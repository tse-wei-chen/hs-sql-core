namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open HsSqlCore.Compiler.Catalog
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Script
open HsSqlCore.Compiler.Rewrite.RewriteSchemaAnalyzer
open HsSqlCore.Compiler.Rewrite.RewriteViewJoinProof

/// Statement-order coordinator. A Catalog is simulated, not queried or
/// executed; neither successful analysis nor a known Catalog authorizes SQL.
module internal RewriteScriptAnalyzer =

    let private readOnly (items: seq<'T>) : IReadOnlyList<'T> =
        (items |> Seq.toArray |> Array.AsReadOnly) :> IReadOnlyList<'T>

    let analyze sql sourceDialect (sourceProfile: SqlProviderCapabilityProfile | null) (initial: SqlCatalogState) =
        if Object.ReferenceEquals(initial, null) then nullArg "initialCatalog"
        RewriteResourceBudget.withCompilation (fun () ->
            let parsed, parsedDocuments = RewriteScriptParser.parseForAnalysis sql sourceDialect sourceProfile
            let results = ResizeArray<SqlStatementAnalysis>()
            let errors = ResizeArray<SqlDiagnostic>()
            let mutable current = initial
            let mutable transaction = RewriteTransactionAnalyzer.Outside
            let mutable session = RewriteSessionAnalyzer.initial sourceDialect sourceProfile

            RewriteResourceBudget.withStage "ScriptAnalysis" SqlDiagnosticStage.SemanticValidation (fun () ->
                for statementIndex = 0 to parsed.Statements.Count - 1 do
                    RewriteResourceBudget.checkpoint ()
                    let syntax = parsed.Statements.[statementIndex]
                    let typed = parsedDocuments.[statementIndex]
                    let mutable boundForEffects : Typestate.BoundSql option = None
                    let mutable boundPhysicalIdentifiers : HsSqlCore.Compiler.SqlSyntax.Identifier list = []
                    let before = current
                    let transactionBefore = RewriteTransactionAnalyzer.status transaction
                    let sessionBefore = RewriteSessionAnalyzer.snapshot session
                    let mutable securityIntents : SqlSecurityIntent list = []
                    let mutable securityDependencies : SqlSecurityDependency list = []
                    let mutable utilityIntents : SqlUtilityIntent list = []
                    let mutable proceduralIntents : SqlProceduralIntent list = []
                    let mutable proceduralDefinitions : SqlProceduralDefinition list = []
                    let mutable sessionOperation = SqlStatementEffectOperation.Unknown
                    let mutable controlOperation = SqlTransactionControlOperation.None
                    let mutable controlSavepointName : string | null = null
                    let mutable rollbackTarget : int option = None
                    let mutable sourceMatchCardinality =
                        if syntax.Kind = SqlScriptStatementKind.Mutation then
                            SqlMutationSourceMatchCardinality.Unverified
                        else SqlMutationSourceMatchCardinality.NotApplicable
                    let status, effects, certainty, bindingStatus, nameStatus, typeStatus, next, changes, diagnostics =
                        if syntax.Status = SqlScriptParseStatus.Invalid then
                            SqlStatementAnalysisStatus.Invalid, SqlEffectKind.None,
                            SqlCatalogKnowledge.Unknown, SqlCatalogBindingStatus.Rejected,
                            SqlCatalogBindingStatus.Rejected, SqlCatalogBindingStatus.NotApplicable, current, [],
                            (if Object.ReferenceEquals(syntax.Diagnostic, null) then []
                             else [nonNull syntax.Diagnostic])
                        elif syntax.Kind = SqlScriptStatementKind.Transaction then
                            let status, certainty, next, nextSession, newTransaction, changes, diagnostics, parsedControl, target, parsedSavepoint =
                                RewriteTransactionAnalyzer.analyze
                                    sourceDialect sourceProfile current session transaction statementIndex syntax
                            controlOperation <- parsedControl
                            controlSavepointName <- parsedSavepoint
                            rollbackTarget <- target
                            // A transaction boundary or savepoint rollback is
                            // responsible for BOTH catalog and session state.
                            // No separate coordinator-side rollback heuristic.
                            transaction <- newTransaction
                            session <- nextSession
                            let effects =
                                if changes.IsEmpty then SqlEffectKind.ChangeTransaction
                                else SqlEffectKind.ChangeTransaction ||| SqlEffectKind.ChangeSchema
                            status, effects, certainty, SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable, SqlCatalogBindingStatus.NotApplicable,
                            next, changes, diagnostics
                        elif syntax.Kind = SqlScriptStatementKind.Security then
                            let status, intents, dependencies, diagnostics =
                                RewriteResourceBudget.withStage "SecurityAnalysis" SqlDiagnosticStage.SemanticValidation (fun () ->
                                    RewriteSecurityAnalyzer.analyze sourceDialect sourceProfile syntax)
                            securityIntents <- intents
                            securityDependencies <- dependencies
                            status, SqlEffectKind.ChangePermissions, SqlCatalogKnowledge.Unknown,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            current, ([]: SqlCatalogChange list), diagnostics
                        elif syntax.Kind = SqlScriptStatementKind.Utility then
                            let status, intents, next, diagnostics =
                                RewriteUtilityAnalyzer.analyze sourceDialect sourceProfile current syntax
                            utilityIntents <- intents
                            let flags =
                                intents |> List.fold (fun all item -> all ||| item.PotentialEffects)
                                    SqlEffectKind.Administrative
                            let flags =
                                if status = SqlStatementAnalysisStatus.Unsupported
                                   || status = SqlStatementAnalysisStatus.Invalid then
                                    flags ||| SqlEffectKind.UnknownEffects
                                else flags
                            status, flags, SqlCatalogKnowledge.Unknown,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            next, ([]: SqlCatalogChange list), diagnostics
                        elif syntax.Kind = SqlScriptStatementKind.Procedural then
                            let status, intents, definitions, next, diagnostics =
                                RewriteResourceBudget.withStage "ProceduralAnalysis" SqlDiagnosticStage.SemanticValidation (fun () ->
                                    RewriteProceduralAnalyzer.analyze sourceDialect sourceProfile current syntax)
                            proceduralIntents <- intents
                            proceduralDefinitions <- definitions
                            // Stored procedures may change rows, schema, session,
                            // transaction boundaries or permissions. Neither CALL
                            // syntax nor a procedure header proves the body.
                            let flags =
                                SqlEffectKind.ReadData ||| SqlEffectKind.WriteData
                                ||| SqlEffectKind.ChangeSchema ||| SqlEffectKind.ChangePermissions
                                ||| SqlEffectKind.ChangeTransaction ||| SqlEffectKind.ChangeSession
                                ||| SqlEffectKind.Administrative ||| SqlEffectKind.UnknownEffects
                            let flags =
                                if not definitions.IsEmpty then
                                    // Creating a routine changes metadata;
                                    // statements in its body have NOT run.
                                    SqlEffectKind.ChangeSchema ||| SqlEffectKind.UnknownEffects
                                else flags
                            status, flags, SqlCatalogKnowledge.Unknown,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            next, ([]: SqlCatalogChange list), diagnostics
                        elif syntax.Kind = SqlScriptStatementKind.Session then
                            let analyzedStatus, analyzedCertainty, analyzedSession, analyzedCatalog, diagnostics, operation =
                                RewriteSessionAnalyzer.analyze sourceDialect sourceProfile session current syntax
                            // A recognized SET/USE is syntax evidence, not proof
                            // that it took effect in an unproven transaction
                            // (for example, one that might already be aborted).
                            // Keep the typed operation but never re-mint a
                            // known Session/Catalog premise while Transaction
                            // remains Unknown. Unsupported syntax already
                            // invalidates these premises in the analyzer.
                            let status, certainty, nextSession, nextCatalog =
                                if transactionBefore = SqlTransactionState.Unknown
                                   && analyzedStatus <> SqlStatementAnalysisStatus.Unsupported then
                                    SqlStatementAnalysisStatus.PartiallyAnalyzed,
                                    SqlCatalogKnowledge.Unknown,
                                    RewriteSessionAnalyzer.unknown,
                                    RewriteCatalogModel.taintAll analyzedCatalog
                                else
                                    analyzedStatus, analyzedCertainty, analyzedSession, analyzedCatalog
                            session <- nextSession
                            sessionOperation <- operation
                            let sessionEffects =
                                if status = SqlStatementAnalysisStatus.PartiallyAnalyzed then
                                    SqlEffectKind.ChangeSession ||| SqlEffectKind.UnknownEffects
                                else SqlEffectKind.ChangeSession
                            status, sessionEffects, certainty,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            nextCatalog, ([]: SqlCatalogChange list), diagnostics
                        elif syntax.Kind = SqlScriptStatementKind.Schema
                             && sourceDialect = SqlAgentToolType.MySQL
                             && transactionBefore = SqlTransactionState.Active then
                            // MySQL non-temporary DDL implicitly commits, but
                            // temporary-table variants and storage engines
                            // have distinct rules. Do not run the generic DDL
                            // virtual-Catalog mutation then pretend an outer
                            // ROLLBACK can restore its original state.
                            let warning =
                                ScriptDiagnostics.diagnostic syntax "SQL_TRANSACTION_IMPLICIT_COMMIT_UNPROVEN"
                                    SqlDiagnosticCategory.Capability
                                    "MySQL DDL may cause an implicit commit or use nontransactional storage; transaction/catalog rollback proof is invalid."
                            SqlStatementAnalysisStatus.Unsupported,
                            SqlEffectKind.ChangeSchema ||| SqlEffectKind.ChangeTransaction
                                ||| SqlEffectKind.UnknownEffects,
                            SqlCatalogKnowledge.Unknown,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable,
                            RewriteCatalogModel.taintAll current,
                            ([]: SqlCatalogChange list), [warning]
                        elif syntax.Kind = SqlScriptStatementKind.Schema then
                            let status, certainty, next, changes, diagnostics =
                                DdlAnalysis.analyze sourceDialect sourceProfile (RewriteSessionAnalyzer.scope session) current syntax
                            let ddlEffect =
                                match changes with
                                | [change] when change.Operation = SqlCatalogOperation.TruncateTable -> SqlEffectKind.WriteData
                                | _ -> SqlEffectKind.ChangeSchema
                            let effects =
                                if sourceDialect = SqlAgentToolType.Oracle
                                   || sourceDialect = SqlAgentToolType.MySQL then
                                    // Oracle and non-temporary MySQL DDL implicitly
                                    // commit even outside an explicit BEGIN.
                                    // The static Outside context cannot prove
                                    // that a MySQL session has autocommit enabled.
                                    // Runtime DML effects remain unproven.
                                    ddlEffect ||| SqlEffectKind.ChangeTransaction
                                else ddlEffect
                            status, effects, certainty, SqlCatalogBindingStatus.NotApplicable,
                            SqlCatalogBindingStatus.NotApplicable, SqlCatalogBindingStatus.NotApplicable,
                            next, changes, diagnostics
                        else
                            let effects =
                                match syntax.Kind with
                                | SqlScriptStatementKind.Query -> SqlEffectKind.ReadData
                                | SqlScriptStatementKind.Mutation -> SqlEffectKind.WriteData
                                | SqlScriptStatementKind.Security -> SqlEffectKind.ChangePermissions
                                | SqlScriptStatementKind.Transaction -> SqlEffectKind.ChangeTransaction
                                | SqlScriptStatementKind.Session -> SqlEffectKind.ChangeSession
                                | SqlScriptStatementKind.Utility -> SqlEffectKind.Administrative
                                | _ -> SqlEffectKind.None
                            let bindingStatus, nameStatus, typeStatus, status, certainty, catalogErrors =
                                if syntax.Status = SqlScriptParseStatus.Parsed
                                   && (syntax.Kind = SqlScriptStatementKind.Query
                                       || syntax.Kind = SqlScriptStatementKind.Mutation) then
                                    let document =
                                        match typed with
                                        | Some parsed -> parsed
                                        | None -> invalidOp "Parsed Script statement is missing its typed AST."
                                    let binding, names, types, state, certainty, diagnostics, matchProof =
                                        RewriteCatalogBinding.verify sourceDialect sourceProfile
                                            (RewriteSessionAnalyzer.scope session) current syntax document
                                            (fun bound identifiers ->
                                                boundForEffects <- Some bound
                                                boundPhysicalIdentifiers <- identifiers)
                                    sourceMatchCardinality <- matchProof
                                    binding, names, types, state, certainty, diagnostics
                                else
                                    SqlCatalogBindingStatus.NotApplicable,
                                    SqlCatalogBindingStatus.NotApplicable,
                                    SqlCatalogBindingStatus.NotApplicable,
                                    SqlStatementAnalysisStatus.Unsupported,
                                    SqlCatalogKnowledge.Unknown,
                                    []
                            let next =
                                if syntax.Kind = SqlScriptStatementKind.Procedural
                                   || syntax.Kind = SqlScriptStatementKind.Unknown then
                                    RewriteCatalogModel.taintAll current
                                else current
                            let diagnostics =
                                let parserDiagnostics =
                                    if Object.ReferenceEquals(syntax.Diagnostic, null) then []
                                    else [nonNull syntax.Diagnostic]
                                parserDiagnostics @ catalogErrors
                            status, effects, certainty, bindingStatus, nameStatus, typeStatus, next, [], diagnostics
                    // Unrecognized or invalid SQL has no exhaustive effect proof.
                    // Apply the same conservative flag to every family before
                    // transaction provenance and structured details are derived.
                    // This never promotes a statement to Analyzed or authorizes SQL.
                    let effects =
                        if status = SqlStatementAnalysisStatus.Unsupported
                           || status = SqlStatementAnalysisStatus.Invalid then
                            effects ||| SqlEffectKind.UnknownEffects
                        else effects
                    // Only opaque, potentially executing families lose the
                    // static Outside premise. Unsupported DDL/DCL/Session and
                    // unknown SQL have unmodeled transaction behavior; routine
                    // calls and executing utilities may run transaction control
                    // indirectly. A syntactically invalid statement has no
                    // modeled execution, and planning-only EXPLAIN remains safe.
                    let outsideBoundaryUnproven =
                        if status = SqlStatementAnalysisStatus.Invalid then false
                        else
                            match syntax.Kind with
                            | SqlScriptStatementKind.Unknown
                            | SqlScriptStatementKind.Procedural -> true
                            | SqlScriptStatementKind.Session
                            | SqlScriptStatementKind.Schema
                            | SqlScriptStatementKind.Security ->
                                status = SqlStatementAnalysisStatus.Unsupported
                            | SqlScriptStatementKind.Utility ->
                                status = SqlStatementAnalysisStatus.Unsupported
                                || (utilityIntents |> List.exists (fun intent ->
                                    intent.ExecutionMode <> SqlUtilityExecutionMode.PlanningOnly))
                            | _ -> false
                    let nextTransaction =
                        RewriteTransactionAnalyzer.invalidateIfUnproven
                            sourceDialect transaction syntax.Kind status outsideBoundaryUnproven
                    let transactionAfter = RewriteTransactionAnalyzer.status nextTransaction
                    let stateBecameUnknown =
                        transactionBefore = SqlTransactionState.Active
                        && transactionAfter = SqlTransactionState.Unknown
                    let outsideProofLost =
                        transactionBefore = SqlTransactionState.Outside
                        && transactionAfter = SqlTransactionState.Unknown
                        && syntax.Kind <> SqlScriptStatementKind.Transaction
                    let transactionProofLost = stateBecameUnknown || outsideProofLost
                    transaction <- nextTransaction
                    // An Unsupported statement can change Session state even
                    // if its surface family is not Session (e.g. DISCARD ALL
                    // or ALTER SESSION). A procedure invocation and an
                    // executing utility also have opaque Session side effects.
                    // Pure EXPLAIN planning and parsed-but-invalid syntax do
                    // not invent a session transition.
                    let sessionUnproven =
                        status = SqlStatementAnalysisStatus.Unsupported
                        || (syntax.Kind = SqlScriptStatementKind.Procedural
                            && not proceduralIntents.IsEmpty)
                        || (syntax.Kind = SqlScriptStatementKind.Utility
                            && (utilityIntents |> List.exists (fun intent ->
                                intent.ExecutionMode <> SqlUtilityExecutionMode.PlanningOnly)))
                    if transactionProofLost || sessionUnproven then
                        session <- RewriteSessionAnalyzer.unknown
                    let after =
                        if transactionProofLost then RewriteCatalogModel.taintAll next else next
                    let additionalErrors =
                        if stateBecameUnknown then
                            [ScriptDiagnostics.diagnostic syntax "SQL_TRANSACTION_CONTEXT_UNPROVEN" SqlDiagnosticCategory.Capability
                                "An unproven statement or failure has invalidated the transaction-state and Catalog proofs."]
                        else []
                    let allDiagnostics = diagnostics @ additionalErrors
                    // Semantic grammar/analysis may be recognized even while
                    // the input transaction state is unproven (notably Oracle
                    // COMMIT/ROLLBACK). Recognition does not re-establish
                    // certainty for the enclosing statement or its effects.
                    let runtimeCertainty =
                        if transactionProofLost
                           || transactionBefore = SqlTransactionState.Unknown then
                            SqlCatalogKnowledge.Unknown
                        else certainty
                    let provenance =
                        RewriteResourceBudget.withStage "TransactionProvenance" SqlDiagnosticStage.SemanticValidation (fun () ->
                            RewriteTransactionProvenance.describe
                                sourceDialect syntax status runtimeCertainty effects
                                transactionBefore (RewriteTransactionAnalyzer.status transaction)
                                controlOperation controlSavepointName rollbackTarget
                                (readOnly allDiagnostics))
                    current <- after
                    for item in allDiagnostics do errors.Add item
                    let detailedEffects, effectCoverage =
                        RewriteResourceBudget.withStage "ScriptEffects" SqlDiagnosticStage.SemanticValidation (fun () ->
                            RewriteStatementEffects.describe sourceDialect sourceProfile syntax
                                status runtimeCertainty effects (readOnly changes)
                                (readOnly securityIntents) (readOnly securityDependencies)
                                (readOnly utilityIntents) (readOnly proceduralIntents)
                                (readOnly proceduralDefinitions) sessionOperation provenance
                                typed boundForEffects)
                    let boundObjectAccesses =
                        RewriteResourceBudget.withStage "ScriptDependencyBinding"
                            SqlDiagnosticStage.Binding (fun () ->
                                RewriteStatementEffects.boundObjectAccesses
                                    syntax nameStatus before sessionBefore
                                    boundForEffects boundPhysicalIdentifiers)
                    results.Add(
                        SqlStatementAnalysis(
                            syntax, status, effects,
                            runtimeCertainty,
                            bindingStatus, nameStatus, typeStatus, before, after,
                            transactionBefore, RewriteTransactionAnalyzer.status transaction,
                            sessionBefore, RewriteSessionAnalyzer.snapshot session,
                            readOnly changes, detailedEffects, effectCoverage,
                            readOnly securityIntents, readOnly securityDependencies,
                            readOnly utilityIntents, readOnly proceduralIntents,
                            readOnly proceduralDefinitions,
                            provenance, sourceMatchCardinality,
                            readOnly boundObjectAccesses, readOnly allDiagnostics)))
            SqlScriptAnalysisResult(
                readOnly results, readOnly errors, current,
                RewriteTransactionAnalyzer.status transaction,
                RewriteSessionAnalyzer.snapshot session))
