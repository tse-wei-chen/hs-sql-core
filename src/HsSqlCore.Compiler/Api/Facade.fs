namespace HsSqlAgent.SqlCore

open System
open System.Collections.Generic
open System.Threading
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Core.Pipeline
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.SqlParsing
open HsSqlAgent.SqlCore.Rewrite
open HsSqlAgent.SqlCore.Script
open HsSqlAgent.SqlCore.Catalog
open HsSqlAgent.SqlCore.Ddl

type private SqlCoreTryState<'T> =
    | CapturedSuccess of 'T
    | CapturedFailure of errorCode: string * errorMessage: string * typedDiagnostics: IReadOnlyList<SqlDiagnostic>
    | LegacyState of
        success: bool *
        value: 'T *
        errorCode: string *
        errorMessage: string *
        typedDiagnostics: IReadOnlyList<SqlDiagnostic>

[<Sealed>]
type SqlCoreTryResult<'T> private (
    state: SqlCoreTryState<'T>,
    diagnostics: IReadOnlyList<string>,
    compileEvidence: SqlCompileEvidence | null) =

    static let noTypedDiagnostics : IReadOnlyList<SqlDiagnostic> =
        Array.Empty<SqlDiagnostic>() :> IReadOnlyList<SqlDiagnostic>

    new(
        success: bool,
        value: 'T,
        errorCode: string,
        errorMessage: string,
        diagnostics: IReadOnlyList<string>,
        typedDiagnostics: IReadOnlyList<SqlDiagnostic>) =
        SqlCoreTryResult<'T>(
            LegacyState(
                success,
                value,
                errorCode,
                errorMessage,
                typedDiagnostics),
            diagnostics,
            null)

    new(
        success: bool,
        value: 'T,
        errorCode: string,
        errorMessage: string,
        diagnostics: IReadOnlyList<string>) =
        SqlCoreTryResult<'T>(
            success,
            value,
            errorCode,
            errorMessage,
            diagnostics,
            noTypedDiagnostics)

    static member internal CapturedSuccess(
        value: 'T,
        diagnostics: IReadOnlyList<string>,
        compileEvidence: SqlCompileEvidence | null) =
        SqlCoreTryResult<'T>(
            CapturedSuccess value,
            diagnostics,
            compileEvidence)

    static member internal CapturedFailure(
        errorCode: string,
        errorMessage: string,
        diagnostics: IReadOnlyList<string>,
        typedDiagnostics: IReadOnlyList<SqlDiagnostic>,
        compileEvidence: SqlCompileEvidence | null) =
        SqlCoreTryResult<'T>(
            CapturedFailure(
                errorCode,
                errorMessage,
                typedDiagnostics),
            diagnostics,
            compileEvidence)

    member _.Success =
        match state with
        | CapturedSuccess _ -> true
        | CapturedFailure _ -> false
        | LegacyState(success, _, _, _, _) -> success

    member _.Value =
        match state with
        | CapturedSuccess value -> value
        | CapturedFailure _ -> Unchecked.defaultof<'T>
        | LegacyState(_, value, _, _, _) -> value

    member _.ErrorCode =
        match state with
        | CapturedSuccess _ -> null
        | CapturedFailure(errorCode, _, _) -> errorCode
        | LegacyState(_, _, errorCode, _, _) -> errorCode

    member _.ErrorMessage =
        match state with
        | CapturedSuccess _ -> null
        | CapturedFailure(_, errorMessage, _) -> errorMessage
        | LegacyState(_, _, _, errorMessage, _) -> errorMessage

    member _.Diagnostics = diagnostics
    member _.CompileEvidence = compileEvidence

    member _.TypedDiagnostics =
        match state with
        | CapturedSuccess _ -> noTypedDiagnostics
        | CapturedFailure(_, _, typedDiagnostics) -> typedDiagnostics
        | LegacyState(_, _, _, _, typedDiagnostics) -> typedDiagnostics

