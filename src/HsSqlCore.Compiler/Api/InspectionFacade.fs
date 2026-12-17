namespace HsSqlAgent.SqlCore

open System
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Core.Pipeline
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.Rewrite

module private MutationInspection =
    let facts parsed =
        match (Typestate.Parsed.value parsed).Statement with
        | CoreModel.Statement.InsertStatement insert ->
            let source =
                match insert.Input with
                | CoreModel.InsertInput.Values _ -> SqlInsertSourceKind.Values
                | CoreModel.InsertInput.QuerySource _ -> SqlInsertSourceKind.Query
                | CoreModel.InsertInput.DefaultValues -> SqlInsertSourceKind.DefaultValues
            SqlMutationFacts(SqlStatementKind.Insert, source, insert.Conflict.IsSome)
        | CoreModel.Statement.UpdateStatement _ ->
            SqlMutationFacts(SqlStatementKind.Update, SqlInsertSourceKind.NotInsert, false)
        | CoreModel.Statement.DeleteStatement _ ->
            SqlMutationFacts(SqlStatementKind.Delete, SqlInsertSourceKind.NotInsert, false)
        | CoreModel.Statement.MergeStatement _ ->
            SqlMutationFacts(SqlStatementKind.Merge, SqlInsertSourceKind.NotInsert, false)
        | CoreModel.Statement.QueryStatement _ ->
            invalidArg "statement" "Mutation inspection requires a DML statement."

[<AbstractClass; Sealed>]
type SqlCoreInspection private () =
    /// <summary>Find query inspection facts attached to an exception or its inner exception chain.</summary>
    /// <param name="error">The exception whose chain is inspected.</param>
    /// <returns>The attached query facts, or null if no facts are present.</returns>
    static member TryGetQueryFactsFromException(error: Exception) =
        ArgumentNullException.ThrowIfNull(error)

        let rec find (current: Exception | null) =
            match current with
            | null -> null
            | value ->
                match RewriteInspection.tryFromException value with
                | Some facts -> facts
                | None -> find value.InnerException

        find error

    /// <summary>Inspect parsed and canonical AST fingerprints and normalization idempotence.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <returns>The structural fingerprints and normalization determinism facts.</returns>
    static member GetDeterminismFacts(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType) =

        CompilerFacadeAdapter.determinismFacts
            sql
            sourceDialect
            targetProvider
            null
            null

    /// <summary>Inspect parsed and canonical AST fingerprints and normalization idempotence.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider.</param>
    /// <returns>The structural fingerprints and normalization determinism facts.</returns>
    static member GetDeterminismFacts(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile,
        targetProfile: SqlProviderCapabilityProfile) =

        CompilerFacadeAdapter.determinismFacts
            sql
            sourceDialect
            targetProvider
            sourceProfile
            targetProfile

    /// <summary>Inspect bound query shape and referenced sources without authorizing or rendering SQL.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <returns>The bound query inspection facts.</returns>
    static member GetQueryFacts(sql: string, sourceDialect: SqlAgentToolType) =
        ArgumentNullException.ThrowIfNull(sql)

        RewriteResourceBudget.withCompilation (fun () ->
            let parsed =
                RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                    SourceFrontend.parseSourceValidated sql sourceDialect null)
            let bound =
                RewriteResourceBudget.withStage "Binding" SqlDiagnosticStage.Binding (fun () ->
                    RewriteBinder.bind sourceDialect parsed)
            RewriteResourceBudget.withStage "Inspection" SqlDiagnosticStage.Binding (fun () ->
                RewriteInspection.inspectBound bound))

    /// <summary>Inspect bound query shape and referenced sources without authorizing or rendering SQL.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <returns>The bound query inspection facts.</returns>
    static member GetQueryFacts(parsed: ParsedStatement) =
        ArgumentNullException.ThrowIfNull(parsed)

        RewriteResourceBudget.withCompilation (fun () ->
            if parsed.EnforceSourceDialectSyntax then
                match parsed.RawSql with
                | null -> ()
                | rawSql when String.IsNullOrWhiteSpace(rawSql) -> ()
                | rawSql ->
                    RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                        SourceFrontend.parseSourceValidated
                            rawSql parsed.SourceDialect parsed.SourceProfile)
                    |> ignore

            let bound =
                RewriteResourceBudget.withStage "Binding" SqlDiagnosticStage.Binding (fun () ->
                    ClrAstImport.toParsed parsed.Statement
                    |> RewriteBinder.bind parsed.SourceDialect)
            RewriteResourceBudget.withStage "Inspection" SqlDiagnosticStage.Binding (fun () ->
                RewriteInspection.inspectBound bound))


    /// <summary>Inspect DML input form without binding, compiling, authorizing or proving a runtime effect.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, or null for the default source profile.</param>
    /// <returns>Immutable structural DML routing facts, not an execution proof.</returns>
    static member GetMutationFacts(sql: string, sourceDialect: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) =
        ArgumentNullException.ThrowIfNull(sql)

        RewriteResourceBudget.withCompilation (fun () ->
            let parsed =
                RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                    SourceFrontend.parseSourceValidated sql sourceDialect sourceProfile)
            MutationInspection.facts parsed)

    /// <summary>Inspect the authoritative compatibility AST's DML input form without authorizing execution.</summary>
    /// <param name="parsed">The compatibility parsed statement; its raw source is revalidated when required.</param>
    /// <returns>Immutable structural DML routing facts, not an execution proof.</returns>
    static member GetMutationFacts(parsed: ParsedStatement) =
        ArgumentNullException.ThrowIfNull(parsed)

        RewriteResourceBudget.withCompilation (fun () ->
            if parsed.EnforceSourceDialectSyntax then
                match parsed.RawSql with
                | null -> ()
                | rawSql when String.IsNullOrWhiteSpace(rawSql) -> ()
                | rawSql ->
                    RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                        SourceFrontend.parseSourceValidated rawSql parsed.SourceDialect parsed.SourceProfile)
                    |> ignore
            RewriteResourceBudget.withStage "LegacyConversion" SqlDiagnosticStage.Binding (fun () ->
                ClrAstImport.toParsed parsed.Statement)
            |> MutationInspection.facts)
