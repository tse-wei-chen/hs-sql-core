namespace HsSqlCore.Compiler

open System
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.SqlParsing
open HsSqlCore.Compiler.Core.Pipeline
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Rewrite

module private MutationInspection =
    open HsSqlCore.Compiler.SqlSyntax
    open System.Collections.Immutable

    let private matches kind count predicate =
        let pairs = ImmutableArray.CreateBuilder<SqlColumnEquality>()
        let column expr =
            match Expr.unspan expr with
            | Column name ->
                match Identifier.parts name with
                | [owner; field] -> Some(owner.Value, field.Value)
                | _ -> None
            | _ -> None
        let pending = System.Collections.Generic.Stack<Expr>()
        predicate |> Option.iter pending.Push
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            match Expr.unspan (pending.Pop()) with
            | Binary(BinaryOperator.And, left, right) ->
                pending.Push right
                pending.Push left
            | Binary(BinaryOperator.Equal, left, right) ->
                match column left, column right with
                | Some(a,b), Some(c,d) -> pairs.Add(SqlColumnEquality(a,b,c,d))
                | _ -> ()
            | _ -> ()
        SqlMutationFacts(kind, SqlInsertSourceKind.NotInsert, false, count, pairs.ToImmutable())

    let facts parsed =
        match (Typestate.Parsed.value parsed).Statement with
        | HsSqlCore.Compiler.SqlSyntax.Statement.InsertStatement insert ->
            let source =
                match insert.Input with
                | HsSqlCore.Compiler.SqlSyntax.InsertInput.Values _ -> SqlInsertSourceKind.Values
                | HsSqlCore.Compiler.SqlSyntax.InsertInput.QuerySource _ -> SqlInsertSourceKind.Query
                | HsSqlCore.Compiler.SqlSyntax.InsertInput.DefaultValues -> SqlInsertSourceKind.DefaultValues
            SqlMutationFacts(SqlStatementKind.Insert, source, insert.Conflict.IsSome, 0, ImmutableArray.Empty)
        | HsSqlCore.Compiler.SqlSyntax.Statement.UpdateStatement update ->
            matches SqlStatementKind.Update update.From.Length update.Where
        | HsSqlCore.Compiler.SqlSyntax.Statement.DeleteStatement delete ->
            matches SqlStatementKind.Delete delete.Using.Length delete.Where
        | HsSqlCore.Compiler.SqlSyntax.Statement.MergeStatement merge ->
            matches SqlStatementKind.Merge 1 (Some merge.MatchPredicate)
        | HsSqlCore.Compiler.SqlSyntax.Statement.QueryStatement _ ->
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

        DocumentCompilation.determinismFacts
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

        DocumentCompilation.determinismFacts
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
    /// <param name="parsed">The parsed statement. The source dialect and profile are captured during parsing.</param>
    /// <returns>The bound query inspection facts.</returns>
    static member GetQueryFacts(parsed: SqlDocument) =
        ArgumentNullException.ThrowIfNull(parsed)

        RewriteResourceBudget.withCompilation (fun () ->
            let bound =
                RewriteResourceBudget.withStage "Binding" SqlDiagnosticStage.Binding (fun () ->
                    parsed.Parsed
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

    /// <summary>Inspect the parsed document's DML input form without authorizing execution.</summary>
    /// <param name="parsed">The parsed statement; its raw source is revalidated when required.</param>
    /// <returns>Immutable structural DML routing facts, not an execution proof.</returns>
    static member GetMutationFacts(parsed: SqlDocument) =
        ArgumentNullException.ThrowIfNull(parsed)

        RewriteResourceBudget.withCompilation (fun () ->
            MutationInspection.facts parsed.Parsed)