module private FacadeResult =
    let private noDiagnostics : IReadOnlyList<string> =
        Array.Empty<string>() :> IReadOnlyList<string>

    let private noTypedDiagnostics : IReadOnlyList<SqlDiagnostic> =
        Array.Empty<SqlDiagnostic>() :> IReadOnlyList<SqlDiagnostic>

    let private singletonDiagnostic diagnostic : IReadOnlyList<SqlDiagnostic> =
        [| diagnostic |] :> IReadOnlyList<SqlDiagnostic>

    let private diagnosticDataKey = "HsSqlAgent.SqlCore.Diagnostic"

    let private dataDiagnostic (ex: exn) =
        match ex.Data[diagnosticDataKey] with
        | :? SqlDiagnostic as diagnostic -> Some diagnostic
        | _ -> None

    let private codeFor (ex: exn) =
        match dataDiagnostic ex with
        | Some diagnostic when diagnostic.Stage = SqlDiagnosticStage.Policy ->
            "SQL_POLICY_DENIED"
        | Some diagnostic
            when diagnostic.Stage = SqlDiagnosticStage.Binding
                 || diagnostic.Stage = SqlDiagnosticStage.SemanticValidation
                 || diagnostic.Stage = SqlDiagnosticStage.TargetCapability
                 || diagnostic.Stage = SqlDiagnosticStage.RenderingInvariant ->
            "SQL_COMPILATION_ERROR"
        | Some diagnostic
            when diagnostic.Stage = SqlDiagnosticStage.Lexical
                 || diagnostic.Stage = SqlDiagnosticStage.Parse
                 || diagnostic.Stage = SqlDiagnosticStage.SourceValidation ->
            "SQL_PARSE_ERROR"
        | _ ->
            match ex with
            | :? SqlParseException -> "SQL_PARSE_ERROR"
            | :? SqlCompilationException -> "SQL_COMPILATION_ERROR"
            | :? UnauthorizedAccessException -> "SQL_POLICY_DENIED"
            | :? ArgumentException -> "INVALID_ARGUMENT"
            | _ -> "SQLCORE_ERROR"

    let private typedDiagnosticsFor (ex: exn) =
        let directDiagnostic : SqlDiagnostic | null =
            match ex with
            | :? SqlParseException as parseError -> parseError.Diagnostic
            | :? SqlCompilationException as compilationError -> compilationError.Diagnostic
            | _ -> null
        match directDiagnostic with
        | null ->
            match dataDiagnostic ex with
            | Some diagnostic -> singletonDiagnostic diagnostic
            | None ->
                match ex with
                | :? SqlParseException ->
                    singletonDiagnostic (
                        SqlDiagnostic(
                            "SQL_PARSE_ERROR",
                            SqlDiagnosticStage.Parse,
                            SqlDiagnosticCategory.Syntax,
                            ex.Message,
                            null))
                | :? SqlCompilationException ->
                    singletonDiagnostic (
                        SqlDiagnostic(
                            "SQL_COMPILATION_ERROR",
                            SqlDiagnosticStage.SemanticValidation,
                            SqlDiagnosticCategory.Semantic,
                            ex.Message,
                            null))
                | :? UnauthorizedAccessException ->
                    singletonDiagnostic (
                        SqlDiagnostic(
                            "SQL_POLICY_DENIED",
                            SqlDiagnosticStage.Policy,
                            SqlDiagnosticCategory.Policy,
                            ex.Message,
                            null))
                | _ -> noTypedDiagnostics
        | diagnostic -> singletonDiagnostic diagnostic

    let private evidenceForValue<'T> (value: 'T) =
        match box value with
        | :? CompiledSqlCommand as command -> command.CompileEvidence
        | _ -> null

    let capture<'T> (action: unit -> 'T) : SqlCoreTryResult<'T> =
        try
            let value = action()
            SqlCoreTryResult<'T>.CapturedSuccess(
                value,
                noDiagnostics,
                evidenceForValue value)
        with
        | :? OperationCanceledException -> reraise()
        | ex ->
            SqlCoreTryResult<'T>.CapturedFailure(
                codeFor ex,
                ex.Message,
                noDiagnostics,
                typedDiagnosticsFor ex,
                SqlCompileEvidence.TryGetFromException(ex))

