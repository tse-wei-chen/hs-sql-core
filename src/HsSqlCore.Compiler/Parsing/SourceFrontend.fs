namespace HsSqlCore.Compiler.Rewrite

open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models

/// Shared profile-aware source frontend for raw SQL, scripts, DDL and inspection.
/// This layer never depends on CLR facade orchestration or target compilation.
module internal SourceFrontend =

    /// Reuse the same source-profile lexical contract for script segmentation.
    /// A permissive second lexer could otherwise reinterpret semicolons inside
    /// provider-specific string literals as statement boundaries.
    let tokenizeSourceValidated ending sql source (sourceProfile: SqlProviderCapabilityProfile | null) =
        RewriteCompilerDialect.sourceDialect source |> ignore
        RewriteLexer.scanWith ending (RewriteCompilerDialect.sourceLexicalSemantics source sourceProfile) sql

    /// The script frontend can recognize MySQL 'user'@'host' as an opaque
    /// DCL account spelling; raw SQL compilation remains strictly unchanged.
    let tokenizeScriptValidated ending sql source (sourceProfile: SqlProviderCapabilityProfile | null) =
        RewriteCompilerDialect.sourceDialect source |> ignore
        let lexical = RewriteCompilerDialect.sourceLexicalSemantics source sourceProfile
        if source = SqlAgentToolType.MySQL then
            RewriteLexer.scanWith ending { lexical with ScriptMySqlAccountSeparator = true } sql
        elif source = SqlAgentToolType.MsSqlServer then
            // GO is a client-side physical batch delimiter. A malformed prior
            // batch must not invalidate lexical scanning of later batches.
            // Query/Mutation statements are still lexed strictly in emit.
            RewriteLexer.scanWith ending { lexical with ScriptDeferUnclosedGrouping = true } sql
        else
            RewriteLexer.scanWith ending lexical sql

    let parseSourceValidated sql source (sourceProfile: SqlProviderCapabilityProfile | null) =
        RewriteParser.parseForWith
            (RewriteCompilerDialect.sourceSemantics source sourceProfile)
            (RewriteCompilerDialect.sourceDialect source)
            sql
