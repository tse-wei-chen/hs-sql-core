namespace HsSqlAgent.SqlCore.Rewrite

open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models

/// The source frontend exposes only profile-aware tokenization and parsing.
/// It never exposes script-specific lexical modes to normal SQL callers.
module internal SourceFrontend =
    val tokenizeSourceValidated: sql: string -> source: SqlAgentToolType -> sourceProfile: (SqlProviderCapabilityProfile | null) -> RewriteLexer.Token list
    val tokenizeScriptValidated: sql: string -> source: SqlAgentToolType -> sourceProfile: (SqlProviderCapabilityProfile | null) -> RewriteLexer.Token list
    val parseSourceValidated: sql: string -> source: SqlAgentToolType -> sourceProfile: (SqlProviderCapabilityProfile | null) -> Typestate.ParsedSql
