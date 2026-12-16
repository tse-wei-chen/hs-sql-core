namespace HsSqlAgent.SqlCore.Rewrite

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Text
open System.Text.RegularExpressions
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.Rewrite.CoreModel
open HsSqlAgent.SqlCore.Rewrite.Typestate

module internal RenderSupport =

    type Provider = PostgreSql | MySql | SqlServer | SQLite | Oracle | Firebird

    // Independent of the source lexer character/token caps: a dialect
    // renderer can expand validated AST nodes when lowering SQL.
    [<Literal>]
    let MaxRenderedSqlLength = 16777216 // UTF-16 code units

    // Guard transient SQL-emitter copies independently of final SQL size.
    // This is a conservative work ceiling, NOT an absolute process RSS cap.
    [<Literal>]
    let private MaxRenderedSqlWorkLength = 134217728L // aggregate appended UTF-16 units

    // Immutable collection references and scope/ordinal travel by value.
    // Do not allocate a reference tuple at every continuation snapshot.
    [<Struct>]
    type private BindingState =
        { Parameters: ImmutableList<obj | null>
          SharedParameters: ImmutableDictionary<string, string * (obj | null)>
          SharedScope: string option
          SharedOrdinal: int }

    [<Struct>]
    type private CompletedFrame =
        { Value: obj | null
          Finish: BindingState }

    type private RenderFrame(action: unit -> obj | null, start: BindingState) =
        // A terminal continuation has no child occurrences to replay.
        // Allocate the child buffer only when the first child is requested.
        let mutable children: ResizeArray<RenderFrame> voption = ValueNone
        member _.Run() = action ()
        member _.Start = start
        member _.Children =
            match children with
            | ValueSome existing -> existing
            | ValueNone ->
                let buffer = ResizeArray<RenderFrame>()
                children <- ValueSome buffer
                buffer
        member val NextChild = 0 with get, set
        member val Result: CompletedFrame voption = ValueNone with get, set

    type private RenderSuspension(owner: obj, frame: RenderFrame) =
        inherit Exception()
        member _.Owner = owner
        member _.Frame = frame

    type RenderContext(provider: Provider, targetRuntime: TargetRuntime, sourceSpan: Span) =
        let mutable parameters = ImmutableList<obj | null>.Empty
        let mutable sharedParameters = ImmutableDictionary.Create<string, string * (obj | null)>(StringComparer.Ordinal)
        let mutable sharedScope: string option = None
        let mutable sharedOrdinal = 0
        let mutable appendedWork = 0L
        let owner = obj ()
        let mutable driving = false
        let mutable current: RenderFrame option = None
        let mutable inlineDepth = 0
        let mutable activeQuery: Query option = None
        // Structural eligibility only: no SQL, scopes or bindings are cached
        // by Query identity. Emission results remain occurrence-specific.
        let localQueryProofs = Dictionary<Query, bool>(HashIdentity.Reference)
        let capture () : BindingState =
            { Parameters = parameters
              SharedParameters = sharedParameters
              SharedScope = sharedScope
              SharedOrdinal = sharedOrdinal }
        let restore (snapshot: BindingState) =
            parameters <- snapshot.Parameters
            sharedParameters <- snapshot.SharedParameters
            sharedScope <- snapshot.SharedScope
            sharedOrdinal <- snapshot.SharedOrdinal

        let failBudget code detail : 'T =
            let location =
                if sourceSpan.Start >= 0 && sourceSpan.Length >= 0 then
                    SqlDiagnosticSpan(sourceSpan.Start, sourceSpan.Length)
                else
                    Unchecked.defaultof<SqlDiagnosticSpan>
            raise (
                SqlCompilationException(
                    detail,
                    SqlDiagnostic(
                        code,
                        SqlDiagnosticStage.RenderingInvariant,
                        SqlDiagnosticCategory.Resource,
                        detail,
                        location)))

        let parameterName index =
            match provider with Oracle -> ":p" + string index | _ -> "@p" + string index

        member _.Provider = provider
        member _.TargetRuntime = targetRuntime

        member this.Bind(value: obj | null) =
            RewriteResourceBudget.checkpoint ()
            match sharedScope with
            | Some scope ->
                let key = scope + ":" + string sharedOrdinal
                sharedOrdinal <- sharedOrdinal + 1
                this.BindShared(key, value)
            | None ->
                let name = parameterName parameters.Count
                parameters <- parameters.Add(value)
                name

        member _.BindShared(key: string, value: obj | null) =
            RewriteResourceBudget.checkpoint ()
            match sharedParameters.TryGetValue(key) with
            | true, (name, existing) ->
                if not (Object.Equals(existing, value)) then
                    raise (SqlCompilationException(
                        "Native SQL renderer reused semantic binding key '" + key + "' for different values."))
                name
            | false, _ ->
                let name = parameterName parameters.Count
                parameters <- parameters.Add(value)
                sharedParameters <- sharedParameters.Add(key, (name, value))
                name

        member _.WithSharedBindings(scope: string, action: unit -> 'T) : 'T =
            let previousScope = sharedScope
            let previousOrdinal = sharedOrdinal
            sharedScope <- Some scope
            sharedOrdinal <- 0
            try action ()
            finally
                sharedScope <- previousScope
                sharedOrdinal <- previousOrdinal

        member _.Parameters = parameters |> Seq.toList

        /// Resume rendering at occurrence boundaries. Persistent binding
        /// snapshots make retries deterministic without retaining/copying an
        /// accumulated parameter array at every Query depth. Work/allocation
        /// budgets are never rolled back along with semantic binding state.
        member this.ResolveLocal(action: unit -> 'T) : 'T =
            let previousCurrent = current
            let previousDriving = driving
            let previousDepth = inlineDepth
            driving <- false
            try this.Resolve(action, false)
            finally
                current <- previousCurrent
                driving <- previousDriving
                inlineDepth <- previousDepth

        member this.ResolveQuery(query: Query, action: unit -> 'T) : 'T =
            let isLocal () =
                match localQueryProofs.TryGetValue query with
                | true, value -> value
                | _ ->
                    let value = RewriteAstTraversal.isLocalQuery query
                    localQueryProofs.Add(query, value)
                    value
            let run () =
                let previous = activeQuery
                activeQuery <- Some query
                try action ()
                finally activeQuery <- previous
            match activeQuery with
            | Some active when Object.ReferenceEquals(active, query) -> action ()
            // Entry/core/subquery helpers for one occurrence are a fixed
            // call chain, not a child Query edge. Schedule that occurrence
            // once; each actual child Query still crosses the heap driver.
            | _ when isLocal () -> this.ResolveLocal run
            | _ -> this.Resolve(run, false)

        member _.Resolve(action: unit -> 'T, inlineAllowed: bool) : 'T =
            RewriteResourceBudget.checkpoint ()
            if driving && inlineAllowed && inlineDepth < 4 then
                inlineDepth <- inlineDepth + 1
                try action ()
                finally inlineDepth <- inlineDepth - 1
            elif driving then
                let parent = Option.get current
                let index = parent.NextChild
                parent.NextChild <- index + 1
                let children = parent.Children
                let child =
                    if index < children.Count then children.[index]
                    else
                        let frame = RenderFrame((fun () -> box (action ())), capture ())
                        children.Add frame
                        frame
                match child.Result with
                | ValueSome result -> restore result.Finish; unbox<'T> result.Value
                | ValueNone -> raise (RenderSuspension(owner, child))
            else
                let root = RenderFrame((fun () -> box (action ())), capture ())
                let pending = ResizeArray<RenderFrame>()
                pending.Add root
                driving <- true
                try
                    while pending.Count > 0 do
                        RewriteResourceBudget.checkpoint ()
                        let last = pending.Count - 1
                        let frame = pending.[last]
                        current <- Some frame
                        inlineDepth <- 0
                        frame.NextChild <- 0
                        restore frame.Start
                        try
                            let value = frame.Run()
                            frame.Result <- ValueSome { Value = value; Finish = capture () }
                            pending.RemoveAt last
                        with :? RenderSuspension as suspension
                            when Object.ReferenceEquals(owner, suspension.Owner) ->
                            pending.Add suspension.Frame
                    match root.Result with
                    | ValueSome result -> restore result.Finish; unbox<'T> result.Value
                    | ValueNone -> invalidOp "Renderer continuation did not produce a document."
                finally
                    current <- None
                    driving <- false
                    inlineDepth <- 0

        member _.CheckDocumentLength(length: int64) =
            RewriteResourceBudget.checkpoint ()
            if length > int64 MaxRenderedSqlLength then
                failBudget "SQL_COMPILER_RENDERED_OUTPUT_LIMIT"
                    ("Rendered SQL exceeds the maximum " + string MaxRenderedSqlLength + " UTF-16 code units.")

        // The limit is checked BEFORE StringBuilder grows, so a huge
        // intermediate buffer cannot allocate above the rendered-SQL cap.
        // Aggregate emitted work also bounds repeated text-copy paths.
        member _.CheckAppend(existingLength: int, addedLength: int) =
            RewriteResourceBudget.checkpoint ()
            if int64 existingLength + int64 addedLength > int64 MaxRenderedSqlLength then
                failBudget
                    "SQL_COMPILER_RENDERED_OUTPUT_LIMIT"
                    ("Rendered SQL exceeds the maximum "
                     + string MaxRenderedSqlLength + " UTF-16 code units.")
            if appendedWork + int64 addedLength > MaxRenderedSqlWorkLength then
                failBudget
                    "SQL_COMPILER_RENDER_WORK_LIMIT"
                    ("SQL rendering exceeds the maximum "
                     + string MaxRenderedSqlWorkLength + " appended UTF-16 code units.")
            appendedWork <- appendedWork + int64 addedLength

    /// SQL documents compose by reference. No parent Query materializes a
    /// child's complete SQL text; only the final bounded emitter copies text.
    type SqlDocument(ctx: RenderContext, node: SqlDocumentNode, length: int) =
        member _.Context = ctx
        member _.Node = node
        member _.Length = length
        member this.Substring(start: int) =
            if start < 0 || start > length then invalidArg "start" "Invalid SQL document slice."
            RewriteResourceBudget.checkpoint ()
            SqlDocument(ctx, DocumentSlice(this, start), length - start)
        static member ReservedText(ctx: RenderContext, value: string) =
            ctx.CheckDocumentLength(int64 value.Length)
            SqlDocument(ctx, DocumentText value, value.Length)
        static member Text(ctx: RenderContext, value: string) =
            ctx.CheckAppend(0, value.Length)
            SqlDocument(ctx, DocumentText value, value.Length)
        static member Sequence(ctx: RenderContext, values: SqlDocument array) =
            let mutable length = 0L
            for value in values do
                length <- length + int64 value.Length
                ctx.CheckDocumentLength length
            SqlDocument(ctx, DocumentSequence values, int length)
    and SqlDocumentNode =
        | DocumentText of string
        | DocumentSequence of SqlDocument array
        | DocumentSlice of SqlDocument * int

    let doc ctx value = SqlDocument.Text(ctx, value)
    let addDocument ctx (left: obj) (right: obj) =
        let convert (value: obj) =
            match value with
            | :? SqlDocument as value -> value
            | :? string as value -> doc ctx value
            | _ -> invalidOp "Only SQL documents/text can be concatenated."
        SqlDocument.Sequence(ctx, [| convert left; convert right |])
    let joinDocuments ctx separator (items: seq<SqlDocument>) =
        let parts = ResizeArray<SqlDocument>()
        for item in items do
            if parts.Count > 0 then parts.Add(doc ctx separator)
            parts.Add item
        SqlDocument.Sequence(ctx, parts.ToArray())

    type RenderBuffer(ctx: RenderContext, initial: SqlDocument) =
        let parts = ResizeArray<SqlDocument>()
        let mutable length = 0L
        do parts.Add initial; length <- int64 initial.Length
        new(ctx, initial: string) = RenderBuffer(ctx, doc ctx initial)
        member this.Append(value: SqlDocument) =
            ctx.CheckDocumentLength(length + int64 value.Length)
            parts.Add value
            length <- length + int64 value.Length
            this
        member this.Append(value: string) = this.Append(doc ctx value)
        member this.Append(value: char) = this.Append(doc ctx (string value))
        member _.ToDocument() = SqlDocument.Sequence(ctx, parts.ToArray())

    let emitDocument (ctx: RenderContext) (root: SqlDocument) =
        let output = StringBuilder()
        let pending = ResizeArray<struct (SqlDocument * int * int)>()
        pending.Add(struct (root, 0, root.Length))
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let struct (current, start, length) = pending.[last]
            pending.RemoveAt last
            match current.Node with
            | DocumentText value ->
                ctx.CheckAppend(output.Length, length)
                output.Append(value, start, length) |> ignore
            | DocumentSlice(inner, offset) -> pending.Add(struct (inner, start + offset, length))
            | DocumentSequence values ->
                let mutable childEnd = current.Length
                for index = values.Length - 1 downto 0 do
                    let child = values.[index]
                    let childStart = childEnd - child.Length
                    let lower = max start childStart
                    let upper = min (start + length) childEnd
                    if upper > lower then pending.Add(struct (child, lower - childStart, upper - lower))
                    childEnd <- childStart
        ctx.CheckAppend(0, output.Length)
        output.ToString()

    let messageText ctx (message: obj) =
        match message with
        | :? string as value -> value
        | :? SqlDocument as value -> emitDocument ctx value
        | _ -> invalidOp "Compiler diagnostic message must be text."

    let invalidDocument ctx message = invalidOp (messageText ctx message)
