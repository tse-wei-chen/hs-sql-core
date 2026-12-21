namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Script
open HsSqlCore.Compiler.SqlParsing
open HsSqlCore.Compiler.Rewrite.RewriteLexer
open HsSqlCore.Compiler.Rewrite.CoreModel
open HsSqlCore.Compiler.Rewrite.Typestate

/// Script-only parsing layer. Never produces executable plans or authorization proofs.
/// The existing parser remains the single owner of recognized Query/Mutation grammar.
module internal RewriteScriptParser =

    /// Opaque procedural bodies have dialect-specific internal semicolons.
    /// Until there is a dedicated procedural parser, never split their bodies
    /// into apparent (and falsely validated) standalone SELECT/DML statements.
    let private requiresOpaqueRemainder (tokens: Token[]) start dialect =
        match RewriteStatementDispatch.candidate tokens start dialect with
        | RewriteStatementDispatch.Recognized RewriteStatementDispatch.Procedural ->
            let first = RewriteStatementDispatch.word tokens start
            // A parameter default or routine SET option may contain a
            // string without quoting the body. Only a top-level AS literal
            // establishes a quoted body; BEGIN ATOMIC stays opaque.
            let quotedDefinition =
                if dialect <> SqlAgentToolType.Postgres || first <> "CREATE" then false
                else
                    let mutable index = start
                    let mutable depth = 0
                    let mutable quoted = false
                    let mutable scanning = true
                    while scanning && index < tokens.Length do
                        RewriteResourceBudget.checkpoint ()
                        RewriteResourceBudget.charge 1L
                        match tokens.[index].Kind with
                        | End | Symbol ';' -> scanning <- false
                        | Symbol '(' -> depth <- depth + 1
                        | Symbol ')' -> depth <- max 0 (depth - 1)
                        | _ when depth = 0 ->
                            match RewriteStatementDispatch.word tokens index with
                            | "BEGIN" ->
                                quoted <- false
                                scanning <- false
                            | "AS" when index + 1 < tokens.Length ->
                                match tokens.[index + 1].Kind with
                                | StringLiteral _ -> quoted <- true
                                | _ -> ()
                            | _ -> ()
                        | _ -> ()
                        index <- index + 1
                    quoted
            // DO accepts a single quoted body and an optional LANGUAGE name
            // before or after it. Only a complete lexical shape proves a
            // statement boundary; the body and its effects remain opaque.
            let quotedDo =
                if dialect <> SqlAgentToolType.Postgres || first <> "DO" then false
                else
                    let at offset =
                        let index = start + offset
                        if index < tokens.Length then Some tokens.[index].Kind else None
                    let body offset =
                        match at offset with
                        | Some(StringLiteral _) -> true
                        | _ -> false
                    let language offset =
                        RewriteStatementDispatch.word tokens (start + offset) = "LANGUAGE"
                        && (match at (offset + 1) with
                            | Some(RewriteLexer.Identifier _) | Some(RewriteLexer.Keyword _) -> true
                            | _ -> false)
                    let terminator offset =
                        match at offset with
                        | Some(Symbol ';') | Some End -> true
                        | _ -> false
                    (body 1 && terminator 2)
                    || (body 1 && language 2 && terminator 4)
                    || (language 1 && body 3 && terminator 4)
            (((first = "CREATE" || first = "RECREATE") && not quotedDefinition)
             || first = "ALTER"
             || (first = "DO" && not quotedDo) || first = "DECLARE" || first = "BEGIN"
             || (dialect = SqlAgentToolType.Firebird
                 && first = "EXECUTE" && RewriteStatementDispatch.word tokens (start + 1) = "BLOCK"))
        | _ -> false

    /// GO is SQL Server's client-side batch separator only when its physical
    /// line contains trivia on both sides. CR and LF terminate physical lines,
    /// matching RewriteLexer, and naturally covering CRLF scripts.
    let private goLineTriviaOnly (sql: string) fromInclusive toExclusive =
        let mutable cursor = fromInclusive
        let mutable valid = true
        while valid && cursor < toExclusive do
            if Char.IsWhiteSpace(sql.[cursor]) then
                cursor <- cursor + 1
            elif cursor + 1 < toExclusive
                 && sql.[cursor] = '-'
                 && sql.[cursor + 1] = '-' then
                cursor <- toExclusive
            elif cursor + 1 < toExclusive
                 && sql.[cursor] = '/'
                 && sql.[cursor + 1] = '*' then
                // Only comments closed before this physical line ends count.
                let closeAt =
                    sql.IndexOf("*/", cursor + 2,
                                toExclusive - (cursor + 2),
                                StringComparison.Ordinal)
                if closeAt < 0 then valid <- false
                else cursor <- closeAt + 2
            else
                valid <- false
        valid

    let private isSqlServerGoLine (sql: string) (token: Token) lineStart lineEnd =
        goLineTriviaOnly sql lineStart token.Start
        && goLineTriviaOnly sql (token.Start + token.Length) lineEnd

    let private invalidDiagnostic (ex: SqlParseException) absoluteStart statementLength =
        match ex.Diagnostic with
        | null ->
            SqlDiagnostic(
                "SQL_SCRIPT_STATEMENT_PARSE_ERROR",
                SqlDiagnosticStage.Parse,
                SqlDiagnosticCategory.Syntax,
                ex.Message,
                SqlDiagnosticSpan(absoluteStart, statementLength))
        | original ->
            let span =
                if isNull original.Span then SqlDiagnosticSpan(absoluteStart, statementLength)
                else SqlDiagnosticSpan(absoluteStart + (nonNull original.Span).Start, (nonNull original.Span).Length)
            SqlDiagnostic(original.Code, original.Stage, original.Category, original.Message, span)

    /// The standalone ParseScript API publishes only its original immutable syntax DTO.
    /// AnalyzeScript additionally keeps typed statements privately, by visible ordinal.
    let private parseCore captureTyped (sql: string) sourceDialect (sourceProfile: SqlProviderCapabilityProfile | null) =
        ArgumentNullException.ThrowIfNull(sql)
        RewriteResourceBudget.withCompilation (fun () ->
            let tokens =
                RewriteResourceBudget.withStage "ScriptLexical" SqlDiagnosticStage.Lexical (fun () ->
                    SourceFrontend.tokenizeScriptValidated sql sourceDialect sourceProfile)
                |> List.toArray
            let result = ResizeArray<SqlScriptStatementSyntax>()
            let diagnostics = ResizeArray<SqlDiagnostic>()
            let captured =
                if captureTyped then Some(ResizeArray<ParsedSql option>()) else None
            // Visible batch ordinals exclude empty physical GO segments.
            // Only a segment that emitted at least one statement advances the index.
            let mutable batch = 0
            let mutable batchHasStatements = false
            let mutable start = -1
            let mutable nesting = 0
            let mutable opaque = false
            let mutable index = 0

            // Line boundaries are cached across ascending GO candidates. A
            // previous LastIndexOf/IndexOf pair per GO token could rescan the
            // same physical line quadratically for a long identifier list.
            // This is lazy for scripts without GO and for other dialects.
            let goLineBreaks = [| '\r'; '\n' |]
            let mutable goLineStart = 0
            let mutable goLineEnd = -1
            let mutable goLinePrefixValid = true

            let isGoSeparator (token: Token) =
                match token.Kind with
                | TokenKind.Identifier(value, false)
                    when sourceDialect = SqlAgentToolType.MsSqlServer
                         && String.Equals(value, "GO", StringComparison.OrdinalIgnoreCase) ->
                    while goLineEnd < token.Start do
                        goLineStart <- goLineEnd + 1
                        let nextLineBreak = sql.IndexOfAny(goLineBreaks, goLineStart)
                        goLineEnd <-
                            if nextLineBreak < 0 then sql.Length else nextLineBreak
                        goLinePrefixValid <- true
                        // Include the scanned source in the existing per-attempt
                        // ScriptDispatch work budget; never bypass stage limits.
                        RewriteResourceBudget.charge (int64 (goLineEnd - goLineStart))

                    // A second GO token on the same line cannot be standalone,
                    // no matter how much trivia precedes or follows it.
                    let isolated =
                        goLinePrefixValid
                        && isSqlServerGoLine sql token goLineStart goLineEnd
                    goLinePrefixValid <- false
                    isolated
                | _ -> false

            // End is a sentinel, never part of a source statement.
            let tokenCount = tokens.Length - 1

            let emit stopExclusive =
                if start >= 0 && stopExclusive > start then
                    let first = tokens.[start]
                    let last = tokens.[stopExclusive - 1]
                    let absoluteStart = first.Start
                    let length = last.Start + last.Length - absoluteStart
                    let text = sql.Substring(absoluteStart, length)
                    let candidate = RewriteStatementDispatch.candidate tokens start sourceDialect
                    let family = RewriteStatementDispatch.candidateFamily candidate
                    let mutable typed: ParsedSql option = None
                    let decision =
                        match candidate with
                        | RewriteStatementDispatch.Parseable _
                        | RewriteStatementDispatch.WithCandidate ->
                            try
                                let parsed =
                                    RewriteResourceBudget.withStage "ScriptStatementParse" SqlDiagnosticStage.Parse (fun () ->
                                        SourceFrontend.parseSourceValidated text sourceDialect sourceProfile)
                                // WITH cannot establish Query/Mutation from tokens.
                                // A successful closed AST parse alone mints this proof.
                                if captureTyped then typed <- Some parsed
                                RewriteStatementDispatch.Verified
                                    (RewriteStatementDispatch.proveParsed parsed)
                            with
                            | :? SqlParseException as ex
                                when not (Object.ReferenceEquals(ex.Diagnostic, null))
                                     && (nonNull ex.Diagnostic).Category = SqlDiagnosticCategory.Resource ->
                                reraise()
                            | :? SqlParseException as ex ->
                                RewriteStatementDispatch.InvalidCandidate(
                                    family, invalidDiagnostic ex absoluteStart length)
                        | _ ->
                            // Preserve the public diagnostic ABI, but never
                            // conflate an unknown token with a recognized
                            // analyze-only family or a successfully parsed AST.
                            let diagnostic =
                                SqlDiagnostic(
                                    "SQL_SCRIPT_UNSUPPORTED_STATEMENT",
                                    SqlDiagnosticStage.Parse,
                                    SqlDiagnosticCategory.Capability,
                                    "Statement family recognized, but semantic analysis is not implemented.",
                                    SqlDiagnosticSpan(absoluteStart, length))
                            match candidate with
                            | RewriteStatementDispatch.Unrecognized ->
                                RewriteStatementDispatch.UnknownCandidate diagnostic
                            | _ ->
                                RewriteStatementDispatch.UnsupportedCandidate(family, diagnostic)
                    let actualKind, status, diagnostic =
                        RewriteStatementDispatch.projectScriptDecision decision
                    diagnostic |> Option.iter diagnostics.Add
                    result.Add(
                        SqlScriptStatementSyntax(
                            actualKind,
                            status,
                            batch,
                            SqlDiagnosticSpan(absoluteStart, length),
                            text,
                            Option.defaultValue Unchecked.defaultof<SqlDiagnostic> diagnostic))
                    match captured with
                    | Some statements -> statements.Add typed
                    | None -> ()
                    batchHasStatements <- true
                start <- -1
                nesting <- 0
                opaque <- false

            RewriteResourceBudget.withStage "ScriptDispatch" SqlDiagnosticStage.Parse (fun () ->
                while index < tokenCount do
                    RewriteResourceBudget.checkpoint ()
                    let token = tokens.[index]
                    // GO is a physical client-side batch boundary even when a
                    // prior malformed statement has unmatched parentheses.
                    // Keep error isolation across independent SQL Server batches.
                    if isGoSeparator token then
                        emit index
                        // An empty GO segment is not an analyzable batch;
                        // trailing and adjacent GO cannot create phantom counts.
                        if batchHasStatements then
                            batch <- batch + 1
                            batchHasStatements <- false
                    else
                        if start < 0 then
                            match token.Kind with
                            | Symbol ';' -> ()
                            | _ ->
                                start <- index
                                opaque <- requiresOpaqueRemainder tokens start sourceDialect
                        match token.Kind with
                        | Symbol '(' -> nesting <- nesting + 1
                        | Symbol ')' ->
                            // Dispatch depth represents *open* grouping only.
                            // An extra ')' makes this statement invalid in the
                            // strict parser; it must not turn depth negative
                            // and swallow later semicolon-separated statements.
                            // Opaque procedure bodies still ignore ';', and an
                            // unmatched opening '(' still blocks recovery.
                            nesting <- max 0 (nesting - 1)
                        | Symbol ';' when nesting = 0 && not opaque ->
                            emit index
                        | _ -> ()
                    index <- index + 1

                emit tokenCount)
            let statements : IReadOnlyList<SqlScriptStatementSyntax> =
                Array.AsReadOnly(result.ToArray())
            let errors : IReadOnlyList<SqlDiagnostic> =
                Array.AsReadOnly(diagnostics.ToArray())
            let batchCount = batch + (if batchHasStatements then 1 else 0)
            SqlScriptParseResult(batchCount, statements, errors),
            (captured |> Option.map (fun statements -> statements.ToArray())))

    let parse (sql: string) sourceDialect (sourceProfile: SqlProviderCapabilityProfile | null) =
        parseCore false sql sourceDialect sourceProfile |> fst

    /// Private AST sidecar; never an executable token, public DTO or cross-call cache.
    let parseForAnalysis (sql: string) sourceDialect (sourceProfile: SqlProviderCapabilityProfile | null) =
        let result, documents = parseCore true sql sourceDialect sourceProfile
        result, Option.get documents