module private FacadeCompile =
    let validateProfile provider argumentName (profile: SqlProviderCapabilityProfile | null) =
        ArgumentNullException.ThrowIfNull(profile)
        let profile = nonNull profile
        match SqlProviderCapabilityProfileRules.ValidationIssue(profile, provider) with
        | SqlProviderCapabilityProfileValidationIssue.None -> ()
        | SqlProviderCapabilityProfileValidationIssue.ProviderMismatch ->
            invalidArg
                argumentName
                ("Capability profile declares provider "
                 + string profile.Provider
                 + ", but compilation declares "
                 + string provider
                 + ".")
        | SqlProviderCapabilityProfileValidationIssue.NegativeCompatibilityLevel ->
            raise (
                ArgumentOutOfRangeException(
                    argumentName,
                    profile.CompatibilityLevel.Value,
                    "Provider compatibility level must be non-negative."))
        | value -> invalidOp ("Unsupported capability profile validation issue '" + string value + "'.")

    let queryText sql sourceDialect targetProvider (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) validationContext executionPolicy =
        CompilerFacadeAdapter.compileQueryValidated
            sql
            sourceDialect
            targetProvider
            sourceProfile
            targetProfile
            validationContext
            executionPolicy

    let queryTextWithFacts sql sourceDialect targetProvider (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) validationContext executionPolicy =
        CompilerFacadeAdapter.compileQueryWithFactsValidated
            sql sourceDialect targetProvider sourceProfile targetProfile validationContext executionPolicy

    let dmlText sql sourceDialect targetProvider (sourceProfile: SqlProviderCapabilityProfile | null) (targetProfile: SqlProviderCapabilityProfile | null) validationContext policy conflictTargetAssurance =
        CompilerFacadeAdapter.compileDmlValidated
            sql
            sourceDialect
            targetProvider
            sourceProfile
            targetProfile
            validationContext
            policy
            conflictTargetAssurance

    let queryParsed parsed targetProvider (targetProfile: SqlProviderCapabilityProfile | null) validationContext executionPolicy =
        CompilerFacadeAdapter.compileQueryParsedValidated
            parsed
            targetProvider
            targetProfile
            validationContext
            executionPolicy

    let dmlParsed parsed targetProvider (targetProfile: SqlProviderCapabilityProfile | null) validationContext policy conflictTargetAssurance =
        CompilerFacadeAdapter.compileDmlParsedValidated
            parsed
            targetProvider
            targetProfile
            validationContext
            policy
            conflictTargetAssurance

