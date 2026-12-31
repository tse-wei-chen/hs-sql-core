namespace HsSqlCore.Compiler.Models

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Globalization
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Core.Compilation

module internal SqlTableClauseRules =
    let private versionError id provider (profile: SqlProviderCapabilityProfile | null) (minimum: Version) : string | null =
        match profile with
        | null -> null
        | p when isNull p.ServerVersion || nonNull p.ServerVersion >= minimum -> null
        | _ -> "SQL capability '" + id + "' requires " + string provider + " " + string minimum + "+."

    let sampleError provider (profile: SqlProviderCapabilityProfile | null) : string | null =
        let id = "select.tablesample"
        match provider with
        | SqlAgentToolType.Postgres -> versionError id provider profile (Version(9,5))
        | SqlAgentToolType.MsSqlServer -> versionError id provider profile (Version(9,0))
        | SqlAgentToolType.Oracle -> null
        | SqlAgentToolType.MySQL ->
            if CapabilityProfile.profileAtLeast provider profile (Version(8,4))
               && (nonNull profile).GetSessionSetting("MYSQL_HEATWAVE") = "1" then null
            else "TABLESAMPLE requires a MySQL 8.4+ profile with MYSQL_HEATWAVE=1 for the secondary engine."
        | _ -> "Table sampling is not supported for " + string provider + "."

    let rotationError provider profile : string | null =
        match provider with
        | SqlAgentToolType.MsSqlServer -> versionError "select.pivot" provider profile (Version(9,0))
        | SqlAgentToolType.Oracle -> versionError "select.pivot" provider profile (Version(11,0))
        | _ -> "PIVOT and UNPIVOT are native only to SQL Server and Oracle."

