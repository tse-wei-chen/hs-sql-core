namespace HsSqlAgent.SqlCore.Models

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Globalization
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Core.Compilation

module internal SqlDmlTargetAliasCapabilityRules =
    let private supported provider =
        provider = SqlAgentToolType.Postgres
        || provider = SqlAgentToolType.Firebird

    let private validationError
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (side: string) : string | null =
        if supported provider then null
        elif provider = SqlAgentToolType.Sqlite then
            if CapabilityProfile.profileAtLeast provider profile (Version(3,35)) then null
            else
                "SQL capability 'dml.target_alias' requires an explicit SQLite " + side
                + " capability profile with ServerVersion 3.35 or newer."
        else
            "SQL capability 'dml.target_alias' is not supported for " + side + " provider "
            + string provider + "; target aliases remain fail-closed."

    let SourceValidationError(sourceDialect: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError sourceDialect sourceProfile "source"

    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider targetProfile "target"

    // SQLite's RETURNING clause cannot resolve target aliases in the same
    // manner as PostgreSQL. Joined and statement-CTE forms also require independent proof.
    let CompositionValidationError(provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.Sqlite then
            "SQL capability 'dml.target_alias' with statement CTEs, RETURNING or joined mutation sources remains fail-closed for SQLite until separately proven."
        else null

module internal SqlDmlUpdateFromCapabilityRules =
    let SQLiteMinimumVersion = Version(3,33)
    let OracleMinimumVersion = Version(26,0)

    let private profileAtLeast
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (minimum: Version) =
        CapabilityProfile.profileAtLeast provider profile minimum

    let private validationError
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (side: string) : string | null =
        match provider with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MsSqlServer -> null
        | SqlAgentToolType.Sqlite when profileAtLeast provider profile SQLiteMinimumVersion -> null
        | SqlAgentToolType.Oracle when profileAtLeast provider profile OracleMinimumVersion -> null
        | SqlAgentToolType.Sqlite ->
            "SQL capability 'dml.update.from' requires an explicit SQLite "
            + side + " capability profile with ServerVersion 3.33 or newer."
        | SqlAgentToolType.Oracle ->
            "SQL capability 'dml.update.from' requires an explicit Oracle "
            + side + " capability profile with ServerVersion 26.0 or newer."
        | _ when side = "target" ->
            "SQL capability 'dml.update.from' remains fail-closed for target provider "
            + string provider + "; equivalent joined-mutation semantics are not yet proven."
        | _ ->
            "SQL capability 'dml.update.from' is not valid for source provider "
            + string provider + " in the current Core source grammar."

    let SourceValidationError(
        provider: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider sourceProfile "source"

    let TargetValidationError(
        provider: SqlAgentToolType,
        targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider targetProfile "target"

module internal SqlDmlDeleteUsingCapabilityRules =
    let OracleMinimumVersion = Version(26,0)

    let private oracle26
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null) =
        provider = SqlAgentToolType.Oracle
        && CapabilityProfile.profileAtLeast provider profile OracleMinimumVersion

    let SourceValidationError(
        provider: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        match provider with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MsSqlServer -> null
        | SqlAgentToolType.Oracle when oracle26 provider sourceProfile -> null
        | SqlAgentToolType.Oracle ->
            "SQL capability 'dml.delete.using' requires an explicit Oracle source capability profile with ServerVersion 26.0 or newer."
        | _ ->
            "SQL capability 'dml.delete.using' is not valid for source provider "
            + string provider + "; joined-delete source grammar remains fail-closed."

    let TargetValidationError(
        provider: SqlAgentToolType,
        targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        match provider with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MsSqlServer -> null
        | SqlAgentToolType.Oracle when oracle26 provider targetProfile -> null
        | SqlAgentToolType.Oracle ->
            "SQL capability 'dml.delete.using' requires an explicit Oracle target capability profile with ServerVersion 26.0 or newer."
        | _ ->
            "SQL capability 'dml.delete.using' remains fail-closed for provider "
            + string provider
            + "; no equivalent joined-delete lowering is proven."

module internal SqlDmlReturningExpressionCapabilityRules =
    let SQLiteMinimumVersion = Version(3,35)
    let FirebirdMinimumVersion = Version(5,0)

    let private profileAtLeast
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (minimum: Version) =
        CapabilityProfile.profileAtLeast provider profile minimum

    let private validationError
        (provider: SqlAgentToolType)
        (profile: SqlProviderCapabilityProfile | null)
        (side: string) : string | null =
        match provider with
        | SqlAgentToolType.Postgres -> null
        | SqlAgentToolType.Sqlite when profileAtLeast provider profile SQLiteMinimumVersion -> null
        | SqlAgentToolType.Firebird when profileAtLeast provider profile FirebirdMinimumVersion -> null
        | SqlAgentToolType.Sqlite ->
            "SQL capability 'dml.returning.expression' requires an explicit SQLite "
            + side + " capability profile with ServerVersion 3.35 or newer."
        | SqlAgentToolType.Firebird ->
            "SQL capability 'dml.returning.expression' requires an explicit Firebird "
            + side + " capability profile with ServerVersion 5.0 or newer."
        | _ when side = "target" ->
            "SQL capability 'dml.returning.expression' remains fail-closed for target provider "
            + string provider + "; no proven rich RETURNING equivalent is declared."
        | _ ->
            "SQL capability 'dml.returning.expression' is not valid for source dialect "
            + string provider + " in the current Core source grammar."

    let SourceValidationError(
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError sourceDialect sourceProfile "source"

    let TargetValidationError(
        provider: SqlAgentToolType,
        targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        validationError provider targetProfile "target"

module internal SqlDmlReturningCapabilityRules =
    let private sqliteVersion = Version(3,35)
    let private firebirdVersion = Version(5,0)
    let private atLeast (actual: Version | null) required =
        CapabilityProfile.versionAtLeast actual required

    let SourceValidationError(sourceDialect: SqlAgentToolType, sourceServerVersion: Version | null) : string | null =
        let supported =
            match sourceDialect with
            | SqlAgentToolType.Postgres
            | SqlAgentToolType.MsSqlServer -> true
            | SqlAgentToolType.Sqlite -> atLeast sourceServerVersion sqliteVersion
            | SqlAgentToolType.Firebird -> atLeast sourceServerVersion firebirdVersion
            | _ -> false
        if supported then null
        else
            match sourceDialect with
            | SqlAgentToolType.Sqlite -> "Raw SQLite RETURNING requires a source capability profile with ServerVersion 3.35 or newer."
            | SqlAgentToolType.Firebird -> "Portable multi-row Firebird DSQL RETURNING requires a source capability profile with ServerVersion 5.0 or newer."
            | SqlAgentToolType.MsSqlServer -> "SQL Server result-row source semantics use OUTPUT; RETURNING spelling remains invalid SQL Server grammar."
            | SqlAgentToolType.Oracle -> "Oracle RETURNING requires RETURNING INTO host or bind variables, which are not represented by the portable Core DML result-row contract."
            | SqlAgentToolType.MySQL -> "MySQL has no declared DML RETURNING result-row syntax in the Core MySQL 8.4 source profile."
            | _ -> "DML RETURNING is not represented for source dialect " + string sourceDialect + "."

    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        let supported =
            match provider with
            | SqlAgentToolType.Postgres -> true
            | SqlAgentToolType.Sqlite ->
                CapabilityProfile.profileAtLeast provider targetProfile sqliteVersion
            | SqlAgentToolType.Firebird ->
                CapabilityProfile.profileAtLeast provider targetProfile firebirdVersion
            | _ -> false
        if supported then null
        else
            match provider with
            | SqlAgentToolType.Sqlite -> "SQLite DML RETURNING requires an explicit target capability profile with ServerVersion 3.35 or newer."
            | SqlAgentToolType.Firebird -> "Portable multi-row Firebird DSQL RETURNING requires an explicit target capability profile with ServerVersion 5.0 or newer."
            | SqlAgentToolType.MsSqlServer -> "SQL Server OUTPUT without INTO is trigger-sensitive and Core has no target-table trigger capability metadata; DML result rows remain fail-closed for SQL Server."
            | SqlAgentToolType.Oracle -> "Oracle DML RETURNING requires RETURNING INTO host or bind variables, which are not represented by the Core result-row execution contract."
            | SqlAgentToolType.MySQL -> "MySQL has no declared DML RETURNING result-row equivalent in the Core MySQL 8.4 target profile."
            | _ -> "DML result rows are not represented for target provider " + string provider + "."

module internal SqlDmlMergeCapabilityRules =
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.MsSqlServer then null
        else
            "Canonical MERGE source grammar is currently modeled only for SQL Server single-row USING (VALUES ...) statements; source dialect "
            + string sourceDialect + " remains fail-closed."

    let TargetValidationError(sourceDialect: SqlAgentToolType, targetProvider: SqlAgentToolType) : string | null =
        if sourceDialect = SqlAgentToolType.MsSqlServer
           && targetProvider = SqlAgentToolType.MsSqlServer then
            null
        elif targetProvider = SqlAgentToolType.MsSqlServer then
            "SQL capability 'dml.merge.single_row' is native-only: SQL Server MERGE is enabled only for SQL Server source semantics with explicit target-key assurance."
        else
            "SQL capability 'dml.merge.single_row' is currently supported only for native SQL Server. Oracle MERGE and cross-provider MERGE lowering remain fail-closed until their source/action and concurrency semantics are proven."

module internal SqlDmlUpsertCapabilityRules =
    let private sqliteVersion = Version(3,24)
    let private mysqlAliasVersion = Version(8,0,19)
    let private atLeastVersion (actual: Version | null) required =
        CapabilityProfile.versionAtLeast actual required
    let private profileAtLeast (profile: SqlProviderCapabilityProfile | null) provider required =
        CapabilityProfile.profileAtLeast provider profile required

    let OnConflictSourceValidationError(sourceDialect: SqlAgentToolType, sourceServerVersion: Version | null) : string | null =
        let supported =
            sourceDialect = SqlAgentToolType.Postgres
            || (sourceDialect = SqlAgentToolType.Sqlite && atLeastVersion sourceServerVersion sqliteVersion)
        if supported then null
        else
            match sourceDialect with
            | SqlAgentToolType.Sqlite -> "Raw SQLite UPSERT requires a source capability profile with ServerVersion 3.24 or newer."
            | SqlAgentToolType.MySQL -> "MySQL ON DUPLICATE KEY UPDATE has no explicit conflict target and is not represented by the deterministic portable upsert contract."
            | SqlAgentToolType.Firebird -> "Firebird source upsert uses UPDATE OR INSERT ... MATCHING rather than ON CONFLICT; use the native explicit MATCHING form so Core can preserve source semantics."
            | SqlAgentToolType.MsSqlServer | SqlAgentToolType.Oracle ->
                "Source dialect " + string sourceDialect + " uses MERGE-style upsert semantics, which require a separate source-row cardinality contract and remain fail-closed."
            | _ -> "Portable INSERT conflict handling is not represented for source dialect " + string sourceDialect + "."

    let DirectTargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        let supported = provider = SqlAgentToolType.Postgres || (provider = SqlAgentToolType.Sqlite && profileAtLeast targetProfile provider sqliteVersion)
        if supported then null
        else
            match provider with
            | SqlAgentToolType.Sqlite -> "SQLite UPSERT requires an explicit target capability profile with ServerVersion 3.24 or newer."
            | SqlAgentToolType.MsSqlServer | SqlAgentToolType.Oracle ->
                "Target provider " + string provider + " requires MERGE-style source/match semantics; portable MERGE remains fail-closed until Core models source-row cardinality and match guarantees."
            | SqlAgentToolType.MySQL | SqlAgentToolType.Firebird ->
                "Portable INSERT conflict handling is not represented as an unconditional target capability for provider " + string provider + "."
            | _ -> "Portable INSERT conflict handling is not represented for target provider " + string provider + "."

    let MySqlConditionalTargetValidationError(targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        if profileAtLeast targetProfile SqlAgentToolType.MySQL mysqlAliasVersion then null
        else "MySQL conflict lowering requires an explicit target capability profile with ServerVersion 8.0.19 or newer so Core can use the proposed-row alias form instead of deprecated VALUES(column) semantics."
