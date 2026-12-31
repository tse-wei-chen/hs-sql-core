namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Text
open System.Text.RegularExpressions
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.Typestate
open HsSqlCore.Compiler.Rewrite.RenderSupport
open HsSqlCore.Compiler.Rewrite.RenderLeaves

module internal RewriteRenderer =

    type RenderedCommand = { Sql: string; Parameters: (obj | null) list; ReturnsRows: bool }

    let private projectionOutputName (item: SelectItem) =
        match item.Alias, Expr.unspan item.Expression with
        | Some alias, _ -> alias
        | None, Column identifier
        | None, BoundColumn(identifier, _) -> Identifier.parts identifier |> List.last
        | _ -> invalidOp "Pagination requires every projected output to have a stable name; use explicit aliases for computed expressions."

    let private isSetQuery (query: Query) = not query.SetOperations.IsEmpty
    let private hasTail (query: Query) =
        not query.OrderBy.IsEmpty || query.Limit.IsSome || query.Offset.IsSome || query.FetchPercent.IsSome || query.FetchWithTies

    // The renderer's Boolean CASE classifier must not recursively consume
    // one CLR call frame per nested CASE result. Keep its original proof:
    // only non-NULL result arms count, and WHEN predicates are not inspected.
    let private isBooleanExpression expression =
        let pending = ResizeArray<Expr>()
        pending.Add expression
        let mutable isBoolean = true
        while isBoolean && pending.Count > 0 do
            let index = pending.Count - 1
            let current = Expr.unspan pending.[index]
            pending.RemoveAt index
            match current with
            | Literal(ScalarValue.Boolean _) -> ()
            | IsNull _ | InList _ | InSubquery _ | Between _
            | Exists _ | Like _ | RegexMatch _ -> ()
            | Unary(UnaryOperator.Not, _) -> ()
            | Binary((BinaryOperator.Equal
                     | BinaryOperator.NotEqual
                     | BinaryOperator.GreaterThan
                     | BinaryOperator.LessThan
                     | BinaryOperator.GreaterThanOrEqual
                     | BinaryOperator.LessThanOrEqual
                     | BinaryOperator.DistinctFrom
                     | BinaryOperator.NotDistinctFrom
                     | BinaryOperator.And
                     | BinaryOperator.Or), _, _) -> ()
            | SimpleCase(_, branches, fallback) ->
                let mutable nonNull = 0
                let push value =
                    match Expr.unspan value with
                    | Literal ScalarValue.Null -> ()
                    | _ ->
                        nonNull <- nonNull + 1
                        pending.Add value
                fallback |> Option.iter push
                NonEmpty.iterReverse (fun (branch: SimpleCaseBranch) ->
                    push branch.Result) branches
                if nonNull = 0 then isBoolean <- false
            | SearchedCase(branches, fallback) ->
                let mutable nonNull = 0
                let push value =
                    match Expr.unspan value with
                    | Literal ScalarValue.Null -> ()
                    | _ ->
                        nonNull <- nonNull + 1
                        pending.Add value
                fallback |> Option.iter push
                NonEmpty.iterReverse (fun (branch: SearchedCaseBranch) ->
                    push branch.Result) branches
                if nonNull = 0 then isBoolean <- false
            | _ -> isBoolean <- false
        isBoolean

    let private renderBooleanTruthValue expression =
        match Expr.unspan expression with
        | Literal(ScalarValue.Boolean true) -> "1"
        | Literal(ScalarValue.Boolean false) -> "0"
        | Literal ScalarValue.Null -> "NULL"
        | _ ->
            raise (SqlCompilationException(
                "Boolean CASE predicates currently require literal TRUE, FALSE, or NULL branch results; richer predicate results remain fail-closed."))

    // Most SQL predicates contain a bound column and a literal, not a
    // recursive scalar graph. Preserve the old allocation-free leaf path
    // instead of constructing a StringBuilder and two frame stacks for
    // each comparison in a long AND/OR chain.
    let private isScalarLeaf expression =
        match Expr.unspan expression with
        | Expr.Column _ | Expr.BoundColumn _ | Expr.Wildcard _
        | Expr.OrderOrdinal _ | Expr.Literal _ | Expr.Interval _ -> true
        | _ -> false

    // SQL fragments are emitted in source order. Text frames and Expr
    // frames share one heap-backed stack, so right-deep and alternating
    // arithmetic / unary / predicate trees do not consume CLR call frames.
    // Distinct field names are required by an F# struct discriminated union.
    [<Struct>]
    type private ScalarRenderFrame =
        | ScalarNode of expression: Expr
        | ScalarText of emittedText: string
        | ScalarRegexCheck
        | ScalarCastComplete of castExpression: Expr
        | ScalarConcatProof of unprovenMessage: string

    // Nested PostgreSQL SET branches share an append-only SQL buffer.
    // Explicit frames avoid a CLR Query -> branch Query recursion and the
    // previous O(depth^2) intermediate SQL materialization.
    type private SetEmitFrame =
        | EnterSetBody of Query
        | EmitSetBranch of SetBranch
        | CloseNestedSet

    // Used by the mixed CTE / derived source streaming path. A single
    // output buffer owns every nested Query boundary, so alternating
    // wrappers never allocate and copy a complete child SQL string.
    type private MixedQueryEmitFrame =
        | FinishMixedCte of outer: Query * cte: Cte
        | FinishMixedDerived of outer: Query * alias: IdentifierPart
        | FinishMixedLateral of outer: Query * alias: IdentifierPart
        | FinishMixedJoinedLateral of outer: Query * preceding: TableSource * alias: IdentifierPart * onPredicate: Expr
        | FinishMixedPrefixedJoinedLateral of outer: Query * preceding: TableSource * earlier: Join list * alias: IdentifierPart * onPredicate: Expr

    let rec private renderExpr (ctx: RenderContext) expression : SqlDocument =
        let plain = Expr.unspan expression
        match plain with
        | Column _ | BoundColumn _ | Literal _ | Wildcard _ | OrderOrdinal _ | Interval _ ->
            renderExprCore ctx plain
        | _ -> ctx.Resolve((fun () -> renderExprCore ctx plain), true)

    and private renderExprCore (ctx: RenderContext) expression : SqlDocument =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        RewriteStackSafety.compile SqlDiagnosticStage.RenderingInvariant
        match expression with
        | Expr.Spanned _ -> renderExpr ctx (Expr.unspan expression)
        | Expr.Column identifier
        | Expr.BoundColumn(identifier, _) -> renderIdentifier ctx identifier
        | Expr.Wildcard None -> doc ctx "*"
        | Expr.Wildcard(Some identifier) -> renderIdentifier ctx identifier + ".*"
        | Expr.OrderOrdinal ordinal -> doc ctx (string (PositiveRowCount.value ordinal))
        | Expr.Literal value -> doc ctx (renderLiteral ctx value)
        | Expr.Interval literal ->
            match ctx.Provider with
            | PostgreSql -> "CAST(" + ctx.Bind(box (IntervalLiteral.value literal)) + " AS interval)"
            | _ -> invalidOp "INTERVAL lowering is not available for this provider."
        | Expr.DateAdd(unit, amountExpression, valueExpression) ->
            match SqlDateMathCapabilityRules.TargetValidationError(unit, providerTool ctx.Provider, "CORE_DATE_ADD") with
            | null -> ()
            | message -> raise (SqlCompilationException(message))
            let amount = renderExpr ctx amountExpression
            let value = renderExpr ctx valueExpression
            let keyword = SqlDateMathUnit.Keyword unit
            match ctx.Provider with
            | SqlServer ->
                "DATEADD(" + keyword + ", " + amount + ", " + value + ")"
            | MySql ->
                "TIMESTAMPADD(" + keyword + ", " + amount + ", " + value + ")"
            | Firebird ->
                match unit with
                | SqlDateMathUnit.Quarter ->
                    "DATEADD(MONTH, (" + amount + " * 3), " + value + ")"
                | _ ->
                    "DATEADD(" + keyword + ", " + amount + ", " + value + ")"
            | PostgreSql ->
                let interval =
                    match unit with
                    | SqlDateMathUnit.Day -> "INTERVAL '1 day'"
                    | SqlDateMathUnit.Week -> "INTERVAL '1 week'"
                    | SqlDateMathUnit.Month -> "INTERVAL '1 month'"
                    | SqlDateMathUnit.Quarter -> "INTERVAL '3 months'"
                    | SqlDateMathUnit.Year -> "INTERVAL '1 year'"
                    | SqlDateMathUnit.Hour -> "INTERVAL '1 hour'"
                    | SqlDateMathUnit.Minute -> "INTERVAL '1 minute'"
                    | SqlDateMathUnit.Second -> "INTERVAL '1 second'"
                "(" + value + " + (" + interval + " * " + amount + "))"
            | Oracle ->
                let interval =
                    match unit with
                    | SqlDateMathUnit.Year
                    | SqlDateMathUnit.Quarter
                    | SqlDateMathUnit.Month ->
                        invalidOp "Oracle calendar-unit DATEADD reached rendering without a lossless rollover proof."
                    | SqlDateMathUnit.Week ->
                        "NUMTODSINTERVAL((" + amount + " * 7), 'DAY')"
                    | SqlDateMathUnit.Day ->
                        "NUMTODSINTERVAL(" + amount + ", 'DAY')"
                    | SqlDateMathUnit.Hour ->
                        "NUMTODSINTERVAL(" + amount + ", 'HOUR')"
                    | SqlDateMathUnit.Minute ->
                        "NUMTODSINTERVAL(" + amount + ", 'MINUTE')"
                    | SqlDateMathUnit.Second ->
                        "NUMTODSINTERVAL(" + amount + ", 'SECOND')"
                "(" + value + " + " + interval + ")"
            | SQLite ->
                let multiplier, modifier =
                    match unit with
                    | SqlDateMathUnit.Month
                    | SqlDateMathUnit.Quarter
                    | SqlDateMathUnit.Year ->
                        invalidOp "SQLite calendar-unit DATEADD reached rendering without a versioned floor-modifier proof."
                    | SqlDateMathUnit.Week -> 7, "day"
                    | SqlDateMathUnit.Day -> 1, "day"
                    | SqlDateMathUnit.Hour -> 1, "hour"
                    | SqlDateMathUnit.Minute -> 1, "minute"
                    | SqlDateMathUnit.Second -> 1, "second"
                let adjusted =
                    if multiplier = 1 then amount
                    else "(" + amount + " * " + string multiplier + ")"
                "DATETIME(" + value + ", PRINTF('%+d " + modifier + "', " + adjusted + "))"
        | Expr.DateDiff(unit, startExpression, finishExpression) ->
            match SqlDateMathCapabilityRules.TargetValidationError(unit, providerTool ctx.Provider, "CORE_DATE_DIFF") with
            | null -> ()
            | message -> raise (SqlCompilationException(message))
            let keyword = SqlDateMathUnit.Keyword unit
            let startValue = renderExpr ctx startExpression
            let finish = renderExpr ctx finishExpression
            match ctx.Provider with
            | PostgreSql ->
                "(CAST(" + finish + " AS date) - CAST(" + startValue + " AS date))"
            | Oracle ->
                "(CAST(" + finish + " AS DATE) - CAST(" + startValue + " AS DATE))"
            | SQLite ->
                "(JULIANDAY(" + finish + ") - JULIANDAY(" + startValue + "))"
            | SqlServer ->
                "DATEDIFF(" + keyword + ", " + startValue + ", " + finish + ")"
            | MySql ->
                "TIMESTAMPDIFF(" + keyword + ", " + startValue + ", " + finish + ")"
            | Firebird ->
                "DATEDIFF(" + keyword + " FROM " + startValue + " TO " + finish + ")"
        | Expr.Unary _ -> renderScalarGraph ctx expression
        | Expr.Binary((BinaryOperator.And | BinaryOperator.Or), _, _) as chain ->
            renderBooleanGraph ctx renderExpr chain
        | Expr.Binary((BinaryOperator.DistinctFrom | BinaryOperator.NotDistinctFrom as op), left, right)
            when ctx.Provider = Oracle ->
            // Oracle null-safe comparison expands the already rendered
            // operands several times. Cache their SQL text once so bind
            // parameters are NOT allocated twice.
            let leftSql = renderExpr ctx left
            let rightSql = renderExpr ctx right
            let equal =
                "CASE WHEN " + leftSql + " IS NULL THEN CASE WHEN " + rightSql
                + " IS NULL THEN 1 ELSE 0 END WHEN " + rightSql
                + " IS NULL THEN 0 WHEN " + leftSql + " = " + rightSql
                + " THEN 1 ELSE 0 END"
            "(" + equal
            + (if op = BinaryOperator.NotDistinctFrom then " = 1)" else " = 0)")
        | Expr.Binary(operator, left, right)
            when isScalarLeaf left && isScalarLeaf right ->
            // The scalar leaves have no nested render graph, so the original
            // direct binary path remains cheaper and retains the exact
            // provider/parameter semantics.
            let leftSql = renderExpr ctx left
            let rightSql = renderExpr ctx right
            match operator, ctx.Provider, ctx.TargetRuntime with
            | BinaryOperator.Modulo, (Oracle | Firebird), _ ->
                "MOD(" + leftSql + ", " + rightSql + ")"
            | BinaryOperator.Concat, MySql, _ ->
                "CONCAT(" + leftSql + ", " + rightSql + ")"
            | BinaryOperator.Concat, SqlServer, SqlServerRuntime(Proven NativePipes) ->
                "(" + leftSql + " || " + rightSql + ")"
            | BinaryOperator.Concat, SqlServer, SqlServerRuntime(Proven PlusOperator) ->
                "(" + leftSql + " + " + rightSql + ")"
            | BinaryOperator.Concat, SqlServer, SqlServerRuntime(Unproven message) ->
                invalidOp (
                    "Validated SQL reached rendering without SQL Server concat proof: "
                    + message)
            | BinaryOperator.NotDistinctFrom, MySql, _ ->
                "(" + leftSql + " <=> " + rightSql + ")"
            | BinaryOperator.DistinctFrom, MySql, _ ->
                "NOT (" + leftSql + " <=> " + rightSql + ")"
            | _ ->
                "(" + leftSql + " " + binaryText operator + " " + rightSql + ")"
        | Expr.Binary _ | Expr.Like _ -> renderScalarGraph ctx expression
        | Expr.RawRegexCall _ ->
            invalidOp "Raw REGEXP_LIKE reached rendering before canonicalization."
        | Expr.RegexMatch _ | Expr.PostgresJsonAccess _ ->
            renderScalarGraph ctx expression
        | Expr.FunctionCall call ->
            renderFunction ctx call
        | Expr.FilteredAggregate(value, predicate) ->
            match ctx.Provider with
            | PostgreSql | SQLite | Oracle | Firebird ->
                renderExpr ctx value + " FILTER (WHERE " + renderPredicate ctx predicate + ")"
            | MySql | SqlServer ->
                match Expr.tryFilteredCountArgument value with
                | Some argument when Expr.isBoundedCountFilterPredicate predicate ->
                    let counted, distinct =
                        match argument with
                        | Expr.AllRows -> doc ctx "1", ""
                        | Expr.DirectColumn value -> renderExpr ctx value, ""
                        | Expr.DirectDistinctColumn value ->
                            renderExpr ctx value, "DISTINCT "
                    let nativeCount =
                        if ctx.Provider = SqlServer then "COUNT_BIG(" else "COUNT("
                    nativeCount + distinct + "CASE WHEN " + renderPredicate ctx predicate
                    + " THEN " + counted + " END)"
                | _ -> invalidOp "Unproven expression.filter reached COUNT CASE lowering."
        | Expr.Windowed(value, window) ->
            let modifier =
                match window.NullTreatment with
                | WindowNullTreatment.DefaultNullTreatment -> ""
                | WindowNullTreatment.IgnoreNulls -> " IGNORE NULLS"
                | WindowNullTreatment.RespectNulls -> " RESPECT NULLS"
            renderExpr ctx value + modifier + " OVER (" + renderWindow ctx window + ")"
        | Expr.Cast _ | Expr.Extract _ -> renderScalarGraph ctx expression
        | Expr.SimpleCase(input, branches, fallback) ->
            let cases = branches |> NonEmpty.toList |> List.map (fun branch -> " WHEN " + renderExpr ctx branch.Match + " THEN " + renderExpr ctx branch.Result) |> joinDocuments ctx ""
            "CASE " + renderExpr ctx input + cases + (fallback |> Option.map (fun value -> " ELSE " + renderExpr ctx value) |> Option.defaultValue (doc ctx "")) + " END"
        | Expr.SearchedCase(branches, fallback) ->
            let cases =
                branches
                |> NonEmpty.toList
                |> List.map (fun branch ->
                    " WHEN " + renderPredicate ctx branch.Condition + " THEN " + renderExpr ctx branch.Result)
                |> joinDocuments ctx ""
            "CASE" + cases + (fallback |> Option.map (fun value -> " ELSE " + renderExpr ctx value) |> Option.defaultValue (doc ctx "")) + " END"
        | Expr.InList _ -> renderScalarGraph ctx expression
        | Expr.InSubquery(value, query, negated) ->
            "(" + renderExpr ctx value
            + (if negated then " NOT IN (" else " IN (")
            + renderSubquery ctx query + "))"
        | Expr.Between _ | Expr.IsNull _ ->
            renderScalarGraph ctx expression
        | Expr.ScalarSubquery query ->
            // Stream a linear scalar SELECT chain, including aliases and
            // non-recursive named/CTE sources. Projection emission precedes
            // the source and alias suffix as in renderSelectBody.
            // Rich query shapes still use the full occurrence driver.
            let mutable current = query
            let mutable wrappers = []
            let mutable scanning = true
            while scanning do
                RewriteResourceBudget.checkpoint ()
                let head = current.Head
                let simple =
                    head.Ctes.IsEmpty
                    && head.DistinctMode = SelectDistinct.AllRows
                    && head.Joins.IsEmpty
                    && head.Where.IsNone && head.GroupBy.IsEmpty
                    && head.Having.IsNone
                    && current.SetOperations.IsEmpty && not (hasTail current)
                    && (match head.From with
                        | None | Some (TableSource.NamedTable _ | TableSource.CteTable _) -> true
                        | _ -> false)
                if not simple then scanning <- false
                else
                    match head.Projection with
                    | [ item ] ->
                        match Expr.unspan item.Expression with
                        | Expr.ScalarSubquery child ->
                            wrappers <- struct (item.Alias, head.From) :: wrappers
                            current <- child
                        | _ -> scanning <- false
                    | _ -> scanning <- false

            if wrappers.IsEmpty then "(" + renderSubquery ctx query + ")"
            else
                let dummySource =
                    match ctx.Provider with
                    | Oracle -> " FROM DUAL"
                    | Firebird -> " FROM RDB$DATABASE"
                    | _ -> ""
                let builder = RenderBuffer(ctx, "")
                builder.Append('(') |> ignore
                for _ in wrappers do
                    RewriteResourceBudget.checkpoint ()
                    builder.Append("SELECT (") |> ignore
                builder.Append(renderSubquery ctx current) |> ignore
                // The list is already in inner-to-outer order. Named/CTE
                // source rendering cannot introduce additional Query edges.
                for struct (alias, source) in wrappers do
                    RewriteResourceBudget.checkpoint ()
                    builder.Append(')') |> ignore
                    alias |> Option.iter (fun name ->
                        builder.Append(" AS ").Append(renderAlias ctx name) |> ignore)
                    match source with
                    | Some table -> builder.Append(" FROM ").Append(renderSource ctx table) |> ignore
                    | None -> builder.Append(dummySource) |> ignore
                builder.Append(')') |> ignore
                builder.ToDocument()
        | Expr.Exists(query, negated) ->
            renderExistsQueryChain ctx query negated

    // A SELECT-with-EXISTS-WHERE chain forms one SQL output stream, not
    // one completed SQL string per enclosing Query. Materializing every
    // inner SELECT first causes quadratic allocations for mixed Expr/Query
    // nesting even after Binder and Normalizer have become iterative.
    //
    // Restrict this fast path to inert, single-leaf SELECTs so every dialect
    // keeps its exact projection parameter and dummy-FROM order. Any CTE,
    // set branch, paging tail, non-EXISTS predicate, or richer SELECT returns
    // to the original provider-aware renderSubquery path.
    and private renderExistsQueryChain (ctx: RenderContext) query negated =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let dummyFrom =
            match ctx.Provider with
            | Oracle -> " FROM DUAL"
            | Firebird -> " FROM RDB$DATABASE"
            | _ -> ""
        let tryWrapper (current: Query) =
            let head = current.Head
            if not head.Ctes.IsEmpty
               || head.DistinctMode <> SelectDistinct.AllRows
               || not head.Joins.IsEmpty
               || not head.GroupBy.IsEmpty || head.Having.IsSome
               || not current.SetOperations.IsEmpty || hasTail current then
                None
            else
                match head.Projection, head.Where with
                | [ { Alias = None; Expression = projected } ], Some predicate ->
                    match head.From, Expr.unspan projected, Expr.unspan predicate with
                    | (None | Some(TableSource.NamedTable _ | TableSource.CteTable _)),
                      (Literal _ | Column _ | BoundColumn _),
                      Exists(child, isNegated) ->
                        Some(projected, head.From, child, isNegated)
                    | _ -> None
                | _ -> None
        // Ordinary EXISTS has no wrappers: don't allocate a builder or
        // per-query continuation state just to surround one subquery.
        if Option.isNone (tryWrapper query) then
            (if negated then "NOT EXISTS (" else "EXISTS (")
            + renderSubquery ctx query + ")"
        else
            let mutable current = query
            let mutable currentNegated = negated
            let mutable wrapping = true
            let mutable levels = 0
            let output = RenderBuffer(ctx, "")
            while wrapping do
                match tryWrapper current with
                | Some(projected, source, child, innerNegated) ->
                    RewriteStackSafety.compile SqlDiagnosticStage.RenderingInvariant
                    output.Append(if currentNegated then "NOT EXISTS (" else "EXISTS (")
                          .Append("SELECT ")
                          .Append(renderExpr ctx projected) |> ignore
                    match source with
                    | Some named -> output.Append(" FROM ").Append((renderSource ctx named) : SqlDocument) |> ignore
                    | None -> output.Append(dummyFrom) |> ignore
                    output.Append(" WHERE ") |> ignore
                    levels <- Operators.(+) levels 1
                    current <- child
                    currentNegated <- innerNegated
                | None -> wrapping <- false
            output.Append(if currentNegated then "NOT EXISTS (" else "EXISTS (")
                  .Append(renderSubquery ctx current)
                  .Append(')') |> ignore
            for _ in 1 .. levels do output.Append(')') |> ignore
            output.ToDocument()

    and private renderPredicate (ctx: RenderContext) expression : SqlDocument =
        ctx.Resolve((fun () -> renderPredicateCore ctx (Expr.unspan expression)), true)

    and private renderPredicateCore (ctx: RenderContext) expression : SqlDocument =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        match ctx.Provider with
        | Oracle | SqlServer ->
            match expression with
            | Spanned(_, inner) -> renderPredicate ctx inner
            | Literal(ScalarValue.Boolean true) -> doc ctx "(1 = 1)"
            | Literal(ScalarValue.Boolean false) -> doc ctx "(1 = 0)"
            | Unary(UnaryOperator.Not, operand) ->
                "NOT (" + renderPredicate ctx operand + ")"
            | Binary((BinaryOperator.And | BinaryOperator.Or), _, _) as chain ->
                renderBooleanGraph ctx renderPredicate chain
            | SimpleCase(input, branches, fallback) when isBooleanExpression expression ->
                let cases =
                    branches
                    |> NonEmpty.toList
                    |> List.map (fun branch ->
                        " WHEN " + renderExpr ctx branch.Match
                        + " THEN " + renderBooleanTruthValue branch.Result)
                    |> joinDocuments ctx ""
                let otherwise =
                    fallback
                    |> Option.map (fun value -> " ELSE " + renderBooleanTruthValue value)
                    |> Option.defaultValue (doc ctx "")
                "(CASE " + renderExpr ctx input + cases + otherwise + " END = 1)"
            | SearchedCase(branches, fallback) when isBooleanExpression expression ->
                let cases =
                    branches
                    |> NonEmpty.toList
                    |> List.map (fun branch ->
                        " WHEN " + renderPredicate ctx branch.Condition
                        + " THEN " + renderBooleanTruthValue branch.Result)
                    |> joinDocuments ctx ""
                let otherwise =
                    fallback
                    |> Option.map (fun value -> " ELSE " + renderBooleanTruthValue value)
                    |> Option.defaultValue (doc ctx "")
                "(CASE" + cases + otherwise + " END = 1)"
            | _ -> renderExpr ctx expression
        | PostgreSql | MySql | SQLite | Firebird ->
            renderExpr ctx expression

    // A Boolean subtree can be left-deep, right-deep or balanced. Each
    // pending binary uses ONE struct frame: after rendering its left child,
    // append its operator; after rendering its right child, close exactly
    // that parent's parentheses. No node reordering, Boolean reassociation,
    // per-node option allocations or managed recursion is needed.
    and private renderBooleanGraph
        (ctx: RenderContext)
        (renderLeaf: RenderContext -> Expr -> SqlDocument)
        expression =
        let pending = ResizeArray<struct (BinaryOperator * Expr * bool)>()
        let builder = RenderBuffer(ctx, "")
        let mutable current = expression
        let mutable visiting = true
        while visiting || pending.Count > 0 do
            if visiting then
                match Expr.unspan current with
                | Binary((BinaryOperator.And | BinaryOperator.Or as op), left, right) ->
                    RewriteStackSafety.compile SqlDiagnosticStage.RenderingInvariant
                    builder.Append('(') |> ignore
                    pending.Add(struct (op, right, false))
                    current <- left
                | _ ->
                    builder.Append(renderLeaf ctx current) |> ignore
                    visiting <- false
            else
                let last = pending.Count - 1
                let struct (op, right, leftFinished) = pending.[last]
                if leftFinished then
                    pending.RemoveAt last
                    builder.Append(')') |> ignore
                else
                    pending.[last] <- struct (op, right, true)
                    builder.Append(' ').Append(binaryText op).Append(' ') |> ignore
                    current <- right
                    visiting <- true
        builder.ToDocument()

    // Preserve exact nested parentheses and left-to-right parameter
    // binding while avoiding depth-proportional recursion and intermediate
    // SQL prefixes for left-deep arithmetic trees. Complex operators (e.g.
    // MOD, CONCAT, IS DISTINCT FROM) continue through their dialect-aware
    // renderer instead of being incorrectly treated as infix arithmetic.
    // Emit the compositional scalar grammar into ONE StringBuilder. The
    // old renderExpr recursively entered itself through every unary,
    // right-nested binary, CAST, LIKE, BETWEEN and IN-list node. Arithmetic
    // is not flattened or reassociated: parentheses are emitted exactly
    // as for the recursive implementation, including dialect-specific
    // MOD/CONCAT/NULL-safe forms and left-to-right parameter binding.
    and private renderScalarGraph (ctx: RenderContext) root =
        let pending = ResizeArray<ScalarRenderFrame>()
        let output = RenderBuffer(ctx, "")
        let inline node value = pending.Add(ScalarNode value)
        let inline text (value: string) = pending.Add(ScalarText value)
        let append (value: string) = output.Append(value) |> ignore
        let wrap prefix suffix child =
            append prefix
            text suffix
            node child
        let binary prefix separator suffix left right =
            append prefix
            text suffix
            node right
            text separator
            node left
        node root
        while pending.Count > 0 do
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt last
            match frame with
            | ScalarText fragment -> append fragment
            | ScalarRegexCheck ->
                match ctx.Provider with
                | SQLite | Firebird ->
                    invalidOp (capabilityError ctx.Provider "function.regex_match")
                | _ -> ()
            | ScalarConcatProof message ->
                invalidOp (
                    "Validated SQL reached rendering without SQL Server concat proof: "
                    + message)
            | ScalarCastComplete original ->
                match Expr.unspan original with
                | Expr.Cast(_, targetType) ->
                    append (
                        " AS "
                        + RewriteCastTypes.renderTarget
                            (providerTool ctx.Provider) targetType
                        + ")")
                | _ -> invalidOp "Scalar CAST completion frame lost its source AST."
            | ScalarNode original ->
                RewriteStackSafety.compile SqlDiagnosticStage.RenderingInvariant
                match Expr.unspan original with
                | Expr.Unary(UnaryOperator.Not, operand) ->
                    wrap "NOT (" ")" operand
                | Expr.Unary(UnaryOperator.Negate, operand) ->
                    wrap "(-" ")" operand
                | Expr.Unary(UnaryOperator.Positive, operand) ->
                    wrap "(+" ")" operand
                | Expr.Binary((BinaryOperator.DistinctFrom
                              | BinaryOperator.NotDistinctFrom), _, _)
                    when ctx.Provider = Oracle ->
                    // Oracle expands operands more than once; renderExpr
                    // caches them in the special-case branch above.
                    output.Append(renderExpr ctx original) |> ignore
                | Expr.Binary(op, left, right) ->
                    match op, ctx.Provider, ctx.TargetRuntime with
                    | BinaryOperator.Modulo, (Oracle | Firebird), _ ->
                        binary "MOD(" ", " ")" left right
                    | BinaryOperator.Concat, MySql, _ ->
                        binary "CONCAT(" ", " ")" left right
                    | BinaryOperator.Concat, SqlServer,
                        SqlServerRuntime(Proven NativePipes) ->
                        binary "(" " || " ")" left right
                    | BinaryOperator.Concat, SqlServer,
                        SqlServerRuntime(Proven PlusOperator) ->
                        binary "(" " + " ")" left right
                    | BinaryOperator.Concat, SqlServer,
                        SqlServerRuntime(Unproven message) ->
                        // A nonportable concat proof originally fails AFTER
                        // its left and right operands have been rendered.
                        pending.Add(ScalarConcatProof message)
                        binary "(" " + " ")" left right
                    | BinaryOperator.NotDistinctFrom, MySql, _ ->
                        binary "(" " <=> " ")" left right
                    | BinaryOperator.DistinctFrom, MySql, _ ->
                        binary "NOT (" " <=> " ")" left right
                    | _ ->
                        binary "(" (" " + binaryText op + " ") ")" left right
                | Expr.IsNull(value, negated) ->
                    wrap "(" (if negated then " IS NOT NULL)" else " IS NULL)") value
                | Expr.Between(value, lower, upper, negated) ->
                    append "("
                    text ")"
                    node upper
                    text " AND "
                    node lower
                    text (if negated then " NOT BETWEEN " else " BETWEEN ")
                    node value
                | Expr.InList(value, items, negated) ->
                    append "("
                    text "))"
                    let entries = NonEmpty.toList items |> List.toArray
                    for index = entries.Length - 1 downto 0 do
                        node entries.[index]
                        if index > 0 then text ", "
                    text (if negated then " NOT IN (" else " IN (")
                    node value
                | Expr.Like(value, pattern, escape, negated, insensitive) ->
                    if insensitive && ctx.Provider <> PostgreSql then
                        invalidOp (capabilityError ctx.Provider "operator.ilike")
                    append (if negated then "NOT ((" else "(")
                    text (if negated then "))" else ")")
                    text (escape
                          |> Option.map (fun value ->
                              " ESCAPE " + renderLikeEscape ctx.Provider value)
                          |> Option.defaultValue "")
                    node pattern
                    text (if insensitive then " ILIKE " else " LIKE ")
                    node value
                | Expr.RegexMatch(value, pattern) ->
                    match ctx.Provider with
                    | PostgreSql ->
                        binary "(" " ~ " ")" value pattern
                    | MySql | Oracle | SqlServer ->
                        binary "REGEXP_LIKE(" ", " ")" value pattern
                    | SQLite | Firebird ->
                        // Historically target checks happen after both
                        // operand subtrees are rendered.
                        pending.Add ScalarRegexCheck
                        binary "REGEXP_LIKE(" ", " ")" value pattern
                | Expr.PostgresJsonAccess(value, selector, resultKind) ->
                    if ctx.Provider <> PostgreSql then
                        invalidOp (capabilityError ctx.Provider "json.operator.postgres_arrow")
                    // The legacy renderer binds the selector first, then
                    // visits the value expression. Retain that exact order.
                    let selectorSql =
                        match selector with
                        | PostgresJsonProperty key -> ctx.Bind(box key)
                        | PostgresJsonArrayIndex index -> ctx.Bind(box index)
                    let operator =
                        match resultKind with
                        | JsonResult -> "->"
                        | TextResult -> "->>"
                    wrap "(" (" " + operator + " " + selectorSql + ")") value
                | Expr.Cast(value, _) ->
                    // CAST target validation/rendering runs only after its
                    // operand, retaining the previous diagnostic precedence.
                    append "CAST("
                    pending.Add(ScalarCastComplete original)
                    node value
                | Expr.Extract(field, value) ->
                    let part =
                        ExtractField.value field
                        |> fun value -> value.Trim().ToUpperInvariant()
                    let oracleClock =
                        match ctx.Provider, part, Expr.unspan value with
                        | Oracle, ("HOUR" | "MINUTE" | "SECOND"), Literal(ScalarValue.LocalDateTime stamp) ->
                            stamp.Year >= 1753 && stamp.Ticks % TimeSpan.TicksPerSecond = 0L
                        | _ -> false
                    if not oracleClock then
                        match SqlDatePartCapabilityRules.TargetValidationError(part, providerTool ctx.Provider) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    match ctx.Provider with
                    | SqlServer when part = "ISODOW" ->
                        // Monday anchor and normalized remainder also cover dates before 1900.
                        wrap "((((DATEDIFF(day, CONVERT(date, '19000101', 112), CAST(" " AS DATE)) % 7) + 7) % 7) + 1)" value
                    | SqlServer when part = "DOW" ->
                        // Sunday anchor: independent of DATEFIRST and session language.
                        wrap "(((DATEDIFF(day, CONVERT(date, '19000107', 112), CAST(" " AS DATE)) % 7) + 7) % 7)" value
                    | SqlServer when part = "DOY" ->
                        wrap "DATEPART(DAYOFYEAR, CAST(" " AS DATE))" value
                    | SqlServer when part = "YEARDAY" ->
                        // Firebird YEARDAY is zero-based, unlike SQL Server DAYOFYEAR.
                        wrap "(DATEPART(DAYOFYEAR, CAST(" " AS DATE)) - 1)" value
                    | SqlServer when part = "ISOYEAR" ->
                        // The ISO week-year is the year of its Thursday; the target proof
                        // requires SQL Server 16.0+. Render the operand only once.
                        wrap "YEAR(DATEADD(day, 3, DATETRUNC(ISO_WEEK, CAST(" " AS DATE))))" value
                    | SqlServer when part = "WEEK" ->
                        wrap "DATEPART(ISO_WEEK, CAST(" " AS DATE))" value
                    | SqlServer ->
                        wrap ("DATEPART(" + part + ", ") ")" value
                    | MySql when part = "ISODOW" ->
                        // WEEKDAY is Monday=0..Sunday=6; ISO is 1..7.
                        wrap "(WEEKDAY(" ") + 1)" value
                    | MySql when part = "DOW" ->
                        // DAYOFWEEK is Sunday=1..Saturday=7, DOW is 0..6.
                        wrap "(DAYOFWEEK(CAST(" " AS DATE)) - 1)" value
                    | MySql when part = "WEEK" ->
                        // MySQL session default_week_format is not ISO.
                        // Mode 3 is Monday-first, week 1 with >=4 days.
                        wrap "WEEK(CAST(" " AS DATE), 3)" value
                    | MySql when part = "ISOYEAR" ->
                        // Mode 3 is ISO Monday-first, week 1 has >=4 days.
                        // YEARWEEK contains the week-year as its leading digits.
                        wrap "(YEARWEEK(CAST(" " AS DATE), 3) DIV 100)" value
                    | MySql when part = "DOY" ->
                        // MySQL's DAYOFYEAR is one-based, like PostgreSQL DOY.
                        wrap "DAYOFYEAR(CAST(" " AS DATE))" value
                    | MySql when part = "YEARDAY" ->
                        // Firebird YEARDAY is zero-based, unlike DAYOFYEAR.
                        wrap "(DAYOFYEAR(CAST(" " AS DATE)) - 1)" value
                    | MySql ->
                        wrap (part + "(") ")" value
                    | PostgreSql when part = "YEARDAY" ->
                        // Preserve Firebird's zero-based indexing and SMALLINT
                        // result when targeting PostgreSQL's one-based DOY.
                        wrap "CAST((EXTRACT(DOY FROM " ") - 1) AS SMALLINT)" value
                    | Oracle when oracleClock ->
                        wrap ("EXTRACT(" + part + " FROM CAST(") " AS TIMESTAMP))" value
                    | Oracle when part = "QUARTER" ->
                        wrap "CEIL(EXTRACT(MONTH FROM CAST(" " AS DATE)) / 3)" value
                    | Oracle when part = "ISODOW" ->
                        // Normalize negative remainders; TRUNC removes time-of-day.
                        wrap "(MOD(MOD(TRUNC(CAST(" " AS DATE)) - DATE '1900-01-01', 7) + 7, 7) + 1)" value
                    | Oracle when part = "DOW" ->
                        wrap "MOD(MOD(TRUNC(CAST(" " AS DATE)) - DATE '1900-01-07', 7) + 7, 7)" value
                    | Oracle when part = "DOY" ->
                        // DDD is one-based; explicitly select the Gregorian calendar.
                        wrap "TO_NUMBER(TO_CHAR(CAST(" " AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian'))" value
                    | Oracle when part = "YEARDAY" ->
                        wrap "(TO_NUMBER(TO_CHAR(CAST(" " AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian')) - 1)" value
                    | Oracle when part = "WEEK" ->
                        // IW is the ISO week number; the date operand is rendered once.
                        wrap "TO_NUMBER(TO_CHAR(CAST(" " AS DATE), 'IW'))" value
                    | Oracle when part = "ISOYEAR" ->
                        // ISO Monday + three days gives the week's Thursday.
                        // TRUNC uses Gregorian rules independent of NLS_CALENDAR.
                        wrap "EXTRACT(YEAR FROM (TRUNC(CAST(" " AS DATE), 'IW') + 3))" value
                    | PostgreSql | Oracle ->
                        wrap ("EXTRACT(" + part + " FROM ") ")" value
                    | Firebird when part = "ISOYEAR" ->
                        // 0001-01-01 is Monday. Nonnegative integer division locates
                        // the week's Monday; +3 reaches Thursday within the DATE range.
                        // Render the date operand once and bound DATEADD's integer offset.
                        wrap "EXTRACT(YEAR FROM DATEADD(CAST((DATEDIFF(DAY FROM DATE '0001-01-01' TO CAST(" " AS DATE)) / 7) * 7 + 3 AS INTEGER) DAY TO DATE '0001-01-01'))" value
                    | Firebird when part = "ISODOW" ->
                        // Firebird WEEKDAY is Sunday=0..Saturday=6, while
                        // PostgreSQL ISODOW is Monday=1..Sunday=7. Both the
                        // range and the result metadata are bounded.
                        wrap "CAST((MOD(EXTRACT(WEEKDAY FROM CAST(" " AS DATE)) + 6, 7) + 1) AS SMALLINT)" value
                    | Firebird when part = "DOY" ->
                        // Firebird YEARDAY is zero-based; PostgreSQL DOY is not.
                        // Explicit cast avoids Firebird INT128 result inference.
                        wrap "CAST((EXTRACT(YEARDAY FROM CAST(" " AS DATE)) + 1) AS SMALLINT)" value
                    | Firebird when part = "QUARTER" ->
                        // Firebird 5 added native QUARTER. The MONTH form also
                        // works on older Firebird versions: month is 1..12,
                        // so positive integer division yields quarter 1..4.
                        // Native QUARTER returns SMALLINT. Explicitly preserve
                        // that result type: Firebird integer arithmetic can
                        // otherwise infer INT128 and change the CLR contract.
                        wrap "CAST(((EXTRACT(MONTH FROM CAST(" " AS DATE)) + 2) / 3) AS SMALLINT)" value
                    | Firebird ->
                        let nativePart = if part = "DOW" then "WEEKDAY" else part
                        // Calendar fields need a DATE; clock fields must keep
                        // the time-of-day (including fractional seconds).
                        let castType =
                            match part with
                            | "HOUR" | "MINUTE" | "SECOND" -> "TIME"
                            | _ -> "DATE"
                        wrap ("EXTRACT(" + nativePart + " FROM CAST(") (" AS " + castType + "))") value
                    | SQLite when part = "ISODOW" ->
                        // STRFTIME('%w') is Sunday=0..Saturday=6 and text.
                        // Preserve Monday=1..Sunday=7 with integer metadata.
                        wrap "CAST(((CAST(STRFTIME('%w', " ") AS INTEGER) + 6) % 7) + 1 AS INTEGER)" value
                    | SQLite when part = "DOW" ->
                        // Sunday-zero numbering is already native; cast text to integer.
                        wrap "CAST(STRFTIME('%w', " ") AS INTEGER)" value
                    | SQLite when part = "WEEK" ->
                        // The ISO week belongs to the week's Thursday.
                        // Its 1-based ordinal maps to week 1..53 by integer division.
                        // Compatible with SQLite before 3.46 (%V support).
                        wrap "CAST((((CAST(STRFTIME('%j', DATE(" ", '-3 days', 'weekday 4')) AS INTEGER) - 1) / 7) + 1) AS INTEGER)" value
                    | SQLite when part = "ISOYEAR" ->
                        // ISO week-year = Gregorian year of its Thursday.
                        // Portable to SQLite versions older than %G support.
                        // DATE(value, '-3 days', 'weekday 4') reaches that Thursday.
                        wrap "CAST(STRFTIME('%Y', DATE(" ", '-3 days', 'weekday 4')) AS INTEGER)" value
                    | SQLite when part = "DOY" ->
                        // STRFTIME('%j') returns text "001".."366", not an integer.
                        wrap "CAST(STRFTIME('%j', " ") AS INTEGER)" value
                    | SQLite when part = "YEARDAY" ->
                        // Retain Firebird's zero-based 0..365 range.
                        wrap "(CAST(STRFTIME('%j', " ") AS INTEGER) - 1)" value
                    | SQLite ->
                        let fmt =
                            match part with
                            | "YEAR" -> "%Y" | "MONTH" -> "%m"
                            | "DAY" -> "%d" | "HOUR" -> "%H"
                            | "MINUTE" -> "%M" | "SECOND" -> "%S"
                            | "QUARTER" -> "%m"
                            | _ ->
                                raise (SqlCompilationException(
                                    "SQLite does not support date part " + part + "."))
                        let prefix =
                            if part = "QUARTER" then
                                "CAST(((CAST(STRFTIME('" + fmt + "', "
                            else "CAST(STRFTIME('" + fmt + "', "
                        let suffix =
                            if part = "QUARTER" then
                                ") AS INTEGER) + 2) / 3) AS INTEGER)"
                            else ") AS INTEGER)"
                        wrap prefix suffix value
                | _ ->
                    // Functions, CASE, windows and Query bodies still have
                    // their specialized semantic/parameter pathways. Only
                    // non-compositional leaves are delegated.
                    output.Append(renderExpr ctx original) |> ignore
        output.ToDocument()

    // Keep dialect-specific locals off the ordinary function rendering stack.
    and private renderNativeSyntax (ctx: RenderContext) (call: FunctionCall) (dispatchName: string) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let fail message = raise (SqlCompilationException(messageText ctx message))
        let requireCount count =
            if call.Arguments.Length <> count || call.IsDistinct then fail "Invalid native function arguments."
        let literalText label expression =
            match Expr.unspan expression with
            | Literal(ScalarValue.Text value) -> value
            | _ -> fail (label + " must be a literal.")
        match dispatchName with
        | ("CURRENT_USER" | "SESSION_USER" | "SYSTEM_USER") when ctx.Provider = PostgreSql ->
            requireCount 0
            doc ctx dispatchName
        | "SESSIONTIMEZONE" when ctx.Provider = Oracle ->
            requireCount 0
            doc ctx dispatchName
        | "LIKELIHOOD" when ctx.Provider = SQLite ->
            requireCount 2
            // SQLite requires a floating-point constant at statement preparation.
            match Expr.unspan call.Arguments[1] with
            | Literal(ScalarValue.Decimal p) when p >= 0M && p <= 1M ->
                let probability = p.ToString("0.0###########################", Globalization.CultureInfo.InvariantCulture)
                "LIKELIHOOD(" + renderExpr ctx call.Arguments[0] + ", " + probability + ")"
            | _ -> fail "SQLite LIKELIHOOD requires a decimal literal between 0 and 1."
        | name when NativeFunctionRules.isOrderedSet name ->
            requireCount (if name = "MODE" then 0 else 1)
            let direct = call.Arguments |> List.map (renderExpr ctx) |> joinDocuments ctx ", "
            let order = call.AggregateOrderBy |> List.collect (renderOrderBy ctx false)
            if order.Length <> 1 then fail "Ordered-set functions require a single native ordering key."
            name + "(" + direct + ") WITHIN GROUP (ORDER BY " + order.Head + ")"
        | "IS_JSON_STRICT" when ctx.Provider = Oracle ->
            requireCount 1
            "(" + renderExpr ctx call.Arguments[0] + " IS JSON STRICT)"
        | "JSON_TEXTCONTAINS" when ctx.Provider = Oracle ->
            requireCount 3
            let path = literalText "JSON_TEXTCONTAINS path" call.Arguments[1]
            "JSON_TEXTCONTAINS(" + renderExpr ctx call.Arguments[0] + ", " + quoteSqlLiteral ctx path
            + ", " + renderExpr ctx call.Arguments[2] + ")"
        | "XMLSERIALIZE" when ctx.Provider = Oracle ->
            requireCount 2
            match Expr.unspan call.Arguments[1] with
            | Literal(ScalarValue.Integer n) when n >= 1L && n <= 4000L ->
                "XMLSERIALIZE(CONTENT " + renderExpr ctx call.Arguments[0] + " AS VARCHAR2("
                + n.ToString(Globalization.CultureInfo.InvariantCulture) + ") NO INDENT)"
            | _ -> fail "XMLSERIALIZE requires a literal length between 1 and 4000."
        | "USERENV" when ctx.Provider = Oracle ->
            requireCount 1
            // Oracle validates this attribute during prepare, before parameter binding.
            match (literalText "USERENV attribute" call.Arguments[0]).ToUpperInvariant() with
            | ("CLIENT_INFO" | "ENTRYID" | "INSTANCE" | "ISDBA" | "LANG" | "LANGUAGE"
              | "SESSIONID" | "SID" | "TERMINAL") as attribute ->
                doc ctx (String.Concat("USERENV('", attribute, "')"))
            | _ -> fail "Unsupported Oracle USERENV attribute."
        | "LNNVL" when ctx.Provider = Oracle ->
            requireCount 1
            match Expr.unspan call.Arguments[0] with
            | Binary(((BinaryOperator.Equal | BinaryOperator.NotEqual | BinaryOperator.LessThan
                     | BinaryOperator.LessThanOrEqual | BinaryOperator.GreaterThan
                     | BinaryOperator.GreaterThanOrEqual) as op), left, right) ->
                "LNNVL(" + renderExpr ctx left + " " + binaryText op + " " + renderExpr ctx right + ")"
            | _ -> fail "Oracle LNNVL requires a simple comparison."
        | ("CORE_MYSQL_DATE_ADD" | "CORE_MYSQL_DATE_SUB") as canonical ->
            requireCount 3
            if ctx.Provider <> MySql || call.IsDistinct then fail "Invalid MySQL date arithmetic."
            let unit = literalText "MySQL interval unit" call.Arguments[2]
            if not (NativeFunctionRules.mysqlIntervalUnits.Contains unit) then fail "Unsupported MySQL interval unit."
            let operation = if canonical = "CORE_MYSQL_DATE_ADD" then "DATE_ADD(" else "DATE_SUB("
            operation + renderExpr ctx call.Arguments[0] + ", INTERVAL " + renderExpr ctx call.Arguments[1] + " " + unit + ")"

        | ("FIRST_DAY" | "LAST_DAY") when ctx.Provider = Firebird ->
            requireCount 2
            let part = literalText "Firebird date part" call.Arguments[0]
            if not (NativeFunctionRules.firebirdDateParts.Contains part) then fail "Invalid Firebird date part."
            dispatchName + "(OF " + part + " FROM " + renderExpr ctx call.Arguments[1] + ")"
        | ("HASH" | "CRYPT_HASH") when ctx.Provider = Firebird && call.Arguments.Length = 2 ->
            requireCount 2
            let algorithm = literalText "Firebird hash algorithm" call.Arguments[1]
            if not ((NativeFunctionRules.firebirdHashAlgorithms dispatchName).Contains algorithm) then
                fail "Invalid Firebird hash algorithm."
            dispatchName + "(" + renderExpr ctx call.Arguments[0] + " USING " + algorithm + ")"
        | "CORE_NATIVE_FORMAT" ->
            if (ctx.Provider <> PostgreSql && ctx.Provider <> SQLite) || call.IsDistinct then fail "Invalid native FORMAT call."
            "FORMAT(" + joinDocuments ctx ", " (call.Arguments |> List.map (renderExpr ctx)) + ")"

        | "CORE_MYSQL_ANY_VALUE" ->
            requireCount 1
            if ctx.Provider <> MySql || call.IsDistinct then fail "Invalid MySQL ANY_VALUE call."
            "ANY_VALUE(" + renderExpr ctx call.Arguments[0] + ")"

        | "CORE_MYSQL_SYSDATE" ->
            requireCount 0
            if ctx.Provider <> MySql || call.IsDistinct then fail "Invalid MySQL SYSDATE() call."
            doc ctx "SYSDATE()"

        | _ -> fail "Unsupported native function syntax."

    and private renderInventoryCall (ctx: RenderContext) (call: FunctionCall) (key: string) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let tool = providerTool ctx.Provider
        let fail message = raise (SqlCompilationException(messageText ctx message))
        let owner, original, counts = InventoryCalls.byCanonical[key]
        if owner <> tool || call.IsDistinct || not (List.contains call.Arguments.Length counts) then
            fail "Invalid native inventory call."
        let render = renderExpr ctx
        match ctx.Provider, original, call.Arguments with
        | Firebird, ("RSA_DECRYPT" | "RSA_ENCRYPT" | "RSA_SIGN_HASH"), [data; keyExpr] ->
            original + "(" + render data + " KEY " + render keyExpr + ")"
        | Firebird, "RSA_VERIFY_HASH", [digest; signature; keyExpr] ->
            original + "(" + render digest + " SIGNATURE " + render signature + " KEY " + render keyExpr + ")"
        | Firebird, ("ENCRYPT" | "DECRYPT"), [data; keyExpr; iv] ->
            original + "(" + render data + " USING AES MODE CBC KEY " + render keyExpr + " IV " + render iv + ")"
        | PostgreSql, "XMLEXISTS", [path; value] ->
            "XMLEXISTS(" + render path + " PASSING " + render value + ")"
        | PostgreSql, ("TIME" | "VARCHAR"), _ ->
            "pg_catalog." + original + "(" + joinDocuments ctx ", " (call.Arguments |> List.map render) + ")"
        | Oracle, name, args when ctx.TargetRuntime = OracleRuntime true && not (InventoryCalls.jsonArrayCounts name).IsEmpty ->
            OracleJsonArrays.render ctx render name args
        | Oracle, "SUBMULTISET", [left; right; marker] ->
            match Expr.unspan marker with
            | Literal(ScalarValue.Text "OF") -> "(" + render left + " SUBMULTISET OF " + render right + ")"
            | _ -> fail "Invalid SUBMULTISET predicate."
        | Oracle, "COLLATE", [expr; collation; marker] ->
            match Expr.unspan collation, Expr.unspan marker with
            | Literal(ScalarValue.Text (("BINARY" | "BINARY_CI") as value)), Literal(ScalarValue.Text "COLLATE") ->
                "(" + render expr + " COLLATE " + value + ")"
            | _ -> fail "Invalid collation."
        | Oracle, (("SYS_DBURIGEN" | "SDO_GEOM_MBR") as name), [value; methodName] ->
            match name, Expr.unspan methodName with
            | "SYS_DBURIGEN", Literal(ScalarValue.Text "GETURL") -> "SYS_DBURIGEN(" + render value + ").GETURL()"
            | "SDO_GEOM_MBR", Literal(ScalarValue.Text "GET_WKT") -> "SDO_GEOM_MBR(" + render value + ").GET_WKT()"
            | _ -> fail "Invalid Oracle object method."
        | Oracle, "SYS_CONNECT_BY_PATH", [expr; separator] ->
            match Expr.unspan separator with
            | Literal(ScalarValue.Text text) when text.Length > 0 ->
                "SYS_CONNECT_BY_PATH(" + render expr + ", " + quoteSqlLiteral ctx text + ")"
            | _ -> "SYS_CONNECT_BY_PATH(" + render expr + ", " + render separator + ")"
        | Oracle, ("VECTOR_RANDOM" | "VECTOR_RANDOM_PER_ROW"), [dimensions] ->
            match Expr.unspan dimensions with
            | Literal(ScalarValue.Integer n) when n >= 1L && n <= 65535L ->
                original + "(" + n.ToString(Globalization.CultureInfo.InvariantCulture) + ")"
            | Literal _ -> fail "Expected a vector dimension between 1 and 65535."
            | _ -> original + "(" + render dimensions + ")"
        | Oracle, name, args when List.contains args.Length (InventoryCalls.modelCounts name) ->
            let column expr =
                match Expr.unspan expr with
                | Column _ | BoundColumn _ -> render expr
                | _ -> fail "Expected a model or attribute identifier."
            match args with
            | [model; x; y] ->
                name + "(" + column model + " USING " + column x + ", " + column y + ")"
            | [model; x; y; marker] when name = "PREDICTION_COST" ->
                match Expr.unspan marker with
                | Literal(ScalarValue.Text "COST MODEL") ->
                    "PREDICTION_COST(" + column model + " COST MODEL USING " + column x + ", " + column y + ")"
                | _ -> fail "Invalid prediction cost matrix."
            | [model; x; y; bound] when name = "PREDICTION_BOUNDS" ->
                match Expr.unspan bound with
                | Literal(ScalarValue.Text (("LOWER" | "UPPER") as field)) ->
                    "PREDICTION_BOUNDS(" + column model + " USING " + column x + ", " + column y + ")." + field
                | _ -> fail "Invalid prediction interval attribute."
            | [model; x; y; a; b] ->
                name + "(" + column model + " USING " + column x + ", " + column y
                + " AND USING " + column a + ", " + column b + ")"
            | _ -> fail "Invalid mining model arguments."
        | Oracle, "ORA_END_USER_CONTEXT", [attribute] ->
            match Expr.unspan attribute with
            | Literal(ScalarValue.Text "USERNAME") -> doc ctx "ORA_END_USER_CONTEXT.USERNAME"
            | _ -> fail "Unsupported end-user context attribute."
        | Oracle, "JSON_TRANSFORM", [doc; path; value] ->
            match Expr.unspan path with
            | Literal(ScalarValue.Text text) ->
                "JSON_TRANSFORM(" + render doc + ", SET " + quoteSqlLiteral ctx text + " = " + render value + ")"
            | _ -> fail "JSON_TRANSFORM SET requires a literal path."
        | Oracle, "APPROX_RANK", [group; aggregate] ->
            match Expr.unspan group, Expr.unspan aggregate with
            | (Column _ | BoundColumn _), FunctionCall nested
                when [ "APPROX_COUNT"; "APPROX_SUM" ]
                     |> List.exists (fun n -> InventoryCalls.canonical tool n = FunctionName.value nested.Name) ->
                "APPROX_RANK(PARTITION BY " + render group + " ORDER BY " + render aggregate + " DESC)"
            | _ -> fail "APPROX_RANK requires a partition column and an approximate count or sum."
        | Oracle, "APPROX_PERCENTILE", [percentile; value] ->
            "APPROX_PERCENTILE(" + render percentile + ") WITHIN GROUP (ORDER BY " + render value + ")"
        | Oracle, "JSON_CHECK", [value] ->
            "JSON_CHECK(" + render value + ",)"
        | Oracle, "JSON_COMPARE", [left; right; options] ->
            match Expr.unspan options with
            | Literal(ScalarValue.Text "STRICT") ->
                "JSON_COMPARE(" + render left + ", " + render right + ", (STRICT))"
            | _ -> fail "JSON_COMPARE requires (STRICT) as its options clause."
        | Oracle, "JSON_TEXTCONTAINS2", [value; path; term] ->
            match Expr.unspan path with
            | Literal(ScalarValue.Text text) ->
                "JSON_TEXTCONTAINS2(" + render value + ", " + quoteSqlLiteral ctx text + ", " + render term + ")"
            | _ -> fail "JSON_TEXTCONTAINS2 requires a literal path."
        | Oracle, "JSON_TEXTCONTAINS2", [value; path; term; label] ->
            match Expr.unspan path, Expr.unspan label with
            | Literal(ScalarValue.Text text), Literal(ScalarValue.Integer n) when n = 1L || n = 2L ->
                "JSON_TEXTCONTAINS2(" + render value + ", " + quoteSqlLiteral ctx text + ", "
                + render term + ", " + n.ToString(Globalization.CultureInfo.InvariantCulture) + ")"
            | Literal _, _ | _, Literal _ -> fail "JSON_TEXTCONTAINS2 requires a literal path and label 1 or 2."
            | _ -> original + "(" + joinDocuments ctx ", " (List.map render call.Arguments) + ")"
        | Oracle, "SYS_XMLCONV", [value; a; b; c; d; e] ->
            let flag expr =
                match Expr.unspan expr with
                | Literal(ScalarValue.Integer n) -> n
                | _ -> fail "SYS_XMLCONV requires literal timestamp conversion flags."
            let flags = [a; b; c; d; e] |> List.map flag
            if flags <> [3L;8L;0L;0L;181L] then fail "Unsupported SYS_XMLCONV conversion flags."
            "SYS_XMLCONV(" + render value + ", 3, 8, 0, 0, 181)"
        | Oracle, name, id::keys when not (InventoryCalls.keyVectorCounts name).IsEmpty ->
            let column expr =
                match Expr.unspan expr with
                | Column _ | BoundColumn _ -> render expr
                | _ -> fail "Key vector clauses require column references."
            match Expr.unspan id, name, keys with
            | Literal(ScalarValue.Integer 1L), "SYS_OP_KEY_VECTOR_CREATE", joinKey::groupKey::load ->
                let prefix = "SYS_OP_KEY_VECTOR_CREATE(1) JOIN KEYS (" + column joinKey
                             + ") GROUPING KEYS (" + column groupKey + ")"
                match load with
                | [] -> prefix
                | [key] -> prefix + " LOAD KEYS (" + column key + ")"
                | _ -> fail "Expected at most one load key."
            | Literal(ScalarValue.Integer 1L), "SYS_OP_KEY_VECTOR_USE", [key] ->
                "SYS_OP_KEY_VECTOR_USE(1) INNER JOIN KEYS (" + column key + ")"
            | Literal(ScalarValue.Integer 1L), "SYS_OP_KEY_VECTOR_PAYLOAD", [key; slot] ->
                match Expr.unspan slot with
                | Literal(ScalarValue.Integer 0L) ->
                    "SYS_OP_KEY_VECTOR_PAYLOAD(1) JOIN KEYS (" + column key + ") LOAD (0 NUMBER)"
                | _ -> fail "Invalid key vector payload slot."
            | Literal(ScalarValue.Integer 1L), "SYS_OP_KEY_VECTOR_SUCCEEDED", [flag] ->
                match Expr.unspan flag with
                | Literal(ScalarValue.Integer 1L) -> doc ctx "SYS_OP_KEY_VECTOR_SUCCEEDED(1, 1)"
                | _ -> fail "Invalid key vector status flag."
            | (Column _ | BoundColumn _), _, _ ->
                original + "(" + joinDocuments ctx ", " (List.map column call.Arguments) + ")"
            | _ -> fail ("Unsupported " + name + " key vector clause.")
        | Oracle, ("ORA_IS_COLUMN_AUTHORIZED" | "ORA_CHECK_DATA_PRIVILEGE" | "SYS_GET_ACLIDS"), (subject :: privilege :: rest) ->
            match Expr.unspan privilege with
            | Literal(ScalarValue.Text "SELECT") ->
                let suffix = joinDocuments ctx ", " (List.map render rest)
                if rest.IsEmpty then original + "(" + render subject + ", 'SELECT')"
                else original + "(" + render subject + ", 'SELECT', " + suffix + ")"
            | _ -> original + "(" + joinDocuments ctx ", " (List.map render call.Arguments) + ")"
        | Oracle, "SYS_OPTXICMP", [left; right; mode] ->
            match Expr.unspan mode with
            | Literal(ScalarValue.Integer 2L) ->
                "SYS_OPTXICMP(" + render left + ", " + render right + ", 2)"
            | Literal _ -> fail "Only node comparison mode 2 is verified for SYS_OPTXICMP."
            | _ -> original + "(" + joinDocuments ctx ", " (List.map render call.Arguments) + ")"
        | Oracle, "SYS_XQ_ATOMCNVCHK", [value; typeCode; mode] ->
            // Oracle 23.26 rejects even a CHAR(1) column with literal flags.
            // Admit only a single quoted ASCII digit for this literal form.
            match Expr.unspan typeCode, Expr.unspan mode with
            | Literal(ScalarValue.Integer 2L), Literal(ScalarValue.Integer 1L) ->
                match Expr.unspan value with
                | Literal(ScalarValue.Text digit) when digit.Length = 1 && digit[0] >= '0' && digit[0] <= '9' ->
                    "SYS_XQ_ATOMCNVCHK(" + quoteSqlLiteral ctx digit + ", 2, 1)"
                | _ -> fail "SYS_XQ_ATOMCNVCHK requires a single digit literal with type 2 and mode 1."
            | Literal _, _ | _, Literal _ -> fail "SYS_XQ_ATOMCNVCHK requires type 2 and mode 1."
            | _ ->
                // Preserve the original column-only catalog control.
                original + "(" + render value + ", " + render typeCode + ", " + render mode + ")"
        | Oracle, "SYS_OP_CSCONV", [value; dest; source] ->
            // Character sets are parse-time literals, while the payload still
            // follows the usual bind path. Preserve column-only catalog probes.
            match Expr.unspan dest, Expr.unspan source with
            | Literal(ScalarValue.Text d), Literal(ScalarValue.Text s) ->
                let charset (token: string) =
                    match token.ToUpperInvariant() with
                    | ("AL32UTF8" | "WE8MSWIN1252") as known -> quoteSqlLiteral ctx known
                    | _ -> fail "Unsupported SYS_OP_CSCONV character set."
                "SYS_OP_CSCONV(" + render value + ", " + charset d + ", " + charset s + ")"
            | Literal _, _ | _, Literal _ -> fail "SYS_OP_CSCONV needs two character set literals."
            | _ -> "SYS_OP_CSCONV(" + render value + ", " + render dest + ", " + render source + ")"
        | Oracle, "SYS_OP_COUNTCHG", [value; blockCount] ->
            // Oracle requires the block history size at parse time.
            match Expr.unspan blockCount with
            | Literal(ScalarValue.Integer 1L) -> "SYS_OP_COUNTCHG(" + render value + ", 1)"
            | Literal _ -> fail "Only a block history size of 1 is verified for SYS_OP_COUNTCHG."
            | _ -> "SYS_OP_COUNTCHG(" + render value + ", " + render blockCount + ")"
        | Oracle, ("XMLQUERY" | "XMLQUERYVAL"), [query; value] ->
            match Expr.unspan query with
            | Literal(ScalarValue.Text path) ->
                original + "(" + quoteSqlLiteral ctx path + " PASSING " + render value + " RETURNING CONTENT)"
            | _ -> fail (original + " requires a literal query.")
        | Oracle, "XMLCAST", [value; target] ->
            // Recheck the target at emission, including programmatically built expressions.
            match Expr.unspan target with
            | Literal(ScalarValue.Text "NUMBER") -> "XMLCAST(" + render value + " AS NUMBER)"
            | Literal(ScalarValue.Text t) when Regex.IsMatch(t, @"\AVARCHAR2\(([1-9][0-9]{0,2}|[1-3][0-9]{3}|4000)\)\z") ->
                "XMLCAST(" + render value + " AS " + t + ")"
            | Literal _ -> fail "Invalid Oracle XMLCAST target."
            | _ -> "XMLCAST(" + render value + ", " + render target + ")"
        | Oracle, ("SYS_XQEXTRACT" | "SYS_XQEXTRREF" | "SYS_PXQEXTRACT" | "SYS_XMLTRANSLATE" | "SYS_XMLEXNSURI"), [value; path] ->
            match Expr.unspan path with
            | Literal(ScalarValue.Text text) -> original + "(" + render value + ", " + quoteSqlLiteral ctx text + ")"
            | _ -> fail "The Oracle XML path must be a literal."
        | Oracle, "VECTOR_ORIGIN", [dimensions; formatExpr] ->
            // Both operands are grammar tokens. Only emit a bounded integer and
            // an unquoted format from this allowlist, never arbitrary SQL text.
            let size =
                match Expr.unspan dimensions with
                | Literal(ScalarValue.Integer n) when n >= 1L && n <= 65535L -> n
                | _ -> fail "VECTOR_ORIGIN needs a literal dimension between 1 and 65535."
            let format =
                match Expr.unspan formatExpr with
                | Column id | BoundColumn(id, _) ->
                    match Identifier.parts id with
                    | [part] when not part.WasQuoted -> part.Value.ToUpperInvariant()
                    | _ -> fail "VECTOR_ORIGIN needs a single unquoted format."
                | _ -> fail "VECTOR_ORIGIN needs a vector format."
            match format with
            | "FLOAT32" | "FLOAT64" | "INT8" ->
                "VECTOR_ORIGIN(" + size.ToString(System.Globalization.CultureInfo.InvariantCulture) + ", " + format + ")"
            | _ -> fail "Unsupported VECTOR_ORIGIN format."
        | Oracle, "VALIDATE_CONVERSION", [value; target] ->
            match Expr.unspan target with
            | Literal(ScalarValue.Text "NUMBER") -> "VALIDATE_CONVERSION(" + render value + " AS NUMBER)"
            | _ -> fail "Invalid Oracle conversion type."
        | Oracle, ("FUZZY_MATCH" | "PHONIC_ENCODE"), algorithm :: operands when
                (original = "FUZZY_MATCH" && operands.Length = 2) ||
                (original = "PHONIC_ENCODE" && operands.Length = 1) ->
            let token =
                match Expr.unspan algorithm with
                | Column id | BoundColumn(id, _) ->
                    match Identifier.parts id with
                    | [part] when not part.WasQuoted -> part.Value.ToUpperInvariant()
                    | _ -> fail "An unquoted data quality algorithm is required."
                | _ -> fail "An Oracle data quality algorithm is required."
            match original, token with
            | "FUZZY_MATCH", ("LEVENSHTEIN" | "DAMERAU_LEVENSHTEIN" | "JARO_WINKLER")
            | "PHONIC_ENCODE", ("DOUBLE_METAPHONE" | "DOUBLE_METAPHONE_ALT") ->
                original + "(" + token + ", " + joinDocuments ctx ", " (operands |> List.map render) + ")"
            | _ -> fail "Unsupported Oracle data quality algorithm."
        | Oracle, "TIME_BUCKET", [value; width; origin; boundary] ->
            let edge =
                match Expr.unspan boundary with
                | Literal(ScalarValue.Text s) when s.Equals("START", StringComparison.OrdinalIgnoreCase) -> doc ctx "START"
                | Literal(ScalarValue.Text s) when s.Equals("END", StringComparison.OrdinalIgnoreCase) -> doc ctx "END"
                | Literal(ScalarValue.Text _) -> fail "TIME_BUCKET boundary must be START or END."
                | _ -> render boundary
            "TIME_BUCKET(" + render value + ", " + render width + ", " + render origin + ", " + edge + ")"
        | Oracle, ("DATEADD" | "DATEDIFF"), [unitExpr; a; b] ->
            let unitSql =
                match Expr.unspan unitExpr with
                | Column id | BoundColumn(id, _) ->
                    match Identifier.parts id with
                    | [part] when not part.WasQuoted ->
                        match part.Value.ToUpperInvariant() with
                        | ("YEAR" | "QUARTER" | "MONTH" | "WEEK" | "DAY" | "HOUR" | "MINUTE"
                          | "SECOND" | "MILLISECOND" | "MICROSECOND" | "NANOSECOND") as keyword -> doc ctx keyword
                        | _ -> render unitExpr
                    | _ -> render unitExpr
                | _ -> render unitExpr
            original + "(" + unitSql + ", " + render a + ", " + render b + ")"
        | Oracle, ("JSON_OBJECT" | "JSON_OBJECTAGG"), [keyExpr; value] ->
            original + "(KEY " + render keyExpr + " VALUE " + render value + ")"
        | Oracle, "XMLQUERY", [query] ->
            match Expr.unspan query with
            | Literal(ScalarValue.Text xquery) ->
                original + "(" + quoteSqlLiteral ctx xquery + " RETURNING CONTENT)"
            | _ -> original + "(" + render query + " RETURNING CONTENT)"
        | Oracle, ("JSON_VALUE" | "JSON_QUERY" | "JSON_EXISTS"), [data; path] ->
            match Expr.unspan path with
            | Literal(ScalarValue.Text jsonPath) ->
                original + "(" + render data + ", " + quoteSqlLiteral ctx jsonPath + ")"
            | _ -> original + "(" + render data + ", " + render path + ")"
        | _ -> original + "(" + joinDocuments ctx ", " (call.Arguments |> List.map render) + ")"

    and private renderIsoFormat (ctx: RenderContext) (call: FunctionCall) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let field name width =
            let operand = renderExpr ctx call.Arguments[0]
            "LPAD(CAST(EXTRACT(" + name + " FROM CAST(" + operand + " AS DATE)) AS VARCHAR(4)), " + width + ", '0')"
        "(" + field "YEAR" "4" + " || '-' || " + field "MONTH" "2" + " || '-' || " + field "DAY" "2" + ")"

    and private renderIntegerJson (ctx: RenderContext) (call: FunctionCall) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let tool = providerTool ctx.Provider
        // Oracle requires a literal SQL/JSON path. The proof accepts only
        // ASCII identifiers and one optional non-negative array index.
        let path = (RewriteScalarTypeEvidence.integerJsonPath tool call.Arguments).Value
        let input = renderExpr ctx call.Arguments[0]
        match ctx.Provider with
        | Oracle -> "JSON_VALUE(" + input + ", '" + path + "' RETURNING NUMBER ERROR ON ERROR NULL ON EMPTY)"
        | SqlServer -> "CONVERT(int, JSON_VALUE(" + input + ", '" + path + "'))"
        | _ -> invalidOp "Unsupported scalar JSON target."

    and private renderFunction (ctx: RenderContext) (call: FunctionCall) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let nativeName = renderFunctionName ctx call.Name
        let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
        let dispatchName =
            if FunctionName.hasQuotedParts call.Name then String.Empty
            else name
        let tool = providerTool ctx.Provider

        let fail message = raise (SqlCompilationException(messageText ctx message))
        let requireCount count =
            if call.Arguments.Length <> count then
                fail ("Canonical function '" + name + "' requires " + string count + " argument(s).")

        let literalText label expression =
            match Expr.unspan expression with
            | Literal(ScalarValue.Text value) -> value
            | _ -> fail (label + " must be a string literal.")

        let literalKeyword label expression =
            let value = literalText label expression |> fun value -> value.Trim().ToUpperInvariant()
            if not (Regex.IsMatch(value, "^[A-Z_]+$", RegexOptions.CultureInvariant)) then
                fail ("Unsafe " + label + " '" + value + "'.")
            value

        let sqlStringLiteral expression label =
            let value = literalText label expression
            quoteSqlLiteral ctx value

        // PostgreSQL expects int4 for string offsets. The generic integer
        // binder supplies int8, so preserve the source type of small literals.
        let renderArgument index argument =
            let sql = renderExpr ctx argument
            match ctx.Provider, dispatchName, Expr.unspan argument with
            | PostgreSql, "ROUND", _ when call.Arguments.Length = 2 && index = 0 ->
                "CAST(" + sql + " AS numeric)"
            | PostgreSql, ("SUBSTR" | "SUBSTRING" | "OVERLAY" | "PG_CATALOG.SUBSTR" | "PG_CATALOG.SUBSTRING" | "PG_CATALOG.OVERLAY"), Literal(ScalarValue.Integer value)
                when index >= (if dispatchName.EndsWith("OVERLAY", StringComparison.Ordinal) then 2 else 1)
                     && value >= int64 Int32.MinValue && value <= int64 Int32.MaxValue ->
                "CAST(" + sql + " AS INTEGER)"
            | _ -> sql

        let renderOrdinary () =
            if dispatchName.StartsWith("CORE_", StringComparison.OrdinalIgnoreCase) then
                fail ("Canonical function '" + name + "' has no native lowering implementation; compilation was rejected.")
            if not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                fail ("Aggregate-local modifiers are not supported for ordinary function '" + name + "'.")
            let rendered = call.Arguments |> List.mapi renderArgument
            let args = joinDocuments ctx ", " rendered
            let ordinaryArgs =
                if ctx.Provider = SqlServer && dispatchName = "ROUND" && call.Arguments.Length = 1
                   && not (FunctionName.requiresNativeIdentifierSemantics call.Name) then
                    args + ", 0"
                else args
            // Unqualified type keywords can be parsed as type modifiers instead of calls.
            let ordinaryName =
                match ctx.Provider, dispatchName with
                | PostgreSql, ("NUMERIC" | "TIMESTAMP" | "INTERVAL" | "BIT" | "CHAR") ->
                    "pg_catalog." + nativeName
                | _ -> nativeName
            ordinaryName + "(" + (if call.IsDistinct then "DISTINCT " else "") + ordinaryArgs + ")"

        match dispatchName with
        | key when InventoryCalls.byCanonical.ContainsKey key ->
            renderInventoryCall ctx call key
        | "LTRIM" | "RTRIM" when ctx.Provider = Firebird && call.Arguments.Length = 1
                                && not (FunctionName.requiresNativeIdentifierSemantics call.Name) ->
            let prefix = if dispatchName = "LTRIM" then "TRIM(LEADING FROM " else "TRIM(TRAILING FROM "
            prefix + renderExpr ctx call.Arguments[0] + ")"
        | "CORE_DATE_ADD" ->
            requireCount 3
            let unit =
                literalKeyword "DATEADD unit" call.Arguments[0]
                |> fun value -> SqlDateMathUnit.Parse(value, "DATEADD")
            renderExpr ctx (DateAdd(unit, call.Arguments[1], call.Arguments[2]))

        | "CORE_DATE_DIFF" ->
            requireCount 3
            let unit =
                literalKeyword "DATEDIFF unit" call.Arguments[0]
                |> fun value -> SqlDateMathUnit.Parse(value, "DATEDIFF")
            renderExpr ctx (DateDiff(unit, call.Arguments[1], call.Arguments[2]))

        | "CORE_DATE_PART" ->
            requireCount 2
            let part = literalKeyword "date part" call.Arguments[0]
            renderExpr ctx (Extract(ExtractField.create part, call.Arguments[1]))

        | "CORE_DATE_FORMAT" when RewriteScalarTypeEvidence.isoFormat tool call.Arguments ->
            renderIsoFormat ctx call
        | "CORE_DATE_FORMAT" ->
            requireCount 2
            match SqlTemporalFormatCapabilityRules.TargetValidationError("CORE_DATE_FORMAT", tool) with
            | null -> ()
            | message -> fail message
            let value = renderExpr ctx call.Arguments[0]
            let formatValue = literalText "date format" call.Arguments[1]
            let format = ctx.BindShared(String.Concat("date-format:", formatValue), box formatValue)
            match ctx.Provider with
            | SqlServer -> "FORMAT(" + value + ", " + format + ")"
            | PostgreSql
            | Oracle -> "TO_CHAR(" + value + ", " + format + ")"
            | MySql -> "DATE_FORMAT(" + value + ", " + format + ")"
            | SQLite -> "STRFTIME(" + format + ", " + value + ")"
            | Firebird -> fail "portable date formatting is not supported by Firebird."

        | "CORE_DATE_ONLY" ->
            requireCount 1
            match SqlDateOnlyCapabilityRules.TargetValidationError(tool, RewriteScalarTypeEvidence.provesDateOnly call.Arguments) with
            | null -> ()
            | message -> fail message
            let operand = renderExpr ctx call.Arguments[0]
            match ctx.Provider with
            | MySql | SQLite -> "DATE(" + operand + ")"
            | Oracle -> "TRUNC(CAST(" + operand + " AS DATE))"
            | SqlServer | PostgreSql | Firebird -> "CAST(" + operand + " AS DATE)"

        | "CORE_DATE_PARSE" when RewriteScalarTypeEvidence.isoParse tool call.Arguments ->
            let value = renderExpr ctx call.Arguments[0]
            match ctx.Provider with
            | SqlServer -> "CONVERT(date, " + value + ", 23)"
            | SQLite -> "DATE(" + value + ")"
            | Firebird -> "CAST(CAST(" + value + " AS VARCHAR(10)) AS DATE)"
            | _ -> fail "Unsupported ISO date parse target."
        | "CORE_DATE_PARSE" ->
            requireCount 2
            match SqlTemporalFormatCapabilityRules.TargetValidationError("CORE_DATE_PARSE", tool) with
            | null -> ()
            | message -> fail message
            let value = renderExpr ctx call.Arguments[0]
            let formatValue = literalText "date parse format" call.Arguments[1]
            let format = ctx.BindShared(String.Concat("date-parse-format:", formatValue), box formatValue)
            match ctx.Provider with
            | MySql -> "DATE(STR_TO_DATE(" + value + ", " + format + "))"
            | PostgreSql
            | Oracle -> "TO_DATE(" + value + ", " + format + ")"
            | _ -> fail "formatted date parsing is not supported by this provider."

        | "OVERLAY"
        | "SUBSTRING" when ctx.Provider = Firebird || dispatchName = "OVERLAY" ->
            let beginning, length =
                match dispatchName, call.Arguments |> List.mapi renderArgument with
                | "OVERLAY", value :: replacement :: start :: tail ->
                    "OVERLAY(" + value + " PLACING " + replacement + " FROM " + start, tail
                | "SUBSTRING", value :: start :: tail ->
                    "SUBSTRING(" + value + " FROM " + start, tail
                | _ -> fail "Invalid positional string function."
            match length with
            | [] -> beginning + ")"
            | [count] -> beginning + " FOR " + count + ")"
            | _ -> fail "Invalid positional string length."

        | "CORE_POSITION" ->
            if ctx.Provider <> Firebird || call.Arguments.Length <> 3 then requireCount 2
            let haystack = renderExpr ctx call.Arguments[0]
            let needle = renderExpr ctx call.Arguments[1]
            match ctx.Provider with
            | SqlServer -> "CHARINDEX(" + needle + ", " + haystack + ")"
            | PostgreSql -> "STRPOS(" + haystack + ", " + needle + ")"
            | MySql -> "LOCATE(" + needle + ", " + haystack + ")"
            | SQLite
            | Oracle -> "INSTR(" + haystack + ", " + needle + ")"
            | Firebird when call.Arguments.Length = 3 ->
                "POSITION(" + needle + ", " + haystack + ", " + renderExpr ctx call.Arguments[2] + ")"
            | Firebird -> "POSITION(" + needle + ", " + haystack + ")"

        | "CORE_JSON_EXTRACT" when (RewriteScalarTypeEvidence.integerJsonPath tool call.Arguments).IsSome ->
            renderIntegerJson ctx call
        | "CORE_JSON_EXTRACT"
        | "CORE_MYSQL_JSON_TEXT"
        | "CORE_JSON_SET" as canonical ->
            let expected = if canonical = "CORE_JSON_SET" then 3 else 2
            requireCount expected
            match SqlJsonCapabilityRules.TargetValidationError(canonical, tool) with
            | null -> ()
            | message -> fail message
            let path = literalText canonical call.Arguments[1]
            let parsedPath =
                match JsonPath.tryParse path with
                | Ok value -> value
                | Error _ ->
                    fail (
                        "JSON path '" + path + "' is outside the portable Core property/array-index subset. "
                        + "SQL capability 'json.path.property_chain' is not supported by provider "
                        + string tool + " for this Core plan.")
            if canonical = "CORE_JSON_SET" && JsonPath.hasArrayIndex parsedPath then
                fail (capabilityError ctx.Provider "json.path.mutation_array_index")
            let value = renderExpr ctx call.Arguments[0]
            let pathExpr () = renderExpr ctx call.Arguments[1]
            if canonical = "CORE_MYSQL_JSON_TEXT" then
                "JSON_UNQUOTE(JSON_EXTRACT(" + value + ", " + pathExpr () + "))"
            elif canonical = "CORE_JSON_EXTRACT" then
                match ctx.Provider with
                | MySql
                | SQLite ->
                    "JSON_EXTRACT(" + value + ", " + pathExpr () + ")"
                | PostgreSql ->
                    let placeholders =
                        JsonPath.postgresSegments parsedPath
                        |> List.map (fun segment -> doc ctx (ctx.Bind(box segment)))
                        |> joinDocuments ctx ", "
                    "JSONB_EXTRACT_PATH(CAST(" + value + " AS jsonb), " + placeholders + ")"
                | _ -> fail "JSON_EXTRACT is not supported losslessly by this provider."
            else
                let newValue =
                    match ctx.Provider with
                    | PostgreSql ->
                        let pgPathPlaceholder = ctx.Bind(box (JsonPath.postgresTextArray parsedPath))
                        let rendered = renderExpr ctx call.Arguments[2]
                        "JSONB_SET(CAST(" + value + " AS jsonb), CAST(" + pgPathPlaceholder + " AS text[]), TO_JSONB(" + rendered + "))"
                    | MySql
                    | SQLite ->
                        let pathSql = pathExpr ()
                        let rendered = renderExpr ctx call.Arguments[2]
                        "JSON_SET(" + value + ", " + pathSql + ", " + rendered + ")"
                    | SqlServer ->
                        let pathSql = pathExpr ()
                        let rendered = renderExpr ctx call.Arguments[2]
                        "JSON_MODIFY(" + value + ", " + pathSql + ", " + rendered + ")"
                    | _ -> fail "JSON_SET is not supported by this provider."
                newValue

        | "CORE_CURRENT_DATE" ->
            requireCount 0
            if call.IsDistinct then fail "Canonical current temporal function 'CORE_CURRENT_DATE' cannot be DISTINCT."
            doc ctx (if ctx.Provider = SqlServer then "CAST(CURRENT_TIMESTAMP AS date)" else "CURRENT_DATE")

        | "CORE_CURRENT_TIME" ->
            requireCount 0
            if call.IsDistinct then fail "Canonical current temporal function 'CORE_CURRENT_TIME' cannot be DISTINCT."
            if ctx.Provider = Oracle then fail "CURRENT_TIME is not supported by Oracle."
            elif ctx.Provider = SqlServer then doc ctx "CAST(CURRENT_TIMESTAMP AS time)"
            else doc ctx "CURRENT_TIME"

        | "CORE_CURRENT_TIMESTAMP" ->
            requireCount 0
            if call.IsDistinct then fail "Canonical current temporal function 'CORE_CURRENT_TIMESTAMP' cannot be DISTINCT."
            doc ctx "CURRENT_TIMESTAMP"

        | ("CURRENT_USER" | "SESSION_USER" | "SYSTEM_USER") when ctx.Provider = PostgreSql -> renderNativeSyntax ctx call dispatchName
        | "PERCENTILE_CONT" | "PERCENTILE_DISC" | "MODE" | "LIKELIHOOD" | "SESSIONTIMEZONE"
        | "IS_JSON_STRICT" | "JSON_TEXTCONTAINS" | "XMLSERIALIZE"
        | "USERENV" | "LNNVL" -> renderNativeSyntax ctx call dispatchName
        | "ROLLUP" when ctx.Provider = Oracle -> fail "ROLLUP requires a top-level GROUP BY key."
        | "CORE_MYSQL_DATE_ADD" | "CORE_MYSQL_DATE_SUB" | "CORE_MYSQL_ANY_VALUE" | "CORE_MYSQL_SYSDATE"
        | "CORE_NATIVE_FORMAT" -> renderNativeSyntax ctx call dispatchName
        | ("FIRST_DAY" | "LAST_DAY" | "CRYPT_HASH") when ctx.Provider = Firebird ->
            renderNativeSyntax ctx call dispatchName
        | "HASH" when ctx.Provider = Firebird && call.Arguments.Length = 2 ->
            renderNativeSyntax ctx call dispatchName

        | "CORE_ORACLE_SYSDATE" ->
            requireCount 0
            if call.IsDistinct then fail "Oracle SYSDATE cannot be DISTINCT."
            if ctx.Provider <> Oracle then
                fail ("SQL capability 'function.oracle_sysdate' is native-only and cannot render for provider " + string (providerTool ctx.Provider) + ".")
            doc ctx "SYSDATE"

        | "CORE_STRING_AGG" ->
            requireCount 2
            if call.IsDistinct then fail "Canonical CORE_STRING_AGG DISTINCT semantics are not enabled."
            let value = renderExpr ctx call.Arguments[0]
            let separator =
                if ctx.Provider = PostgreSql || ctx.Provider = SqlServer then
                    doc ctx (ctx.Bind(box (literalText "string aggregate separator" call.Arguments[1])))
                else
                    sqlStringLiteral call.Arguments[1] "string aggregate separator"
            let ordering =
                if call.AggregateOrderBy.IsEmpty then None
                else
                    call.AggregateOrderBy
                    |> List.collect (renderOrderBy ctx false)
                    |> joinDocuments ctx ", "
                    |> fun sql -> Some("ORDER BY " + sql)
            match ordering, ctx.Provider with
            | Some order, PostgreSql -> "STRING_AGG(" + value + ", " + separator + " " + order + ")"
            | Some order, SQLite -> "GROUP_CONCAT(" + value + ", " + separator + " " + order + ")"
            | Some order, SqlServer -> "STRING_AGG(" + value + ", " + separator + ") WITHIN GROUP (" + order + ")"
            | Some order, Oracle -> "LISTAGG(" + value + ", " + separator + ") WITHIN GROUP (" + order + ")"
            | Some order, MySql -> "GROUP_CONCAT(" + value + " " + order + " SEPARATOR " + separator + ")"
            | Some _, Firebird -> fail "Aggregate-local ORDER BY lowering is not supported by Firebird."
            | None, SqlServer
            | None, PostgreSql -> "STRING_AGG(" + value + ", " + separator + ")"
            | None, MySql -> "GROUP_CONCAT(" + value + " SEPARATOR " + separator + ")"
            | None, SQLite -> "GROUP_CONCAT(" + value + ", " + separator + ")"
            | None, Oracle -> "LISTAGG(" + value + ", " + separator + ")"
            | None, Firebird -> "LIST(" + value + ", " + separator + ")"

        | _ -> renderOrdinary ()

    and private renderWindow (ctx: RenderContext) window =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let parts = ResizeArray<SqlDocument>()
        if not window.PartitionBy.IsEmpty then parts.Add("PARTITION BY " + (window.PartitionBy |> List.map (renderExpr ctx) |> joinDocuments ctx ", "))
        if not window.OrderBy.IsEmpty then parts.Add("ORDER BY " + (window.OrderBy |> List.map (renderOrderBy ctx false) |> List.collect id |> joinDocuments ctx ", "))
        window.Frame |> Option.iter (fun frame ->
            let unitText =
                match frame.Unit with
                | WindowFrameUnit.Rows -> "ROWS"
                | WindowFrameUnit.Range -> "RANGE"
                | WindowFrameUnit.Groups -> "GROUPS"
            let frameSql = match frame.Extent with SingleBound start -> unitText + " " + frameBoundText start | BetweenBounds(start, finish) -> unitText + " BETWEEN " + frameBoundText start + " AND " + frameBoundText finish
            let exclusionSql =
                match frame.Exclusion with
                | None -> ""
                | Some WindowFrameExclusion.ExcludeCurrentRow -> " EXCLUDE CURRENT ROW"
                | Some WindowFrameExclusion.ExcludeGroup -> " EXCLUDE GROUP"
                | Some WindowFrameExclusion.ExcludeTies -> " EXCLUDE TIES"
                | Some WindowFrameExclusion.ExcludeNoOthers -> " EXCLUDE NO OTHERS"
            parts.Add(frameSql + exclusionSql))
        joinDocuments ctx " " parts

    and private renderOrderBy (ctx: RenderContext) setTail (order: OrderBy) : SqlDocument list =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let expression = renderExpr ctx order.Expression
        let direction = if order.Descending then " DESC" else " ASC"
        match order.NullOrdering, ctx.Provider with
        | NullOrdering.Default, _ -> [ expression + direction ]
        | NullOrdering.NullsFirst, (PostgreSql | SQLite | Oracle | Firebird) -> [ expression + direction + " NULLS FIRST" ]
        | NullOrdering.NullsLast, (PostgreSql | SQLite | Oracle | Firebird) -> [ expression + direction + " NULLS LAST" ]
        | explicitNulls, (MySql | SqlServer) ->
            if setTail then invalidOp (capabilityError ctx.Provider "ordering.nulls")
            let targetDefault = (not order.Descending && explicitNulls = NullOrdering.NullsFirst) || (order.Descending && explicitNulls = NullOrdering.NullsLast)
            if targetDefault then [ expression + direction ]
            else
                match Expr.unspan order.Expression with
                | BoundColumn(_, LocalRowSource)
                | BoundColumn(_, OuterRowSource) ->
                    let nullRank, nonNullRank = if explicitNulls = NullOrdering.NullsLast then 1, 0 else 0, 1
                    let nullRankSql = ctx.Bind(box nullRank)
                    let nonNullRankSql = ctx.Bind(box nonNullRank)
                    [ "CASE WHEN (" + expression + " IS NULL) THEN " + nullRankSql + " ELSE " + nonNullRankSql + " END ASC"; expression + direction ]
                | _ -> invalidOp (capabilityError ctx.Provider "ordering.nulls")

    and private renderCtes (ctx: RenderContext) (ctes: Cte list) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        if List.isEmpty ctes then doc ctx ""
        else
            let recursiveScope = ctes |> List.exists (fun cte -> cte.RecursiveScope)
            let emitRecursive = recursiveScope && ctx.Provider <> Oracle && ctx.Provider <> SqlServer
            if emitRecursive then
                let provider = providerTool ctx.Provider
                if not (SqlRecursiveCteCapabilityRules.SupportsWithRecursiveSyntax(provider)) then
                    raise (SqlCompilationException(String.Concat(
                        "SQL capability 'select.recursive_cte' is not supported by target provider ",
                        string provider, "; this provider does not use the modeled WITH RECURSIVE syntax contract.")))
            let result = RenderBuffer(ctx, "WITH ")
            if emitRecursive then result.Append("RECURSIVE ") |> ignore

            // CTE output names are part of its schema, not optional cosmetic
            // aliases. Dropping them silently changes column identity for
            // SELECT, INSERT, UPDATE and DELETE consumers across providers.
            let appendCteHeader (cte: Cte) =
                result.Append(renderAlias ctx cte.Name) |> ignore
                if not cte.ColumnAliases.IsEmpty then
                    result.Append('(') |> ignore
                    cte.ColumnAliases
                    |> List.iteri (fun index name ->
                        if index > 0 then result.Append(", ") |> ignore
                        result.Append(renderAlias ctx name) |> ignore)
                    result.Append(')') |> ignore
                result.Append(" AS (") |> ignore

            ctes
            |> List.iteri (fun index cte ->
                if index > 0 then result.Append(", ") |> ignore
                appendCteHeader cte

                // Streaming one-CTE nesting is crucial: each nested CTE body
                // used to render to a complete string before its parent,
                // allocating O(depth^2) SQL text. Keep Query tails, SET,
                // recursive scopes and multi-CTE bodies on the full path.
                let nested = ResizeArray<Query>()
                let mutable current = cte.Query
                let mutable walking = true
                while walking do
                    RewriteResourceBudget.checkpoint ()
                    match current.Head.Ctes with
                    | [ innerCte ] when not innerCte.RecursiveScope
                                        && current.SetOperations.IsEmpty
                                        && not (hasTail current) ->
                        result.Append("WITH ") |> ignore
                        appendCteHeader innerCte
                        nested.Add(current)
                        current <- innerCte.Query
                    | _ -> walking <- false

                result.Append((renderCteQuery ctx current) : SqlDocument) |> ignore
                for nesting = nested.Count - 1 downto 0 do
                    result.Append(") ") |> ignore
                    let query = nested.[nesting]
                    result.Append(
                        (renderSelectBody ctx { query.Head with Ctes = [] }) : SqlDocument)
                    |> ignore
                result.Append(')') |> ignore)
            result.Append(' ').ToDocument()

    and private renderSource (ctx: RenderContext) source : SqlDocument =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        match source with
        | OracleRows(rows, alias) ->
            if ctx.Provider <> Oracle then invalidOp "Oracle row source reached a different target."
            else renderOracleRows ctx rows alias
        | JsonRecords source ->
            if ctx.Provider <> PostgreSql then invalidOp "JSON record source reached a different dialect."
            else
                let field (column, kind) =
                    renderAlias ctx column + " " + (string kind).ToUpperInvariant()
                let fields = source.Fields |> NonEmpty.toList |> List.map field |> joinDocuments ctx ", "
                source.FunctionName + "(CAST(" + renderLiteral ctx (ScalarValue.Text source.Json)
                + " AS " + source.InputType + ")) AS " + renderAlias ctx source.Alias + "(" + fields + ")"
        | ModifiedTable(NamedTable(input, None), { Clause = AnalyticView(calc, output); Alias = Some hierarchy; Provider = SqlAgentToolType.Oracle })
            when ctx.Provider = Oracle ->
            renderAnalyticView ctx input hierarchy calc output
        | TableSource.ModifiedTable(input, modifier) ->
            if modifier.Provider <> providerTool ctx.Provider then
                invalidOp "Table clause reached a different target dialect."
            else renderSource ctx input + renderTableModifier ctx modifier
        | TableSource.NamedTable(identifier, alias) | TableSource.CteTable(identifier, alias) ->
            renderIdentifier ctx identifier + (alias |> Option.map (fun value -> tableAliasPrefix ctx.Provider + renderAlias ctx value) |> Option.defaultValue (doc ctx ""))
        | TableSource.DerivedTable(query, alias) ->
            renderDerivedSourceChain ctx query alias false
        | TableSource.LateralDerivedTable(query, alias) ->
            match SqlLateralDerivedTableCapabilityRules.SyntaxEmissionValidationError(providerTool ctx.Provider) with
            | null -> renderDerivedSourceChain ctx query alias true
            | message -> raise (SqlCompilationException(message))

    // Outside-in emission preserves projection binding and provider alias
    // syntax without recursively allocating a string at every nested Query.
    and private renderDerivedSourceChain (ctx: RenderContext) query alias lateral =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let tryWrapper (current: Query) =
            let head = current.Head
            // TOP/FIRST/SKIP need prefix rewriting; PostgreSQL, MySQL,
            // SQLite and Oracle tails are suffixes and can stream safely.
            let tailIsSuffix =
                not (hasTail current)
                || (match ctx.Provider with
                    | PostgreSql | MySql | SQLite | Oracle -> true
                    | SqlServer | Firebird -> false)
            if not head.Ctes.IsEmpty
               || head.DistinctMode <> SelectDistinct.AllRows
               || not head.Joins.IsEmpty
               || not head.GroupBy.IsEmpty || head.Having.IsSome
               || not current.SetOperations.IsEmpty || not tailIsSuffix then
                None
            else
                match head.From with
                | Some (TableSource.DerivedTable(inner, innerAlias)) ->
                    Some(head.Projection, inner, innerAlias)
                | _ -> None
        match tryWrapper query with
        | None ->
            (if lateral then "LATERAL (" else "(")
            + renderQuery ctx query + ")"
            + tableAliasPrefix ctx.Provider + renderAlias ctx alias
        | Some _ ->
            let result = RenderBuffer(ctx, if lateral then "LATERAL (" else "(")
            let wrappers = ResizeArray<struct (IdentifierPart * Query)>()
            let mutable current = query
            let mutable scanning = true
            while scanning do
                RewriteResourceBudget.checkpoint ()
                match tryWrapper current with
                | None -> scanning <- false
                | Some(projection, inner, childAlias) ->
                    result.Append("SELECT ") |> ignore
                    projection
                    |> List.iteri (fun index item ->
                        if index > 0 then result.Append(", ") |> ignore
                        result.Append(renderExpr ctx item.Expression) |> ignore
                        item.Alias
                        |> Option.iter (fun itemAlias ->
                            result.Append(" AS ").Append(renderAlias ctx itemAlias) |> ignore))
                    result.Append(" FROM (") |> ignore
                    wrappers.Add(struct (childAlias, current))
                    current <- inner
            result.Append(renderQuery ctx current) |> ignore
            for index = wrappers.Count - 1 downto 0 do
                let struct (childAlias, wrapper) = wrappers.[index]
                result.Append(')')
                      .Append(tableAliasPrefix ctx.Provider)
                      .Append(renderAlias ctx childAlias) |> ignore
                wrapper.Head.Where
                |> Option.iter (fun predicate ->
                    result.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
                result.Append((renderOrderClause ctx false wrapper.OrderBy) : SqlDocument) |> ignore
                if hasTail wrapper then
                    // Only providers with a suffix-only paging contract
                    // can reach here; passing "" avoids copying a prefix.
                    result.Append((renderPaging ctx wrapper (doc ctx "")) : SqlDocument) |> ignore
            result.Append(')')
                  .Append(tableAliasPrefix ctx.Provider)
                  .Append(renderAlias ctx alias)
                  .ToDocument()

    and private renderSelectBody (ctx: RenderContext) (select: Select) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let groupScope expression =
            if ctx.Provider <> PostgreSql then None
            else
                select.GroupBy
                |> List.tryFindIndex (fun grouped -> Expr.equivalent expression grouped)
                |> Option.map (fun index -> String.Concat("postgres-group:", string index))

        let renderProjectionExpression expression =
            match groupScope expression with
            | Some scope -> ctx.WithSharedBindings(scope, fun () -> renderExpr ctx expression)
            | None -> renderExpr ctx expression

        let projection =
            select.Projection
            |> List.map (fun item ->
                renderProjectionExpression item.Expression
                + (item.Alias
                   |> Option.map (fun alias -> " AS " + renderAlias ctx alias)
                   |> Option.defaultValue (doc ctx "")))
            |> joinDocuments ctx ", "

        let distinctSql =
            match select.DistinctMode with
            | SelectDistinct.AllRows -> doc ctx ""
            | SelectDistinct.DistinctRows -> doc ctx "DISTINCT "
            | SelectDistinct.DistinctOn expressions ->
                if ctx.Provider <> PostgreSql then
                    raise (SqlCompilationException(
                        "SQL capability 'select.distinct_on' is not supported by this target provider."))
                "DISTINCT ON ("
                + (expressions
                   |> NonEmpty.toList
                   |> List.map (renderExpr ctx)
                   |> joinDocuments ctx ", ")
                + ") "
        // Projection and DISTINCT ON expressions bind before FROM/JOIN
        // exactly as before. Build the text once instead of copying the
        // complete SELECT prefix for every JOIN, WHERE, GROUP and HAVING.
        let sql = RenderBuffer(ctx, "SELECT ")
        sql.Append(distinctSql).Append(projection) |> ignore
        select.From
        |> Option.iter (fun source ->
            // Unwrap only at the SELECT boundary. The query clause is
            // rendered after JOIN, WHERE, GROUP BY and HAVING below.
            let input =
                match source with
                | ModifiedTable(input, { Clause = OracleQueryTail _ }) -> input
                | _ -> source
            sql.Append(" FROM ").Append(renderSource ctx input) |> ignore)
        if select.From.IsNone then
            match ctx.Provider with
            | Oracle -> sql.Append(" FROM DUAL") |> ignore
            | Firebird -> sql.Append(" FROM RDB$DATABASE") |> ignore
            | _ -> ()
        for join in select.Joins do
            let joinSql =
                match join with
                | ApplyJoin(ApplyKind.CrossApply, _) -> "CROSS APPLY"
                | ApplyJoin(ApplyKind.OuterApply, _) -> "OUTER APPLY"
                | NaturalJoin(kind, _) ->
                    match SqlNaturalJoinCapabilityRules.SyntaxEmissionValidationError(providerTool ctx.Provider) with
                    | null -> naturalJoinText kind
                    | message -> raise (SqlCompilationException(message))
                | _ -> joinText join.Kind
            sql.Append(" ").Append(joinSql).Append(" ")
               .Append(renderSource ctx join.Source) |> ignore
            match join with
            | CrossJoin _
            | ApplyJoin _
            | NaturalJoin _ -> ()
            | OnJoin(_, _, predicate) ->
                sql.Append(" ON ").Append(renderPredicate ctx predicate) |> ignore
            | UsingJoin(_, _, columns) ->
                match SqlUsingJoinCapabilityRules.TargetValidationError(providerTool ctx.Provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
                let names =
                    columns
                    |> NonEmpty.toList
                    |> List.map (renderAlias ctx)
                    |> joinDocuments ctx ", "
                sql.Append(" USING (").Append(names).Append(")") |> ignore
        select.Where
        |> Option.iter (fun predicate ->
            sql.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
        if not select.GroupBy.IsEmpty then
            let grouped =
                select.GroupBy
                |> List.mapi (fun index expression ->
                    if ctx.Provider = PostgreSql then
                        ctx.WithSharedBindings(
                            String.Concat("postgres-group:", string index),
                            fun () -> renderExpr ctx expression)
                    else
                        match ctx.Provider, Expr.unspan expression with
                        | Oracle, FunctionCall rollup when FunctionName.value rollup.Name = "ROLLUP"
                                                          && not (FunctionName.hasQuotedParts rollup.Name)
                                                          && not rollup.IsDistinct && rollup.Arguments.Length = 1 ->
                            "ROLLUP(" + renderExpr ctx rollup.Arguments[0] + ")"
                        | _ -> renderExpr ctx expression)
                |> joinDocuments ctx ", "
            sql.Append(" GROUP BY ").Append(grouped) |> ignore
        select.Having
        |> Option.iter (fun predicate ->
            sql.Append(" HAVING ").Append(renderPredicate ctx predicate) |> ignore)
        select.OracleClause |> Option.iter (fun clause ->
            if ctx.Provider <> Oracle then invalidDocument ctx "Oracle query clause reached a different target." |> ignore
            sql.Append(renderOracleClause ctx clause) |> ignore)
        sql.ToDocument()

    // Stream SET arms into an existing bounded buffer. Consumers with
    // outer paging wrappers need not materialize and then concatenate an
    // entire intermediate UNION body before enforcing the output budget.
    and private appendSetBody (ctx: RenderContext) (sql: RenderBuffer) (query: Query) =
        let pending = ResizeArray<SetEmitFrame>()
        pending.Add(EnterSetBody query)
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt(last)
            match frame with
            | EnterSetBody current ->
                sql.Append(renderSelectBody ctx { current.Head with Ctes = [] }) |> ignore
                for branch in List.rev current.SetOperations do
                    pending.Add(EmitSetBranch branch)
            | EmitSetBranch branch ->
                let branchNoTail =
                    { branch.Query with
                        OrderBy = []
                        Limit = None
                        Offset = None
                        FetchPercent = None
                        FetchWithTies = false }
                sql.Append(" ").Append(setText ctx.Provider branch.Operator).Append(" ") |> ignore
                if (ctx.Provider = PostgreSql || ctx.Provider = Oracle)
                   && not branchNoTail.SetOperations.IsEmpty
                   && branchNoTail.Head.Ctes.IsEmpty then
                    sql.Append('(') |> ignore
                    pending.Add(CloseNestedSet)
                    pending.Add(EnterSetBody branchNoTail)
                elif (ctx.Provider = PostgreSql || ctx.Provider = Oracle)
                     && not branchNoTail.SetOperations.IsEmpty then
                    // Preserve the full WITH/SET contract for the uncommon
                    // CTE-bearing branch; do not lower away capability proof.
                    sql.Append("(").Append((renderQueryCore ctx branchNoTail) : SqlDocument)
                       .Append(')') |> ignore
                elif branchNoTail.Head.Ctes.IsEmpty then
                    sql.Append((renderQueryCore ctx branchNoTail) : SqlDocument) |> ignore
                else
                    sql.Append("SELECT * FROM (")
                       .Append((renderQueryCore ctx branchNoTail) : SqlDocument)
                       .Append(") AS ")
                       .Append(renderAlias ctx
                           { Value = "_set_branch"
                             WasQuoted = false
                             PreserveSpelling = false
                             Span = { Start = 0; Length = 0 } }) |> ignore
            | CloseNestedSet -> sql.Append(')') |> ignore

    and private renderSetBody (ctx: RenderContext) (query: Query) =
        let sql = RenderBuffer(ctx, "")
        appendSetBody ctx sql query
        sql.ToDocument()

    and private renderOrderClause (ctx: RenderContext) setTail orderBy =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        if List.isEmpty orderBy then doc ctx ""
        else " ORDER BY " + (orderBy |> List.collect (renderOrderBy ctx setTail) |> joinDocuments ctx ", ")

    and private renderPaging (ctx: RenderContext) (query: Query) (sql: SqlDocument) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let intValue value = NonNegativeRowCount.value value
        let percentValue value = NonNegativePercentage.value value
        if query.FetchPercent.IsSome && ctx.Provider <> Oracle then
            invalidOp ("FETCH PERCENT reached rendering for unsupported provider " + string (providerTool ctx.Provider) + ".")
        match ctx.Provider with
        | PostgreSql when query.FetchWithTies ->
            let withOffset =
                query.Offset
                |> Option.map (fun value -> sql + " OFFSET " + ctx.Bind(box (intValue value)) + " ROWS")
                |> Option.defaultValue sql
            match query.Limit with
            | Some limit ->
                withOffset + " FETCH FIRST " + ctx.Bind(box (intValue limit)) + " ROWS WITH TIES"
            | None ->
                invalidOp "FETCH WITH TIES reached PostgreSQL rendering without a row-count limit."
        | PostgreSql ->
            let withLimit = query.Limit |> Option.map (fun value -> sql + " LIMIT " + ctx.Bind(box (intValue value))) |> Option.defaultValue sql
            query.Offset |> Option.map (fun value -> withLimit + " OFFSET " + ctx.Bind(box (intValue value))) |> Option.defaultValue withLimit
        | MySql ->
            match query.Limit, query.Offset with
            | None, None -> sql
            | None, Some offset -> sql + " LIMIT 18446744073709551615 OFFSET " + ctx.Bind(box (intValue offset))
            | Some limit, None -> sql + " LIMIT " + ctx.Bind(box (intValue limit))
            | Some limit, Some offset -> sql + " LIMIT " + ctx.Bind(box (intValue limit)) + " OFFSET " + ctx.Bind(box (intValue offset))
        | SQLite ->
            match query.Limit, query.Offset with
            | None, None -> sql
            | None, Some offset -> sql + " LIMIT -1 OFFSET " + ctx.Bind(box (intValue offset))
            | Some limit, None -> sql + " LIMIT " + ctx.Bind(box (intValue limit))
            | Some limit, Some offset -> sql + " LIMIT " + ctx.Bind(box (intValue limit)) + " OFFSET " + ctx.Bind(box (intValue offset))
        | Oracle ->
            match query.Limit, query.FetchPercent, query.Offset, query.FetchWithTies with
            | None, None, None, false -> sql
            | None, None, Some offset, false ->
                sql + " OFFSET " + ctx.Bind(box (int64 (intValue offset))) + " ROWS"
            | Some limit, None, offset, true ->
                sql
                + " OFFSET "
                + ctx.Bind(box (int64 (offset |> Option.map intValue |> Option.defaultValue 0)))
                + " ROWS FETCH NEXT "
                + ctx.Bind(box (intValue limit))
                + " ROWS WITH TIES"
            | Some limit, None, offset, false ->
                sql
                + " OFFSET "
                + ctx.Bind(box (int64 (offset |> Option.map intValue |> Option.defaultValue 0)))
                + " ROWS FETCH NEXT "
                + ctx.Bind(box (intValue limit))
                + " ROWS ONLY"
            | None, Some percent, offset, ties ->
                sql
                + " OFFSET "
                + ctx.Bind(box (int64 (offset |> Option.map intValue |> Option.defaultValue 0)))
                + " ROWS FETCH NEXT "
                + ctx.Bind(box (percentValue percent))
                + " PERCENT ROWS "
                + (if ties then "WITH TIES" else "ONLY")
            | Some _, Some _, _, _ ->
                invalidOp "FETCH row count and percentage reached Oracle rendering simultaneously."
            | None, None, _, true ->
                invalidOp "FETCH WITH TIES reached Oracle rendering without a row count or percentage."
        | Firebird ->
            match query.Limit, query.Offset with
            | Some limit, Some offset when intValue limit > 0 && intValue offset > 0 ->
                let first = Operators.(+) (int64 (intValue offset)) 1L
                let last = Operators.(+) (int64 (intValue offset)) (int64 (intValue limit))
                sql + " ROWS " + ctx.Bind(box first) + " TO " + ctx.Bind(box last)
            | _ -> sql
        | SqlServer -> sql

    and private renderSqlServerOffset (ctx: RenderContext) (query: Query) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let projection = query.Head.Projection
        let outputNames = projection |> List.map projectionOutputName
        let internalNames =
            outputNames
            |> List.mapi (fun index _ ->
                { Value = String.Concat("_core_page_", string index)
                  WasQuoted = false
                  PreserveSpelling = false
                  Span = { Start = 0; Length = 0 } })
        let baseAlias = "[_core_page_base]"
        let wrapperAlias = "[results_wrapper]"
        let rowAlias = "[_core_page_row]"
        let baseProjection = ResizeArray<SqlDocument>()
        (projection, internalNames)
        ||> List.iter2 (fun item alias ->
            baseProjection.Add(renderExpr ctx item.Expression + " AS " + renderAlias ctx alias))

        let projectionIndex (order: OrderBy) =
            match Expr.unspan order.Expression with
            | OrderOrdinal ordinal ->
                let index = PositiveRowCount.value ordinal - 1
                if index >= 0 && index < projection.Length then Some index else None
            | Column identifier
            | BoundColumn(identifier, _) when Identifier.parts identifier |> List.length = 1 ->
                let name = Identifier.parts identifier |> List.head |> fun part -> part.Value
                let aliasMatches =
                    projection
                    |> List.indexed
                    |> List.choose (fun (index, item) ->
                        item.Alias
                        |> Option.bind (fun alias ->
                            if StringComparer.OrdinalIgnoreCase.Equals(alias.Value, name) then Some index else None))
                match aliasMatches with
                | [ index ] -> Some index
                | _ :: _ :: _ -> invalidOp ("SQL Server OFFSET pagination ORDER BY alias '" + name + "' is ambiguous.")
                | [] -> projection |> List.tryFindIndex (fun item -> Expr.equivalent item.Expression order.Expression)
            | _ -> projection |> List.tryFindIndex (fun item -> Expr.equivalent item.Expression order.Expression)

        let windowOrders =
            query.OrderBy
            |> List.mapi (fun orderIndex order ->
                let orderAlias =
                    match projectionIndex order with
                    | Some index -> internalNames[index]
                    | None when not query.Head.Distinct ->
                        let hidden =
                            { Value = String.Concat("_core_page_order_", string orderIndex)
                              WasQuoted = false
                              PreserveSpelling = false
                              Span = { Start = 0; Length = 0 } }
                        baseProjection.Add(renderExpr ctx order.Expression + " AS " + renderAlias ctx hidden)
                        hidden
                    | None ->
                        invalidOp "SQL Server DISTINCT OFFSET pagination requires every ORDER BY expression to resolve to a projected output."
                renderAlias ctx orderAlias + (if order.Descending then " DESC" else " ASC"))

        // OFFSET wrapping used to copy the entire growing SELECT prefix for
        // every JOIN/WHERE/GROUP/HAVING. Append once, with a pre-allocation cap.
        let baseSql = RenderBuffer(ctx, "SELECT ")
        if query.Head.Distinct then baseSql.Append("DISTINCT ") |> ignore
        baseSql.Append(baseProjection |> Seq.toList |> joinDocuments ctx ", ") |> ignore
        query.Head.From
        |> Option.iter (fun source ->
            baseSql.Append(" FROM ").Append(renderSource ctx source) |> ignore)
        for join in query.Head.Joins do
            let joinSql =
                match join with
                | ApplyJoin(ApplyKind.CrossApply, _) -> "CROSS APPLY"
                | ApplyJoin(ApplyKind.OuterApply, _) -> "OUTER APPLY"
                | _ -> joinText join.Kind
            baseSql.Append(" ").Append(joinSql).Append(" ")
                   .Append(renderSource ctx join.Source) |> ignore
            match join with
            | CrossJoin _ | ApplyJoin _ -> ()
            | NaturalJoin _ ->
                invalidOp "NATURAL JOIN cannot enter SQL Server pagination lowering without an explicit target capability."
            | OnJoin(_, _, predicate) ->
                baseSql.Append(" ON ").Append(renderPredicate ctx predicate) |> ignore
            | UsingJoin(_, _, _) ->
                invalidOp "JOIN USING cannot enter SQL Server pagination lowering without an explicit target capability."
        query.Head.Where
        |> Option.iter (fun predicate ->
            baseSql.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
        if not query.Head.GroupBy.IsEmpty then
            baseSql.Append(" GROUP BY ")
                   .Append(query.Head.GroupBy |> List.map (renderExpr ctx) |> joinDocuments ctx ", ") |> ignore
        query.Head.Having
        |> Option.iter (fun predicate ->
            baseSql.Append(" HAVING ").Append(renderPredicate ctx predicate) |> ignore)

        let windowOrder =
            if windowOrders.IsEmpty then doc ctx "ORDER BY (SELECT 0)"
            else "ORDER BY " + joinDocuments ctx ", " windowOrders
        let middleOutputs =
            internalNames
            |> List.map (fun alias -> baseAlias + "." + renderAlias ctx alias)
            |> joinDocuments ctx ", "
        let middleSql = RenderBuffer(ctx, "SELECT ")
        middleSql.Append(middleOutputs)
                 .Append(", ROW_NUMBER() OVER (")
                 .Append(windowOrder)
                 .Append(") AS ")
                 .Append(rowAlias)
                 .Append(" FROM (")
                 .Append(baseSql.ToDocument())
                 .Append(") AS ")
                 .Append(baseAlias) |> ignore
        let outerOutputs =
            (internalNames, outputNames)
            ||> List.map2 (fun internalName externalName ->
                wrapperAlias
                + "."
                + renderAlias ctx internalName
                + " AS "
                + renderAlias ctx externalName)
            |> joinDocuments ctx ", "
        let offset = query.Offset |> Option.map NonNegativeRowCount.value |> Option.defaultValue 0
        let predicate =
            match query.Limit with
            | None -> wrapperAlias + "." + rowAlias + " >= " + ctx.Bind(box (Operators.(+) (int64 offset) 1L))
            | Some limit ->
                wrapperAlias
                + "."
                + rowAlias
                + " BETWEEN "
                + ctx.Bind(box (Operators.(+) (int64 offset) 1L))
                + " AND "
                + ctx.Bind(box (Operators.(+) (int64 offset) (int64 (NonNegativeRowCount.value limit))))
        // Budget every wrapper segment before its next allocation,
        // instead of creating an unbounded second copy of the page SQL.
        let output = RenderBuffer(ctx, renderCtes ctx query.Head.Ctes)
        output.Append("SELECT ")
              .Append(outerOutputs)
              .Append(" FROM (")
              .Append(middleSql.ToDocument())
              .Append(") AS ")
              .Append(wrapperAlias)
              .Append(" WHERE ")
              .Append(predicate)
              .Append(" ORDER BY ")
              .Append(wrapperAlias)
              .Append(".")
              .Append(rowAlias)
              .Append(" ASC")
              .ToDocument()

    and private renderSqlServerSetOffset (ctx: RenderContext) (query: Query) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let outputNames = query.Head.Projection |> List.map projectionOutputName
        let internalNames =
            outputNames
            |> List.mapi (fun index _ ->
                { Value = String.Concat("_core_page_", string index)
                  WasQuoted = false
                  PreserveSpelling = false
                  Span = { Start = 0; Length = 0 } })
        let setAlias = "[_set]"
        let baseAlias = "[_core_page_base]"
        let wrapperAlias = "[results_wrapper]"
        let rowAlias = "[_core_page_row]"
        let body = renderSetBody ctx query
        let pageSourceOutputs =
            (outputNames, internalNames)
            ||> List.map2 (fun outputName internalName ->
                setAlias
                + "."
                + renderAlias ctx outputName
                + " AS "
                + renderAlias ctx internalName)
            |> joinDocuments ctx ", "
        let pageSource = RenderBuffer(ctx, "SELECT ")
        pageSource.Append(pageSourceOutputs)
                  .Append(" FROM (")
                  .Append(body)
                  .Append(") AS ")
                  .Append(setAlias) |> ignore

        let resolveOrder (order: OrderBy) =
            let index =
                match Expr.unspan order.Expression with
                | OrderOrdinal ordinal -> PositiveRowCount.value ordinal - 1
                | Column identifier
                | BoundColumn(identifier, _) when Identifier.parts identifier |> List.length = 1 ->
                    let reference = Identifier.parts identifier |> List.head |> fun part -> part.Value
                    let matches =
                        outputNames
                        |> List.indexed
                        |> List.filter (fun (_, alias) -> StringComparer.OrdinalIgnoreCase.Equals(alias.Value, reference))
                    match matches with
                    | [ (index, _) ] -> index
                    | _ -> invalidOp ("SQL Server set-operation OFFSET pagination ORDER BY reference '" + reference + "' is not a unique combined output name.")
                | _ -> invalidOp "SQL Server set-operation OFFSET pagination supports ORDER BY output names or ordinals only."
            if index < 0 || index >= internalNames.Length then
                invalidOp "SQL Server set-operation OFFSET pagination ORDER BY position is outside the projected output width."
            renderAlias ctx internalNames[index] + (if order.Descending then " DESC" else " ASC")

        let windowOrder =
            if query.OrderBy.IsEmpty then doc ctx "ORDER BY (SELECT 0)"
            else "ORDER BY " + (query.OrderBy |> List.map resolveOrder |> joinDocuments ctx ", ")
        let middleOutputs =
            internalNames
            |> List.map (fun alias -> baseAlias + "." + renderAlias ctx alias)
            |> joinDocuments ctx ", "
        let middleSql = RenderBuffer(ctx, "SELECT ")
        middleSql.Append(middleOutputs)
                 .Append(", ROW_NUMBER() OVER (")
                 .Append(windowOrder)
                 .Append(") AS ")
                 .Append(rowAlias)
                 .Append(" FROM (")
                 .Append(pageSource.ToDocument())
                 .Append(") AS ")
                 .Append(baseAlias) |> ignore
        let outerOutputs =
            (internalNames, outputNames)
            ||> List.map2 (fun internalName externalName ->
                wrapperAlias
                + "."
                + renderAlias ctx internalName
                + " AS "
                + renderAlias ctx externalName)
            |> joinDocuments ctx ", "
        let offset = query.Offset |> Option.map NonNegativeRowCount.value |> Option.defaultValue 0
        let predicate =
            match query.Limit with
            | None -> wrapperAlias + "." + rowAlias + " >= " + ctx.Bind(box (Operators.(+) (int64 offset) 1L))
            | Some limit ->
                wrapperAlias
                + "."
                + rowAlias
                + " BETWEEN "
                + ctx.Bind(box (Operators.(+) (int64 offset) 1L))
                + " AND "
                + ctx.Bind(box (Operators.(+) (int64 offset) (int64 (NonNegativeRowCount.value limit))))
        // Budget every wrapper segment before its next allocation,
        // instead of creating an unbounded second copy of the page SQL.
        let output = RenderBuffer(ctx, renderCtes ctx query.Head.Ctes)
        output.Append("SELECT ")
              .Append(outerOutputs)
              .Append(" FROM (")
              .Append(middleSql.ToDocument())
              .Append(") AS ")
              .Append(wrapperAlias)
              .Append(" WHERE ")
              .Append(predicate)
              .Append(" ORDER BY ")
              .Append(wrapperAlias)
              .Append(".")
              .Append(rowAlias)
              .Append(" ASC")
              .ToDocument()

    and private renderSetTailWrapper (ctx: RenderContext) (query: Query) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        match ctx.Provider, query.Offset, query.Limit with
        | SqlServer, Some offset, limit
            when NonNegativeRowCount.value offset > 0
                 && (limit |> Option.map NonNegativeRowCount.value <> Some 0) ->
            renderSqlServerSetOffset ctx query
        | SqlServer, _, Some limit ->
            let prefix = renderCtes ctx query.Head.Ctes
            let body = renderSetBody ctx query
            let top = ctx.Bind(box (NonNegativeRowCount.value limit))
            let alias = renderAlias ctx { Value = "_set"; WasQuoted = false; PreserveSpelling = false; Span = { Start = 0; Length = 0 } }
            // Retain body-before-TOP binding order, while bounding every
            // wrapper append instead of concatenating another full copy.
            let sql = RenderBuffer(ctx, prefix)
            sql.Append("SELECT TOP (").Append(top).Append(") * FROM (")
               .Append(body).Append(")").Append(tableAliasPrefix ctx.Provider)
               .Append(alias).Append(renderOrderClause ctx true query.OrderBy).ToDocument()
        | Firebird, offset, Some limit when NonNegativeRowCount.value limit = 0 ->
            let first = ctx.Bind(box 0)
            let skip =
                match offset with
                | Some value when NonNegativeRowCount.value value > 0 ->
                    " SKIP " + ctx.Bind(box (NonNegativeRowCount.value value))
                | _ -> doc ctx ""
            let prefix = renderCtes ctx query.Head.Ctes
            let alias = renderAlias ctx { Value = "_set"; WasQuoted = false; PreserveSpelling = false; Span = { Start = 0; Length = 0 } }
            let sql = RenderBuffer(ctx, prefix)
            sql.Append("SELECT FIRST ").Append(first).Append(skip).Append(" * FROM (") |> ignore
            appendSetBody ctx sql query
            sql.Append(")").Append(tableAliasPrefix ctx.Provider).Append(alias)
               .Append(renderOrderClause ctx true query.OrderBy).ToDocument()
        | Firebird, None, Some limit ->
            let first = ctx.Bind(box (NonNegativeRowCount.value limit))
            let prefix = renderCtes ctx query.Head.Ctes
            let alias = renderAlias ctx { Value = "_set"; WasQuoted = false; PreserveSpelling = false; Span = { Start = 0; Length = 0 } }
            let sql = RenderBuffer(ctx, prefix)
            sql.Append("SELECT FIRST ").Append(first).Append(" * FROM (") |> ignore
            appendSetBody ctx sql query
            sql.Append(")").Append(tableAliasPrefix ctx.Provider).Append(alias)
               .Append(renderOrderClause ctx true query.OrderBy).ToDocument()
        | Firebird, Some offset, None when NonNegativeRowCount.value offset > 0 ->
            let skip = ctx.Bind(box (NonNegativeRowCount.value offset))
            let prefix = renderCtes ctx query.Head.Ctes
            let alias = renderAlias ctx { Value = "_set"; WasQuoted = false; PreserveSpelling = false; Span = { Start = 0; Length = 0 } }
            let sql = RenderBuffer(ctx, prefix)
            sql.Append("SELECT SKIP ").Append(skip).Append(" * FROM (") |> ignore
            appendSetBody ctx sql query
            sql.Append(")").Append(tableAliasPrefix ctx.Provider).Append(alias)
               .Append(renderOrderClause ctx true query.OrderBy).ToDocument()
        | _ ->
            let prefix = renderCtes ctx query.Head.Ctes
            let sql = RenderBuffer(ctx, prefix)
            sql.Append("SELECT * FROM (") |> ignore
            appendSetBody ctx sql query
            let alias =
                renderAlias ctx
                    { Value = "_set"; WasQuoted = false; PreserveSpelling = false; Span = { Start = 0; Length = 0 } }
            sql.Append(")")
               .Append(tableAliasPrefix ctx.Provider)
               .Append(alias)
               .Append(renderOrderClause ctx true query.OrderBy)
               // The terminal paging grammar is suffix-only on this path
               // for every provider; rendering it against "" avoids a
               // second copy of the entire SELECT/SET SQL text.
               .Append(renderPaging ctx query (doc ctx ""))
               .ToDocument()

    and private renderQueryCore (ctx: RenderContext) (query: Query) : SqlDocument =
        ctx.ResolveQuery(query, renderQueryBody)

    and private renderQueryBody (ctx: RenderContext) (query: Query) : SqlDocument =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        RewriteStackSafety.compile SqlDiagnosticStage.RenderingInvariant
        if isSetQuery query && hasTail query then renderSetTailWrapper ctx query
        elif ctx.Provider = SqlServer
             && query.Offset |> Option.exists (fun value -> NonNegativeRowCount.value value > 0)
             && (query.Limit |> Option.map NonNegativeRowCount.value <> Some 0)
             && not (isSetQuery query) then
            renderSqlServerOffset ctx query
        else
            match ctx.Provider, query.Offset, query.Limit, isSetQuery query with
            | SqlServer, _, Some limit, false when NonNegativeRowCount.value limit = 0 ->
                let top = ctx.Bind(box 0)
                let ctes = renderCtes ctx query.Head.Ctes
                let body = renderSelectBody ctx { query.Head with Ctes = [] }
                let withOrder = body + renderOrderClause ctx false query.OrderBy
                let head = if query.Head.Distinct then "SELECT DISTINCT " else "SELECT "
                ctes + head + "TOP (" + top + ") " + withOrder.Substring(head.Length)
            | SqlServer, None, Some limit, false ->
                let top = ctx.Bind(box (NonNegativeRowCount.value limit))
                let ctes = renderCtes ctx query.Head.Ctes
                let body = renderSelectBody ctx { query.Head with Ctes = [] }
                let withOrder = body + renderOrderClause ctx false query.OrderBy
                let head = if query.Head.Distinct then "SELECT DISTINCT " else "SELECT "
                ctes + head + "TOP (" + top + ") " + withOrder.Substring(head.Length)
            | Firebird, None, Some limit, false ->
                let first = ctx.Bind(box (NonNegativeRowCount.value limit))
                let ctes = renderCtes ctx query.Head.Ctes
                let body = renderSelectBody ctx { query.Head with Ctes = [] }
                let withOrder = body + renderOrderClause ctx false query.OrderBy
                let head = if query.Head.Distinct then "SELECT DISTINCT " else "SELECT "
                let replacement = if query.Head.Distinct then "SELECT FIRST " + first + " DISTINCT " else "SELECT FIRST " + first + " "
                ctes + replacement + withOrder.Substring(head.Length)
            | Firebird, Some offset, Some limit, false when NonNegativeRowCount.value limit = 0 ->
                let first = ctx.Bind(box 0)
                let skip =
                    if NonNegativeRowCount.value offset > 0 then
                        " SKIP " + ctx.Bind(box (NonNegativeRowCount.value offset))
                    else doc ctx ""
                let ctes = renderCtes ctx query.Head.Ctes
                let body = renderSelectBody ctx { query.Head with Ctes = [] }
                let withOrder = body + renderOrderClause ctx false query.OrderBy
                let head = if query.Head.Distinct then "SELECT DISTINCT " else "SELECT "
                let replacement =
                    if query.Head.Distinct then "SELECT FIRST " + first + skip + " DISTINCT "
                    else "SELECT FIRST " + first + skip + " "
                ctes + replacement + withOrder.Substring(head.Length)
            | Firebird, Some offset, None, false when NonNegativeRowCount.value offset > 0 ->
                let skip = ctx.Bind(box (NonNegativeRowCount.value offset))
                let ctes = renderCtes ctx query.Head.Ctes
                let body = renderSelectBody ctx { query.Head with Ctes = [] }
                let withOrder = body + renderOrderClause ctx false query.OrderBy
                let head = if query.Head.Distinct then "SELECT DISTINCT " else "SELECT "
                let replacement = if query.Head.Distinct then "SELECT SKIP " + skip + " DISTINCT " else "SELECT SKIP " + skip + " "
                ctes + replacement + withOrder.Substring(head.Length)
            | _ ->
                let ctes = renderCtes ctx query.Head.Ctes
                let body = if isSetQuery query then renderSetBody ctx query else renderSelectBody ctx { query.Head with Ctes = [] }
                let withOrder = body + renderOrderClause ctx (isSetQuery query) query.OrderBy
                ctes + renderPaging ctx query withOrder

    and private tryRenderMixedLinearQuery (ctx: RenderContext) (query: Query) =
        // Restrict this optimization to a proven, non-recursive linear
        // grammar: single CTE definition or ordinary derived FROM,
        // SELECT without SET/paging or GROUP/JOIN/DISTINCT. All richer
        // cases go through the existing capability-checked renderer.
        let frames = ResizeArray<MixedQueryEmitFrame>()
        let mutable current = query
        let mutable sawCte = false
        let mutable sawDerived = false
        let mutable sawLateral = false
        let mutable scanning = true
        while scanning do
            RewriteResourceBudget.checkpoint ()
            if current.SetOperations.IsEmpty && not (hasTail current) then
                let head = current.Head
                match head.Ctes, head.From with
                | [ cte ], Some (TableSource.CteTable _)
                    when not cte.RecursiveScope ->
                    frames.Add(FinishMixedCte(current, cte))
                    sawCte <- true
                    current <- cte.Query
                | [], Some (TableSource.DerivedTable(inner, alias))
                    when head.DistinctMode = SelectDistinct.AllRows
                         && head.Joins.IsEmpty && head.GroupBy.IsEmpty
                         && head.Having.IsNone ->
                    frames.Add(FinishMixedDerived(current, alias))
                    sawDerived <- true
                    current <- inner
                | [], Some (TableSource.LateralDerivedTable(inner, alias))
                    when head.DistinctMode = SelectDistinct.AllRows
                         && head.Joins.IsEmpty && head.GroupBy.IsEmpty
                         && head.Having.IsNone ->
                    // Skipping renderSource must not skip its fail-closed
                    // provider proof. Only a primary FROM LATERAL is safe
                    // to stream without constructing left-join scope.
                    match SqlLateralDerivedTableCapabilityRules.SyntaxEmissionValidationError(providerTool ctx.Provider) with
                    | null ->
                        frames.Add(FinishMixedLateral(current, alias))
                        sawLateral <- true
                        current <- inner
                    | message -> raise (SqlCompilationException(message))
                | [], Some ((TableSource.NamedTable _ | TableSource.CteTable _) as preceding)
                    when head.DistinctMode = SelectDistinct.AllRows
                         && head.GroupBy.IsEmpty && head.Having.IsNone ->
                    match head.Joins with
                    | [ OnJoin(OnJoinKind.Inner, TableSource.LateralDerivedTable(inner, alias), predicate) ] ->
                        match SqlLateralDerivedTableCapabilityRules.SyntaxEmissionValidationError(providerTool ctx.Provider) with
                        | null ->
                            frames.Add(FinishMixedJoinedLateral(current, preceding, alias, predicate))
                            sawLateral <- true
                            current <- inner
                        | message -> raise (SqlCompilationException(message))
                    | joins ->
                        match List.rev joins with
                        | OnJoin(OnJoinKind.Inner, TableSource.LateralDerivedTable(inner, alias), predicate) :: precedingReversed
                            when not precedingReversed.IsEmpty &&
                                 (precedingReversed |> List.forall (function
                                     | OnJoin(OnJoinKind.Inner,
                                              (TableSource.NamedTable _ | TableSource.CteTable _ | TableSource.LateralDerivedTable _), _) -> true
                                     | _ -> false)) ->
                            // All preceding sources/predicates keep their
                            // original parameter order. Only the last
                            // Query crosses the heap continuation.
                            match SqlLateralDerivedTableCapabilityRules.SyntaxEmissionValidationError(providerTool ctx.Provider) with
                            | null ->
                                frames.Add(FinishMixedPrefixedJoinedLateral(
                                    current, preceding, List.rev precedingReversed, alias, predicate))
                                sawLateral <- true
                                current <- inner
                            | message -> raise (SqlCompilationException(message))
                        | _ -> scanning <- false
                | _ -> scanning <- false
            else
                scanning <- false

        if not (sawCte && sawDerived) && not sawLateral then None
        else
            let sql = RenderBuffer(ctx, "")
            // Emit the lexical SQL prefixes outside-in. Projection
            // expressions bind before each derived body, whereas CTE
            // definitions bind before their referencing SELECT.
            for frame in frames do
                RewriteResourceBudget.checkpoint ()
                match frame with
                | FinishMixedCte(_, cte) ->
                    sql.Append("WITH ")
                       .Append(renderAlias ctx cte.Name)
                       .Append(" AS (") |> ignore
                | FinishMixedDerived(outer, _)
                | FinishMixedLateral(outer, _)
                | FinishMixedJoinedLateral(outer, _, _, _)
                | FinishMixedPrefixedJoinedLateral(outer, _, _, _, _) as frame ->
                    sql.Append("SELECT ") |> ignore
                    outer.Head.Projection
                    |> List.iteri (fun index item ->
                        if index > 0 then sql.Append(", ") |> ignore
                        sql.Append(renderExpr ctx item.Expression) |> ignore
                        item.Alias |> Option.iter (fun alias ->
                            sql.Append(" AS ").Append(renderAlias ctx alias) |> ignore))
                    match frame with
                    | FinishMixedLateral _ -> sql.Append(" FROM LATERAL (") |> ignore
                    | FinishMixedJoinedLateral(_, preceding, _, _) ->
                        sql.Append(" FROM ").Append(renderSource ctx preceding)
                           .Append(" INNER JOIN LATERAL (") |> ignore
                    | FinishMixedPrefixedJoinedLateral(_, preceding, earlier, _, _) ->
                        sql.Append(" FROM ").Append(renderSource ctx preceding) |> ignore
                        for join in earlier do
                            RewriteResourceBudget.checkpoint ()
                            sql.Append(" INNER JOIN ").Append(renderSource ctx join.Source) |> ignore
                            match join with
                            | OnJoin(_, _, condition) ->
                                sql.Append(" ON ").Append(renderPredicate ctx condition) |> ignore
                            | _ -> invalidOp "Streaming JOIN proof requires an ON predicate."
                        sql.Append(" INNER JOIN LATERAL (") |> ignore
                    | _ -> sql.Append(" FROM (") |> ignore

            sql.Append(renderQueryCore ctx current) |> ignore
            for index = frames.Count - 1 downto 0 do
                RewriteResourceBudget.checkpoint ()
                match frames.[index] with
                | FinishMixedCte(outer, _) ->
                    sql.Append(") ")
                       .Append(renderSelectBody ctx { outer.Head with Ctes = [] })
                    |> ignore
                | FinishMixedDerived(outer, alias)
                | FinishMixedLateral(outer, alias) ->
                    sql.Append(')')
                       .Append(tableAliasPrefix ctx.Provider)
                       .Append(renderAlias ctx alias) |> ignore
                    outer.Head.Where |> Option.iter (fun predicate ->
                        sql.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
                | FinishMixedJoinedLateral(outer, _, alias, onPredicate)
                | FinishMixedPrefixedJoinedLateral(outer, _, _, alias, onPredicate) ->
                    sql.Append(')')
                       .Append(tableAliasPrefix ctx.Provider)
                       .Append(renderAlias ctx alias)
                       .Append(" ON ")
                       .Append(renderPredicate ctx onPredicate) |> ignore
                    outer.Head.Where |> Option.iter (fun predicate ->
                        sql.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
            Some(sql.ToDocument())

    // A linear correlated WHERE column IN (Query) chain needs a single
    // append-only SQL buffer: Query -> predicate -> Query must not build
    // recursive SELECT strings. Projection values still bind before IN.
    and private tryRenderLinearInQuery (ctx: RenderContext) (query: Query) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let tryWrapper (current: Query) =
            let head = current.Head
            if not head.Ctes.IsEmpty || not head.Joins.IsEmpty
               || head.DistinctMode <> SelectDistinct.AllRows
               || not head.GroupBy.IsEmpty || head.Having.IsSome
               || not current.SetOperations.IsEmpty || hasTail current then None
            else
                match head.Projection, head.From, head.Where |> Option.map Expr.unspan with
                | [ item ], Some ((TableSource.NamedTable _ | TableSource.CteTable _) as source),
                  Some(InSubquery(value, inner, false)) ->
                    match Expr.unspan item.Expression, Expr.unspan value with
                    | (Literal _ | Column _ | BoundColumn _),
                      (Column _ | BoundColumn _) -> Some(item, source, value, inner)
                    | _ -> None
                | _ -> None
        let output = RenderBuffer(ctx, "")
        let mutable current = query
        let mutable count = 0
        let mutable scanning = true
        while scanning do
            RewriteResourceBudget.checkpoint ()
            match tryWrapper current with
            | Some(item, source, value, inner) ->
                output.Append("SELECT ").Append((renderExpr ctx item.Expression) : SqlDocument) |> ignore
                item.Alias |> Option.iter (fun alias ->
                    output.Append(" AS ").Append(renderAlias ctx alias) |> ignore)
                output.Append(" FROM ").Append((renderSource ctx source) : SqlDocument)
                      .Append(" WHERE (").Append((renderExpr ctx value) : SqlDocument)
                      .Append(" IN (") |> ignore
                count <- Operators.(+) count 1
                current <- inner
            | None -> scanning <- false
        if count = 0 then None
        else
            output.Append((renderQueryCore ctx current) : SqlDocument) |> ignore
            for _ in 1 .. count do output.Append("))") |> ignore
            Some(output.ToDocument())


    // Append a linear searched CASE -> scalar Query chain outside-in.
    // Condition parameters precede child parameters; ELSE binds on unwind.
    and private tryRenderLinearCaseQuery (ctx: RenderContext) (query: Query) =
        let tryWrapper (current: Query) =
            let head = current.Head
            if not head.Ctes.IsEmpty || head.From.IsSome
               || not head.Joins.IsEmpty
               || head.DistinctMode <> SelectDistinct.AllRows
               || head.Where.IsSome || not head.GroupBy.IsEmpty
               || head.Having.IsSome
               || not current.SetOperations.IsEmpty || hasTail current then None
            else
                match head.Projection with
                | [ { Alias = None; Expression = projection } ] ->
                    match Expr.unspan projection with
                    | SearchedCase(branches, Some fallback) ->
                        match NonEmpty.toList branches, Expr.unspan fallback with
                        | [ branch ], Literal _ ->
                            match Expr.unspan branch.Result, Expr.unspan branch.Condition with
                            | ScalarSubquery child, Binary _ ->
                                Some(branch.Condition, fallback, child)
                            | _ -> None
                        | _ -> None
                    | _ -> None
                | _ -> None
        let dummyFrom =
            match ctx.Provider with
            | Oracle -> " FROM DUAL"
            | Firebird -> " FROM RDB$DATABASE"
            | _ -> ""
        let mutable current = query
        let fallbacks = ResizeArray<Expr>()
        let output = RenderBuffer(ctx, "")
        let mutable scanning = true
        while scanning do
            RewriteResourceBudget.checkpoint ()
            match tryWrapper current with
            | Some(condition, fallback, child) ->
                output.Append("SELECT CASE WHEN ")
                      .Append((renderPredicate ctx condition) : SqlDocument)
                      .Append(" THEN (") |> ignore
                fallbacks.Add(fallback)
                current <- child
            | None -> scanning <- false
        if fallbacks.Count = 0 then None
        else
            output.Append((renderQueryCore ctx current) : SqlDocument) |> ignore
            for index = fallbacks.Count - 1 downto 0 do
                output.Append(") ELSE ")
                      .Append((renderExpr ctx fallbacks.[index]) : SqlDocument)
                      .Append(" END")
                      .Append(dummyFrom) |> ignore
            Some(output.ToDocument())

    and private renderQuery (ctx: RenderContext) query : SqlDocument =
        ctx.ResolveQuery(query, renderQueryEntry)

    and private renderQueryEntry (ctx: RenderContext) query : SqlDocument =
        match tryRenderLinearCaseQuery ctx query with
        | Some sql -> sql
        | None ->
            match tryRenderLinearInQuery ctx query with
            | Some sql -> sql
            | None ->
                match tryRenderMixedLinearQuery ctx query with
                | Some sql -> sql
                | None -> renderQueryCore ctx query

    and private renderSubquery (ctx: RenderContext) query : SqlDocument =
        ctx.ResolveQuery(query, renderSubqueryBody)

    and private renderSubqueryBody (ctx: RenderContext) query : SqlDocument =
        if isSetQuery query
           && hasTail query
           && (ctx.Provider = PostgreSql || ctx.Provider = MySql || ctx.Provider = SQLite) then
            let prefix = renderCtes ctx query.Head.Ctes
            let sql = RenderBuffer(ctx, prefix)
            appendSetBody ctx sql query
            sql.Append(renderOrderClause ctx true query.OrderBy)
               .Append(renderPaging ctx query (doc ctx "")).ToDocument()
        else
            renderQueryCore ctx query

    and private renderCteQuery (ctx: RenderContext) query : SqlDocument =
        ctx.ResolveQuery(query, renderCteQueryBody)

    and private renderCteQueryBody (ctx: RenderContext) query : SqlDocument =
        if isSetQuery query
           && hasTail query
           && not query.Head.Ctes.IsEmpty
           && (ctx.Provider = PostgreSql || ctx.Provider = MySql || ctx.Provider = SQLite) then
            let sql = RenderBuffer(ctx, "SELECT * FROM (")
            sql.Append(renderCtes ctx query.Head.Ctes) |> ignore
            appendSetBody ctx sql query
            let alias =
                renderAlias ctx
                    { Value = "_set"
                      WasQuoted = false
                      PreserveSpelling = false
                      Span = { Start = 0; Length = 0 } }
            sql.Append(")").Append(tableAliasPrefix ctx.Provider).Append(alias)
               .Append(renderOrderClause ctx true query.OrderBy)
               .Append(renderPaging ctx query (doc ctx "")).ToDocument()
        else
            renderQueryCore ctx query

    let private renderReturning (ctx: RenderContext) (items: ReturningItem list) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        if List.isEmpty items then doc ctx ""
        else
            match ctx.Provider with
            | PostgreSql | SQLite | Firebird ->
                " RETURNING " + (items |> List.map (fun item -> renderExpr ctx item.Expression + (item.Alias |> Option.map (fun alias -> " AS " + renderAlias ctx alias) |> Option.defaultValue (doc ctx ""))) |> joinDocuments ctx ", ")
            | _ -> invalidOp "RETURNING is not supported by the target provider."

    let private renderSqlServerOutput image (ctx: RenderContext) (items: ReturningItem list) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        if List.isEmpty items then doc ctx ""
        else
            let renderItem = function
                | ReturningColumn(identifier, alias) ->
                    if Identifier.parts identifier |> List.length <> 1 then
                        invalidOp "Validated SQL Server OUTPUT requires target-only single-part columns."
                    image
                    + "."
                    + renderIdentifier ctx identifier
                    + (alias
                       |> Option.map (fun value -> " AS " + renderAlias ctx value)
                       |> Option.defaultValue (doc ctx ""))
                | ReturningWildcard None -> image + ".*"
                | ReturningWildcard(Some _) ->
                    invalidOp "Validated SQL Server OUTPUT wildcard cannot be aliased."
                | ReturningExpression _ ->
                    invalidOp "Validated SQL Server OUTPUT does not admit rich expressions."
            " OUTPUT " + (items |> List.map renderItem |> joinDocuments ctx ", ")

    let private renderTrailingReturning (ctx: RenderContext) items =
        if ctx.Provider = SqlServer then doc ctx "" else renderReturning ctx items

    let private conflictArithmeticText = function
        | ConflictAdd -> "+"
        | ConflictSubtract -> "-"
        | ConflictMultiply -> "*"
        | ConflictDivide -> "/"
        | ConflictModulo -> "%"

    [<Struct>]
    type private ConflictRenderFrame =
        | ConflictNode of conflictValue: ConflictValue
        | ConflictText of emittedText: string

    let private renderConflictValue (ctx: RenderContext) (proposedQualifier: string) (value: ConflictValue) =
        // Explicit preorder emission preserves left-to-right parameter
        // binding for nested conflict arithmetic without consuming a CLR
        // call frame for every ConflictBinary/ConflictNegate.
        let pending = ResizeArray<ConflictRenderFrame>()
        let output = RenderBuffer(ctx, "")
        pending.Add(ConflictNode value)
        while pending.Count > 0 do
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt(last)
            match frame with
            | ConflictText text -> output.Append(text) |> ignore
            | ConflictNode node ->
                match node with
                | ConflictProposedColumn identifier ->
                    output.Append(proposedQualifier).Append(".").Append(renderIdentifier ctx identifier)
                    |> ignore
                | ConflictTargetColumn identifier ->
                    output.Append(renderIdentifier ctx identifier) |> ignore
                | ConflictLiteral scalar ->
                    output.Append(renderExpr ctx (Expr.Literal scalar)) |> ignore
                | ConflictNegate operand ->
                    output.Append("(-") |> ignore
                    pending.Add(ConflictText ")")
                    pending.Add(ConflictNode operand)
                | ConflictBinary(operator, left, right) ->
                    output.Append("(") |> ignore
                    pending.Add(ConflictText ")")
                    pending.Add(ConflictNode right)
                    pending.Add(ConflictText(" " + conflictArithmeticText operator + " "))
                    pending.Add(ConflictNode left)
        output.ToDocument()

    let private renderConflict (ctx: RenderContext) conflict =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        match conflict with
        | None -> doc ctx ""
        | Some conflict ->
            let targetClause =
                conflict.TargetColumns
                |> Option.map (fun columns ->
                    " (" + (columns |> NonEmpty.toList |> List.map (renderIdentifier ctx) |> joinDocuments ctx ", ") + ")")
                |> Option.defaultValue (doc ctx "")
            match ctx.Provider with
            | PostgreSql | SQLite ->
                match conflict.Action with
                | DoNothing -> " ON CONFLICT" + targetClause + " DO NOTHING"
                | UpdateProposedValues assignments ->
                    if Option.isNone conflict.TargetColumns then
                        invalidOp "ON CONFLICT DO UPDATE reached rendering without an explicit conflict target."
                    let values =
                        assignments
                        |> NonEmpty.toList
                        |> List.map (fun assignment ->
                            renderIdentifier ctx assignment.Target
                            + " = "
                            + renderConflictValue ctx "EXCLUDED" assignment.Value)
                        |> joinDocuments ctx ", "
                    " ON CONFLICT" + targetClause + " DO UPDATE SET " + values
            | _ -> invalidOp "Portable INSERT conflict lowering is not supported by the target provider."

    // Row-major VALUES rendering must not allocate one intermediate SQL
    // string per row and a second aggregate concatenation. All writes check
    // the bound before StringBuilder growth, including conflict/RETURNING.
    let private appendValues (ctx: RenderContext) (output: RenderBuffer) rows =
        rows
        |> NonEmpty.toList
        |> List.iteri (fun rowIndex row ->
            if rowIndex > 0 then output.Append(", ") |> ignore
            output.Append('(') |> ignore
            row
            |> NonEmpty.toList
            |> List.iteri (fun columnIndex value ->
                if columnIndex > 0 then output.Append(", ") |> ignore
                output.Append(renderExpr ctx value) |> ignore)
            output.Append(')') |> ignore)

    let private renderInsertValues (ctx: RenderContext) (prefix: SqlDocument) rows conflict returning =
        let result = RenderBuffer(ctx, prefix)
        result.Append(" VALUES ") |> ignore
        appendValues ctx result rows
        result.Append(renderConflict ctx conflict)
              .Append(renderTrailingReturning ctx returning).ToDocument()

    let private renderInsert (ctx: RenderContext) insert =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let columns = if insert.Columns.IsEmpty then doc ctx "" else " (" + (insert.Columns |> List.map (renderAlias ctx) |> joinDocuments ctx ", ") + ")"
        match ctx.Provider, insert.Conflict with
        | Firebird, Some conflict ->
            let values =
                match insert.Input with
                | Values rows when NonEmpty.length rows = 1 -> rows |> NonEmpty.toList |> List.head |> NonEmpty.toList |> List.map (renderExpr ctx) |> joinDocuments ctx ", "
                | _ -> invalidOp "Firebird UPDATE OR INSERT requires exactly one VALUES row."
            let targets =
                conflict.TargetColumns
                |> Option.defaultWith (fun () -> invalidOp "Firebird UPDATE OR INSERT requires an explicit MATCHING conflict target.")
                |> NonEmpty.toList
                |> List.map (renderIdentifier ctx)
                |> joinDocuments ctx ", "
            "UPDATE OR INSERT INTO " + renderIdentifier ctx insert.Target + columns + " VALUES (" + values + ") MATCHING (" + targets + ")" + renderTrailingReturning ctx insert.Returning
        | MySql, Some conflict ->
            let values =
                match insert.Input with
                | Values rows when NonEmpty.length rows = 1 ->
                    rows
                    |> NonEmpty.toList
                    |> List.head
                    |> NonEmpty.toList
                    |> List.map (renderExpr ctx)
                    |> joinDocuments ctx ", "
                | _ ->
                    invalidOp "Validated MySQL conflict lowering requires exactly one VALUES row."
            let preferredAlias = "__core_proposed"
            let targetName =
                insert.Target
                |> Identifier.parts
                |> List.last
                |> fun part -> part.Value
            let aliasName =
                if StringComparer.OrdinalIgnoreCase.Equals(targetName, preferredAlias) then
                    String.Concat(preferredAlias, "_row")
                else
                    preferredAlias
            let alias =
                renderAlias
                    ctx
                    { Value = aliasName
                      WasQuoted = false
                      PreserveSpelling = false
                      Span = { Start = 0; Length = 0 } }
            let assignments =
                match conflict.Action with
                | DoNothing ->
                    invalidOp "Validated MySQL conflict lowering cannot contain DO NOTHING."
                | UpdateProposedValues assignments ->
                    assignments
                    |> NonEmpty.toList
                    |> List.map (fun assignment ->
                        let proposed =
                            match ConflictValue.trySimpleProposed assignment.Value with
                            | Some identifier -> identifier
                            | None ->
                                invalidOp "Validated MySQL conflict lowering admits only direct proposed-row assignments."
                        renderIdentifier ctx assignment.Target
                        + " = "
                        + alias
                        + "."
                        + renderIdentifier ctx proposed)
                    |> joinDocuments ctx ", "
            "INSERT INTO "
            + renderIdentifier ctx insert.Target
            + columns
            + " VALUES ("
            + values
            + ") AS "
            + alias
            + " ON DUPLICATE KEY UPDATE "
            + assignments
        | Oracle, None ->
            let prefix = "INSERT INTO " + renderIdentifier ctx insert.Target + columns
            match insert.Input with
            | Values rows when NonEmpty.length rows > 1 ->
                let table = renderIdentifier ctx insert.Target
                let result = RenderBuffer(ctx, "INSERT ALL")
                rows |> NonEmpty.toList |> List.iter (fun row ->
                    result.Append(" INTO ").Append(table).Append(columns)
                          .Append(" VALUES (") |> ignore
                    row |> NonEmpty.toList |> List.iteri (fun index value ->
                        if index > 0 then result.Append(", ") |> ignore
                        result.Append(renderExpr ctx value) |> ignore)
                    result.Append(')') |> ignore)
                result.Append(" SELECT 1 FROM DUAL")
                      .Append(renderTrailingReturning ctx insert.Returning).ToDocument()
            | QuerySource query when not query.Head.Ctes.IsEmpty ->
                let withClause = renderCtes ctx query.Head.Ctes
                let source = renderQuery ctx { query with Head = { query.Head with Ctes = [] } }
                prefix + " " + withClause + source + renderTrailingReturning ctx insert.Returning
            | QuerySource query -> prefix + " " + renderQuery ctx query + renderTrailingReturning ctx insert.Returning
            | Values rows ->
                renderInsertValues ctx prefix rows None insert.Returning
            | DefaultValues -> prefix + " DEFAULT VALUES" + renderTrailingReturning ctx insert.Returning
        | Firebird, None ->
            let prefix = "INSERT INTO " + renderIdentifier ctx insert.Target + columns
            match insert.Input with
            | Values rows when NonEmpty.length rows > 1 ->
                let result = RenderBuffer(ctx, prefix + " ")
                rows |> NonEmpty.toList |> List.iteri (fun rowIndex row ->
                    if rowIndex > 0 then result.Append(" UNION ALL ") |> ignore
                    result.Append("SELECT ") |> ignore
                    row |> NonEmpty.toList |> List.iteri (fun index value ->
                        if index > 0 then result.Append(", ") |> ignore
                        result.Append(renderExpr ctx value) |> ignore)
                    result.Append(" FROM RDB$DATABASE") |> ignore)
                result.Append(renderTrailingReturning ctx insert.Returning).ToDocument()
            | QuerySource query when not query.Head.Ctes.IsEmpty ->
                let withClause = renderCtes ctx query.Head.Ctes
                let source = renderQuery ctx { query with Head = { query.Head with Ctes = [] } }
                prefix + " " + withClause + source + renderTrailingReturning ctx insert.Returning
            | QuerySource query -> prefix + " " + renderQuery ctx query + renderTrailingReturning ctx insert.Returning
            | Values rows ->
                renderInsertValues ctx prefix rows None insert.Returning
            | DefaultValues -> prefix + " DEFAULT VALUES" + renderTrailingReturning ctx insert.Returning
        | _ ->
            let prefix =
                "INSERT INTO "
                + renderIdentifier ctx insert.Target
                + columns
                + (if ctx.Provider = SqlServer then
                       renderSqlServerOutput "INSERTED" ctx insert.Returning
                   else
                       doc ctx "")
            match insert.Input with
            | QuerySource query when not query.Head.Ctes.IsEmpty ->
                let withClause = renderCtes ctx query.Head.Ctes
                let source = renderQuery ctx { query with Head = { query.Head with Ctes = [] } }
                match ctx.Provider with
                | PostgreSql | SqlServer | SQLite ->
                    withClause + prefix + " " + source
                    + renderConflict ctx insert.Conflict + renderTrailingReturning ctx insert.Returning
                | MySql ->
                    prefix + " " + withClause + source
                    + renderConflict ctx insert.Conflict + renderTrailingReturning ctx insert.Returning
                | Oracle | Firebird ->
                    invalidOp "Provider-specific INSERT ... SELECT path was not selected."
            | QuerySource query ->
                prefix + " " + renderQuery ctx query
                + renderConflict ctx insert.Conflict + renderTrailingReturning ctx insert.Returning
            | Values rows ->
                renderInsertValues ctx prefix rows insert.Conflict insert.Returning
            | DefaultValues ->
                prefix + " DEFAULT VALUES"
                + renderConflict ctx insert.Conflict + renderTrailingReturning ctx insert.Returning

    let private renderUpdate (ctx: RenderContext) (update: Update) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let targetAlias =
            match update.TargetAlias with
            | None -> doc ctx ""
            | Some alias when ctx.Provider = PostgreSql || ctx.Provider = Firebird || ctx.Provider = SQLite ->
                " AS " + renderAlias ctx alias
            | Some _ -> invalidOp "DML target aliases are not supported by the target provider."

        // Emit each assignment after checking the output work budget,
        // instead of constructing both a list of rendered assignments and
        // a second joined SET clause. Render parameter order is unchanged.
        let sql = RenderBuffer(ctx, renderCtes ctx update.Ctes + "UPDATE ")
        sql.Append(renderIdentifier ctx update.Target)
           .Append(targetAlias)
           .Append(" SET ") |> ignore
        update.Assignments
        |> List.iteri (fun index assignment ->
            if index > 0 then sql.Append(", ") |> ignore
            sql.Append(renderIdentifier ctx assignment.Target)
               .Append(" = ")
               .Append(renderExpr ctx assignment.Value) |> ignore)
        if ctx.Provider = SqlServer then
            sql.Append(renderSqlServerOutput "INSERTED" ctx update.Returning) |> ignore
        if not update.From.IsEmpty then
            if ctx.Provider <> PostgreSql
               && ctx.Provider <> SqlServer
               && ctx.Provider <> SQLite
               && ctx.Provider <> Oracle then
                invalidOp "UPDATE ... FROM is not supported by the target provider."
            sql.Append(" FROM ") |> ignore
            update.From
            |> List.iteri (fun index source ->
                if index > 0 then sql.Append(", ") |> ignore
                sql.Append(renderSource ctx source) |> ignore)
        update.Where
        |> Option.iter (fun predicate ->
            sql.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
        sql.Append(renderTrailingReturning ctx update.Returning).ToDocument()

    let private renderDelete (ctx: RenderContext) (delete: Delete) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let invalidOp message = invalidDocument ctx message
        let targetAlias =
            match delete.TargetAlias with
            | None -> doc ctx ""
            | Some alias when ctx.Provider = PostgreSql || ctx.Provider = Firebird || ctx.Provider = SQLite ->
                " AS " + renderAlias ctx alias
            | Some _ -> invalidOp "DML target aliases are not supported by the target provider."
        let renderedTarget = renderIdentifier ctx delete.Target
        let sql = RenderBuffer(ctx,
            renderCtes ctx delete.Ctes
            + "DELETE FROM "
            + renderedTarget
            + targetAlias
            + (if ctx.Provider = SqlServer then
                   renderSqlServerOutput "DELETED" ctx delete.Returning
               else
                   doc ctx ""))
        if not delete.Using.IsEmpty then
            match ctx.Provider with
            | PostgreSql ->
                sql.Append(" USING ") |> ignore
            | SqlServer ->
                if delete.TargetAlias.IsSome then
                    invalidOp "SQL Server joined DELETE target aliases require FROM-scope alias declaration and are not represented by the current Core DML target-alias shape."
                sql.Append(" FROM ").Append(renderedTarget).Append(", ") |> ignore
            | Oracle ->
                if delete.TargetAlias.IsSome then
                    invalidOp "Oracle direct-join DELETE target aliases are not represented by the current Core target-alias lowering."
                sql.Append(" FROM ") |> ignore
            | _ ->
                invalidOp "Joined DELETE is not supported by the target provider."
            delete.Using
            |> List.iteri (fun index source ->
                if index > 0 then sql.Append(", ") |> ignore
                sql.Append(renderSource ctx source) |> ignore)
        delete.Where
        |> Option.iter (fun predicate ->
            sql.Append(" WHERE ").Append(renderPredicate ctx predicate) |> ignore)
        sql.Append(renderTrailingReturning ctx delete.Returning).ToDocument()

    let private renderMerge (ctx: RenderContext) (merge: Merge) =
        if ctx.Provider <> SqlServer then
            invalidOp "Validated canonical MERGE reached a non-SQL Server renderer."
        // Source values must bind before ON, matched UPDATE and unmatched
        // INSERT expressions. One bounded buffer preserves that ordering
        // without large joined intermediate assignment/value strings.
        let sql = RenderBuffer(ctx, "MERGE INTO ")
        // SQL Server native MERGE requires a serializable target key-range
        // fence, including the not-yet-existing key for WHEN NOT MATCHED.
        // The owning transaction, live key proof and approval remain outside
        // SqlCore; this hint does not independently authorize execution.
        sql.Append(renderIdentifier ctx merge.Target)
           .Append(" WITH (HOLDLOCK) AS ")
           .Append(renderAlias ctx merge.TargetAlias)
           .Append(" USING (VALUES (") |> ignore
        merge.Source.SourceValues
        |> NonEmpty.toList
        |> List.iteri (fun index value ->
            if index > 0 then sql.Append(", ") |> ignore
            sql.Append(renderExpr ctx value) |> ignore)
        sql.Append(")) AS ")
           .Append(renderAlias ctx merge.Source.Alias)
           .Append(" (") |> ignore
        merge.Source.SourceColumns
        |> NonEmpty.toList
        |> List.iteri (fun index column ->
            if index > 0 then sql.Append(", ") |> ignore
            sql.Append(renderAlias ctx column) |> ignore)
        sql.Append(") ON ").Append(renderPredicate ctx merge.MatchPredicate) |> ignore

        merge.Matched
        |> Option.iter (function
            | MergeDelete ->
                sql.Append(" WHEN MATCHED THEN DELETE") |> ignore
            | MergeUpdate assignments ->
                sql.Append(" WHEN MATCHED THEN UPDATE SET ") |> ignore
                assignments
                |> NonEmpty.toList
                |> List.iteri (fun index assignment ->
                    if index > 0 then sql.Append(", ") |> ignore
                    sql.Append(renderIdentifier ctx assignment.Target)
                       .Append(" = ")
                       .Append(renderExpr ctx assignment.Value) |> ignore))

        merge.NotMatched
        |> Option.iter (fun mergeInsert ->
            sql.Append(" WHEN NOT MATCHED THEN INSERT (") |> ignore
            mergeInsert.InsertColumns
            |> NonEmpty.toList
            |> List.iteri (fun index column ->
                if index > 0 then sql.Append(", ") |> ignore
                sql.Append(renderIdentifier ctx column) |> ignore)
            sql.Append(") VALUES (") |> ignore
            mergeInsert.InsertValues
            |> NonEmpty.toList
            |> List.iteri (fun index value ->
                if index > 0 then sql.Append(", ") |> ignore
                sql.Append(renderExpr ctx value) |> ignore)
            sql.Append(')') |> ignore)

        sql.Append(';').ToDocument()

    let private providerForRuntime = function
        | TargetRuntime.PostgreSqlRuntime -> Provider.PostgreSql
        | TargetRuntime.MySqlRuntime -> Provider.MySql
        | TargetRuntime.SqlServerRuntime _ -> Provider.SqlServer
        | TargetRuntime.SQLiteRuntime -> Provider.SQLite
        | TargetRuntime.OracleRuntime _ -> Provider.Oracle
        | TargetRuntime.FirebirdRuntime -> Provider.Firebird

    let render (executable: RewritePolicy.ExecutableSql) : RenderedCommand =
        let targetRuntime = RewritePolicy.Executable.targetRuntime executable
        let document = RewritePolicy.Executable.value executable
        let ctx = RenderContext(providerForRuntime targetRuntime, targetRuntime, document.Span)
        let sql, returnsRows =
            match document.Statement with
            | Statement.QueryStatement query -> renderQuery ctx query, false
            | Statement.InsertStatement insert -> renderInsert ctx insert, not insert.Returning.IsEmpty
            | Statement.UpdateStatement update -> renderUpdate ctx update, not update.Returning.IsEmpty
            | Statement.DeleteStatement delete -> renderDelete ctx delete, not delete.Returning.IsEmpty
            | Statement.MergeStatement merge -> renderMerge ctx merge, false
        // Fail closed before exposing a generated command to the executor.
        // This guards the delivered artifact size; individual specialized
        // emitters still need streaming checks to cap transient allocations.
        if sql.Length > MaxRenderedSqlLength then
            let detail =
                "Rendered SQL exceeds the maximum "
                + string MaxRenderedSqlLength
                + " UTF-16 code units."
            let location =
                if document.Span.Start >= 0 && document.Span.Length >= 0 then
                    SqlDiagnosticSpan(document.Span.Start, document.Span.Length)
                else
                    Unchecked.defaultof<SqlDiagnosticSpan>
            raise (
                SqlCompilationException(
                    detail,
                    SqlDiagnostic(
                        "SQL_COMPILER_RENDERED_OUTPUT_LIMIT",
                        SqlDiagnosticStage.RenderingInvariant,
                        SqlDiagnosticCategory.Resource,
                        detail,
                        location)))
        { Sql = emitDocument ctx sql; Parameters = ctx.Parameters; ReturnsRows = returnsRows }