module internal SqlJoinCapabilityRules =
    let private sqliteMin = Version(3,39)
    let private normalize (kind: string) = kind.Trim().ToUpperInvariant()
    let private sqliteError (kind: string) (profile: SqlProviderCapabilityProfile | null) (side: string) : string | null =
        let cap = if kind = "RIGHT" then "join.right" else "join.full"
        match profile with
        | null ->
            "SQL capability '" + cap + "' requires a declared SQLite " + side + " capability profile with ServerVersion 3.39+."
        | value ->
            match value.ServerVersion with
            | null ->
                "SQL capability '" + cap + "' requires a declared SQLite " + side + " capability profile with ServerVersion 3.39+."
            | version when version.CompareTo(sqliteMin) < 0 ->
                "SQL capability '" + cap + "' requires SQLite " + side + " ServerVersion 3.39+; declared version is " + version.ToString() + "."
            | _ -> (null : string | null)

    let SourceValidationError(joinKind: string, sourceDialect: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        let kind = normalize joinKind
        if kind = "FULL" && sourceDialect = SqlAgentToolType.MySQL then
            "Raw MySQL FULL OUTER JOIN is not valid source syntax. SQL capability 'join.full' is not supported by source provider MySQL."
        elif sourceDialect = SqlAgentToolType.Sqlite && (kind = "RIGHT" || kind = "FULL") then sqliteError kind sourceProfile "source"
        else null

    let TargetValidationError(joinKind: string, provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        let kind = normalize joinKind
        if kind = "FULL" && provider = SqlAgentToolType.MySQL then
            "SQL capability 'join.full' is not supported by provider MySQL for this Core plan."
        elif provider = SqlAgentToolType.Sqlite && (kind = "RIGHT" || kind = "FULL") then sqliteError kind targetProfile "target"
        else null

/// Native SQL Server CTE-prefixed mutations entered the language in
/// SQL Server 2005. Explicit older source/target versions must fail closed.
module internal SqlSqlServerWithMutationCteCapabilityRules =
    let MinimumVersion = Version(9, 0)

    let private validationError (provider: SqlAgentToolType)
                                (profile: SqlProviderCapabilityProfile | null)
                                (side: string) : string | null =
        if provider <> SqlAgentToolType.MsSqlServer then null
        else
            match profile with
            | null -> null
            | p when isNull p.ServerVersion -> null
            | p when (nonNull p.ServerVersion).CompareTo(MinimumVersion) >= 0 -> null
            | p ->
                "SQL capability 'sqlserver.with_mutation_cte' requires SQL Server "
                + side + " ServerVersion " + string MinimumVersion
                + "+; declared version is " + string p.ServerVersion + "."

    let SourceValidationError(provider, sourceProfile) =
        validationError provider sourceProfile "source"

    let TargetValidationError(provider, targetProfile) =
        validationError provider targetProfile "target"

/// An explicit MySQL version must never silently turn an unsupported ordinary
/// CTE into a parsed/compiled statement. Missing profiles retain the legacy
/// permissive contract; declaring a version below 8.0.1 rejects the syntax.
module internal SqlMySqlOrdinaryCteCapabilityRules =
    let MinimumVersion = Version(8, 0, 1)

    let private validationError (provider: SqlAgentToolType)
                                (profile: SqlProviderCapabilityProfile | null)
                                (side: string) : string | null =
        if provider <> SqlAgentToolType.MySQL then null
        else
            match profile with
            | null -> null
            | p when isNull p.ServerVersion -> null
            | p when (nonNull p.ServerVersion).CompareTo(MinimumVersion) >= 0 -> null
            | p ->
                "SQL capability 'select.cte' requires MySQL " + side
                + " ServerVersion " + string MinimumVersion
                + "+; declared version is " + string p.ServerVersion + "."

    let SourceValidationError(provider, sourceProfile) =
        validationError provider sourceProfile "source"

    let TargetValidationError(provider, targetProfile) =
        validationError provider targetProfile "target"

module internal SqlRecursiveCteCapabilityRules =
    let PostgresMinimumVersion = Version(8,4)
    let MySqlMinimumVersion = Version(8,0,1)
    let SqliteMinimumVersion = Version(3,8,3)
    let FirebirdMinimumVersion = Version(2,1)

    let SupportsWithRecursiveSyntax(provider: SqlAgentToolType) =
        provider = SqlAgentToolType.Postgres
        || provider = SqlAgentToolType.MySQL
        || provider = SqlAgentToolType.Sqlite
        || provider = SqlAgentToolType.Firebird

    let private minimumVersion = function
        | SqlAgentToolType.Postgres -> Some PostgresMinimumVersion
        | SqlAgentToolType.MySQL -> Some MySqlMinimumVersion
        | SqlAgentToolType.Sqlite -> Some SqliteMinimumVersion
        | SqlAgentToolType.Firebird -> Some FirebirdMinimumVersion
        | _ -> None

    let private requiresExplicitVersion provider =
        provider = SqlAgentToolType.MySQL
        || provider = SqlAgentToolType.Sqlite
        || provider = SqlAgentToolType.Firebird

    let private validationError
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (side: string) : string | null =
        match minimumVersion provider with
        | None ->
            "SQL capability 'select.recursive_cte' is not supported by " + side
            + " provider " + string provider
            + "; this provider does not use the modeled WITH RECURSIVE syntax contract."
        | Some minimum ->
            match profile with
            | null when requiresExplicitVersion provider ->
                "SQL capability 'select.recursive_cte' requires an explicit " + side
                + " ServerVersion for provider " + string provider
                + "; minimum proven version is " + minimum.ToString() + "."
            | null -> null
            | value ->
                match value.ServerVersion with
                | null when requiresExplicitVersion provider ->
                    "SQL capability 'select.recursive_cte' requires an explicit " + side
                    + " ServerVersion for provider " + string provider
                    + "; minimum proven version is " + minimum.ToString() + "."
                | null -> (null : string | null)
                | version when version.CompareTo(minimum) >= 0 -> (null : string | null)
                | version ->
                    "SQL capability 'select.recursive_cte' requires " + string provider + " " + side
                    + " ServerVersion " + minimum.ToString() + "+; declared version is "
                    + version.ToString() + "."

    let SourceValidationError(
        provider: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider sourceProfile "source"

    let TargetValidationError(
        provider: SqlAgentToolType,
        targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        match provider with
        | SqlAgentToolType.Oracle | SqlAgentToolType.MsSqlServer ->
            let minimum = if provider = SqlAgentToolType.Oracle then Version(11,2) else Version(9,0)
            match targetProfile with
            | null -> "select.recursive_cte requires a target version."
            | profile ->
                match profile.ServerVersion with
                | null -> "select.recursive_cte requires a target version."
                | version when version.CompareTo(minimum) >= 0 -> null
                | _ -> "select.recursive_cte requires target version " + minimum.ToString() + " or later."
        | _ -> validationError provider targetProfile "target"

module internal SqlNaturalJoinCapabilityRules =
    let SupportsNative(provider: SqlAgentToolType) =
        provider = SqlAgentToolType.Postgres
        || provider = SqlAgentToolType.MySQL
        || provider = SqlAgentToolType.Sqlite
        || provider = SqlAgentToolType.Oracle

    let private firebirdDialectError (profile: SqlProviderCapabilityProfile | null) side : string | null =
        match profile with
        | value when not (isNull value) ->
            let value = nonNull value
            if CapabilityProfile.profileAtLeast SqlAgentToolType.Firebird value (Version(5,0))
               && value.GetSessionSetting("DATABASE_SQL_DIALECT") = "3"
               && value.GetSessionSetting("CLIENT_SQL_DIALECT") = "3" then null
            else
                "SQL capability 'join.natural' requires explicit Firebird " + side
                + " ServerVersion 5.0+ and database SQL dialect 3 (DATABASE_SQL_DIALECT=3, CLIENT_SQL_DIALECT=3)."
        | _ ->
            "SQL capability 'join.natural' requires explicit Firebird " + side
            + " ServerVersion 5.0+ and database SQL dialect 3 (DATABASE_SQL_DIALECT=3, CLIENT_SQL_DIALECT=3)."

    let SourceValidationError(provider: SqlAgentToolType, profile: SqlProviderCapabilityProfile | null) : string | null =
        if SupportsNative(provider) then null
        elif provider = SqlAgentToolType.Firebird then firebirdDialectError profile "source"
        else
            "NATURAL JOIN is not valid Transact-SQL source syntax. SQL capability 'join.natural' is not supported by source provider "
            + string provider + "."

    let TargetValidationError(provider: SqlAgentToolType, profile: SqlProviderCapabilityProfile | null) : string | null =
        if SupportsNative(provider) then null
        elif provider = SqlAgentToolType.Firebird then firebirdDialectError profile "target"
        else
            "SQL capability 'join.natural' is not supported by target provider " + string provider + "."

    let SyntaxEmissionValidationError(provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.Firebird then null
        else TargetValidationError(provider, null)

module internal SqlUsingJoinCapabilityRules =
    let Supports(provider: SqlAgentToolType) =
        provider <> SqlAgentToolType.MsSqlServer

    let SourceValidationError(provider: SqlAgentToolType) : string | null =
        if Supports(provider) then null
        else
            "JOIN ... USING is not valid Transact-SQL source syntax. SQL capability 'join.using' is not supported by source provider MsSqlServer."

    let TargetValidationError(provider: SqlAgentToolType) : string | null =
        if Supports(provider) then null
        else
            "SQL capability 'join.using' is not supported by provider MsSqlServer because Transact-SQL has no native JOIN ... USING form and Core does not lower named-column join semantics to ON without a proven merged-column equivalence."

/// Plain Oracle EXCEPT (distinct) is a 21c SQL grammar feature, unlike
/// pre-21c MINUS. Source grammar proof does not imply a matching target
/// version, and ordinary DISTINCT semantics do not need the stricter
/// NLS_SORT=BINARY premise required by duplicate-preserving Set ALL.
module internal SqlOracleExceptSourceCapabilityRules =
    let MinimumVersion = Version(21, 0)

    let SourceValidationError(
        provider: SqlAgentToolType,
        profile: SqlProviderCapabilityProfile | null) : string | null =
        if provider <> SqlAgentToolType.Oracle then null
        else
            match profile with
            | null -> "SQL capability 'set.except_source' requires explicit Oracle source ServerVersion 21.0+; use MINUS with older Oracle versions."
            | value when value.Provider <> SqlAgentToolType.Oracle ->
                "SQL capability 'set.except_source' requires Oracle source ServerVersion 21.0+ and a matching Oracle capability profile."
            | value when isNull value.ServerVersion
                         || (nonNull value.ServerVersion).CompareTo(MinimumVersion) < 0 ->
                "SQL capability 'set.except_source' requires Oracle source ServerVersion 21.0+; use MINUS for Oracle 19c and earlier."
            | _ -> null

module internal SqlSetAllCapabilityRules =
    let OracleMinimumVersion = Version(21, 0)
    let MySqlMinimumVersion = Version(8, 0, 31)

    let private capabilityId (operatorName: string) =
        match operatorName.Trim().ToUpperInvariant() with
        | "INTERSECT" -> "set.intersect_all"
        | "EXCEPT" | "MINUS" -> "set.except_all"
        | value -> "set." + value.ToLowerInvariant() + "_all"

    // Oracle documents that BINARY_CI/BINARY_AI can substitute equivalent
    // character values under Set ALL. NLS_SORT=BINARY is a required
    // explicitly declared session invariant for cross-provider equivalence.
    let private hasBinarySort (profile: SqlProviderCapabilityProfile) =
        String.Equals(profile.GetSessionSetting("NLS_SORT"), "BINARY", StringComparison.OrdinalIgnoreCase)

    let private oracleProven (profile: SqlProviderCapabilityProfile | null) =
        match profile with
        | null -> false
        | value when value.Provider <> SqlAgentToolType.Oracle -> false
        | value when isNull value.ServerVersion
                     || (nonNull value.ServerVersion).CompareTo(OracleMinimumVersion) < 0 -> false
        | value -> hasBinarySort value

    let private mysqlProven (profile: SqlProviderCapabilityProfile | null) =
        match profile with
        | null -> false
        | value when value.Provider <> SqlAgentToolType.MySQL -> false
        | value when isNull value.ServerVersion -> false
        | value -> (nonNull value.ServerVersion).CompareTo(MySqlMinimumVersion) >= 0

    let private validationError operatorName provider profile (side: string) : string | null =
        if provider = SqlAgentToolType.Postgres
           || (provider = SqlAgentToolType.Oracle && oracleProven profile)
           || (provider = SqlAgentToolType.MySQL && mysqlProven profile) then null
        elif provider = SqlAgentToolType.MySQL then
            "SQL capability '" + capabilityId operatorName
            + "' for " + side + " provider MySQL requires an explicit"
            + " capability profile with ServerVersion 8.0.31+; duplicate-preserving set operators are native from this version."
        elif provider = SqlAgentToolType.Oracle then
            "SQL capability '" + capabilityId operatorName
            + "' requires an explicit Oracle " + side
            + " capability profile with ServerVersion 21.0+ and NLS_SORT=BINARY "
            + "to preserve duplicates, NULL cardinality and original character values."
        else
            "SQL capability '" + capabilityId operatorName + "' is not supported by " + side
            + " provider " + string provider
            + "; duplicate-preserving " + operatorName.Trim().ToUpperInvariant()
            + " ALL remains fail-closed until a provider/version-specific semantic contract is declared."

    let SourceValidationError(operatorName: string, provider: SqlAgentToolType,
                              profile: SqlProviderCapabilityProfile | null) : string | null =
        validationError operatorName provider profile "source"

    let TargetValidationError(operatorName: string, provider: SqlAgentToolType,
                              profile: SqlProviderCapabilityProfile | null) : string | null =
        validationError operatorName provider profile "target"

module internal SqlDistinctOnCapabilityRules =
    let SourceValidationError(provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.Postgres then null
        else
            "DISTINCT ON is PostgreSQL-specific source syntax. SQL capability 'select.distinct_on' is not supported by source provider "
            + string provider + "."

    let TargetValidationError(provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.Postgres then null
        else
            "SQL capability 'select.distinct_on' is not supported by provider " + string provider
            + " because Core has no proven cross-provider lowering for PostgreSQL first-row-per-group semantics."

module internal SqlFetchPercentCapabilityRules =
    let OracleMinimumVersion = Version(12,1)

    let private validationError (provider: SqlAgentToolType) (profile: SqlProviderCapabilityProfile | null) (side: string) : string | null =
        if provider <> SqlAgentToolType.Oracle then
            "SQL capability 'select.fetch_percent' is not supported by " + side
            + " provider " + string provider
            + "; FETCH ... PERCENT is currently modeled only as Oracle-native row-limiting semantics."
        else
            match profile with
            | null -> null
            | value ->
                match value.ServerVersion with
                | null -> (null : string | null)
                | version when version.CompareTo(OracleMinimumVersion) >= 0 -> (null : string | null)
                | version ->
                    "SQL capability 'select.fetch_percent' requires Oracle "
                    + side + " ServerVersion " + OracleMinimumVersion.ToString()
                    + "+; declared version is " + version.ToString() + "."

    let SourceValidationError(provider: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider sourceProfile "source"

    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider targetProfile "target"

module internal SqlFetchWithTiesCapabilityRules =
    let PostgresMinimumVersion = Version(13,0)
    let OracleMinimumVersion = Version(12,1)

    let private minimumVersion = function
        | SqlAgentToolType.Postgres -> Some PostgresMinimumVersion
        | SqlAgentToolType.Oracle -> Some OracleMinimumVersion
        | _ -> None

    let private validationError (provider: SqlAgentToolType) (profile: SqlProviderCapabilityProfile | null) (side: string) : string | null =
        match minimumVersion provider with
        | None ->
            "SQL capability 'select.fetch_with_ties' is not supported by " + side
            + " provider " + string provider
            + "; FETCH ... WITH TIES remains fail-closed."
        | Some minimum ->
            match profile with
            | null -> null
            | value ->
                match value.ServerVersion with
                | null -> null
                | version when version.CompareTo(minimum) >= 0 -> null
                | version ->
                    "SQL capability 'select.fetch_with_ties' requires " + string provider + " "
                    + side + " ServerVersion " + minimum.ToString()
                    + "+; declared version is " + version.ToString() + "."

    let SourceValidationError(provider: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider sourceProfile "source"

    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider targetProfile "target"

/// APPLY is a dedicated Join case, not a rewritten ON TRUE JOIN.
module internal SqlApplyJoinCapabilityRules =
    let OracleMinimumVersion = Version(12,1)

    // Only the already-modeled SQL Server derived SELECT contract is
    // admitted for APPLY-to-LATERAL. Runtime LATERAL gates still apply.
    let CanLowerToLateral(source, target) =
        (source = SqlAgentToolType.MsSqlServer || source = SqlAgentToolType.Oracle)
        && (target = SqlAgentToolType.Postgres
            || target = SqlAgentToolType.MySQL
            || target = SqlAgentToolType.Firebird)

    let private validationError provider (profile: SqlProviderCapabilityProfile | null) side : string | null =
        match provider with
        | SqlAgentToolType.MsSqlServer ->
            match profile with
            | null -> null
            | p when isNull p.ServerVersion -> null
            | p when (nonNull p.ServerVersion).CompareTo(Version(9,0)) < 0 ->
                "SQL capability 'select.apply_join' requires SQL Server " + side
                + " ServerVersion 9.0+; declared version is " + string p.ServerVersion + "."
            | _ -> null
        | SqlAgentToolType.Oracle ->
            match profile with
            | null -> "SQL capability 'select.apply_join' requires explicit Oracle " + side + " ServerVersion 12.1+."
            | p when isNull p.ServerVersion ->
                "SQL capability 'select.apply_join' requires explicit Oracle " + side + " ServerVersion 12.1+."
            | p when (nonNull p.ServerVersion).CompareTo(OracleMinimumVersion) < 0 ->
                "SQL capability 'select.apply_join' requires Oracle " + side
                + " ServerVersion 12.1+; declared version is " + string p.ServerVersion + "."
            | _ -> null
        | _ -> "SQL capability 'select.apply_join' is not supported by " + side
               + " provider " + string provider + "; provider-specific APPLY syntax remains fail-closed."

    let SourceValidationError(provider, profile) = validationError provider profile "source"
    let TargetValidationError(provider, profile) = validationError provider profile "target"

    let TargetSyntaxValidationError provider : string | null =
        match provider with
        | SqlAgentToolType.MsSqlServer | SqlAgentToolType.Oracle -> null
        | _ -> "SQL capability 'select.apply_join' is not supported by target provider " + string provider + "."

module internal SqlLateralDerivedTableCapabilityRules =
    let PostgresMinimumVersion = Version(9,3)
    let MySqlMinimumVersion = Version(8,0,14)
    let OracleMinimumVersion = Version(12,1)
    let FirebirdMinimumVersion = Version(4,0)

    let CanLowerToApply(source, target) =
        (source = SqlAgentToolType.Postgres || source = SqlAgentToolType.Firebird
         || source = SqlAgentToolType.MySQL || source = SqlAgentToolType.Oracle)
        && target = SqlAgentToolType.MsSqlServer

    /// After source/target runtime proof, emission needs only a native
    /// dialect check. Never infer a runtime version from the renderer.
    let SyntaxEmissionValidationError(provider: SqlAgentToolType) : string | null =
        match provider with
        | SqlAgentToolType.Postgres | SqlAgentToolType.MySQL
        | SqlAgentToolType.Oracle | SqlAgentToolType.Firebird -> null
        | _ ->
            "SQL capability 'select.lateral_derived' is not supported by target provider "
            + string provider + "; LATERAL derived-table correlation remains fail-closed."

    let private validationError provider (profile: SqlProviderCapabilityProfile | null) side : string | null =
        match provider with
        | SqlAgentToolType.Postgres ->
            match profile with
            | null -> null
            | value ->
                match value.ServerVersion with
                | null -> null
                | version when version.CompareTo(PostgresMinimumVersion) < 0 ->
                    "SQL capability 'select.lateral_derived' requires PostgreSQL " + side
                    + " ServerVersion 9.3+; declared version is " + version.ToString() + "."
                | _ -> null
        | SqlAgentToolType.MySQL ->
            match profile with
            | null ->
                "SQL capability 'select.lateral_derived' requires an explicit MySQL "
                + side + " ServerVersion 8.0.14+."
            | value ->
                match value.ServerVersion with
                | null ->
                    "SQL capability 'select.lateral_derived' requires an explicit MySQL "
                    + side + " ServerVersion 8.0.14+."
                | version when version.CompareTo(MySqlMinimumVersion) < 0 ->
                    "SQL capability 'select.lateral_derived' requires MySQL " + side
                    + " ServerVersion 8.0.14+; declared version is " + version.ToString() + "."
                | _ -> null
        | SqlAgentToolType.Oracle ->
            // 12c introduced native left-correlated inline views. Runtime
            // 11g and missing profiles cannot prove the source or target.
            match profile with
            | null ->
                "SQL capability 'select.lateral_derived' requires an explicit Oracle "
                + side + " ServerVersion 12.1+."
            | value ->
                match value.ServerVersion with
                | null ->
                    "SQL capability 'select.lateral_derived' requires an explicit Oracle "
                    + side + " ServerVersion 12.1+."
                | version when version.CompareTo(OracleMinimumVersion) < 0 ->
                    "SQL capability 'select.lateral_derived' requires Oracle " + side
                    + " ServerVersion 12.1+; declared version is " + version.ToString() + "."
                | _ -> null
        | SqlAgentToolType.Firebird ->
            if CapabilityProfile.profileAtLeast SqlAgentToolType.Firebird profile FirebirdMinimumVersion then null
            else
                "SQL capability 'select.lateral_derived' requires explicit Firebird "
                + side + " ServerVersion 4.0+."
        | _ ->
            "SQL capability 'select.lateral_derived' is not supported by " + side
            + " provider " + string provider
            + "; LATERAL derived-table correlation remains fail-closed."

    let SourceValidationError(provider: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider sourceProfile "source"

    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider targetProfile "target"
