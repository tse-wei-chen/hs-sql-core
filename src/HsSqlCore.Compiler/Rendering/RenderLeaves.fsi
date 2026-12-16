namespace HsSqlAgent.SqlCore.Rewrite

open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Rewrite.CoreModel
open HsSqlAgent.SqlCore.Rewrite.RenderSupport

/// Non-recursive provider leaf emission. Keep scalar conversion and
/// identifier quoting implementation details out of the consuming modules.
module internal RenderLeaves =
    val renderIdentifier: ctx: RenderContext -> identifier: Identifier -> SqlDocument
    val renderAlias: ctx: RenderContext -> alias: IdentifierPart -> SqlDocument
    val renderFunctionName: ctx: RenderContext -> functionName: FunctionName -> SqlDocument
    val quoteSqlLiteral: ctx: RenderContext -> value: string -> SqlDocument
    val tableAliasPrefix: Provider -> string
    val providerTool: Provider -> SqlAgentToolType
    val capabilityError: provider: Provider -> capability: string -> string
    val renderLiteral: ctx: RenderContext -> value: ScalarValue -> string
    val renderLikeEscape: provider: Provider -> escape: LikeEscape -> string
    val binaryText: BinaryOperator -> string
    val joinText: JoinKind -> string
    val naturalJoinText: OnJoinKind -> string
    val setText: provider: Provider -> operator: SetOperator -> string
    val frameBoundText: WindowFrameBound -> string
