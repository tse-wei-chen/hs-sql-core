
namespace HsSqlCore.Compiler.SqlParsing

open System
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Rewrite
open HsSqlCore.Compiler.SqlSyntax

module private DocumentQueries =
    let metadataPart name =
        if String.IsNullOrWhiteSpace(name) || name.Contains(char 0) then
            invalidArg (nameof name) "A metadata identifier must be nonempty and contain no NUL."
        { Value = name; WasQuoted = true; PreserveSpelling = true; Span = Span.unknown }

    let select ctes target alias sources predicate projections limit =
        let head =
            { Ctes = ctes
              DistinctMode = if List.isEmpty sources then AllRows else DistinctRows
              ProjectionItems = NonEmpty.ofList "projections" projections
              From = Some(NamedTable(target, alias))
              Joins = List.map CrossJoin sources
              Where = predicate
              GroupBy = []
              Having = None
              OracleClause = None
              Span = Span.unknown }
        { Head = head; SetOperations = []; OrderBy = []
          Limit = Option.map NonNegativeRowCount.create limit
          Offset = None; FetchPercent = None; FetchWithTies = false; Span = Span.unknown }

/// A parsed document owns its dialect, profile and immutable native statement.
/// Reuse it for inspection and compilation without converting or reparsing SQL.
[<Sealed>]
type SqlDocument internal (parsed: Typestate.ParsedSql, dialect: SqlAgentToolType,
                           profile: SqlProviderCapabilityProfile | null, sql: string | null) =
    member internal _.Parsed = parsed
    member _.SourceDialect = dialect
    member _.SourceProfile = profile
    member _.SourceText = sql
    member _.Syntax = (Typestate.Parsed.value parsed).Statement
    member _.Span = (Typestate.Parsed.value parsed).Span
    member _.Kind = SqlDocument.Classify parsed

    /// Bind the write target to exact database metadata. The derived document has no source text.
    member _.WithMutationTarget([<ParamArray>] parts: string array) =
        ArgumentNullException.ThrowIfNull(parts)
        let target =
            parts
            |> Array.map DocumentQueries.metadataPart
            |> Array.toList
            |> Identifier.create
        let document = Typestate.Parsed.value parsed
        let statement =
            match document.Statement with
            | InsertStatement i -> InsertStatement { i with Target = target }
            | UpdateStatement u -> UpdateStatement { u with Target = target }
            | DeleteStatement d -> DeleteStatement { d with Target = target }
            | MergeStatement m -> MergeStatement { m with Target = target }
            | QueryStatement _ -> invalidOp "A query has no mutation target."
        SqlDocument(Typestate.Parsed.create { document with Statement = statement }, dialect, profile, null)

    member private _.FromQuery(query: Query) =
        let document = { Statement = QueryStatement query; Span = Span.unknown }
        SqlDocument(Typestate.Parsed.create document, dialect, profile, null)

    /// Select target identities using the mutation's scope and predicate.
    member this.SelectMutationRows(columns: string array, limit: Nullable<int>) =
        ArgumentNullException.ThrowIfNull(columns)
        let ctes, target, alias, sources, predicate =
            match this.Syntax with
            | UpdateStatement u -> u.Ctes, u.Target, u.TargetAlias, u.From, u.Where
            | DeleteStatement d -> d.Ctes, d.Target, d.TargetAlias, d.Using, d.Where
            | _ -> invalidOp "Row selection requires UPDATE or DELETE."
        let qualifier = defaultArg alias (List.last target.Parts)
        let items =
            match Array.toList columns with
            | [] when not (List.isEmpty sources) ->
                invalidArg (nameof columns) "Joined mutations require target identity columns."
            | [] -> [ { Expression = Literal(Integer 1L); Alias = Some(DocumentQueries.metadataPart "__match") } ]
            | names ->
                names |> List.map (fun name ->
                    let id = Identifier.create [qualifier; DocumentQueries.metadataPart name]
                    { Expression = Column id; Alias = None })
        DocumentQueries.select ctes target alias sources predicate items (Option.ofNullable limit)
        |> this.FromQuery

    /// Project existing values for a physical key before an INSERT or MERGE.
    member this.SelectByIntegerKey(columns: string array, key: string, value: int64, limit: int) =
        ArgumentNullException.ThrowIfNull(columns)
        let target =
            match this.Syntax with
            | InsertStatement i -> i.Target
            | MergeStatement m -> m.Target
            | _ -> invalidOp "Key selection requires INSERT or MERGE."
        let column name = Column(Identifier.create [DocumentQueries.metadataPart name])
        let items = columns |> Array.toList |> List.map (fun name -> { Expression = column name; Alias = None })
        let predicate = Binary(Equal, column key, Literal(Integer value))
        DocumentQueries.select [] target None [] (Some predicate) items (Some limit)
        |> this.FromQuery

    /// Preserve the full source query, changing only its output aliases.
    member this.SelectInsertSource(columns: string array) =
        ArgumentNullException.ThrowIfNull(columns)
        match this.Syntax with
        | InsertStatement { Input = QuerySource query } ->
            let items =
                List.map2 (fun (item: SelectItem) name ->
                    { item with Alias = Some(DocumentQueries.metadataPart name) })
                    query.Head.Projection (Array.toList columns)
            this.FromQuery { query with Head = { query.Head with ProjectionItems = NonEmpty.ofList "columns" items } }
        | _ -> invalidOp "Source selection requires INSERT SELECT."

    static member internal Classify(parsed: Typestate.ParsedSql) =
        match (Typestate.Parsed.value parsed).Statement with
        | SqlSyntax.Statement.QueryStatement _ -> SqlStatementKind.Query
        | SqlSyntax.Statement.InsertStatement _ -> SqlStatementKind.Insert
        | SqlSyntax.Statement.UpdateStatement _ -> SqlStatementKind.Update
        | SqlSyntax.Statement.DeleteStatement _ -> SqlStatementKind.Delete
        | SqlSyntax.Statement.MergeStatement _ -> SqlStatementKind.Merge

    static member internal ValidateSourceProfile(
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) =
        match sourceProfile with
        | null -> ()
        | profile ->
            match SqlProviderCapabilityProfileRules.ValidationIssue(profile, sourceDialect) with
            | SqlProviderCapabilityProfileValidationIssue.None -> ()
            | SqlProviderCapabilityProfileValidationIssue.ProviderMismatch ->
                raise (ArgumentException(
                    "Source capability profile declares provider "
                    + string profile.Provider
                    + ", but parser source dialect is "
                    + string sourceDialect
                    + ".",
                    "sourceProfile"))
            | SqlProviderCapabilityProfileValidationIssue.NegativeCompatibilityLevel ->
                raise (ArgumentOutOfRangeException(
                    "sourceProfile",
                    profile.CompatibilityLevel,
                    "Provider compatibility level must be non-negative."))
            | value ->
                raise (InvalidOperationException(
                    "Unsupported source capability profile validation issue '" + string value + "'."))

    static member private Parse(
        sql: string,
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null,
        expectQuery: bool) =
        ArgumentNullException.ThrowIfNull(sql)
        SqlDocument.ValidateSourceProfile(sourceDialect, sourceProfile)
        try
            RewriteResourceBudget.withCompilation (fun () ->
                let parsed =
                    RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                        SourceFrontend.parseSourceValidated
                            sql sourceDialect sourceProfile)
                let kind = SqlDocument.Classify parsed
                if expectQuery && kind <> SqlStatementKind.Query then
                    raise (SqlParseException("ParseQuery requires a SELECT statement."))
                if not expectQuery && kind = SqlStatementKind.Query then
                    raise (SqlParseException("ParseDml requires an INSERT, UPDATE, or DELETE statement."))
                SqlDocument(parsed, sourceDialect, sourceProfile, sql))
        with
        | :? SqlParseException -> reraise()
        | :? ArgumentException as ex when String.Equals(ex.ParamName, "sql", StringComparison.Ordinal) ->
            raise (SqlParseException(ex.Message, ex))

    static member ParseQuery(
        sql: string,
        sourceDialect: SqlAgentToolType) =
        SqlDocument.Parse(sql, sourceDialect, null, true)

    static member ParseQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) =
        SqlDocument.Parse(sql, sourceDialect, sourceProfile, true)

    static member ParseDml(
        sql: string,
        sourceDialect: SqlAgentToolType) =
        SqlDocument.Parse(sql, sourceDialect, null, false)

    static member ParseDml(
        sql: string,
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) =
        SqlDocument.Parse(sql, sourceDialect, sourceProfile, false)
