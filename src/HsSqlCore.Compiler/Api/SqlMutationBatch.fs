namespace HsSqlCore.Compiler.SqlParsing

open System
open System.Collections.Generic
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Rewrite
open HsSqlCore.Compiler.Rewrite.RewriteLexer

/// CLR-friendly non-empty ordered DML batch. Statements are parsed independently by the existing
/// closed F# parser; the batch boundary is only responsible for lexer-aware statement separation.
[<Sealed>]
type SqlMutationBatch private (statements: SqlDocument array) =
    member _.Statements : IReadOnlyList<SqlDocument> = Array.AsReadOnly(statements)
    member _.Count = statements.Length
    static member internal Create(statements: SqlDocument array) = SqlMutationBatch(statements)

/// Parses one or more semicolon-separated DML statements without ever splitting raw SQL text on
/// semicolons. The existing provider-aware lexer identifies only top-level statement terminators,
/// so semicolons inside literals, quoted identifiers and comments remain part of the statement.



    static member Parse(sql: string, sourceDialect: SqlAgentToolType) =
        SqlMutationBatch.Parse(sql, sourceDialect, null)

    static member Parse(
        sql: string,
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) =
        ArgumentNullException.ThrowIfNull(sql)
        if String.IsNullOrWhiteSpace(sql) then
            raise (SqlParseException("DML SQL text cannot be empty."))

        SqlDocument.ValidateSourceProfile(sourceDialect, sourceProfile)
        RewriteResourceBudget.withCompilation (fun () ->
            let lexical = RewriteCompilerDialect.sourceLexicalSemantics sourceDialect sourceProfile
            let tokens =
                RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                    RewriteLexer.tokenizeWith lexical sql)
            let statements = ResizeArray<SqlDocument>()
            let mutable segmentStart = 0
            let mutable segmentTokenCount = 0

            let addSegment finish =
                let raw = sql.Substring(segmentStart, finish - segmentStart)
                if String.IsNullOrWhiteSpace(raw) then
                    raise (SqlParseException("DML batch contains an empty statement."))
                // Nested text-parser calls must reuse the enclosing compilation
                // session so each statement consumes the same aggregate quota.
                let parsed = SqlDocument.ParseDml(raw.Trim(), sourceDialect, sourceProfile)
                statements.Add(parsed)

            RewriteResourceBudget.withStage "BatchSplit" SqlDiagnosticStage.Parse (fun () ->
                for token in tokens do
                    RewriteResourceBudget.checkpoint ()
                    match token.Kind with
                    | Symbol ';' ->
                        if segmentTokenCount = 0 then
                            raise (SqlParseException("DML batch contains an empty statement."))
                        addSegment token.Start
                        segmentStart <- token.Start + token.Length
                        segmentTokenCount <- 0
                    | End ->
                        if segmentTokenCount > 0 then
                            addSegment token.Start
                    | _ ->
                        segmentTokenCount <- segmentTokenCount + 1

                if statements.Count = 0 then
                    raise (SqlParseException("DML batch must contain at least one INSERT, UPDATE, or DELETE statement."))

                SqlMutationBatch.Create(statements.ToArray())))
