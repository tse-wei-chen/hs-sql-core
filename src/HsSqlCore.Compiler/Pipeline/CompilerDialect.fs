namespace HsSqlAgent.SqlCore.Rewrite

open System
open System.Collections.Immutable
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Core.Pipeline
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.Rewrite.CoreModel
open HsSqlAgent.SqlCore.Rewrite.RewritePolicy
open HsSqlAgent.SqlCore.Rewrite.Typestate

/// Compose the existing provider rules into verified compiler inputs.
/// This module owns dialect/profile proofs, not SQL parsing, rendering,
/// exception translation, command materialization or compile evidence.
module internal RewriteCompilerDialect =

    let sourceDialect = function
        | SqlAgentToolType.Postgres -> SourceDialectConfig.SourceDialect.PostgreSql
        | SqlAgentToolType.MySQL -> SourceDialectConfig.SourceDialect.MySql
        | SqlAgentToolType.MsSqlServer -> SourceDialectConfig.SourceDialect.SqlServer
        | SqlAgentToolType.Sqlite -> SourceDialectConfig.SourceDialect.SQLite
        | SqlAgentToolType.Oracle -> SourceDialectConfig.SourceDialect.Oracle
        | SqlAgentToolType.Firebird -> SourceDialectConfig.SourceDialect.Firebird
        | value -> invalidArg "sourceDialect" ("Unsupported source dialect '" + string value + "'.")

    let private capabilityProof side (message: string | null) =
        match message with
        | null -> CapabilityProof.ProvenCapability
        | value ->
            CapabilityProof.RejectedCapability(
                CapabilityRejection.create side value)

    let private sourceCapabilityProof message =
        capabilityProof CapabilitySide.SourceCapability message

    let private targetCapabilityProof message =
        capabilityProof CapabilitySide.TargetCapability message

    let private rejectedTarget message =
        CapabilityProof.RejectedCapability(
            CapabilityRejection.create CapabilitySide.TargetCapability message)

    let private sourceJoinProofs source (sourceProfile: SqlProviderCapabilityProfile | null) : JoinProofs =
        { RightJoin =
            SqlJoinCapabilityRules.SourceValidationError("RIGHT", source, sourceProfile)
            |> sourceCapabilityProof
          FullJoin =
            SqlJoinCapabilityRules.SourceValidationError("FULL", source, sourceProfile)
            |> sourceCapabilityProof }

    let private targetJoinProofs target (targetProfile: SqlProviderCapabilityProfile | null) : JoinProofs =
        { RightJoin =
            SqlJoinCapabilityRules.TargetValidationError("RIGHT", target, targetProfile)
            |> targetCapabilityProof
          FullJoin =
            SqlJoinCapabilityRules.TargetValidationError("FULL", target, targetProfile)
            |> targetCapabilityProof }

    let private sourceOrderingProofs source : SourceOrderingProofs =
        { NullsFirst =
            SqlNullOrderingCapabilityRules.SourceValidationError(
                source,
                HsSqlAgent.SqlCore.Core.Ast.NullOrderingKind.First)
            |> sourceCapabilityProof
          NullsLast =
            SqlNullOrderingCapabilityRules.SourceValidationError(
                source,
                HsSqlAgent.SqlCore.Core.Ast.NullOrderingKind.Last)
            |> sourceCapabilityProof }

    let private targetNullOrdering target =
        if SqlNullOrderingCapabilityRules.RequiresTargetRewrite(target) then
            TargetNullOrdering.RewriteNullOrdering
        else
            TargetNullOrdering.NativeNullOrdering

    let private filterPredicateProofs provider side proof : FilterPredicateProofs =
        { OuterReference =
            SqlAggregateFilterCapabilityRules.PredicateValidationError(
                provider,
                side,
                SqlAggregateFilterPredicateFeature.OuterReference)
            |> proof
          Subquery =
            SqlAggregateFilterCapabilityRules.PredicateValidationError(
                provider,
                side,
                SqlAggregateFilterPredicateFeature.Subquery)
            |> proof
          WindowFunction =
            SqlAggregateFilterCapabilityRules.PredicateValidationError(
                provider,
                side,
                SqlAggregateFilterPredicateFeature.WindowFunction)
            |> proof }

    let private sourceRegexProof source =
        match SqlSourceFunctionRegistry.Find("REGEXP_LIKE") with
        | null -> invalidOp "REGEXP_LIKE source function contract is missing."
        | contract ->
            contract.ValidationError(source, 2)
            |> sourceCapabilityProof

    let private sourceExpressionProofs source (sourceProfile: SqlProviderCapabilityProfile | null) : ExpressionProofs =
        let filterError =
            match SqlAggregateFilterCapabilityRules.RawSourceSyntaxError(source) with
            | null -> SqlAggregateFilterCapabilityRules.ValidationError(source, sourceProfile, "source")
            | value -> value
        { ILike =
            SqlIlikeCapabilityRules.SourceValidationError(source)
            |> sourceCapabilityProof
          DistinctFrom = CapabilityProof.ProvenCapability
          IntervalLiteral =
            SqlIntervalLiteralCapabilityRules.SourceValidationError(source)
            |> sourceCapabilityProof
          RegexMatch = sourceRegexProof source
          AggregateFilter = filterError |> sourceCapabilityProof
          QuotedFunction =
            SqlQuotedFunctionCapabilityRules.SourceValidationError(source)
            |> sourceCapabilityProof
          QualifiedFunction =
            SqlQualifiedFunctionCapabilityRules.SourceValidationError(source)
            |> sourceCapabilityProof
          OffsetTimestamp = CapabilityProof.ProvenCapability
          FirebirdTimeZoneType =
            SqlFirebirdTimeZoneTypeCapabilityRules.CastSourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          FirebirdExtendedDecimal =
            if source <> SqlAgentToolType.Firebird
               || SqlFirebirdTimeZoneTypeCapabilityRules.SupportsTargetProfile(sourceProfile) then
                CapabilityProof.ProvenCapability
            else
                sourceCapabilityProof (
                    "SQL capability 'numeric.decimal_extended' requires an explicit Firebird source "
                    + "capability profile with ServerVersion 4.0 or newer.")
          StandaloneTime = CapabilityProof.ProvenCapability
          FilterPredicate = filterPredicateProofs source "source" sourceCapabilityProof }

    let private providerName = function
        | SqlAgentToolType.Postgres -> "Postgres"
        | SqlAgentToolType.MySQL -> "MySQL"
        | SqlAgentToolType.MsSqlServer -> "MsSqlServer"
        | SqlAgentToolType.Sqlite -> "Sqlite"
        | SqlAgentToolType.Oracle -> "Oracle"
        | SqlAgentToolType.Firebird -> "Firebird"
        | value -> string value

    let private targetExpressionProofs source target (targetProfile: SqlProviderCapabilityProfile | null) : ExpressionProofs =
        { ILike =
            if SqlIlikeCapabilityRules.SupportsTarget(target) then
                CapabilityProof.ProvenCapability
            else
                rejectedTarget (
                    "PostgreSQL-specific ILIKE cannot be lowered here: SQL capability 'operator.ilike' is not supported by provider "
                    + providerName target
                    + " for this Core plan.")
          DistinctFrom =
            SqlDistinctFromCapabilityRules.TargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          IntervalLiteral =
            if SqlIntervalLiteralCapabilityRules.IsTargetSupported(target) then
                CapabilityProof.ProvenCapability
            else
                rejectedTarget (
                    "SQL capability 'expression.interval' is not supported by provider "
                    + providerName target
                    + " for this Core plan.")
          RegexMatch =
            SqlRegexCapabilityRules.TargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          AggregateFilter =
            SqlAggregateFilterCapabilityRules.ValidationError(target, targetProfile, "target")
            |> targetCapabilityProof
          QuotedFunction =
            SqlQuotedFunctionCapabilityRules.TargetValidationError(source, target)
            |> targetCapabilityProof
          QualifiedFunction =
            SqlQualifiedFunctionCapabilityRules.TargetValidationError(source, target)
            |> targetCapabilityProof
          OffsetTimestamp =
            SqlOffsetTimestampCapabilityRules.TargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          FirebirdTimeZoneType =
            SqlFirebirdTimeZoneTypeCapabilityRules.CastTargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          FirebirdExtendedDecimal =
            if target <> SqlAgentToolType.Firebird
               || SqlFirebirdTimeZoneTypeCapabilityRules.SupportsTargetProfile(targetProfile) then
                CapabilityProof.ProvenCapability
            else
                rejectedTarget (
                    "SQL capability 'numeric.decimal_extended' requires an explicit Firebird target capability profile with ServerVersion 4.0 or newer.")
          StandaloneTime =
            SqlStandaloneTimeCapabilityRules.TargetValidationError(target)
            |> targetCapabilityProof
          FilterPredicate = filterPredicateProofs target "target" targetCapabilityProof }

    let private sourceDmlProofs source (sourceProfile: SqlProviderCapabilityProfile | null) : DmlProofs =
        let sourceVersion : Version | null =
            match sourceProfile with
            | null -> null
            | value -> value.ServerVersion
        { Returning =
            SqlDmlReturningCapabilityRules.SourceValidationError(source, sourceVersion)
            |> sourceCapabilityProof
          ReturningExpression =
            SqlDmlReturningExpressionCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          TargetAlias =
            SqlDmlTargetAliasCapabilityRules.SourceValidationError(source)
            |> sourceCapabilityProof
          UpdateFrom =
            SqlDmlUpdateFromCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          DeleteUsing =
            SqlDmlDeleteUsingCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          Merge =
            SqlDmlMergeCapabilityRules.SourceValidationError(source)
            |> sourceCapabilityProof
          SqlServerOutput = OutputAssuranceNotRequired }

    let private targetDmlProofs
        source
        target
        (targetProfile: SqlProviderCapabilityProfile | null)
        (resultRowAssurance: DmlResultRowAssurance | null) : DmlProofs =

        let returning =
            if source = SqlAgentToolType.MsSqlServer || target = SqlAgentToolType.MsSqlServer then
                if source <> target then
                    rejectedTarget (
                        "SQL Server OUTPUT and RETURNING row-image semantics are native-only until trigger timing is proven equivalent across providers. Source provider "
                        + string source
                        + ", target provider "
                        + string target
                        + ".")
                elif isNull resultRowAssurance then
                    rejectedTarget (
                        "SQL Server OUTPUT without INTO requires metadata-backed statement assurance proving the target table has no enabled trigger for the DML operation.")
                else
                    ProvenCapability
            else
                SqlDmlReturningCapabilityRules.TargetValidationError(target, targetProfile)
                |> targetCapabilityProof

        let outputAssurance =
            if target <> SqlAgentToolType.MsSqlServer then
                OutputAssuranceNotRequired
            else
                match resultRowAssurance with
                | null -> MissingSqlServerOutputAssurance
                | assurance ->
                    AssuredNoEnabledOutputTriggers(
                        assurance.TargetTable,
                        assurance.Operation)

        { Returning = returning
          ReturningExpression =
            SqlDmlReturningExpressionCapabilityRules.TargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          TargetAlias =
            SqlDmlTargetAliasCapabilityRules.TargetValidationError(target)
            |> targetCapabilityProof
          UpdateFrom =
            SqlDmlUpdateFromCapabilityRules.TargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          DeleteUsing =
            SqlDmlDeleteUsingCapabilityRules.TargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          Merge =
            SqlDmlMergeCapabilityRules.TargetValidationError(source, target)
            |> targetCapabilityProof
          SqlServerOutput = outputAssurance }

    let private sourceOnConflictProof source (sourceProfile: SqlProviderCapabilityProfile | null) =
        let sourceVersion : Version | null =
            match sourceProfile with
            | null -> null
            | value -> value.ServerVersion
        SqlDmlUpsertCapabilityRules.OnConflictSourceValidationError(source, sourceVersion)
        |> sourceCapabilityProof

    let sourceLexicalSemantics source (sourceProfile: SqlProviderCapabilityProfile | null) : RewriteLexer.LexicalSemantics =
        let grammar = SqlSourceDialectGrammarRules.For(source)
        let delimiter feature =
            if grammar.SupportsLexicalFeature(feature) then
                RewriteLexer.IdentifierDelimiterSemantics.AllowIdentifierDelimiter
            else
                RewriteLexer.IdentifierDelimiterSemantics.RejectIdentifierDelimiter
        let doubleQuote =
            if grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.DoubleQuotedIdentifierRequiresAnsiMode)
               && not (SqlSourceDialectGrammarRules.UsesMySqlAnsiQuotedIdentifiers(source, sourceProfile)) then
                RewriteLexer.DoubleQuoteSemantics.RejectMySqlDoubleQuoteAmbiguity
            else
                RewriteLexer.DoubleQuoteSemantics.AllowDoubleQuotedIdentifier
        let backslash =
            if grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.BackslashSensitiveQuotedText)
               && not (SqlSourceDialectGrammarRules.UsesMySqlNoBackslashEscapes(source, sourceProfile)) then
                RewriteLexer.BackslashSemantics.RejectMySqlBackslashAmbiguity
            else
                RewriteLexer.BackslashSemantics.BackslashIsLiteral
        { DoubleQuote = doubleQuote
          Backtick = delimiter SqlSourceLexicalFeatures.BacktickQuotedIdentifier
          Bracket = delimiter SqlSourceLexicalFeatures.BracketQuotedIdentifier
          Backslash = backslash
          HashLineComment = grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.HashLineComment)
          DashDashCommentRequiresSeparator =
            grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.DashDashCommentRequiresSeparator)
          PostgresEscapeString =
            grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.PostgresEscapeString)
          PostgresDollarQuotedString =
            grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.PostgresDollarQuotedString)
          OracleQuotedString =
            grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.OracleQuotedString)
          HashPrefixedIdentifier =
            grammar.SupportsLexicalFeature(SqlSourceLexicalFeatures.HashPrefixedIdentifier)
          ScriptMySqlAccountSeparator = false
          ScriptDeferUnclosedGrouping = false
          PostgresExactNumeric = source = SqlAgentToolType.Postgres }

    let sourceSemantics source (sourceProfile: SqlProviderCapabilityProfile | null) : SourceDialectConfig.SourceSemantics =
        { EnforceDialectSyntax = true
          MySqlPipes =
            if SqlConcatCapabilityRules.SupportsMySqlPipesAsConcat(source, sourceProfile) then
                SourceDialectConfig.MySqlPipesSemantics.PipesAsConcat
            else
                SourceDialectConfig.MySqlPipesSemantics.RejectAmbiguousPipes
          MySqlNoBackslashEscapes =
            SqlSourceDialectGrammarRules.UsesMySqlNoBackslashEscapes(source, sourceProfile)
          MySqlNullSafeEqualitySyntax =
            SqlDistinctFromCapabilityRules.MySqlNullSafeEqualitySourceSyntaxValidationError(source)
            |> sourceCapabilityProof
          MySqlJsonArrowSyntax =
            SqlJsonCapabilityRules.MySqlArrowSourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          PostgresJsonArrowSyntax =
            SqlJsonCapabilityRules.PostgresArrowSourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          DistinctFromSyntax =
            SqlDistinctFromCapabilityRules.SourceSyntaxValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          Joins = sourceJoinProofs source sourceProfile
          Expressions = sourceExpressionProofs source sourceProfile
          Dml = sourceDmlProofs source sourceProfile
          SqlServerWithMutationCte =
            SqlSqlServerWithMutationCteCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          MySqlOrdinaryCte =
            SqlMySqlOrdinaryCteCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          MySqlWithUpdateCte =
            (if source = SqlAgentToolType.MySQL
                && not (isNull sourceProfile)
                && not (isNull (nonNull sourceProfile).ServerVersion)
                && (nonNull (nonNull sourceProfile).ServerVersion).CompareTo(Version(8, 0)) < 0 then
                ("SQL capability 'mysql.with_update' requires MySQL source ServerVersion 8.0+; declared version is "
                + string (nonNull sourceProfile).ServerVersion + "." : string | null)
             else null)
            |> sourceCapabilityProof
          SqliteWithUpdateCte =
            (if source = SqlAgentToolType.Sqlite
                && not (isNull sourceProfile)
                && not (isNull (nonNull sourceProfile).ServerVersion)
                && (nonNull (nonNull sourceProfile).ServerVersion).CompareTo(Version(3, 8, 3)) < 0 then
                ("SQL capability 'sqlite.with_update' requires SQLite source ServerVersion 3.8.3+; declared version is "
                + string (nonNull sourceProfile).ServerVersion + "." : string | null)
             else null)
            |> sourceCapabilityProof
          MySqlWithDeleteCte =
            (if source = SqlAgentToolType.MySQL
                && not (isNull sourceProfile)
                && not (isNull (nonNull sourceProfile).ServerVersion)
                && (nonNull (nonNull sourceProfile).ServerVersion).CompareTo(Version(8, 0)) < 0 then
                ("SQL capability 'mysql.with_delete' requires MySQL source ServerVersion 8.0+; declared version is "
                + string (nonNull sourceProfile).ServerVersion + "." : string | null)
             else null)
            |> sourceCapabilityProof
          SqliteWithDeleteCte =
            (if source = SqlAgentToolType.Sqlite
                && not (isNull sourceProfile)
                && not (isNull (nonNull sourceProfile).ServerVersion)
                && (nonNull (nonNull sourceProfile).ServerVersion).CompareTo(Version(3, 8, 3)) < 0 then
                ("SQL capability 'sqlite.with_delete' requires SQLite source ServerVersion 3.8.3+; declared version is "
                + string (nonNull sourceProfile).ServerVersion + "." : string | null)
             else null)
            |> sourceCapabilityProof
          OnConflict = sourceOnConflictProof source sourceProfile
          Ordering = sourceOrderingProofs source
          FetchPercent =
            SqlFetchPercentCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          FetchWithTies =
            SqlFetchWithTiesCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          ApplyJoin =
            SqlApplyJoinCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          LateralDerivedTable =
            SqlLateralDerivedTableCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          RecursiveCte =
            SqlRecursiveCteCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          SetAll =
            SqlSetAllCapabilityRules.SourceValidationError("INTERSECT", source, sourceProfile)
            |> sourceCapabilityProof
          OracleExceptSyntax =
            SqlOracleExceptSourceCapabilityRules.SourceValidationError(source, sourceProfile)
            |> sourceCapabilityProof
          Lexical = sourceLexicalSemantics source sourceProfile }

    let targetRuntime target (targetProfile: SqlProviderCapabilityProfile | null) =
        match target with
        | SqlAgentToolType.Postgres -> TargetRuntime.PostgreSqlRuntime
        | SqlAgentToolType.MySQL -> TargetRuntime.MySqlRuntime
        | SqlAgentToolType.Sqlite -> TargetRuntime.SQLiteRuntime
        | SqlAgentToolType.Oracle -> TargetRuntime.OracleRuntime
        | SqlAgentToolType.Firebird -> TargetRuntime.FirebirdRuntime
        | SqlAgentToolType.MsSqlServer ->
            match SqlConcatCapabilityRules.EvaluateSqlServerTarget(targetProfile) with
            | SqlServerConcatTargetMode.NativePipes ->
                TargetRuntime.SqlServerRuntime(SqlServerConcatCapability.Proven SqlServerConcatLowering.NativePipes)
            | SqlServerConcatTargetMode.PlusOperator ->
                TargetRuntime.SqlServerRuntime(SqlServerConcatCapability.Proven SqlServerConcatLowering.PlusOperator)
            | SqlServerConcatTargetMode.Rejected ->
                TargetRuntime.SqlServerRuntime(
                    SqlServerConcatCapability.Unproven(
                        SqlConcatCapabilityRules.SqlServerTargetValidationError(targetProfile)))
            | value ->
                invalidOp ("Unsupported SQL Server concat target mode '" + string value + "'.")
        | value -> invalidArg "targetProvider" ("Unsupported target provider '" + string value + "'.")

    let private columnSetAssurance (columns: ImmutableArray<string>) =
        if columns.IsDefaultOrEmpty then
            ColumnSetAssurance.MissingAssurance
        else
            ColumnSetAssurance.AssuredColumns(columns |> Seq.toList)

    let private mySqlUniqueKeyAssurance (assurance: DmlConflictTargetAssurance | null) =
        match assurance with
        | null -> MySqlUniqueKeyAssurance.MissingMySqlUniqueKeyAssurance
        | value when value.MatchedUniqueKeyColumns.IsDefaultOrEmpty ->
            MySqlUniqueKeyAssurance.MissingMySqlUniqueKeyAssurance
        | value ->
            MySqlUniqueKeyAssurance.AssuredMySqlUniqueKey(
                value.MatchedUniqueKeyColumns |> Seq.toList,
                value.IsSoleEnforcedUniqueKey)

    let private conflictProofs source target (targetProfile: SqlProviderCapabilityProfile | null) (assurance: DmlConflictTargetAssurance | null) : ConflictProofs =
        let firebirdPrimaryKey, sourceRows, mergeTargetKey =
            match assurance with
            | null ->
                ColumnSetAssurance.MissingAssurance,
                ColumnSetAssurance.MissingAssurance,
                ColumnSetAssurance.MissingAssurance
            | value ->
                let mergeColumns =
                    if not value.MatchedUniqueKeyColumns.IsDefaultOrEmpty then
                        value.MatchedUniqueKeyColumns
                    else
                        value.PrimaryKeyColumns
                columnSetAssurance value.PrimaryKeyColumns,
                columnSetAssurance value.SourceRowsUniqueByInsertColumns,
                columnSetAssurance mergeColumns
        { SourceProvider = source
          DirectTarget =
            SqlDmlUpsertCapabilityRules.DirectTargetValidationError(target, targetProfile)
            |> targetCapabilityProof
          MySqlConditionalTarget =
            SqlDmlUpsertCapabilityRules.MySqlConditionalTargetValidationError(targetProfile)
            |> targetCapabilityProof
          FirebirdPrimaryKey = firebirdPrimaryKey
          MySqlUniqueKey = mySqlUniqueKeyAssurance assurance
          SourceRowsUniqueByInsertColumns = sourceRows
          MergeTargetKey = mergeTargetKey }

    let private verifiedSource source semantics sourceProfile =
        RewritePipeline.VerifiedSource.create
            (sourceDialect source)
            semantics
            sourceProfile

    let private verifiedTarget source target targetProfile resultRowAssurance =
        RewritePipeline.VerifiedTarget.create
            (targetRuntime target targetProfile)
            targetProfile
            (targetExpressionProofs source target targetProfile)
            (targetJoinProofs target targetProfile)
            (targetNullOrdering target)
            (targetDmlProofs source target targetProfile resultRowAssurance)

    let compileOptions source semantics target sourceProfile targetProfile conflictTargetAssurance resultRowAssurance policy allowed schemaSnapshot liveKeyAssurance sqlServerLiveProof =
        RewritePipeline.createOptions
            (verifiedSource source semantics sourceProfile)
            (verifiedTarget source target targetProfile resultRowAssurance)
            (conflictProofs source target targetProfile conflictTargetAssurance)
            policy
            allowed
            schemaSnapshot
            liveKeyAssurance
            sqlServerLiveProof
