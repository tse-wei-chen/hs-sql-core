
namespace HsSqlAgent.SqlCore.Rewrite

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Security.Cryptography
open System.Text
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Core.Execution
open HsSqlAgent.SqlCore.Core.Pipeline
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.SqlParsing
open HsSqlAgent.SqlCore.Rewrite.CoreModel
open HsSqlAgent.SqlCore.Rewrite.RewritePolicy
open HsSqlAgent.SqlCore.Rewrite.RewriteRenderer
open HsSqlAgent.SqlCore.Rewrite.Typestate

/// CLR boundary adapter. SQL text crosses into the closed F# DU exactly once here.
module internal RewriteFacadeAdapter =

    /// Reuse the same source-profile lexical contract for script segmentation.
    /// A permissive second lexer could otherwise reinterpret semicolons inside
    /// provider-specific string literals as statement boundaries.
    let tokenizeSourceValidated sql source (sourceProfile: SqlProviderCapabilityProfile | null) =
        RewriteCompilerDialect.sourceDialect source |> ignore
        RewriteLexer.tokenizeWith (RewriteCompilerDialect.sourceLexicalSemantics source sourceProfile) sql

    /// The script frontend can recognize MySQL 'user'@'host' as an opaque
    /// DCL account spelling; raw SQL compilation remains strictly unchanged.
    let tokenizeScriptValidated sql source (sourceProfile: SqlProviderCapabilityProfile | null) =
        RewriteCompilerDialect.sourceDialect source |> ignore
        let lexical = RewriteCompilerDialect.sourceLexicalSemantics source sourceProfile
        if source = SqlAgentToolType.MySQL then
            RewriteLexer.tokenizeWith { lexical with ScriptMySqlAccountSeparator = true } sql
        elif source = SqlAgentToolType.MsSqlServer then
            // GO is a client-side physical batch delimiter. A malformed prior
            // batch must not invalidate lexical scanning of later batches.
            // Query/Mutation statements are still lexed strictly in emit.
            RewriteLexer.tokenizeWith { lexical with ScriptDeferUnclosedGrouping = true } sql
        else
            RewriteLexer.tokenizeWith lexical sql

    let parseSourceValidated sql source (sourceProfile: SqlProviderCapabilityProfile | null) =
        RewriteParser.parseForWith
            (RewriteCompilerDialect.sourceSemantics source sourceProfile)
            (RewriteCompilerDialect.sourceDialect source)
            sql

    let private structuralFingerprint (document: Document) =
        document
        |> sprintf "%A"
        |> Encoding.UTF8.GetBytes
        |> SHA256.HashData
        |> Convert.ToHexString
        |> fun value -> value.ToLowerInvariant()

    let internal determinismFacts
        sql
        source
        target
        (sourceProfile: SqlProviderCapabilityProfile | null)
        (targetProfile: SqlProviderCapabilityProfile | null) =

        RewriteResourceBudget.withCompilation (fun () ->
            if String.IsNullOrWhiteSpace(sql) then invalidArg "sql" "SQL text cannot be empty."
            match sourceProfile with
            | null -> ()
            | profile when profile.Provider <> source ->
                invalidArg "sourceProfile" "Source capability profile provider does not match source dialect."
            | _ -> ()
            match targetProfile with
            | null -> ()
            | profile when profile.Provider <> target ->
                invalidArg "targetProfile" "Target capability profile provider does not match target provider."
            | _ -> ()

            let semantics = RewriteCompilerDialect.sourceSemantics source sourceProfile
            let parserDialect = RewriteCompilerDialect.sourceDialect source
            let runtime = RewriteCompilerDialect.targetRuntime target targetProfile
            let parsed =
                RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                    parseSourceValidated sql source sourceProfile)
            let parsedDocument = Parsed.value parsed
            let bound =
                RewriteResourceBudget.withStage "Binding" SqlDiagnosticStage.Binding (fun () ->
                    RewriteBinder.bind source parsed)
            let canonical =
                RewriteResourceBudget.withStage "Normalization" SqlDiagnosticStage.SemanticValidation (fun () ->
                    RewriteStages.normalize
                        semantics.EnforceDialectSyntax
                        parserDialect
                        runtime
                        semantics.Expressions.RegexMatch
                        semantics.Ordering
                        semantics.MySqlPipes
                        sourceProfile
                        targetProfile
                        null
                        null
                        null
                        bound)
            let canonicalDocument = Canonical.value canonical
            RewriteResourceBudget.withStage "Inspection" SqlDiagnosticStage.SemanticValidation (fun () ->
                let renormalized =
                    RewriteStages.normalizeDocumentForInspection
                        parserDialect runtime canonicalDocument
                let canonicalFingerprint = structuralFingerprint canonicalDocument
                let renormalizedFingerprint = structuralFingerprint renormalized
                SqlDeterminismInspectionFacts(
                    structuralFingerprint parsedDocument,
                    canonicalFingerprint,
                    renormalizedFingerprint,
                    StringComparer.Ordinal.Equals(canonicalFingerprint, renormalizedFingerprint))))

    let private parameters targetProvider (values: (obj | null) list) =
        let prefix = if targetProvider = SqlAgentToolType.Oracle then ":p" else "@p"
        values
        |> List.mapi (fun index value ->
            RewriteResourceBudget.checkpoint ()
            SqlParameterValue(prefix + string index, value))
        |> ImmutableArray.CreateRange

    let private allowedTables (tables: IReadOnlySet<string> | null) =
        match tables with
        | null -> None
        | values when values.Count = 0 -> None
        | values -> Some(values |> Seq.toList)

    let private queryPolicy (policy: SqlExecutionPlanPolicy) =
        let queryRows =
            if policy.QueryMaxRows <= 0 then RowCap.Unlimited
            else RowCap.MaxRows(PositiveRowCount.create policy.QueryMaxRows)
        { RewritePolicy.safeDefaults with
            QueryRows = queryRows
            NativeFunctionPolicy = policy.NativeFunctionPolicy }

    let private mutationSafety requireWhere allowFullTable =
        if not requireWhere && allowFullTable then MutationSafety.AllowAllRows
        else MutationSafety.RequirePredicate

    let private dmlPolicy (policy: DmlCompilationPolicy | null) =
        match policy with
        | null -> RewritePolicy.safeDefaults
        | value ->
            { RewritePolicy.safeDefaults with
                UpdateSafety = mutationSafety value.RequireWhereForUpdate value.AllowFullTableUpdate
                DeleteSafety = mutationSafety value.RequireWhereForDelete value.AllowFullTableDelete }

    let private compilationErrorMessage (message: string) =
        message.StartsWith("INSERT ", StringComparison.Ordinal)
        || message.StartsWith("CTE ", StringComparison.Ordinal)
        || message.StartsWith("Column reference", StringComparison.Ordinal)
        || message.StartsWith("COUNT(DISTINCT *)", StringComparison.Ordinal)
        || message.StartsWith("ORDER BY projection alias", StringComparison.Ordinal)
        || message.StartsWith("ORDER BY alias", StringComparison.Ordinal)
        || message.StartsWith("SQL capability", StringComparison.Ordinal)
        || message.Contains("not supported by the target provider", StringComparison.Ordinal)
        || message.Contains("requires provider", StringComparison.Ordinal)
        || message.Contains("cannot be safely lowered", StringComparison.Ordinal)
        || message.Contains("Pagination requires", StringComparison.Ordinal)
        || message.Contains("OFFSET pagination", StringComparison.Ordinal)

    let private unknownQualifierError (message: string) =
        message.Contains("references unknown table/alias qualifier", StringComparison.Ordinal)

    let private diagnosticDataKey = "HsSqlAgent.SqlCore.Diagnostic"

    let private decisionBoundaryForStage = function
        | SqlDiagnosticStage.Lexical -> SqlCompileDecisionBoundary.Lexical
        | SqlDiagnosticStage.Parse -> SqlCompileDecisionBoundary.Parse
        | SqlDiagnosticStage.Binding -> SqlCompileDecisionBoundary.Binding
        | SqlDiagnosticStage.SourceValidation -> SqlCompileDecisionBoundary.SourceValidation
        | SqlDiagnosticStage.SemanticValidation -> SqlCompileDecisionBoundary.SemanticValidation
        | SqlDiagnosticStage.TargetCapability -> SqlCompileDecisionBoundary.TargetCapability
        | SqlDiagnosticStage.Policy -> SqlCompileDecisionBoundary.Policy
        | SqlDiagnosticStage.RenderingInvariant -> SqlCompileDecisionBoundary.RenderingInvariant
        | value -> invalidOp ("Unsupported SQL diagnostic stage '" + string value + "'.")

    let private exceptionDecisionBoundary (ex: exn) =
        let fromDiagnostic (diagnostic: SqlDiagnostic) =
            decisionBoundaryForStage diagnostic.Stage
        let directDiagnostic : SqlDiagnostic | null =
            match ex with
            | :? SqlParseException as parseError -> parseError.Diagnostic
            | :? SqlCompilationException as compilationError -> compilationError.Diagnostic
            | _ -> null
        match directDiagnostic with
        | null ->
            match ex.Data[diagnosticDataKey] with
            | :? SqlDiagnostic as diagnostic -> fromDiagnostic diagnostic
            | _ ->
                match ex with
                | :? SqlParseException -> SqlCompileDecisionBoundary.Parse
                | :? UnauthorizedAccessException -> SqlCompileDecisionBoundary.Policy
                | :? ArgumentException -> SqlCompileDecisionBoundary.InputValidation
                | :? InvalidOperationException -> SqlCompileDecisionBoundary.SemanticValidation
                | _ -> SqlCompileDecisionBoundary.InputValidation
        | diagnostic -> fromDiagnostic diagnostic

    let private exceptionDecisionCode (ex: exn) =
        let diagnosticCode (diagnostic: SqlDiagnostic) = diagnostic.Code
        let directDiagnostic : SqlDiagnostic | null =
            match ex with
            | :? SqlParseException as parseError -> parseError.Diagnostic
            | :? SqlCompilationException as compilationError -> compilationError.Diagnostic
            | _ -> null
        match directDiagnostic with
        | null ->
            match ex.Data[diagnosticDataKey] with
            | :? SqlDiagnostic as diagnostic -> diagnosticCode diagnostic
            | _ ->
                match ex with
                | :? SqlParseException -> "SQL_PARSE_ERROR"
                | :? UnauthorizedAccessException -> "SQL_POLICY_DENIED"
                | :? SqlCompilationException -> "SQL_COMPILATION_ERROR"
                | :? ArgumentException -> "INVALID_ARGUMENT"
                | _ -> "SQLCORE_ERROR"
        | diagnostic -> diagnosticCode diagnostic

    let private attachRejectedEvidence context (ex: exn) =
        let existing = SqlCompileEvidence.TryGetFromException(ex)
        if isNull existing then
            let familyMismatch =
                match ex.Data["HsSqlAgent.SqlCore.FamilyMismatch"] with
                | :? bool as value -> value
                | _ -> false
            let evidence =
                CompileEvidenceBuilder.build
                    context
                    SqlCompileVerdict.Rejected
                    (if familyMismatch then SqlCompileDecisionBoundary.InputValidation
                     else exceptionDecisionBoundary ex)
                    (if familyMismatch then "SQL_API_STATEMENT_KIND_MISMATCH"
                     else exceptionDecisionCode ex)
                    null
            ex.Data[SqlCompileEvidence.DataKey] <- evidence

    let private attachReclassifiedEvidence
        (command: CompiledSqlCommand)
        decisionBoundary
        decisionCode
        (ex: exn) =

        match command.CompileEvidence with
        | null -> ()
        | translatedEvidence ->
            let rejectedEvidence =
                CompileEvidenceBuilder.reclassify
                    translatedEvidence
                    SqlCompileVerdict.Rejected
                    decisionBoundary
                    decisionCode
                    null
            ex.Data[SqlCompileEvidence.DataKey] <- rejectedEvidence

    let private compilationExceptionFrom (ex: InvalidOperationException) =
        match ex.Data[diagnosticDataKey] with
        | :? SqlDiagnostic as diagnostic ->
            SqlCompilationException(ex.Message, ex, diagnostic)
        | _ ->
            SqlCompilationException(ex.Message, ex)

    // Consume the same canonical digest host verifiers obtain from the snapshot.
    let private schemaDigest (snapshot: SqlSchemaSnapshot | null) =
        match snapshot with
        | null -> None
        | value -> Some value.Sha256

    let private fingerprintPolicyVersion policyVersion schema =
        match schemaDigest schema with
        | None -> policyVersion
        | Some digest -> policyVersion + "|schema-sha256=" + digest

    let private compileEvidenceContext
        source
        target
        sourceProfile
        targetProfile
        conflictTargetAssurance
        resultRowAssurance
        policyVersion
        (policy: RewritePolicy.ExecutionPolicy)
        allowed
        schemaSnapshot =

        CompileEvidenceBuilder.create
            source
            target
            sourceProfile
            targetProfile
            conflictTargetAssurance
            resultRowAssurance
            policyVersion
            policy.QueryMaxRows
            (not policy.AllowUnboundedUpdate)
            (not policy.AllowUnboundedDelete)
            allowed
            (schemaDigest schemaSnapshot)

    let private run intent (options: RewritePipeline.CompileOptions) (sql: string) =
        try
            RewritePipeline.compileWithParsedFor intent options sql
        with
        | :? UnauthorizedAccessException -> reraise()
        | :? SqlCompilationException -> reraise()
        | :? SqlParseException -> reraise()
        | :? ArgumentException as ex
            when ex.Data.Contains("HsSqlAgent.SqlCore.FamilyMismatch") -> reraise()
        | :? ArgumentException as ex when String.Equals(ex.ParamName, "sql", StringComparison.Ordinal) ->
            raise (SqlParseException(ex.Message, ex))
        | :? InvalidOperationException as ex when compilationErrorMessage ex.Message ->
            raise (compilationExceptionFrom ex)

    let private runWithQueryFacts (options: RewritePipeline.CompileOptions) (sql: string) =
        try
            RewritePipeline.compileWithQueryFacts options sql
        with
        | :? UnauthorizedAccessException -> reraise()
        | :? SqlCompilationException -> reraise()
        | :? SqlParseException -> reraise()
        | :? ArgumentException as ex
            when ex.Data.Contains("HsSqlAgent.SqlCore.FamilyMismatch") -> reraise()
        | :? ArgumentException as ex when String.Equals(ex.ParamName, "sql", StringComparison.Ordinal) ->
            raise (SqlParseException(ex.Message, ex))
        | :? InvalidOperationException as ex when compilationErrorMessage ex.Message ->
            raise (compilationExceptionFrom ex)

    let private buildTranslatedCommand evidenceContext target policyVersion schemaSnapshot kind (rendered: RenderedCommand) =
        let command =
            RewriteResourceBudget.withStage "Materialization" SqlDiagnosticStage.RenderingInvariant (fun () ->
                RewriteResourceBudget.checkpoint ()
                let parameterValues = parameters target rendered.Parameters
                CompiledSqlCommand.Create(rendered.Sql, parameterValues, kind, String.Empty, target, rendered.ReturnsRows))
        RewriteResourceBudget.withStage "Fingerprint" SqlDiagnosticStage.Policy (fun () ->
            // Account for each parameter before hashing; the rendered SQL itself
            // is already bounded by the renderer's separate text-size contract.
            RewriteResourceBudget.charge (1L + int64 command.Parameters.Length)
            let fingerprint = DmlFingerprintService.ComputePlanFingerprint(command, fingerprintPolicyVersion policyVersion schemaSnapshot)
            let evidence =
                CompileEvidenceBuilder.build
                    evidenceContext
                    SqlCompileVerdict.Translated
                    SqlCompileDecisionBoundary.Completed
                    "SQL_COMPILE_TRANSLATED"
                    fingerprint
            CompiledSqlCommand.Create(rendered.Sql, command.Parameters, kind, fingerprint, target, rendered.ReturnsRows, evidence))

    let private compile intent source target (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) (conflictTargetAssurance: DmlConflictTargetAssurance | null) (resultRowAssurance: DmlResultRowAssurance | null) policyVersion policy allowed schemaSnapshot liveKeyAssurance sqlServerLiveProof sql =
        if String.IsNullOrWhiteSpace(sql) then invalidArg "sql" "SQL text cannot be empty."
        let evidenceContext =
            compileEvidenceContext
                source
                target
                sourceProfile
                targetProfile
                conflictTargetAssurance
                resultRowAssurance
                policyVersion
                policy
                allowed
                schemaSnapshot
        try
            RewriteResourceBudget.withCompilation (fun () ->
                let parsed, rendered =
                    run intent
                        (RewriteCompilerDialect.compileOptions
                            source
                            (RewriteCompilerDialect.sourceSemantics source sourceProfile)
                            target
                            sourceProfile
                            targetProfile
                            conflictTargetAssurance
                            resultRowAssurance
                            policy
                            allowed
                            schemaSnapshot
                            liveKeyAssurance
                            sqlServerLiveProof)
                        sql
                buildTranslatedCommand evidenceContext target policyVersion schemaSnapshot (RewriteCompatibilityAstAdapter.kind parsed) rendered)
        with ex ->
            attachRejectedEvidence evidenceContext ex
            reraise()

    let compileQueryValidated sql source target (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) (validationContext: SqlPlanValidationContext) (executionPolicy: SqlExecutionPlanPolicy) =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        ArgumentException.ThrowIfNullOrWhiteSpace(validationContext.PolicyVersion)
        let command = compile RewritePipeline.QueryOnly source target sourceProfile targetProfile null null validationContext.PolicyVersion (queryPolicy executionPolicy) (allowedTables validationContext.AllowedTables) validationContext.SchemaSnapshot null null sql
        if command.Kind <> SqlStatementKind.Query then
            let error = ArgumentException("CompileQuery requires a SELECT statement.", "sql")
            attachReclassifiedEvidence
                command
                SqlCompileDecisionBoundary.InputValidation
                "SQL_API_STATEMENT_KIND_MISMATCH"
                error
            raise error
        command

    let compileQueryWithFactsValidated sql source target (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) (validationContext: SqlPlanValidationContext) (executionPolicy: SqlExecutionPlanPolicy) =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        ArgumentException.ThrowIfNullOrWhiteSpace(validationContext.PolicyVersion)
        if String.IsNullOrWhiteSpace(sql) then invalidArg "sql" "SQL text cannot be empty."
        let queryExecutionPolicy = queryPolicy executionPolicy
        let allowed = allowedTables validationContext.AllowedTables
        let evidenceContext =
            compileEvidenceContext source target sourceProfile targetProfile null null validationContext.PolicyVersion queryExecutionPolicy allowed validationContext.SchemaSnapshot
        try
            RewriteResourceBudget.withCompilation (fun () ->
                let parsed, facts, rendered =
                    runWithQueryFacts
                        (RewriteCompilerDialect.compileOptions source (RewriteCompilerDialect.sourceSemantics source sourceProfile) target sourceProfile targetProfile null null queryExecutionPolicy allowed validationContext.SchemaSnapshot null null)
                        sql
                let command =
                    buildTranslatedCommand evidenceContext target validationContext.PolicyVersion validationContext.SchemaSnapshot (RewriteCompatibilityAstAdapter.kind parsed) rendered
                if command.Kind <> SqlStatementKind.Query then
                    let error = ArgumentException("CompileQuery requires a SELECT statement.", "sql")
                    attachReclassifiedEvidence command SqlCompileDecisionBoundary.InputValidation "SQL_API_STATEMENT_KIND_MISMATCH" error
                    raise error
                CompiledQueryWithFacts(command, facts))
        with ex ->
            match SqlCompileEvidence.TryGetFromException(ex) with
            | null -> attachRejectedEvidence evidenceContext ex
            | _ -> ()
            reraise()

    let private liveKeyPolicyVersion (context: SqlPlanValidationContext) =
        let version =
            match context.SqliteUpdateFromKeyAssurance with
            | null -> context.PolicyVersion
            | assurance -> context.PolicyVersion + "|live-sqlite-pk=" + assurance.ProofIdentity
        match context.SqlServerCteUniqueKeyAssurance with
        | null -> version
        | assurance when isNull assurance.TargetKeyColumn -> version
        | assurance -> version + "|live-sqlserver-cte-exact-integer=" + assurance.ProofIdentity

    let compileDmlValidated sql source target (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) (validationContext: SqlPlanValidationContext) (policy: DmlCompilationPolicy | null) (conflictTargetAssurance: DmlConflictTargetAssurance | null) =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentException.ThrowIfNullOrWhiteSpace(validationContext.PolicyVersion)
        let command =
            try
                compile RewritePipeline.MutationOnly source target sourceProfile targetProfile conflictTargetAssurance validationContext.DmlResultRowAssurance (liveKeyPolicyVersion validationContext) (dmlPolicy policy) (allowedTables validationContext.AllowedTables) validationContext.SchemaSnapshot validationContext.SqliteUpdateFromKeyAssurance validationContext.SqlServerCteUniqueKeyAssurance sql
            with
            | :? InvalidOperationException as ex when unknownQualifierError ex.Message ->
                raise (compilationExceptionFrom ex)
        if command.Kind = SqlStatementKind.Query then
            let error =
                SqlCompilationException(
                    "Unsupported DML statement: CompileDml requires INSERT, UPDATE, DELETE, or MERGE.")
            attachReclassifiedEvidence
                command
                SqlCompileDecisionBoundary.InputValidation
                "SQL_API_STATEMENT_KIND_MISMATCH"
                error
            raise error
        command


    let private legacyKind (statement: HsSqlAgent.SqlCore.Core.Ast.SqlStatement) =
        match statement with
        | :? HsSqlAgent.SqlCore.Core.Ast.SelectStatement
        | :? HsSqlAgent.SqlCore.Core.Ast.QueryStatement -> SqlStatementKind.Query
        | :? HsSqlAgent.SqlCore.Core.Ast.InsertStatement -> SqlStatementKind.Insert
        | :? HsSqlAgent.SqlCore.Core.Ast.UpdateStatement -> SqlStatementKind.Update
        | :? HsSqlAgent.SqlCore.Core.Ast.DeleteStatement -> SqlStatementKind.Delete
        | :? HsSqlAgent.SqlCore.Core.Ast.MergeStatement -> SqlStatementKind.Merge
        | value -> raise (SqlCompilationException("Unsupported legacy statement '" + value.GetType().Name + "'."))

    let private parsedSourceSemantics (parsed: ParsedStatement) =
        if parsed.EnforceSourceDialectSyntax then
            RewriteCompilerDialect.sourceSemantics parsed.SourceDialect parsed.SourceProfile
        else
            SourceDialectConfig.SourceSemantics.defaultValue

    let private runParsed intent options parsed =
        try RewritePipeline.compileParsedFor intent options parsed
        with
        | :? UnauthorizedAccessException -> reraise()
        | :? SqlCompilationException -> reraise()
        | :? InvalidOperationException as ex when compilationErrorMessage ex.Message ->
            raise (compilationExceptionFrom ex)

    let private compileParsed intent (parsed: ParsedStatement) target (targetProfile: SqlProviderCapabilityProfile | null) (conflictTargetAssurance: DmlConflictTargetAssurance | null) (resultRowAssurance: DmlResultRowAssurance | null) policyVersion policy allowed schemaSnapshot liveKeyAssurance sqlServerLiveProof =
        let source = parsed.SourceDialect
        let evidenceContext =
            compileEvidenceContext
                source
                target
                parsed.SourceProfile
                targetProfile
                conflictTargetAssurance
                resultRowAssurance
                policyVersion
                policy
                allowed
                schemaSnapshot
        try
            RewriteResourceBudget.withCompilation (fun () ->
                if parsed.EnforceSourceDialectSyntax then
                    match parsed.RawSql with
                    | null -> ()
                    | rawSql when String.IsNullOrWhiteSpace(rawSql) -> ()
                    | rawSql ->
                        // Validate declared source syntax without treating
                        // RawSql as the executable AST source of truth.
                        RewriteResourceBudget.withStage "Parsing" SqlDiagnosticStage.Parse (fun () ->
                            parseSourceValidated rawSql source parsed.SourceProfile)
                        |> ignore
                let rewritten =
                    RewriteResourceBudget.withStage "LegacyConversion" SqlDiagnosticStage.Binding (fun () ->
                        RewriteLegacyAstAdapter.toParsed parsed.Statement)
                let rendered =
                    runParsed intent
                        (RewriteCompilerDialect.compileOptions
                            source
                            (parsedSourceSemantics parsed)
                            target
                            parsed.SourceProfile
                            targetProfile
                            conflictTargetAssurance
                            resultRowAssurance
                            policy
                            allowed
                            schemaSnapshot
                            liveKeyAssurance
                            sqlServerLiveProof)
                        rewritten
                buildTranslatedCommand evidenceContext target policyVersion schemaSnapshot (legacyKind parsed.Statement) rendered)
        with ex ->
            attachRejectedEvidence evidenceContext ex
            reraise()

    let compileQueryParsedValidated (parsed: ParsedStatement) target (targetProfile: SqlProviderCapabilityProfile | null) (validationContext: SqlPlanValidationContext) (executionPolicy: SqlExecutionPlanPolicy) =
        ArgumentNullException.ThrowIfNull(parsed)
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        ArgumentException.ThrowIfNullOrWhiteSpace(validationContext.PolicyVersion)
        let command =
            compileParsed
                RewritePipeline.QueryOnly
                parsed
                target
                targetProfile
                null
                null
                validationContext.PolicyVersion
                (queryPolicy executionPolicy)
                (allowedTables validationContext.AllowedTables)
                validationContext.SchemaSnapshot
                null
                null
        if command.Kind <> SqlStatementKind.Query then
            let error = ArgumentException("CompileQuery requires a SELECT statement.", "parsed")
            attachReclassifiedEvidence
                command
                SqlCompileDecisionBoundary.InputValidation
                "SQL_API_STATEMENT_KIND_MISMATCH"
                error
            raise error
        command

    let compileDmlParsedValidated (parsed: ParsedStatement) target (targetProfile: SqlProviderCapabilityProfile | null) (validationContext: SqlPlanValidationContext) (policy: DmlCompilationPolicy | null) (conflictTargetAssurance: DmlConflictTargetAssurance | null) =
        ArgumentNullException.ThrowIfNull(parsed)
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentException.ThrowIfNullOrWhiteSpace(validationContext.PolicyVersion)
        let command =
            try
                compileParsed
                    RewritePipeline.MutationOnly
                    parsed
                    target
                    targetProfile
                    conflictTargetAssurance
                    validationContext.DmlResultRowAssurance
                    (liveKeyPolicyVersion validationContext)
                    (dmlPolicy policy)
                    (allowedTables validationContext.AllowedTables)
                    validationContext.SchemaSnapshot
                    validationContext.SqliteUpdateFromKeyAssurance
                    validationContext.SqlServerCteUniqueKeyAssurance
            with
            | :? InvalidOperationException as ex when unknownQualifierError ex.Message ->
                raise (compilationExceptionFrom ex)
        if command.Kind = SqlStatementKind.Query then
            let error =
                SqlCompilationException(
                    "Unsupported DML statement: CompileDml requires INSERT, UPDATE, DELETE, or MERGE.")
            attachReclassifiedEvidence
                command
                SqlCompileDecisionBoundary.InputValidation
                "SQL_API_STATEMENT_KIND_MISMATCH"
                error
            raise error
        command