/// CLR-friendly compiler facade. SQL text enters the closed F# DU + typestate pipeline directly.
/// Historical ParsedStatement overloads are a one-way compatibility seam: the CLR AST is converted
/// immediately to the same closed DU and cannot bypass binding, validation, policy, or rendering.
[<AbstractClass; Sealed>]
type SqlCoreFacade private () =

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    /// <remarks>Immutable CLR options use the same source validation, Catalog and cancellation path as the historical overloads; they do not carry compiler authorization.</remarks>
    static member AnalyzeScript(
        sql: string,
        options: SqlScriptAnalysisOptions) : SqlScriptAnalysisResult =
        ArgumentNullException.ThrowIfNull(options)
        SqlCoreFacade.AnalyzeScript(
            sql, options.SourceDialect, options.InitialCatalog,
            options.SourceProfile, options.CancellationToken)

    /// <summary>Segment and classify source SQL using the selected dialect without authorizing or executing it.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>The source statement classifications, spans and parse diagnostics.</returns>
    static member ParseScript(
        sql: string,
        options: SqlScriptParseOptions) : SqlScriptParseResult =
        ArgumentNullException.ThrowIfNull(options)
        SqlCoreFacade.ParseScript(
            sql, options.SourceDialect, options.SourceProfile,
            options.CancellationToken)

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    /// <remarks>Static source classification only. This never binds, authorizes, renders, or executes SQL. Static Script analysis. Never opens a connection or produces a CompiledSqlCommand. Without an initial Catalog, the world is open and all unmentioned objects have UNKNOWN existence; callers must explicitly supply KnownEmpty() to assert that an empty catalog is a proven starting point. The initial catalog is open-world unless supplied explicitly by a caller.</remarks>
    static member AnalyzeScript(
        sql: string,
        sourceDialect: SqlAgentToolType) : SqlScriptAnalysisResult =
        SqlCoreFacade.AnalyzeScript(sql, sourceDialect, SqlCatalogState.Unknown(), null)

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    /// <remarks>Cancel static analysis cooperatively without affecting the existing no-token API. The initial catalog is open-world unless supplied explicitly by a caller.</remarks>
    static member AnalyzeScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        cancellationToken: CancellationToken) : SqlScriptAnalysisResult =
        SqlCoreFacade.AnalyzeScript(
            sql, sourceDialect, SqlCatalogState.Unknown(), null, cancellationToken)

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="initialCatalog">The caller-supplied starting virtual catalog; it is not a live database attestation.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    static member AnalyzeScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        initialCatalog: SqlCatalogState) : SqlScriptAnalysisResult =
        SqlCoreFacade.AnalyzeScript(sql, sourceDialect, initialCatalog, null)

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="initialCatalog">The caller-supplied starting virtual catalog; it is not a live database attestation.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    static member AnalyzeScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        initialCatalog: SqlCatalogState,
        cancellationToken: CancellationToken) : SqlScriptAnalysisResult =
        SqlCoreFacade.AnalyzeScript(
            sql, sourceDialect, initialCatalog, null, cancellationToken)

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="initialCatalog">The caller-supplied starting virtual catalog; it is not a live database attestation.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect. Null uses the applicable default or absence of evidence.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    static member AnalyzeScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        initialCatalog: SqlCatalogState,
        sourceProfile: SqlProviderCapabilityProfile | null) : SqlScriptAnalysisResult =
        SqlCoreFacade.AnalyzeScript(
            sql, sourceDialect, initialCatalog, sourceProfile, CancellationToken.None)

    /// <summary>Analyze source SQL and static catalog effects without producing an executable command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="initialCatalog">The caller-supplied starting virtual catalog; it is not a live database attestation.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect. Null uses the applicable default or absence of evidence.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The statement classifications, diagnostics and virtual catalog effects.</returns>
    static member AnalyzeScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        initialCatalog: SqlCatalogState,
        sourceProfile: SqlProviderCapabilityProfile | null,
        cancellationToken: CancellationToken) : SqlScriptAnalysisResult =
        ArgumentNullException.ThrowIfNull(sql)
        ArgumentNullException.ThrowIfNull(initialCatalog)
        match sourceProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile sourceDialect "sourceProfile" profile
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            RewriteScriptAnalyzer.analyze sql sourceDialect sourceProfile initialCatalog)

    /// <summary>Segment and classify source SQL using the selected dialect without authorizing or executing it.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <returns>The source statement classifications, spans and parse diagnostics.</returns>
    static member ParseScript(
        sql: string,
        sourceDialect: SqlAgentToolType) : SqlScriptParseResult =
        SqlCoreFacade.ParseScript(sql, sourceDialect, null)

    /// <summary>Segment and classify source SQL using the selected dialect without authorizing or executing it.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The source statement classifications, spans and parse diagnostics.</returns>
    static member ParseScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        cancellationToken: CancellationToken) : SqlScriptParseResult =
        SqlCoreFacade.ParseScript(sql, sourceDialect, null, cancellationToken)

    /// <summary>Segment and classify source SQL using the selected dialect without authorizing or executing it.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect. Null uses the applicable default or absence of evidence.</param>
    /// <returns>The source statement classifications, spans and parse diagnostics.</returns>
    static member ParseScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : SqlScriptParseResult =
        SqlCoreFacade.ParseScript(sql, sourceDialect, sourceProfile, CancellationToken.None)

    /// <summary>Segment and classify source SQL using the selected dialect without authorizing or executing it.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect. Null uses the applicable default or absence of evidence.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The source statement classifications, spans and parse diagnostics.</returns>
    static member ParseScript(
        sql: string,
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null,
        cancellationToken: CancellationToken) : SqlScriptParseResult =
        ArgumentNullException.ThrowIfNull(sql)
        match sourceProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile sourceDialect "sourceProfile" profile
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            RewriteScriptParser.parse sql sourceDialect sourceProfile)

    /// <summary>Compile a supported additive native DDL statement under the supplied compiler policy.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>The compiled DDL plan; not a live database or execution authorization.</returns>
    /// <remarks>Strictly additive, single-statement native DDL compilation ONLY. This is not physical schema validation, Host permission or approval.</remarks>
    static member CompileDdl(
        sql: string,
        options: DdlCompilationOptions) : CompiledDdlPlan =
        ArgumentNullException.ThrowIfNull(sql)
        ArgumentNullException.ThrowIfNull(options)
        if not (isNull options.SourceProfile) then
            FacadeCompile.validateProfile options.SourceDialect "sourceProfile" options.SourceProfile
        if not (isNull options.TargetProfile) then
            FacadeCompile.validateProfile options.TargetDialect "targetProfile" options.TargetProfile
        RewriteResourceBudget.withCancellation options.CancellationToken (fun () ->
            RewriteDdlCompiler.compile options sql)

    /// <summary>Attempt additive native DDL compilation, returning supported failure diagnostics.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>A typed result containing the compiled plan or failure diagnostics.</returns>
    /// <remarks>Cancellation propagates; grammar, validation and policy denials return diagnostics. Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryCompileDdl(
        sql: string,
        options: DdlCompilationOptions) : SqlCoreTryResult<CompiledDdlPlan> =
        FacadeResult.capture (fun () -> SqlCoreFacade.CompileDdl(sql, options))

    /// <summary>Compile a supported closed PostgreSQL multi-statement DDL batch.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>The compiled batch plan; not a guarantee of atomic execution.</returns>
    /// <remarks>Closed PostgreSQL multi-DDL compilation, never an atomic execution claim or permission. The shared Script lexer owns statement splitting.</remarks>
    static member CompileDdlBatch(
        sql: string,
        options: DdlCompilationOptions) : CompiledDdlBatchPlan =
        ArgumentNullException.ThrowIfNull(sql)
        ArgumentNullException.ThrowIfNull(options)
        if not (isNull options.SourceProfile) then
            FacadeCompile.validateProfile options.SourceDialect "sourceProfile" options.SourceProfile
        if not (isNull options.TargetProfile) then
            FacadeCompile.validateProfile options.TargetDialect "targetProfile" options.TargetProfile
        RewriteResourceBudget.withCancellation options.CancellationToken (fun () ->
            RewriteDdlCompiler.compileBatch options sql)

    /// <summary>Attempt supported DDL batch compilation.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>A typed result containing the compiled batch plan or failure diagnostics.</returns>
    /// <remarks>Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryCompileDdlBatch(
        sql: string,
        options: DdlCompilationOptions) : SqlCoreTryResult<CompiledDdlBatchPlan> =
        FacadeResult.capture (fun () -> SqlCoreFacade.CompileDdlBatch(sql, options))

    /// <summary>Project the effects of compiled DDL onto a static virtual catalog without accessing a database.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>The projected schema effects and diagnostics, not live schema attestation.</returns>
    /// <remarks>Read-only virtual-Catalog schema diff. A Known Catalog supplied by the caller is NEVER a live database proof and can never authorize DDL.</remarks>
    static member PreviewDdl(
        sql: string,
        options: DdlCompilationOptions) : DdlSchemaPreview =
        SqlCoreFacade.PreviewDdl(sql, options, SqlCatalogState.Unknown())

    /// <summary>Project the effects of compiled DDL onto a static virtual catalog without accessing a database.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <param name="initialCatalog">The caller-supplied starting virtual catalog; it is not a live database attestation.</param>
    /// <returns>The projected schema effects and diagnostics, not live schema attestation.</returns>
    static member PreviewDdl(
        sql: string,
        options: DdlCompilationOptions,
        initialCatalog: SqlCatalogState) : DdlSchemaPreview =
        ArgumentNullException.ThrowIfNull(sql)
        ArgumentNullException.ThrowIfNull(options)
        ArgumentNullException.ThrowIfNull(initialCatalog)
        RewriteResourceBudget.withCancellation options.CancellationToken (fun () ->
            RewriteResourceBudget.withCompilation (fun () ->
                let plan = SqlCoreFacade.CompileDdl(sql, options)
                RewriteResourceBudget.withStage "DdlPreview" SqlDiagnosticStage.SemanticValidation
                    (fun () -> RewriteDdlPreview.project plan initialCatalog)))

    /// <summary>Attempt a static preview of compiled DDL.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <returns>A typed result containing the preview or failure diagnostics.</returns>
    /// <remarks>Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryPreviewDdl(
        sql: string,
        options: DdlCompilationOptions) : SqlCoreTryResult<DdlSchemaPreview> =
        FacadeResult.capture (fun () -> SqlCoreFacade.PreviewDdl(sql, options))

    /// <summary>Attempt a static preview of compiled DDL.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="options">The options for this operation, including dialect, applicable policy or catalog, and cancellation.</param>
    /// <param name="initialCatalog">The caller-supplied starting virtual catalog; it is not a live database attestation.</param>
    /// <returns>A typed result containing the preview or failure diagnostics.</returns>
    /// <remarks>Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryPreviewDdl(
        sql: string,
        options: DdlCompilationOptions,
        initialCatalog: SqlCatalogState) : SqlCoreTryResult<DdlSchemaPreview> =
        FacadeResult.capture (fun () -> SqlCoreFacade.PreviewDdl(sql, options, initialCatalog))

    /// <summary>Compile a compatibility parsed query to a validated, parameterized target-dialect command.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        parsed: ParsedStatement,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy) : CompiledSqlCommand =
        SqlCoreFacade.CompileQuery(parsed, targetProvider, validationContext, executionPolicy, null)

    /// <summary>Compile a compatibility parsed query to a validated, parameterized target-dialect command.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider. Null uses the applicable default or absence of evidence.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        parsed: ParsedStatement,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        targetProfile: SqlProviderCapabilityProfile | null) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(parsed)
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        match parsed.SourceProfile with
        | null -> ()
        | sourceProfile -> FacadeCompile.validateProfile parsed.SourceDialect "sourceProfile" sourceProfile
        match targetProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile targetProvider "targetProfile" profile
        FacadeCompile.queryParsed parsed targetProvider targetProfile validationContext executionPolicy

    /// <summary>Compile a compatibility parsed mutation to a validated, parameterized target-dialect command.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <returns>The compiled mutation with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileDml(
        parsed: ParsedStatement,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext) : CompiledSqlCommand =
        SqlCoreFacade.CompileDml(parsed, targetProvider, validationContext, null, null, null)

    /// <summary>Compile a compatibility parsed mutation to a validated, parameterized target-dialect command.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="policy">The DML compiler policy controlling mutation safety. Null uses the applicable default or absence of evidence.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider. Null uses the applicable default or absence of evidence.</param>
    /// <param name="conflictTargetAssurance">Caller-supplied conflict-target evidence for supported cross-dialect mutation lowering. Null uses the applicable default or absence of evidence.</param>
    /// <returns>The compiled mutation with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileDml(
        parsed: ParsedStatement,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        policy: DmlCompilationPolicy | null,
        targetProfile: SqlProviderCapabilityProfile | null,
        conflictTargetAssurance: DmlConflictTargetAssurance | null) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(parsed)
        ArgumentNullException.ThrowIfNull(validationContext)
        match parsed.SourceProfile with
        | null -> ()
        | sourceProfile -> FacadeCompile.validateProfile parsed.SourceDialect "sourceProfile" sourceProfile
        match targetProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile targetProvider "targetProfile" profile
        FacadeCompile.dmlParsed
            parsed
            targetProvider
            targetProfile
            validationContext
            policy
            conflictTargetAssurance

    /// <summary>Compile a query to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        FacadeCompile.queryText
            sql
            sourceDialect
            targetProvider
            null
            null
            validationContext
            executionPolicy

    /// <summary>Compile a query to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider. Null uses the applicable default or absence of evidence.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        targetProfile: SqlProviderCapabilityProfile | null) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        match targetProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile targetProvider "targetProfile" profile
        FacadeCompile.queryText
            sql
            sourceDialect
            targetProvider
            null
            targetProfile
            validationContext
            executionPolicy

    /// <summary>Compile a query to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        sourceProfile: SqlProviderCapabilityProfile,
        targetProfile: SqlProviderCapabilityProfile) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        FacadeCompile.validateProfile sourceDialect "sourceProfile" sourceProfile
        FacadeCompile.validateProfile targetProvider "targetProfile" targetProfile
        FacadeCompile.queryText
            sql
            sourceDialect
            targetProvider
            sourceProfile
            targetProfile
            validationContext
            executionPolicy

    /// <summary>Compile a query and collect inspection facts from its bound source representation.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <returns>The compiled query and its inspection facts.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQueryWithFacts(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy) : CompiledQueryWithFacts =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        FacadeCompile.queryTextWithFacts sql sourceDialect targetProvider null null validationContext executionPolicy

    /// <summary>Compile a query and collect inspection facts from its bound source representation.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect. Null uses the applicable default or absence of evidence.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider. Null uses the applicable default or absence of evidence.</param>
    /// <returns>The compiled query and its inspection facts.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQueryWithFacts(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        sourceProfile: SqlProviderCapabilityProfile | null,
        targetProfile: SqlProviderCapabilityProfile | null) : CompiledQueryWithFacts =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(executionPolicy)
        match sourceProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile sourceDialect "sourceProfile" profile
        match targetProfile with
        | null -> ()
        | profile -> FacadeCompile.validateProfile targetProvider "targetProfile" profile
        FacadeCompile.queryTextWithFacts sql sourceDialect targetProvider sourceProfile targetProfile validationContext executionPolicy

    /// <summary>Compile a mutation to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <returns>The compiled mutation with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileDml(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(validationContext)
        FacadeCompile.dmlText
            sql
            sourceDialect
            targetProvider
            null
            null
            validationContext
            null
            null

    /// <summary>Compile a mutation to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="policy">The DML compiler policy controlling mutation safety.</param>
    /// <param name="sourceProfile">The caller-supplied source capability profile, matching the source dialect.</param>
    /// <param name="targetProfile">The caller-supplied target capability profile, matching the target provider.</param>
    /// <param name="conflictTargetAssurance">Caller-supplied conflict-target evidence for supported cross-dialect mutation lowering.</param>
    /// <returns>The compiled mutation with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileDml(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        policy: DmlCompilationPolicy,
        sourceProfile: SqlProviderCapabilityProfile,
        targetProfile: SqlProviderCapabilityProfile,
        conflictTargetAssurance: DmlConflictTargetAssurance) : CompiledSqlCommand =
        ArgumentNullException.ThrowIfNull(validationContext)
        ArgumentNullException.ThrowIfNull(policy)
        ArgumentNullException.ThrowIfNull(conflictTargetAssurance)
        FacadeCompile.validateProfile sourceDialect "sourceProfile" sourceProfile
        FacadeCompile.validateProfile targetProvider "targetProfile" targetProfile
        FacadeCompile.dmlText
            sql
            sourceDialect
            targetProvider
            sourceProfile
            targetProfile
            validationContext
            policy
            conflictTargetAssurance

    /// <summary>Attempt query compilation and return supported failure diagnostics.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <returns>A typed result containing the compiled query or failure diagnostics.</returns>
    /// <remarks>Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryCompileQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy) : SqlCoreTryResult<CompiledSqlCommand> =
        FacadeResult.capture (fun () ->
            SqlCoreFacade.CompileQuery(
                sql,
                sourceDialect,
                targetProvider,
                validationContext,
                executionPolicy))

    /// <summary>Attempt mutation compilation and return supported failure diagnostics.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <returns>A typed result containing the compiled mutation or failure diagnostics.</returns>
    /// <remarks>Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryCompileDml(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext) : SqlCoreTryResult<CompiledSqlCommand> =
        FacadeResult.capture (fun () ->
            SqlCoreFacade.CompileDml(
                sql,
                sourceDialect,
                targetProvider,
                validationContext))

    /// <summary>Compile a query to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Opt-in cancellation is scoped to this synchronous compiler attempt. The same validated F# pipeline remains the only producer of commands. Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        cancellationToken: CancellationToken) : CompiledSqlCommand =
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            SqlCoreFacade.CompileQuery(
                sql, sourceDialect, targetProvider, validationContext, executionPolicy))

    /// <summary>Compile a mutation to a validated, parameterized target-dialect command.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The compiled mutation with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileDml(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        cancellationToken: CancellationToken) : CompiledSqlCommand =
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            SqlCoreFacade.CompileDml(
                sql, sourceDialect, targetProvider, validationContext))

    /// <summary>Compile a compatibility parsed query to a validated, parameterized target-dialect command.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The compiled query with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileQuery(
        parsed: ParsedStatement,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        cancellationToken: CancellationToken) : CompiledSqlCommand =
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            SqlCoreFacade.CompileQuery(
                parsed, targetProvider, validationContext, executionPolicy))

    /// <summary>Compile a compatibility parsed mutation to a validated, parameterized target-dialect command.</summary>
    /// <param name="parsed">The compatibility parsed statement. Its current statement is the authoritative input; source SQL may be revalidated when required.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>The compiled mutation with parameters, fingerprint and compile evidence.</returns>
    /// <remarks>Compilation does not execute the command or grant host or database authorization.</remarks>
    static member CompileDml(
        parsed: ParsedStatement,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        cancellationToken: CancellationToken) : CompiledSqlCommand =
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            SqlCoreFacade.CompileDml(
                parsed, targetProvider, validationContext))

    /// <summary>Attempt query compilation and return supported failure diagnostics.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="executionPolicy">The query execution-plan policy, including any configured row cap.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>A typed result containing the compiled query or failure diagnostics.</returns>
    /// <remarks>Cancellation propagates as OperationCanceledException and is never represented as a failed SQL validation or ordinary Try result. Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryCompileQuery(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        executionPolicy: SqlExecutionPlanPolicy,
        cancellationToken: CancellationToken) : SqlCoreTryResult<CompiledSqlCommand> =
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            SqlCoreFacade.TryCompileQuery(
                sql, sourceDialect, targetProvider, validationContext, executionPolicy))

    /// <summary>Attempt mutation compilation and return supported failure diagnostics.</summary>
    /// <param name="sql">The source SQL text.</param>
    /// <param name="sourceDialect">The dialect used to interpret the source SQL.</param>
    /// <param name="targetProvider">The provider whose SQL dialect the compiler targets.</param>
    /// <param name="validationContext">The compiler validation context, including policy version and any supplied table or schema constraints.</param>
    /// <param name="cancellationToken">A token for cooperative cancellation of this synchronous operation.</param>
    /// <returns>A typed result containing the compiled mutation or failure diagnostics.</returns>
    /// <remarks>Cancellation is propagated rather than represented as an ordinary SQL failure.</remarks>
    static member TryCompileDml(
        sql: string,
        sourceDialect: SqlAgentToolType,
        targetProvider: SqlAgentToolType,
        validationContext: SqlPlanValidationContext,
        cancellationToken: CancellationToken) : SqlCoreTryResult<CompiledSqlCommand> =
        RewriteResourceBudget.withCancellation cancellationToken (fun () ->
            SqlCoreFacade.TryCompileDml(
                sql, sourceDialect, targetProvider, validationContext))
