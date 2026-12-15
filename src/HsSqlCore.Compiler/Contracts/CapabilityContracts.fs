
namespace HsSqlAgent.SqlCore.Models

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Globalization
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Core.Compilation

module internal CapabilityProfile =
    let versionAtLeast (actual: Version | null) (required: Version) =
        match actual with
        | null -> false
        | version -> version.CompareTo(required) >= 0

    let profileAtLeast
        (expectedProvider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (required: Version) =
        match profile with
        | null -> false
        | value when value.Provider <> expectedProvider -> false
        | value -> versionAtLeast value.ServerVersion required

type internal SqlServerConcatTargetMode =
    | Rejected = 0
    | PlusOperator = 1
    | NativePipes = 2

type internal SqlAggregateFilterPredicateFeature =
    | OuterReference = 0
    | Subquery = 1
    | WindowFunction = 2

type internal SqlCurrentTemporalKind =
    | Date = 0
    | Time = 1
    | Timestamp = 2

type internal SqlDateMathUnit =
    | Day
    | Week
    | Month
    | Quarter
    | Year
    | Hour
    | Minute
    | Second

module internal SqlDateMathUnit =
    let Keyword = function
        | SqlDateMathUnit.Day -> "DAY"
        | SqlDateMathUnit.Week -> "WEEK"
        | SqlDateMathUnit.Month -> "MONTH"
        | SqlDateMathUnit.Quarter -> "QUARTER"
        | SqlDateMathUnit.Year -> "YEAR"
        | SqlDateMathUnit.Hour -> "HOUR"
        | SqlDateMathUnit.Minute -> "MINUTE"
        | SqlDateMathUnit.Second -> "SECOND"

    let Parse(rawUnit: string, surfaceName: string) =
        match rawUnit.Trim().ToUpperInvariant() with
        | "DAY" | "DD" | "D" -> SqlDateMathUnit.Day
        | "WEEK" | "WK" | "WW" -> SqlDateMathUnit.Week
        | "MONTH" | "MM" | "M" -> SqlDateMathUnit.Month
        | "QUARTER" | "QQ" | "Q" -> SqlDateMathUnit.Quarter
        | "YEAR" | "YY" | "YYYY" -> SqlDateMathUnit.Year
        | "HOUR" | "HH" -> SqlDateMathUnit.Hour
        | "MINUTE" | "MI" | "N" -> SqlDateMathUnit.Minute
        | "SECOND" | "SS" | "S" -> SqlDateMathUnit.Second
        | _ ->
            raise (SqlCompilationException(
                "Unsupported " + surfaceName + " date-part unit '" + rawUnit + "'."))

[<Flags>]
type internal SqlSourceLexicalFeatures =
    | None = 0
    | HashLineComment = 1
    | DashDashCommentRequiresSeparator = 2
    | PostgresEscapeString = 4
    | PostgresDollarQuotedString = 8
    | OracleQuotedString = 16
    | DoubleQuotedIdentifierRequiresAnsiMode = 32
    | BacktickQuotedIdentifier = 64
    | BracketQuotedIdentifier = 128
    | HashPrefixedIdentifier = 256
    | BackslashSensitiveQuotedText = 512

type internal SqlSourceRowLimitGrammar =
    { SupportsLimitKeyword: bool
      SupportsLimitAll: bool
      SupportsCommaLimit: bool
      OffsetRequiresLimit: bool
      UsesStandardOffsetFetch: bool
      OffsetRowKeywordOptional: bool
      OffsetRequiresOrderBy: bool
      SupportsFetch: bool
      FetchRequiresPrecedingOffset: bool
      FetchCountOptional: bool
      FetchCountMustBePositive: bool
      SupportsTop: bool }

[<Sealed>]
type internal SqlSourceDialectGrammarContract(
    lexicalFeatures: SqlSourceLexicalFeatures,
    rowLimit: SqlSourceRowLimitGrammar) =
    member _.LexicalFeatures = lexicalFeatures
    member _.RowLimit = rowLimit
    member _.SupportsLexicalFeature(feature: SqlSourceLexicalFeatures) =
        (int lexicalFeatures &&& int feature) <> 0

module internal SqlSourceDialectGrammarRules =
    let For(sourceDialect: SqlAgentToolType) =
        let flags, rowLimit =
            match sourceDialect with
            | SqlAgentToolType.Postgres ->
                (SqlSourceLexicalFeatures.PostgresEscapeString ||| SqlSourceLexicalFeatures.PostgresDollarQuotedString),
                { SupportsLimitKeyword = true
                  SupportsLimitAll = true
                  SupportsCommaLimit = false
                  OffsetRequiresLimit = false
                  UsesStandardOffsetFetch = true
                  OffsetRowKeywordOptional = true
                  OffsetRequiresOrderBy = false
                  SupportsFetch = true
                  FetchRequiresPrecedingOffset = false
                  FetchCountOptional = true
                  FetchCountMustBePositive = false
                  SupportsTop = false }
            | SqlAgentToolType.MySQL ->
                (SqlSourceLexicalFeatures.HashLineComment
                 ||| SqlSourceLexicalFeatures.DashDashCommentRequiresSeparator
                 ||| SqlSourceLexicalFeatures.DoubleQuotedIdentifierRequiresAnsiMode
                 ||| SqlSourceLexicalFeatures.BacktickQuotedIdentifier
                 ||| SqlSourceLexicalFeatures.BackslashSensitiveQuotedText),
                { SupportsLimitKeyword = true
                  SupportsLimitAll = false
                  SupportsCommaLimit = true
                  OffsetRequiresLimit = true
                  UsesStandardOffsetFetch = false
                  OffsetRowKeywordOptional = false
                  OffsetRequiresOrderBy = false
                  SupportsFetch = false
                  FetchRequiresPrecedingOffset = false
                  FetchCountOptional = false
                  FetchCountMustBePositive = false
                  SupportsTop = false }
            | SqlAgentToolType.MsSqlServer ->
                (SqlSourceLexicalFeatures.BracketQuotedIdentifier ||| SqlSourceLexicalFeatures.HashPrefixedIdentifier),
                { SupportsLimitKeyword = false
                  SupportsLimitAll = false
                  SupportsCommaLimit = false
                  OffsetRequiresLimit = false
                  UsesStandardOffsetFetch = true
                  OffsetRowKeywordOptional = false
                  OffsetRequiresOrderBy = true
                  SupportsFetch = true
                  FetchRequiresPrecedingOffset = true
                  FetchCountOptional = false
                  FetchCountMustBePositive = true
                  SupportsTop = true }
            | SqlAgentToolType.Sqlite ->
                (SqlSourceLexicalFeatures.BacktickQuotedIdentifier ||| SqlSourceLexicalFeatures.BracketQuotedIdentifier),
                { SupportsLimitKeyword = true
                  SupportsLimitAll = false
                  SupportsCommaLimit = true
                  OffsetRequiresLimit = true
                  UsesStandardOffsetFetch = false
                  OffsetRowKeywordOptional = false
                  OffsetRequiresOrderBy = false
                  SupportsFetch = false
                  FetchRequiresPrecedingOffset = false
                  FetchCountOptional = false
                  FetchCountMustBePositive = false
                  SupportsTop = false }
            | SqlAgentToolType.Oracle ->
                SqlSourceLexicalFeatures.OracleQuotedString,
                { SupportsLimitKeyword = false
                  SupportsLimitAll = false
                  SupportsCommaLimit = false
                  OffsetRequiresLimit = false
                  UsesStandardOffsetFetch = true
                  OffsetRowKeywordOptional = false
                  OffsetRequiresOrderBy = false
                  SupportsFetch = true
                  FetchRequiresPrecedingOffset = false
                  FetchCountOptional = true
                  FetchCountMustBePositive = false
                  SupportsTop = false }
            | SqlAgentToolType.Firebird ->
                SqlSourceLexicalFeatures.None,
                { SupportsLimitKeyword = false
                  SupportsLimitAll = false
                  SupportsCommaLimit = false
                  OffsetRequiresLimit = false
                  UsesStandardOffsetFetch = true
                  OffsetRowKeywordOptional = false
                  OffsetRequiresOrderBy = false
                  SupportsFetch = true
                  FetchRequiresPrecedingOffset = false
                  FetchCountOptional = true
                  FetchCountMustBePositive = false
                  SupportsTop = false }
            | value -> raise (ArgumentOutOfRangeException("sourceDialect", value, "No source grammar contract."))
        SqlSourceDialectGrammarContract(flags, rowLimit)

    let UsesMySqlAnsiQuotedIdentifiers(sourceDialect: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) =
        if sourceDialect <> SqlAgentToolType.MySQL then false
        else
            match sourceProfile with
            | null -> false
            | profile when profile.Provider = SqlAgentToolType.MySQL ->
                profile.HasSessionMode("ANSI_QUOTES") || profile.HasSessionMode("ANSI")
            | _ -> false

    let UsesMySqlNoBackslashEscapes(sourceDialect: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) =
        if sourceDialect <> SqlAgentToolType.MySQL then false
        else
            match sourceProfile with
            | null -> false
            | profile when profile.Provider = SqlAgentToolType.MySQL ->
                profile.HasSessionMode("NO_BACKSLASH_ESCAPES")
            | _ -> false

module internal SqlConcatCapabilityRules =
    let private v14 = Version(14,0)
    let private v17 = Version(17,0)

    let SupportsMySqlPipesAsConcat(sourceDialect: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) =
        if sourceDialect <> SqlAgentToolType.MySQL then false
        else
            match sourceProfile with
            | null -> false
            | profile when profile.Provider = SqlAgentToolType.MySQL ->
                profile.HasSessionMode("PIPES_AS_CONCAT") || profile.HasSessionMode("ANSI")
            | _ -> false

    let SourceSemanticValidationError(sourceDialect: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.MySQL then
            "MySQL '||' semantics depend on PIPES_AS_CONCAT sql_mode; Core rejects the operator because session sql_mode is not part of the compilation plan."
        else null

    let RawSourceSyntaxError(sourceDialect: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.MsSqlServer then
            "Raw SQL Server source operator '||' remains fail-closed. SQL Server 2025 (17.x) introduces ANSI pipes concatenation, but Core has not yet declared a T-SQL 17.x source grammar/precedence contract."
        else null

    let private sqlServerPlusFallback (profile: SqlProviderCapabilityProfile) =
        match profile.GetSessionSetting("CONCAT_NULL_YIELDS_NULL") with
        | setting when String.Equals(setting, "ON", StringComparison.OrdinalIgnoreCase) ->
            SqlServerConcatTargetMode.PlusOperator
        | _ -> SqlServerConcatTargetMode.Rejected

    let EvaluateSqlServerTarget(targetProfile: SqlProviderCapabilityProfile | null) =
        match targetProfile with
        | null -> SqlServerConcatTargetMode.Rejected
        | profile when profile.Provider <> SqlAgentToolType.MsSqlServer ->
            SqlServerConcatTargetMode.Rejected
        | profile ->
            match profile.ServerVersion with
            | null -> sqlServerPlusFallback profile
            | version
                when version.CompareTo(v17) >= 0
                     && profile.CompatibilityLevel.HasValue
                     && profile.CompatibilityLevel.Value >= 170 ->
                SqlServerConcatTargetMode.NativePipes
            | version when version.CompareTo(v14) >= 0 ->
                SqlServerConcatTargetMode.PlusOperator
            | _ -> sqlServerPlusFallback profile

    let SqlServerTargetValidationError(targetProfile: SqlProviderCapabilityProfile | null) : string =
        let version, compatibility, concatNull =
            match targetProfile with
            | null -> "undeclared", "undeclared", "undeclared"
            | profile ->
                let version =
                    match profile.ServerVersion with
                    | null -> "undeclared"
                    | value -> value.ToString()
                let compatibility =
                    if profile.CompatibilityLevel.HasValue then string profile.CompatibilityLevel.Value
                    else "undeclared"
                let concatNull =
                    match profile.GetSessionSetting("CONCAT_NULL_YIELDS_NULL") with
                    | null -> "undeclared"
                    | value -> value
                version, compatibility, concatNull
        "SQL capability 'expression.concat' for SQL Server requires declared runtime proof. "
        + "ServerVersion 17.0+ with CompatibilityLevel 170+ uses native ANSI ||; "
        + "ServerVersion 14.0+ uses + because CONCAT_NULL_YIELDS_NULL is always ON; "
        + "older or undeclared versions require SessionSettings['CONCAT_NULL_YIELDS_NULL']='ON'. "
        + "Declared profile: ServerVersion=" + version + ", CompatibilityLevel=" + compatibility + ", CONCAT_NULL_YIELDS_NULL=" + concatNull + "."

module internal SqlIlikeCapabilityRules =
    let SupportsTarget(provider: SqlAgentToolType) = provider = SqlAgentToolType.Postgres
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.Postgres then null
        else "ILIKE is PostgreSQL-specific and is not valid for source dialect " + string sourceDialect + "."

module internal SqlDistinctFromCapabilityRules =
    let private sqlServerMinimumVersion = Version(16, 0)

    let private profileAtLeast
        (profile: SqlProviderCapabilityProfile | null)
        provider
        (minimum: Version) =
        CapabilityProfile.profileAtLeast provider profile minimum

    let SourceSyntaxValidationError(
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        match sourceDialect with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.Sqlite
        | SqlAgentToolType.Firebird -> null
        | SqlAgentToolType.MsSqlServer when
            profileAtLeast sourceProfile SqlAgentToolType.MsSqlServer sqlServerMinimumVersion ->
            null
        | SqlAgentToolType.MsSqlServer ->
            "SQL capability 'operator.is_distinct_from' requires SQL Server source ServerVersion 16.0+ (SQL Server 2022) for native IS [NOT] DISTINCT FROM syntax."
        | SqlAgentToolType.MySQL ->
            "MySQL source uses the native NULL-safe equality operator <=> instead of IS [NOT] DISTINCT FROM."
        | SqlAgentToolType.Oracle ->
            "Oracle source SQL has no declared native IS [NOT] DISTINCT FROM spelling in the Core source grammar."
        | value ->
            "SQL capability 'operator.is_distinct_from' is not declared for source dialect " + string value + "."

    let MySqlNullSafeEqualitySourceSyntaxValidationError(sourceDialect: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.MySQL then null
        else
            "MySQL native <=> NULL-safe equality spelling is not valid for declared source dialect "
            + string sourceDialect
            + "; the canonical null-safe comparison semantic must enter through that dialect's declared source grammar."

    let TargetValidationError(
        provider: SqlAgentToolType,
        targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        match provider with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MySQL
        | SqlAgentToolType.Sqlite
        | SqlAgentToolType.Oracle
        | SqlAgentToolType.Firebird -> null
        | SqlAgentToolType.MsSqlServer when
            profileAtLeast targetProfile SqlAgentToolType.MsSqlServer sqlServerMinimumVersion ->
            null
        | SqlAgentToolType.MsSqlServer ->
            "SQL capability 'operator.is_distinct_from' requires SQL Server target ServerVersion 16.0+ (SQL Server 2022) for native IS [NOT] DISTINCT FROM lowering."
        | value ->
            "SQL capability 'operator.is_distinct_from' is not supported by target provider " + string value + "."

module internal SqlIntervalLiteralCapabilityRules =
    let IsTargetSupported(provider: SqlAgentToolType) = provider = SqlAgentToolType.Postgres
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.Postgres then null
        else
            "INTERVAL 'literal' is not valid for declared source dialect " + string sourceDialect
            + " in the Core source capability profile. Core models this interval-literal shape as PostgreSQL source syntax; other dialect interval forms require their own structured translation contract."

module internal SqlQuotedFunctionCapabilityRules =
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        match sourceDialect with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MySQL
        | SqlAgentToolType.MsSqlServer
        | SqlAgentToolType.Sqlite
        | SqlAgentToolType.Oracle
        | SqlAgentToolType.Firebird -> null
        | value -> "Quoted function identifiers are not modeled for source dialect " + string value + "."

    let TargetValidationError(sourceDialect: SqlAgentToolType, provider: SqlAgentToolType) : string | null =
        if sourceDialect = provider then null
        else
            "SQL capability 'function.quoted_identifier' preserves provider-native quoted function identity only when source and target providers match. "
            + "Quoted function identity is provider-bound because delimiter, case-folding, and namespace resolution semantics differ across providers. "
            + "Source provider is " + string sourceDialect + "; target provider is " + string provider + "."

module internal SqlQualifiedFunctionCapabilityRules =
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        match sourceDialect with
        | SqlAgentToolType.Sqlite ->
            "SQL capability 'function.qualified' is not valid for SQLite source grammar; scalar function calls use an unqualified function-name."
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MySQL
        | SqlAgentToolType.MsSqlServer
        | SqlAgentToolType.Oracle
        | SqlAgentToolType.Firebird -> null
        | value ->
            "SQL capability 'function.qualified' is not modeled for source dialect " + string value + "."

    let TargetValidationError(sourceDialect: SqlAgentToolType, provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.Sqlite then
            "SQL capability 'function.qualified' is not supported by SQLite target grammar; scalar function calls use an unqualified function-name."
        elif sourceDialect = provider then null
        else
            "SQL capability 'function.qualified' preserves provider-native function namespace identity only when source and target providers match. "
            + "Qualified function identity is provider-bound and is not silently reinterpreted across database/schema/package namespaces. "
            + "Source provider is " + string sourceDialect + "; target provider is " + string provider + "."

module internal SqlModuloCapabilityRules =
    let private usesFunction provider = provider = SqlAgentToolType.Oracle || provider = SqlAgentToolType.Firebird
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        if usesFunction sourceDialect then
            "Operator '%' is not valid portable source syntax for " + string sourceDialect + "; use the provider's MOD function instead."
        else null

module internal SqlNullOrderingCapabilityRules =
    let RequiresTargetRewrite(provider: SqlAgentToolType) =
        provider = SqlAgentToolType.MySQL || provider = SqlAgentToolType.MsSqlServer

    let SourceValidationError(sourceDialect: SqlAgentToolType, nullOrdering: HsSqlAgent.SqlCore.Core.Ast.NullOrderingKind) : string | null =
        if nullOrdering = HsSqlAgent.SqlCore.Core.Ast.NullOrderingKind.Default || not (RequiresTargetRewrite sourceDialect) then null
        else
            let modifier = if nullOrdering = HsSqlAgent.SqlCore.Core.Ast.NullOrderingKind.First then "NULLS FIRST" else "NULLS LAST"
            "ORDER BY modifier '" + modifier + "' is not valid for declared source dialect "
            + string sourceDialect + " in the Core source capability profile."

module internal SqlStandaloneTimeCapabilityRules =
    let TargetValidationError(provider: SqlAgentToolType) : string | null =
        if provider <> SqlAgentToolType.Oracle then null
        else "Oracle has no standalone TIME data type. SQL capability 'literal.time' is not supported by provider Oracle for this Core plan."
