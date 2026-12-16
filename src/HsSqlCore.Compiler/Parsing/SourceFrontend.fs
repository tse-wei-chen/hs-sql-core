namespace HsSqlAgent.SqlCore.Rewrite

open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models

/// Shared profile-aware source frontend for raw SQL, scripts, DDL and inspection.
/// This layer never depends on CLR facade orchestration or target compilation.
module internal SourceFrontend =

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
