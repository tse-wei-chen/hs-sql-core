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

module internal ScriptDiagnostics =
    let diagnostic (syntax: SqlScriptStatementSyntax) code category message =
        SqlDiagnostic(code, SqlDiagnosticStage.SemanticValidation, category, message, syntax.Span)

/// Shared result construction for static schema analysis; never execution evidence.
module internal DdlAnalysisOutcomes =

    let changed (syntax: SqlScriptStatementSyntax) name operation certainty =
        SqlCatalogChange(name, operation, certainty, syntax.Span)

    let changedExact (syntax: SqlScriptStatementSyntax)
                             (name: SqlCatalogQualifiedName) operation certainty =
        SqlCatalogChange(
            name.DisplayName, operation, certainty, syntax.Span, null, name)

    let fail (state: SqlCatalogState) (syntax: SqlScriptStatementSyntax) message =
        let error = ScriptDiagnostics.diagnostic syntax "SQL_SCHEMA_SEMANTIC_INVALID" SqlDiagnosticCategory.Semantic message
        // A locally invalid DDL is rejected regardless of prior schema
        // state, but rejection must never promote an incomplete Catalog
        // into a known, closed-world proof. Keep a known rejection only
        // when the caller's current Catalog itself is completely known.
        let certainty =
            if state.Knowledge = SqlCatalogKnowledge.Known then
                SqlCatalogKnowledge.Known
            else SqlCatalogKnowledge.Unknown
        SqlStatementAnalysisStatus.Invalid, certainty,
        state, ([]: SqlCatalogChange list), [error]

    let exact (syntax: SqlScriptStatementSyntax) (name: SqlCatalogQualifiedName) operation (next: SqlCatalogState) =
        SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
        next, [changedExact syntax name operation SqlCatalogKnowledge.Known], ([]: SqlDiagnostic list)

    let dependencyUnproven (state: SqlCatalogState) (syntax: SqlScriptStatementSyntax) message =
        let unknown = RewriteCatalogModel.taintAll state
        let error =
            ScriptDiagnostics.diagnostic syntax "SQL_SCHEMA_DEPENDENCY_UNPROVEN"
                SqlDiagnosticCategory.Capability message
        SqlStatementAnalysisStatus.Unsupported, SqlCatalogKnowledge.Unknown,
        unknown,
        [changed syntax "*" SqlCatalogOperation.Indeterminate SqlCatalogKnowledge.Unknown],
        [error]
