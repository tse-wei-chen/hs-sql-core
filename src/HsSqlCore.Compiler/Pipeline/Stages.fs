namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Core.Pipeline
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlTranslation.DateFormats
open HsSqlCore.Compiler.SqlTranslation.Functions
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.Typestate

module internal RewriteStages =

    type ValidatedSql = private ValidatedSql of Document * TargetRuntime

    module Validated =
        let internal value (ValidatedSql(document, _)) = document
        let internal targetRuntime (ValidatedSql(_, targetRuntime)) = targetRuntime

    let private functionRegistry : IFunctionRegistry =
        FunctionRegistry(FunctionDefinitionLoader.LoadEmbedded()) :> IFunctionRegistry

    let private dateFormats = DateFormatTranslator()

    let private sourceProvider = function
        | SourceDialectConfig.SourceDialect.PostgreSql -> SqlAgentToolType.Postgres
        | SourceDialectConfig.SourceDialect.MySql -> SqlAgentToolType.MySQL
        | SourceDialectConfig.SourceDialect.SqlServer -> SqlAgentToolType.MsSqlServer
        | SourceDialectConfig.SourceDialect.SQLite -> SqlAgentToolType.Sqlite
        | SourceDialectConfig.SourceDialect.Oracle -> SqlAgentToolType.Oracle
        | SourceDialectConfig.SourceDialect.Firebird -> SqlAgentToolType.Firebird

    let private compilationError message =
        raise (SqlCompilationException(message))

    let private sourceCapabilityMessage =
        RewriteCapabilityProvenance.sourceMessage "source semantic validation"

    let private targetCapabilityMessage =
        RewriteCapabilityProvenance.targetMessage "target capability validation"

    let private diagnosticDataKey = "HsSqlAgent.SqlCore.Diagnostic"

    let private stageDiagnostic code stage category (span: Span) message =
        let diagnosticSpan =
            if span.Start < 0 || span.Length < 0 then null
            else SqlDiagnosticSpan(span.Start, span.Length)
        SqlDiagnostic(code, stage, category, message, diagnosticSpan)

    let private withCompilationDiagnostic code stage category (span: Span) (action: unit -> 'T) =
        try
            action()
        with
        | :? SqlCompilationException as ex when isNull ex.Diagnostic ->
            let diagnostic = stageDiagnostic code stage category span ex.Message
            raise (SqlCompilationException(ex.Message, ex, diagnostic))
        | :? SqlCompilationException ->
            reraise()
        | :? InvalidOperationException as ex ->
            ex.Data[diagnosticDataKey] <- stageDiagnostic code stage category span ex.Message
            reraise()

    let private iterDistinctOn action (select: Select) =
        match select.DistinctMode with
        | SelectDistinct.DistinctOn expressions -> expressions |> NonEmpty.iter action
        | SelectDistinct.AllRows
        | SelectDistinct.DistinctRows -> ()

    let private mapDistinctOn action = function
        | SelectDistinct.DistinctOn expressions ->
            expressions |> NonEmpty.map action |> SelectDistinct.DistinctOn
        | SelectDistinct.AllRows -> SelectDistinct.AllRows
        | SelectDistinct.DistinctRows -> SelectDistinct.DistinctRows

    let private emptyFunction name arguments =
        { FunctionCall.Name = FunctionName.create name
          Arguments = arguments
          IsDistinct = false
          AggregateOrderBy = []
          AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
          AggregateSeparator = None }

    let private textLiteral label expression =
        match Expr.unspan expression with
        | Literal(ScalarValue.Text value) -> value
        | _ -> compilationError (label + " must be a string literal.")

    let private keywordValue label expression =
        match Expr.unspan expression with
        | Column identifier
        | BoundColumn(identifier, _) ->
            let parts = Identifier.parts identifier
            if parts.Length <> 1 then compilationError (label + " must be an unquoted SQL keyword.")
            parts.Head.Value
        | Literal(ScalarValue.Text value) -> value
        | _ -> compilationError (label + " must be an unquoted SQL keyword.")

    let private dateOnlyOperand target expression =
        match target with
        | SqlAgentToolType.Oracle ->
            FunctionCall(emptyFunction "TRUNC" [ Cast(expression, CastType.forTarget target SqlType.SqlDate "DATE") ])
        | SqlAgentToolType.MySQL
        | SqlAgentToolType.Sqlite ->
            FunctionCall(emptyFunction "DATE" [ expression ])
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MsSqlServer
        | SqlAgentToolType.Firebird ->
            Cast(expression, CastType.forTarget target SqlType.SqlDate "DATE")
        | value ->
            compilationError ("Unsupported target provider '" + string value + "' for portable DATEDIFF DAY normalization.")

    let private canonicalCall (call: FunctionCall) name arguments =
        FunctionCall
            { call with
                Name = FunctionName.create name
                Arguments = arguments
                AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                AggregateSeparator = None }

    let rec private normalizeExpr source target expression =
        // Standalone DML expression trees use the existing scalar mapper.
        // Its Query callback delegates to the mixed graph mapper below,
        // so nested Query/Select/Source subgraphs do not recurse.
        RewriteAstTraversal.mapPostOrder
            (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
            (normalizeScalarNode source target)
            (normalizeQuery source target)
            expression

    and private normalizeScalarNode source target (rebuilt: Expr) =
        match rebuilt with
        | Unary(Positive, operand) -> operand
        | RawRegexCall(arguments, _) ->
            match arguments with
            | [ value; pattern ] -> RegexMatch(value, pattern)
            | values ->
                compilationError (
                    "Function 'CORE_REGEX_MATCH' requires 2 argument(s); received "
                    + string values.Length + ".")
        | FunctionCall call -> normalizeFunctionPrepared source target call
        | Cast(value, targetType) ->
            Cast(
                value,
                RewriteCastTypes.normalize
                    (sourceProvider source)
                    (TargetRuntime.provider target)
                    targetType)
        | _ -> rebuilt

    and private normalizeFunctionPrepared source target (call: FunctionCall) =
        // Child arguments and aggregate ORDER BY are already normalized by
        // the shared post-order walker, in the original source order.
        let sourceTool = sourceProvider source
        let targetTool = TargetRuntime.provider target
        let arguments = call.Arguments
        let sourceName = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
        let sourceRegistryName =
            let postgresCatalogPrefix = "PG_CATALOG."
            if sourceTool = SqlAgentToolType.Postgres
               && sourceName.StartsWith(postgresCatalogPrefix, StringComparison.Ordinal) then
                sourceName.Substring(postgresCatalogPrefix.Length)
            else
                sourceName

        let sourceContract = SqlSourceFunctionRegistry.Find(sourceName)
        let requireSourceContract () =
            match Option.ofObj sourceContract with
            | Some contract -> contract
            | None -> invalidOp ("Source function contract '" + sourceName + "' was unexpectedly absent.")

        let currentKind =
            match sourceName with
            | "CURRENT_DATE" -> Some SqlCurrentTemporalKind.Date
            | "CURRENT_TIME" -> Some SqlCurrentTemporalKind.Time
            | "CURRENT_TIMESTAMP" -> Some SqlCurrentTemporalKind.Timestamp
            | _ -> None

        if FunctionName.requiresNativeIdentifierSemantics call.Name then
            // Native quoted or qualified names are opaque identities. They are never canonicalized
            // into portable built-ins; same-provider compilation preserves them, while cross-provider
            // compilation remains intact until the typed target capability boundary rejects it.
            FunctionCall call
        else
            match currentKind with
            | Some kind ->
                let canonical =
                    match kind with
                    | SqlCurrentTemporalKind.Date -> "CORE_CURRENT_DATE"
                    | SqlCurrentTemporalKind.Time -> "CORE_CURRENT_TIME"
                    | SqlCurrentTemporalKind.Timestamp -> "CORE_CURRENT_TIMESTAMP"
                    | value -> compilationError ("Unsupported current temporal kind '" + string value + "'.")
                if not arguments.IsEmpty then
                    compilationError (sourceName + " does not accept arguments.")
                canonicalCall call canonical []
            | None when InventoryCalls.contains sourceTool sourceName ->
                if sourceTool <> targetTool then compilationError (sourceName + " is native-only.")
                if not (InventoryCalls.accepts sourceTool sourceName arguments.Length) then
                    compilationError ("SQL capability 'function." + sourceName.ToLowerInvariant() + "' has no inventory contract for this argument count.")
                if call.IsDistinct || not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                    compilationError (sourceName + " does not support aggregate modifiers.")
                canonicalCall call (InventoryCalls.canonical sourceTool sourceName) arguments
            | None when sourceName = "WEEK" ->
                compilationError "WEEK(...) has no proven ISO week source contract; MySQL WEEK depends on default_week_format unless a mode is explicit and proven."
            | None when SqlDatePartCapabilityRules.IsRepresentedPart(sourceName)
                        && not (sourceTool = SqlAgentToolType.Postgres && sourceName = "TIMEZONE" && arguments.Length = 2) ->
                if arguments.Length <> 1 then
                    compilationError (sourceName + " requires exactly 1 argument.")
                canonicalCall call "CORE_DATE_PART" [ Literal(ScalarValue.Text sourceName); arguments.Head ]
            | None when SqlDateOnlyCapabilityRules.IsMySqlSourceFunction(sourceTool, sourceName) ->
                if arguments.Length <> 1 then
                    compilationError "MySQL DATE(expr) requires exactly 1 argument."
                canonicalCall call "CORE_DATE_ONLY" arguments

            | None when sourceTool = SqlAgentToolType.MySQL
                        && (sourceName = "DATE_ADD" || sourceName = "DATE_SUB" || sourceName = "ANY_VALUE") ->
                // ANY_VALUE is a scalar in MySQL, unlike the PostgreSQL and Oracle aggregate.
                let count = if sourceName = "ANY_VALUE" then 1 else 3
                if targetTool <> sourceTool || arguments.Length <> count || call.IsDistinct
                   || not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                    compilationError ("Invalid native MySQL " + sourceName + " call.")
                canonicalCall call ("CORE_MYSQL_" + sourceName) arguments
            | None when sourceName = "LENGTH" && sourceTool = SqlAgentToolType.MySQL ->
                // MySQL LENGTH counts bytes, even for multibyte text.
                if targetTool <> SqlAgentToolType.MySQL || arguments.Length <> 1 then
                    compilationError "MySQL byte LENGTH requires one argument and a MySQL target."
                canonicalCall call "OCTET_LENGTH" arguments
            | None when sourceName = "SYSDATE" && sourceTool = SqlAgentToolType.MySQL ->
                if targetTool <> sourceTool || not arguments.IsEmpty then
                    compilationError "MySQL SYSDATE() requires a MySQL target and no arguments."
                canonicalCall call "CORE_MYSQL_SYSDATE" []
            | None when sourceName = "JSON_UNQUOTE" ->
                if sourceTool <> SqlAgentToolType.MySQL || targetTool <> SqlAgentToolType.MySQL
                   || call.IsDistinct || not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                    compilationError "SQL capability 'json.operator.mysql_unquoted_arrow' is native-only."
                match arguments |> List.map Expr.unspan with
                | [ FunctionCall extraction ]
                    when FunctionName.value extraction.Name = "CORE_JSON_EXTRACT"
                         && not extraction.IsDistinct && extraction.AggregateOrderBy.IsEmpty
                         && extraction.AggregateSeparator.IsNone ->
                    match extraction.Arguments |> List.map Expr.unspan with
                    | [ (Column _ | BoundColumn(_, _)); Literal(ScalarValue.Text _) ] ->
                        canonicalCall call "CORE_MYSQL_JSON_TEXT" extraction.Arguments
                    | _ -> compilationError "MySQL JSON text extraction requires a column and a constant JSON path."
                | [_] -> canonicalCall call "JSON_UNQUOTE" arguments
                | _ -> compilationError "JSON_UNQUOTE requires exactly one argument."

            | None when sourceName = "FORMAT" && (sourceTool = SqlAgentToolType.Sqlite || sourceTool = SqlAgentToolType.Postgres) ->
                let limit = if sourceTool = SqlAgentToolType.Sqlite then 127 else 100
                if targetTool <> sourceTool || arguments.IsEmpty || arguments.Length > limit || call.IsDistinct
                   || not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                    compilationError "FORMAT requires native scalar arguments and a matching target."
                canonicalCall call "CORE_NATIVE_FORMAT" arguments
            | None when not (isNull sourceContract) ->
                match (requireSourceContract ()).CanonicalizationKind with
                | SqlSourceFunctionCanonicalizationKind.DateAdd ->
                    if call.IsDistinct then
                        compilationError "CORE_DATE_ADD does not support DISTINCT."
                    if not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                        compilationError "CORE_DATE_ADD does not support aggregate-local modifiers."
                    if arguments.Length <> 3 then
                        compilationError (sourceName + " requires exactly 3 arguments.")
                    let unit =
                        keywordValue (sourceName + " date-part unit") arguments[0]
                        |> fun value -> SqlDateMathUnit.Parse(value, sourceName)
                    DateAdd(unit, arguments[1], arguments[2])

                | SqlSourceFunctionCanonicalizationKind.DateDiff ->
                    if call.IsDistinct then
                        compilationError "CORE_DATE_DIFF does not support DISTINCT."
                    if not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                        compilationError "CORE_DATE_DIFF does not support aggregate-local modifiers."
                    let portableDay startValue endValue =
                        let canonical =
                            DateDiff(
                                SqlDateMathUnit.Day,
                                dateOnlyOperand targetTool startValue,
                                dateOnlyOperand targetTool endValue)
                        if targetTool = SqlAgentToolType.Sqlite then
                            Cast(canonical, CastType.forTarget targetTool SqlType.SqlInteger "INTEGER")
                        else canonical
                    match arguments with
                    | [ finish; startValue ] ->
                        portableDay startValue finish
                    | [ unitExpr; startValue; finish ] ->
                        let unit =
                            keywordValue (sourceName + " date-part unit") unitExpr
                            |> fun value -> SqlDateMathUnit.Parse(value, sourceName)
                        if (sourceTool = SqlAgentToolType.MsSqlServer
                            || sourceTool = SqlAgentToolType.Firebird
                            || (sourceTool = SqlAgentToolType.MySQL && sourceName = "TIMESTAMPDIFF"))
                           && sourceTool = targetTool then
                            DateDiff(unit, startValue, finish)
                        elif unit <> SqlDateMathUnit.Day then
                            let keyword = SqlDateMathUnit.Keyword unit
                            compilationError (
                                "Cross-dialect DATEDIFF unit '" + keyword + "' from " + string sourceTool + " to " + string targetTool
                                + " is not translated: SQL capability 'core_date_diff.unit." + keyword.ToLowerInvariant()
                                + "' is not modeled losslessly. DAY is the currently modeled portable intersection.")
                        else
                            portableDay startValue finish
                    | values ->
                        compilationError (
                            sourceName + " requires either the portable 2-argument (end, start) shape or the "
                            + "3-argument (unit, start, end) shape; received " + string values.Length + " arguments.")

                | SqlSourceFunctionCanonicalizationKind.DatePart ->
                    if call.IsDistinct then
                        compilationError "CORE_DATE_PART does not support DISTINCT."
                    if not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then
                        compilationError "CORE_DATE_PART does not support aggregate-local modifiers."
                    if arguments.Length <> 2 then
                        compilationError (sourceName + " requires exactly 2 arguments.")
                    let rawPart =
                        if sourceName = "DATE_PART" then
                            textLiteral "DATE_PART field" arguments[0]
                        else
                            keywordValue "DATEPART field" arguments[0]
                    let part =
                        match sourceTool, sourceName, rawPart.Trim().ToUpperInvariant() with
                        | SqlAgentToolType.MsSqlServer, "DATEPART", ("ISO_WEEK" | "ISOWK" | "ISOWW") -> "WEEK"
                        | SqlAgentToolType.MsSqlServer, "DATEPART", ("WEEK" | "WK" | "WW") ->
                            compilationError "SQL Server DATEPART(WEEK/WK/WW) depends on DATEFIRST and is not ISO week; use ISO_WEEK for ISO semantics."
                        | _, _, part -> part
                    if not (SqlDatePartCapabilityRules.IsRepresentedPart(part)) then
                        compilationError (
                            "Date part " + part
                            + " is outside the declared Core date-part family.")
                    Extract(ExtractField.create part, arguments[1])

                | SqlSourceFunctionCanonicalizationKind.DateFormat ->
                    if arguments.Length <> 2 then compilationError "DATE_FORMAT/FORMAT requires exactly 2 arguments."
                    let rawFormat = textLiteral "DATE_FORMAT format" arguments[1]
                    let translated =
                        try dateFormats.Translate(rawFormat, sourceTool, targetTool)
                        with
                        | :? FormatException as ex ->
                            raise (SqlCompilationException(
                                "portable date formatting from " + string sourceTool + " to " + string targetTool + " is not supported: " + ex.Message,
                                ex))
                        | :? NotSupportedException as ex ->
                            raise (SqlCompilationException(
                                "portable date formatting from " + string sourceTool + " to " + string targetTool + " is not supported: " + ex.Message,
                                ex))
                    canonicalCall call "CORE_DATE_FORMAT" [ arguments[0]; Literal(ScalarValue.Text translated) ]

                | SqlSourceFunctionCanonicalizationKind.DateParse ->
                    if arguments.Length <> 2 then compilationError "TO_DATE requires exactly 2 arguments."
                    let rawFormat = textLiteral "TO_DATE format" arguments[1]
                    let translated =
                        try dateFormats.Translate(rawFormat, sourceTool, targetTool)
                        with
                        | :? FormatException as ex ->
                            raise (SqlCompilationException(
                                "formatted date parsing from " + string sourceTool + " to " + string targetTool + " is not supported: " + ex.Message,
                                ex))
                        | :? NotSupportedException as ex ->
                            raise (SqlCompilationException(
                                "formatted date parsing from " + string sourceTool + " to " + string targetTool + " is not supported: " + ex.Message,
                                ex))
                    canonicalCall call "CORE_DATE_PARSE" [ arguments[0]; Literal(ScalarValue.Text translated) ]

                | SqlSourceFunctionCanonicalizationKind.Position ->
                    let canonicalArguments =
                        match arguments with
                        | [_; _] when sourceName = "STRPOS" || sourceName = "INSTR" -> arguments
                        | [needle; haystack] -> [haystack; needle]
                        | [needle; haystack; start] when sourceName = "POSITION" && sourceTool = SqlAgentToolType.Firebird ->
                            if targetTool <> SqlAgentToolType.Firebird then
                                compilationError "Three-argument POSITION requires a Firebird target."
                            [haystack; needle; start]
                        | _ -> compilationError (sourceName + " requires exactly 2 arguments.")
                    canonicalCall call "CORE_POSITION" canonicalArguments

                | SqlSourceFunctionCanonicalizationKind.JsonExtract ->
                    if arguments.Length <> 2 then compilationError "JSON_EXTRACT requires exactly 2 arguments."
                    canonicalCall call "CORE_JSON_EXTRACT" arguments

                | SqlSourceFunctionCanonicalizationKind.JsonSet ->
                    if arguments.Length <> 3 then compilationError "JSON_SET requires exactly 3 arguments."
                    canonicalCall call "CORE_JSON_SET" arguments

                | SqlSourceFunctionCanonicalizationKind.RegexMatch ->
                    if arguments.Length <> 2 then
                        compilationError ("Function 'CORE_REGEX_MATCH' requires 2 argument(s); received " + string arguments.Length + ".")
                    RegexMatch(arguments[0], arguments[1])

                | SqlSourceFunctionCanonicalizationKind.CurrentTimestamp ->
                    if not arguments.IsEmpty then compilationError (sourceName + " does not accept arguments.")
                    canonicalCall call "CORE_CURRENT_TIMESTAMP" []

                | SqlSourceFunctionCanonicalizationKind.OracleSysdate ->
                    if sourceTool <> SqlAgentToolType.Oracle then
                        compilationError "SYSDATE source semantics are modeled only for Oracle."
                    if not arguments.IsEmpty then
                        compilationError "Oracle SYSDATE does not accept arguments."
                    canonicalCall call "CORE_ORACLE_SYSDATE" []

                | SqlSourceFunctionCanonicalizationKind.StringAggregate ->
                    if sourceName = "STRING_AGG" && arguments.Length <> 2 then
                        compilationError "STRING_AGG requires exactly 2 arguments."
                    let normalizedArguments =
                        if sourceName = "GROUP_CONCAT" && sourceTool = SqlAgentToolType.MySQL then
                            if arguments.Length <> 1 then
                                compilationError (
                                    "MySQL GROUP_CONCAT comma-separated arguments are multiple value expressions, not a separator. "
                                    + "Core currently supports exactly one value expression; use portable STRING_AGG(value, separator) "
                                    + "or native SEPARATOR 'literal' for an explicit delimiter.")
                            let separator = call.AggregateSeparator |> Option.defaultValue ","
                            [ arguments.Head; Literal(ScalarValue.Text separator) ]
                        elif arguments.Length = 1 then
                            let separator =
                                match sourceName with
                                | "LISTAGG" -> ""
                                | "GROUP_CONCAT"
                                | "LIST" -> ","
                                | _ -> compilationError ("String aggregate '" + sourceName + "' requires an explicit separator.")
                            [ arguments.Head; Literal(ScalarValue.Text separator) ]
                        else arguments
                    canonicalCall call "CORE_STRING_AGG" normalizedArguments

                | value ->
                    compilationError (
                        "Unsupported source function canonicalization kind '" + string value + "' for function '" + sourceName + "'.")

            | None when sourceName = "DATE" && sourceTool = SqlAgentToolType.Sqlite ->
                if targetTool <> sourceTool || arguments.Length <> 1 then
                    compilationError "SQLite DATE requires one argument and a SQLite target."
                FunctionCall { call with Name = FunctionName.create "DATE"; Arguments = arguments }

            | None when sourceName = "DATE" && sourceTool = SqlAgentToolType.MySQL ->
                if arguments.Length <> 1 then
                    compilationError "MySQL DATE(expr) requires exactly 1 argument."
                if targetTool <> SqlAgentToolType.MySQL then
                    compilationError (
                        "MySQL DATE(expr) is currently a native-only source capability. "
                        + "Cross-provider lowering remains fail-closed because MySQL DATE coercion and invalid-input semantics "
                        + "are not proven equivalent to target CAST/date functions. Target provider is "
                        + string targetTool + ".")
                FunctionCall { call with Name = FunctionName.create "DATE"; Arguments = arguments }

            | None when NativeFunctionRules.contracts.ContainsKey sourceName ->
                if sourceTool <> targetTool then compilationError (sourceName + " is native-only.")
                let _, _, providers = NativeFunctionRules.contracts[sourceName]
                if not (List.contains sourceTool providers) then
                    compilationError ("SQL capability 'function." + sourceName.ToLowerInvariant() + "' is unavailable for " + string sourceTool + ".")
                if not (NativeFunctionRules.validPairs sourceName sourceTool arguments.Length) then
                    compilationError (sourceName + " requires complete key/value or path/value pairs.")
                let lo, hi = NativeFunctionRules.arity sourceName sourceTool
                if arguments.Length < lo || arguments.Length > hi then
                    compilationError (sourceName + " expects " + string lo + " to " + string hi + " arguments.")
                FunctionCall { call with Name = FunctionName.create sourceName; Arguments = arguments }

            | None when sourceName = "REPLACE" ->
                if sourceTool <> targetTool then
                    compilationError "REPLACE is native-only because NULL, collation and truncation semantics differ across providers."
                if arguments.Length <> 3 && not (sourceTool = SqlAgentToolType.Oracle && arguments.Length = 2) then
                    compilationError "REPLACE requires three arguments. Oracle also accepts two."
                FunctionCall { call with Name = FunctionName.create "REPLACE"; Arguments = arguments }

            | None when sourceName = "COALESCE" ->
                if arguments.Length < 2 then compilationError "COALESCE requires at least 2 arguments."
                let renderedName =
                    if FunctionName.requiresNativeIdentifierSemantics call.Name then
                        call.Name
                    else
                        FunctionName.create "COALESCE"
                FunctionCall { call with Name = renderedName; Arguments = arguments }

            | None when SqlCanonicalFunctionRegistry.IsDirectPortable(sourceRegistryName) ->
                let renderedName =
                    if sourceTool = targetTool && FunctionName.requiresNativeIdentifierSemantics call.Name then
                        call.Name
                    else
                        let name = if sourceTool = targetTool then sourceName else sourceRegistryName
                        FunctionName.create name
                FunctionCall { call with Name = renderedName; Arguments = arguments }

            | None ->
                let sourceDefinition =
                    match functionRegistry.Find(sourceTool, sourceRegistryName, arguments.Length) |> Option.ofObj with
                    | Some definition -> definition
                    | None ->
                        compilationError (
                            "Function '" + sourceName + "' is not registered for source dialect "
                            + string sourceTool + "; normalization remains fail-closed.")
                if not sourceDefinition.Semantic.HasValue then
                    compilationError ("Function '" + sourceName + "' has no portable semantic mapping from " + string sourceTool + ".")

                let semantic = sourceDefinition.Semantic.Value
                if sourceTool <> targetTool then
                    match semantic with
                    | SemanticFunction.Random ->
                        compilationError (
                            "Random function '" + sourceName + "' is not translated across dialects because providers differ in value range and evaluation frequency.")
                    | SemanticFunction.StringLength when sourceTool = SqlAgentToolType.MsSqlServer ->
                        if arguments.Length <> 1 then compilationError "SQL Server LEN requires exactly 1 argument."
                        let targetLength =
                            match targetTool with
                            | SqlAgentToolType.Postgres
                            | SqlAgentToolType.Oracle
                            | SqlAgentToolType.Sqlite -> "LENGTH"
                            | SqlAgentToolType.MySQL
                            | SqlAgentToolType.Firebird -> "CHAR_LENGTH"
                            | value -> compilationError ("SQL Server LEN has no Core cross-dialect lowering for target provider " + string value + ".")
                        let trimmed = FunctionCall(emptyFunction "RTRIM" [ arguments.Head ])
                        FunctionCall { call with Name = FunctionName.create targetLength; Arguments = [ trimmed ] }
                    | SemanticFunction.StringLength when targetTool = SqlAgentToolType.MsSqlServer ->
                        compilationError "Portable string length cannot be translated losslessly to SQL Server LEN because LEN excludes trailing spaces."
                    | SemanticFunction.Repeat when sourceTool = SqlAgentToolType.MsSqlServer || targetTool = SqlAgentToolType.MsSqlServer ->
                        compilationError "REPLICATE/REPEAT is not translated across SQL Server because SQL Server REPLICATE can truncate non-MAX inputs."
                    | SemanticFunction.Coalesce when sourceName <> "COALESCE" ->
                        compilationError (
                            "Provider-specific null function '" + sourceName
                            + "' is not translated across dialects because its type-conversion rules differ from COALESCE.")
                    | _ ->
                        let targetDefinition =
                            match functionRegistry.Find(targetTool, semantic, arguments.Length) |> Option.ofObj with
                            | Some definition -> definition
                            | None ->
                                compilationError (
                                    "Semantic function '" + string semantic + "' with " + string arguments.Length
                                    + " argument(s) is not supported by " + string targetTool + ".")
                        if targetDefinition.TranslationKind = FunctionTranslationKind.Template
                           || targetDefinition.TranslationKind = FunctionTranslationKind.Specialized then
                            compilationError (
                                "Function '" + sourceName + "' requires Core " + string targetDefinition.TranslationKind
                                + " translation for target provider " + string targetTool
                                + "; no lossless Core translator is registered yet.")
                        FunctionCall { call with Name = FunctionName.create (targetDefinition.Name.Trim().ToUpperInvariant()); Arguments = arguments }
                else
                    let renderedName =
                        if FunctionName.requiresNativeIdentifierSemantics call.Name then
                            call.Name
                        else
                            FunctionName.create sourceName
                    FunctionCall { call with Name = renderedName; Arguments = arguments }

    and private normalizeCteAliases (cte: Cte) =
        // The Query has already been normalized by the mixed post-order
        // mapper, so aliases are lowered after the CTE body completes.
        if cte.ColumnAliases.IsEmpty then cte
        else
            let projection = cte.Query.Head.Projection
            if projection |> List.exists (fun item ->
                match Expr.unspan item.Expression with Wildcard _ -> true | _ -> false) then
                invalidOp (
                    "CTE '" + cte.Name.Value
                    + "' column aliases cannot be lowered safely when the CTE projection contains a wildcard.")
            if projection.Length <> cte.ColumnAliases.Length then
                invalidOp (
                    "CTE '" + cte.Name.Value + "' declares "
                    + string cte.ColumnAliases.Length
                    + " column alias(es) but its statically modeled projection has "
                    + string projection.Length + " column(s).")
            let rewritten =
                (projection, cte.ColumnAliases)
                ||> List.map2 (fun item alias -> { item with Alias = Some alias })
                |> NonEmpty.ofList "CTE projection"
            { cte with
                ColumnAliases = []
                Query =
                    { cte.Query with
                        Head = { cte.Query.Head with ProjectionItems = rewritten } } }

    and private normalizeQuery sourceDialect target (query: Query) =
        // Deep, inert scalar wrappers were already proven safe for peeling
        // and rebuilding; retain that optimization instead of allocating a
        // full mixed-graph frame set at each of thousands of nested SELECTs.
        if RewriteAstTraversal.trySimpleScalarChain query |> Option.isSome then
            let wrappers = ResizeArray<struct (Query * SelectItem)>()
            let mutable current = query
            let mutable peeling = true
            while peeling do
                match RewriteAstTraversal.trySimpleScalarChain current with
                | Some(item, child) ->
                    RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation
                    wrappers.Add(struct (current, item))
                    current <- child
                | None -> peeling <- false
            let mutable normalized = normalizeQuery sourceDialect target current
            for index = wrappers.Count - 1 downto 0 do
                let struct (outer, item) = wrappers.[index]
                normalized <- RewriteAstTraversal.rebuildSimpleScalarChain outer item normalized
            normalized
        else
            let select = query.Head
            let plainSource = function
                | OracleRows _ | JsonRecords _ | NamedTable _ | CteTable _ -> true
                | ModifiedTable _ | DerivedTable _ | LateralDerivedTable _ -> false
            let queryFree expression =
                not (RewriteAstTraversal.exists true
                    (function
                     | ScalarSubquery _ | Exists _ | InSubquery _ -> true
                     | _ -> false) expression)
            let isFlat =
                // This branch has no child Query anywhere, including CASE,
                // aggregate-local ORDER BY, join ON or statement ORDER BY.
                // Scanning AST expressions is iterative and has no semantic
                // effects, so the old scalar fast path retains its exact
                // source-order error and parameter behavior.
                query.SetOperations.IsEmpty
                && select.Ctes.IsEmpty
                && (select.From |> Option.map plainSource |> Option.defaultValue true)
                && (select.Joins |> List.forall (fun join ->
                    plainSource join.Source
                    && (join.Predicate |> Option.map queryFree |> Option.defaultValue true)))
                && (match select.DistinctMode with
                    | SelectDistinct.DistinctOn values ->
                        NonEmpty.toList values |> List.forall queryFree
                    | SelectDistinct.AllRows | SelectDistinct.DistinctRows -> true)
                && (NonEmpty.toList select.ProjectionItems
                    |> List.forall (fun item -> queryFree item.Expression))
                && (select.Where |> Option.map queryFree |> Option.defaultValue true)
                && (select.GroupBy |> List.forall queryFree)
                && (select.Having |> Option.map queryFree |> Option.defaultValue true)
                && (query.OrderBy |> List.forall (fun item -> queryFree item.Expression))
            if isFlat then
                RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation
                let head =
                    { select with
                        DistinctMode =
                            select.DistinctMode
                            |> mapDistinctOn (normalizeExpr sourceDialect target)
                        ProjectionItems =
                            select.ProjectionItems
                            |> NonEmpty.map (fun item ->
                                { item with
                                    Expression =
                                        normalizeExpr sourceDialect target item.Expression })
                        Joins =
                            select.Joins
                            |> List.map (function
                                | OnJoin(kind, source, predicate) ->
                                    OnJoin(kind, source, normalizeExpr sourceDialect target predicate)
                                | other -> other)
                        Where = select.Where |> Option.map (normalizeExpr sourceDialect target)
                        GroupBy = select.GroupBy |> List.map (normalizeExpr sourceDialect target)
                        Having = select.Having |> Option.map (normalizeExpr sourceDialect target) }
                { query with
                    Head = head
                    OrderBy =
                        query.OrderBy
                        |> List.map (fun order ->
                            { order with
                                Expression =
                                    normalizeExpr sourceDialect target order.Expression }) }
            else
                // Mixed Query/Expr/Select/CTE/Source/Join edges are handled
                // by one heap-backed post-order frame machine, never by a
                // depth-proportional callback chain.
                RewriteAstTraversal.mapQueryGraphPostOrder
                    (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
                    (normalizeScalarNode sourceDialect target)
                    (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
                    normalizeCteAliases
                    query

    and private normalizeSource sourceDialect target (source: TableSource) =
        RewriteAstTraversal.mapSourceGraphPostOrder
            (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
            (normalizeScalarNode sourceDialect target)
            (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
            normalizeCteAliases
            source

    let private normalizeReturning source target (items: ReturningItem list) =
        items
        |> List.map (function
            | ReturningColumn(identifier, alias) ->
                ReturningColumn(identifier, alias)
            | ReturningWildcard alias ->
                ReturningWildcard alias
            | ReturningExpression(expression, alias) ->
                ReturningExpression(normalizeExpr source target expression, alias))

    let private normalizeDocument source target document =
        let statement =
            match document.Statement with
            | QueryStatement query -> QueryStatement(normalizeQuery source target query)
            | InsertStatement insert ->
                let input =
                    match insert.Input with
                    | Values rows -> Values(rows |> NonEmpty.map (NonEmpty.map (normalizeExpr source target)))
                    | QuerySource query -> QuerySource(normalizeQuery source target query)
                    | DefaultValues -> DefaultValues
                InsertStatement { insert with Input = input; Returning = normalizeReturning source target insert.Returning }
            | UpdateStatement update ->
                UpdateStatement
                    { update with
                        Ctes = update.Ctes |> List.map (fun cte ->
                            { cte with Query = normalizeQuery source target cte.Query })
                        AssignmentItems =
                            update.AssignmentItems
                            |> NonEmpty.map (fun assignment ->
                                { assignment with Value = normalizeExpr source target assignment.Value })
                        From = update.From |> List.map (normalizeSource source target)
                        Where = update.Where |> Option.map (normalizeExpr source target)
                        Returning = normalizeReturning source target update.Returning }
            | DeleteStatement delete ->
                DeleteStatement
                    { delete with
                        Ctes = delete.Ctes |> List.map (fun cte ->
                            { cte with Query = normalizeQuery source target cte.Query })
                        Using = delete.Using |> List.map (normalizeSource source target)
                        Where = delete.Where |> Option.map (normalizeExpr source target)
                        Returning = normalizeReturning source target delete.Returning }
            | MergeStatement merge ->
                let matched =
                    merge.Matched
                    |> Option.map (function
                        | MergeDelete -> MergeDelete
                        | MergeUpdate assignments ->
                            assignments
                            |> NonEmpty.map (fun assignment ->
                                { assignment with Value = normalizeExpr source target assignment.Value })
                            |> MergeUpdate)
                let notMatched =
                    merge.NotMatched
                    |> Option.map (fun mergeInsert ->
                        { mergeInsert with
                            InsertValues =
                                mergeInsert.InsertValues |> NonEmpty.map (normalizeExpr source target) })
                MergeStatement
                    { merge with
                        Source =
                            { merge.Source with
                                SourceValues = merge.Source.SourceValues |> NonEmpty.map (normalizeExpr source target) }
                        MatchPredicate = normalizeExpr source target merge.MatchPredicate
                        Matched = matched
                        NotMatched = notMatched }
        { document with Statement = statement }

    let internal normalizeDocumentForInspection sourceDialect targetRuntime document =
        normalizeDocument sourceDialect targetRuntime document

    let private bindExtensions (bindings: Collections.Immutable.ImmutableDictionary<string,SqlExtensionFunction>) source target (document: Document) =
        match document.Statement with
        | QueryStatement query when not bindings.IsEmpty ->
            let resolve = function
                | FunctionCall call as expr when not (FunctionName.requiresNativeIdentifierSemantics call.Name) ->
                    let alias = FunctionName.value call.Name
                    match bindings.TryGetValue alias with
                    | false, _ -> expr
                    | true, item ->
                        if source <> item.Provider || target <> item.Provider then
                            compilationError ("Extension alias " + alias + " requires matching source and target providers.")
                        if call.Arguments.Length <> item.Arity then
                            compilationError ("Extension alias " + alias + " requires " + string item.Arity + " arguments.")
                        let nativeName =
                            match item.Schema with
                            | null ->
                                // Keep the call opaque to built-in rewrites and strict native-function policies.
                                Identifier.create
                                    [ { Value = item.FunctionName.ToLowerInvariant()
                                        WasQuoted = true
                                        PreserveSpelling = true
                                        Span = { Start = -1; Length = 0 } } ]
                                |> FunctionName.ofIdentifier
                            | schema -> FunctionName.create (schema + "." + item.FunctionName)
                        FunctionCall { call with Name = nativeName }
                | expr -> expr
            let rewritten = RewriteAstTraversal.mapQueryGraphPostOrder ignore resolve ignore id query
            { document with Statement = QueryStatement rewritten }
        | _ -> document

    let normalize bindings enforceDialectSyntax sourceDialect targetRuntime sourceRegexProof sourceOrdering mySqlPipes sourceProfile targetProfile liveKeyAssurance sqlServerLiveProof schemaSnapshot bound =
        Transition.normalize
            (fun document ->
                withCompilationDiagnostic
                    "SQL_SOURCE_VALIDATION_REJECTED"
                    SqlDiagnosticStage.SourceValidation
                    SqlDiagnosticCategory.Capability
                    document.Span
                    (fun () -> RewriteSourceValidation.verifyRegexDocument sourceRegexProof document)

                let source = sourceProvider sourceDialect
                let target = TargetRuntime.provider targetRuntime

                withCompilationDiagnostic
                    "SQL_SEMANTIC_VALIDATION_FAILED"
                    SqlDiagnosticStage.SemanticValidation
                    SqlDiagnosticCategory.Semantic
                    document.Span
                    (fun () ->
                        AggregateValidation.validateDocument
                            enforceDialectSyntax
                            source
                            sourceProfile
                            target
                            targetProfile
                            liveKeyAssurance
                            sqlServerLiveProof
                            schemaSnapshot
                            document)

                if enforceDialectSyntax then
                    withCompilationDiagnostic
                        "SQL_SOURCE_VALIDATION_REJECTED"
                        SqlDiagnosticStage.SourceValidation
                        SqlDiagnosticCategory.Capability
                        document.Span
                        (fun () ->
                            // Preserve source dialect errors unless this exact native overload is enabled.
                            let allowNative name =
                                source = target && InventoryCalls.contains source name
                                && isNull (InventoryCalls.targetError target name targetProfile)
                            RewriteSourceValidation.validateRawDocument (source, allowNative) sourceOrdering mySqlPipes document)

                withCompilationDiagnostic
                    "SQL_NORMALIZATION_REJECTED"
                    SqlDiagnosticStage.SemanticValidation
                    SqlDiagnosticCategory.Semantic
                    document.Span
                    (fun () ->
                        bindExtensions bindings source target document
                        |> normalizeDocument sourceDialect targetRuntime))
            bound

    let private identifierText = Identifier.text

    let private identifierDiagnosticSpan identifier =
        let parts = Identifier.parts identifier
        match parts with
        | [] -> null
        | first :: _ ->
            let last = List.last parts
            if first.Span.Start < 0 || last.Span.Start < 0 then null
            else
                let finish = last.Span.Start + max 0 last.Span.Length
                SqlDiagnosticSpan(first.Span.Start, max 0 (finish - first.Span.Start))

    let private ensureTableAllowed allowedTables identifier =
        match allowedTables with
        | None | Some [] -> ()
        | Some allowed ->
            let table = identifierText identifier
            if not (allowed |> List.exists (fun value -> StringComparer.OrdinalIgnoreCase.Equals(value, table))) then
                let message = "SQL plan is not authorized to access table(s): " + table
                let diagnostic =
                    SqlDiagnostic(
                        "SQL_POLICY_TABLE_NOT_ALLOWED",
                        SqlDiagnosticStage.Policy,
                        SqlDiagnosticCategory.Policy,
                        message,
                        identifierDiagnosticSpan identifier)
                let error = UnauthorizedAccessException(message)
                error.Data[diagnosticDataKey] <- diagnostic
                raise error

    let private isWildcard expression =
        match Expr.unspan expression with
        | Wildcard _ -> true
        | _ -> false

    let private ensureNoDistinctWildcard (call: FunctionCall) =
        if call.IsDistinct && call.Arguments |> List.exists isWildcard then
            invalidOp "COUNT(DISTINCT *) is not a valid Core aggregate shape."

    // All policy checks run as an explicit continuation-machine traversal.
    // Preserve the legacy recursive walk's first-error order, notably CTEs
    // before SELECT, query alias checks before UNION tails, and ON predicates.
    let private validateWalk allowedTables frame =
        RewriteAstTraversal.iterIncludingQueries (function
            | RewriteAstTraversal.ExprNode(RawRegexCall _) ->
                invalidOp "Raw REGEXP_LIKE reached plan validation before canonicalization."
            | RewriteAstTraversal.ExprNode(FunctionCall call) ->
                ensureNoDistinctWildcard call
            | RewriteAstTraversal.SourceNode(NamedTable(identifier, _)) ->
                ensureTableAllowed allowedTables identifier
            | RewriteAstTraversal.AfterCtes select ->
                if select.From.IsNone && select.Joins.IsEmpty
                   && (select.Projection |> List.exists (fun item -> isWildcard item.Expression)) then
                    invalidOp "Column reference '*' requires a FROM source in the portable Core query model."
            | RewriteAstTraversal.AfterQueryHead query ->
                let duplicateAliases = HashSet<string>(StringComparer.OrdinalIgnoreCase)
                let seenAliases = HashSet<string>(StringComparer.OrdinalIgnoreCase)
                for item in query.Head.Projection do
                    match item.Alias with
                    | Some alias when not (seenAliases.Add alias.Value) ->
                        duplicateAliases.Add alias.Value |> ignore
                    | _ -> ()
                if duplicateAliases.Count > 0 then
                    for order in query.OrderBy do
                        match Expr.unspan order.Expression with
                        | Column identifier
                        | BoundColumn(identifier, ProjectionAlias)
                            when Identifier.parts identifier |> List.length = 1 ->
                            let name = identifierText identifier
                            if duplicateAliases.Contains name then
                                if query.Head.From.IsNone && query.Head.Joins.IsEmpty then
                                    invalidOp ("ORDER BY projection alias '" + name + "' is ambiguous in a no-FROM query.")
                                else
                                    invalidOp ("ORDER BY alias '" + name + "' is ambiguous.")
                        | _ -> ()
            | _ -> ()) frame

    let private validateExpr allowedTables expression =
        validateWalk allowedTables (RewriteAstTraversal.ExprNode expression)

    let private validateSource allowedTables source =
        validateWalk allowedTables (RewriteAstTraversal.SourceNode source)

    let private validateQuery allowedTables query =
        validateWalk allowedTables (RewriteAstTraversal.QueryNode query)

    // Use heap-backed work frames rather than consuming a CLR call frame
    // for every nested INSERT VALUES scalar expression.
    let private validateInsertValueScope expression =
        RewriteAstTraversal.iter (function
            | Column identifier
            | BoundColumn(identifier, _) ->
                invalidOp ("INSERT VALUES scalar expression cannot reference column '" + identifierText identifier + "' outside a scalar subquery; use INSERT ... SELECT when the inserted value depends on a source row.")
            | Wildcard _ | OrderOrdinal _ ->
                invalidOp "INSERT VALUES scalar expression cannot contain a wildcard or ORDER BY ordinal."
            | RawRegexCall _ ->
                invalidOp "Raw REGEXP_LIKE reached INSERT validation before canonicalization."
            | _ -> ()) expression

    let private projectionWidth query =
        if query.Head.Projection |> List.exists (fun item -> isWildcard item.Expression) then None
        else Some query.Head.Projection.Length

    let private validateInsertShape insert =
        match insert.Input with
        | DefaultValues -> ()
        | Values rows ->
            if insert.Columns.IsEmpty && insert.Conflict.IsSome then
                invalidOp "INSERT conflict handling requires explicit target columns; implicit target-column order is not admitted for conflict proofs."
            let expectedImplicitWidth =
                if insert.Columns.IsEmpty then
                    rows |> NonEmpty.toList |> List.head |> NonEmpty.length |> Some
                else None
            rows
            |> NonEmpty.iter (fun row ->
                match expectedImplicitWidth with
                | Some expected when NonEmpty.length row <> expected ->
                    invalidOp "INSERT VALUES without an explicit column list requires every row to have the same width."
                | None when NonEmpty.length row <> insert.Columns.Length ->
                    invalidOp "INSERT VALUES row width does not match target column count."
                | _ -> ()
                row |> NonEmpty.iter validateInsertValueScope)
        | QuerySource query ->
            if insert.Columns.IsEmpty then
                ()
            else
                match projectionWidth query with
                | None -> invalidOp "INSERT ... SELECT requires a statically known source projection width; wildcard projections are rejected at the Core validation boundary."
                | Some width when width <> insert.Columns.Length ->
                    invalidOp ("INSERT ... SELECT projection width " + string width + " does not match target column count " + string insert.Columns.Length + ".")
                | _ -> ()

    let private validateReturning allowedTables (items: ReturningItem list) =
        items |> List.iter (fun (item: ReturningItem) -> validateExpr allowedTables item.Expression)

    let private validateDocument allowedTables document =
        match document.Statement with
        | QueryStatement query -> validateQuery allowedTables query
        | InsertStatement insert ->
            ensureTableAllowed allowedTables insert.Target
            validateInsertShape insert
            match insert.Input with
            | Values rows -> rows |> NonEmpty.iter (NonEmpty.iter (validateExpr allowedTables))
            | QuerySource query -> validateQuery allowedTables query
            | DefaultValues -> ()
            validateReturning allowedTables insert.Returning
        | UpdateStatement update ->
            update.Ctes |> List.iter (fun cte -> validateQuery allowedTables cte.Query)
            ensureTableAllowed allowedTables update.Target
            update.From |> List.iter (validateSource allowedTables)
            update.AssignmentItems |> NonEmpty.iter (fun assignment -> validateExpr allowedTables assignment.Value)
            update.Where |> Option.iter (validateExpr allowedTables)
            validateReturning allowedTables update.Returning
        | DeleteStatement delete ->
            delete.Ctes |> List.iter (fun cte -> validateQuery allowedTables cte.Query)
            ensureTableAllowed allowedTables delete.Target
            delete.Using |> List.iter (validateSource allowedTables)
            delete.Where |> Option.iter (validateExpr allowedTables)
            validateReturning allowedTables delete.Returning
        | MergeStatement merge ->
            ensureTableAllowed allowedTables merge.Target
            merge.Source.SourceValues |> NonEmpty.iter (validateExpr allowedTables)
            validateExpr allowedTables merge.MatchPredicate
            merge.Matched
            |> Option.iter (function
                | MergeDelete -> ()
                | MergeUpdate assignments ->
                    assignments |> NonEmpty.iter (fun item -> validateExpr allowedTables item.Value))
            merge.NotMatched
            |> Option.iter (fun mergeInsert ->
                mergeInsert.InsertValues |> NonEmpty.iter (validateExpr allowedTables))
        document

    let validate allowedTables targetRuntime targetProfile sourceExpressions targetExpressions sourceJoins targetJoins targetOrdering sourceDml targetDml conflictProofs canonical =
        let document = Canonical.value canonical

        let sourceCheck action =
            withCompilationDiagnostic
                "SQL_SOURCE_VALIDATION_REJECTED"
                SqlDiagnosticStage.SourceValidation
                SqlDiagnosticCategory.Capability
                document.Span
                action

        let semanticCheck action =
            withCompilationDiagnostic
                "SQL_SEMANTIC_VALIDATION_FAILED"
                SqlDiagnosticStage.SemanticValidation
                SqlDiagnosticCategory.Semantic
                document.Span
                action

        let targetCheck action =
            withCompilationDiagnostic
                "SQL_TARGET_CAPABILITY_REJECTED"
                SqlDiagnosticStage.TargetCapability
                SqlDiagnosticCategory.Capability
                document.Span
                action

        targetCheck (fun () -> RewriteStructuralValidation.validateNestedCteDocument targetRuntime document)
        targetCheck (fun () -> RewriteStructuralValidation.validateNoFromDocument targetRuntime document)
        sourceCheck (fun () ->
            RewriteCapabilityValidation.proveFilterDocument
                sourceCapabilityMessage sourceExpressions false document)
        targetCheck (fun () ->
            let provider = TargetRuntime.provider targetRuntime
            let allowFilteredCount =
                provider = SqlAgentToolType.MySQL
                || provider = SqlAgentToolType.MsSqlServer
            RewriteCapabilityValidation.proveFilterDocument
                targetCapabilityMessage targetExpressions allowFilteredCount document)

        let validated =
            semanticCheck (fun () ->
                SemanticValidation.validateDocument targetRuntime document
                validateDocument allowedTables document)

        targetCheck (fun () -> RewriteCapabilityValidation.proveTargetDocument targetRuntime targetProfile targetExpressions validated |> ignore)
        sourceCheck (fun () -> RewritePlanCapabilityValidation.proveJoins sourceCapabilityMessage sourceJoins validated)
        targetCheck (fun () -> RewritePlanCapabilityValidation.proveJoins targetCapabilityMessage targetJoins validated)
        targetCheck (fun () -> RewritePlanCapabilityValidation.proveOrderingAndPaging targetRuntime targetOrdering validated)
        sourceCheck (fun () -> RewritePlanCapabilityValidation.proveDml sourceCapabilityMessage sourceDml validated)
        targetCheck (fun () -> RewritePlanCapabilityValidation.proveDml targetCapabilityMessage targetDml validated)
        targetCheck (fun () -> RewritePlanCapabilityValidation.proveConflicts targetRuntime conflictProofs validated)
        ValidatedSql(validated, targetRuntime)
