namespace HsSqlCore.Compiler.Rewrite

open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models

/// The source frontend exposes only profile-aware tokenization and parsing.
/// It never exposes script-specific lexical modes to normal SQL callers.
module internal SourceFrontend =
    val tokenizeSourceValidated: ending: RewriteLexer.TokenEnding -> sql: string -> source: SqlAgentToolType -> sourceProfile: (SqlProviderCapabilityProfile | null) -> RewriteLexer.Token[]
    val tokenizeScriptValidated: ending: RewriteLexer.TokenEnding -> sql: string -> source: SqlAgentToolType -> sourceProfile: (SqlProviderCapabilityProfile | null) -> RewriteLexer.Token[]
    val parseSourceValidated: sql: string -> source: SqlAgentToolType -> sourceProfile: (SqlProviderCapabilityProfile | null) -> Typestate.ParsedSql
