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

    let private normalizeJoin source target join =
        if SqlApplyJoinCapabilityRules.CanLowerToLateral(sourceProvider source, TargetRuntime.provider target) then
            match join with
            | ApplyJoin(ApplyKind.CrossApply, DerivedTable(query, alias)) ->
                CrossJoin(LateralDerivedTable(query, alias))
            | ApplyJoin(ApplyKind.OuterApply, DerivedTable(query, alias)) ->
                OnJoin(OnJoinKind.Left, LateralDerivedTable(query, alias), Literal(ScalarValue.Boolean true))
            | other -> other
        elif SqlLateralDerivedTableCapabilityRules.CanLowerToApply(sourceProvider source, TargetRuntime.provider target) then
            match join with
            | CrossJoin(LateralDerivedTable(query, alias)) -> ApplyJoin(ApplyKind.CrossApply, DerivedTable(query, alias))
            | OnJoin((OnJoinKind.Inner | OnJoinKind.Left) as kind, LateralDerivedTable(query, alias), predicate) ->
                match Expr.unspan predicate with
                | Literal(ScalarValue.Boolean true) ->
                    let applied = if kind = OnJoinKind.Left then ApplyKind.OuterApply else ApplyKind.CrossApply
                    ApplyJoin(applied, DerivedTable(query, alias))
                | _ -> join
            | other -> other
        else join

    // PostgreSQL civil year fields have closed Gregorian arithmetic for
    // positive, proved date/local-timestamp literals. Keep the year
    // extraction and all arithmetic in the executing target database.
    let private lowerCivilDatePart source target (field: ExtractField) operand =
        let part = ExtractField.value field |> fun value -> value.ToUpperInvariant()
        let proven =
            match Expr.unspan operand with
            | Literal(ScalarValue.Date date) -> date.Year >= 1753
            | Literal(ScalarValue.LocalDateTime stamp) -> stamp.Year >= 1753
            | _ -> false
        if source = SqlAgentToolType.Postgres && target <> SqlAgentToolType.Postgres
           && proven && (part = "CENTURY" || part = "DECADE" || part = "MILLENNIUM") then
            let n v = Literal(ScalarValue.Integer v)
            let year = Extract(ExtractField.create "YEAR", operand)
            let adjusted = if part = "DECADE" then year else Binary(BinaryOperator.Subtract, year, n 1L)
            let divisor = n (if part = "CENTURY" then 100L elif part = "DECADE" then 10L else 1000L)
            let divisible = Binary(BinaryOperator.Subtract, adjusted, Binary(BinaryOperator.Modulo, adjusted, divisor))
            let quotient = Binary(BinaryOperator.Divide, divisible, divisor)
            if part = "DECADE" then quotient else Binary(BinaryOperator.Add, quotient, n 1L)
        else Extract(field, operand)

    let private closedScalar source target name (call: FunctionCall) =
        let text value = Literal(ScalarValue.Text value)
        let iso value = canonicalCall call "CORE_DATE_FORMAT" [value; text "YYYY-MM-DD"]
        let jsonTarget = target = SqlAgentToolType.Firebird || target = SqlAgentToolType.Oracle
        let extraction = jsonTarget || target = SqlAgentToolType.MsSqlServer
        let jsonText mysql args =
            match RewriteScalarTypeEvidence.tryJsonText mysql args with
            | Some (Literal ScalarValue.Null) when target = SqlAgentToolType.Firebird ->
                Some(Cast(Literal ScalarValue.Null, CastType.forTarget target (SqlType.SqlVariableString(Some 16)) "VARCHAR(16)"))
            | result -> result
        if call.IsDistinct || not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome then None
        else
            match source, name, call.Arguments |> List.map Expr.unspan with
            | SqlAgentToolType.Sqlite, "STRFTIME", [Literal(ScalarValue.Text format); Literal(ScalarValue.Text value)] ->
                let pattern = if value.Length = 10 then "yyyy-MM-dd" else "yyyy-MM-dd HH:mm:ss"
                match RewriteScalarTypeEvidence.tryCivilStamp pattern value with
                | Some stamp when target = SqlAgentToolType.Firebird && format = "%Y-%m-%d" ->
                    Some(iso (Literal(ScalarValue.LocalDateTime stamp)))
                | Some stamp when target = SqlAgentToolType.Oracle ->
                    let digits = function
                        | "%H" -> Some "HH"
                        | "%M" -> Some "mm"
                        | "%S" -> Some "ss"
                        | _ -> None
                    digits format |> Option.map (fun mask -> text (stamp.ToString(mask, Globalization.CultureInfo.InvariantCulture)))
                | _ -> None
            | SqlAgentToolType.MsSqlServer, "FORMAT", [Literal(ScalarValue.Date date); Literal(ScalarValue.Text "yyyy-MM-dd"); Literal(ScalarValue.Text "en-US")]
                when target = SqlAgentToolType.Firebird && date.Year >= 1753 ->
                Some(iso (Literal(ScalarValue.Date date)))
            | SqlAgentToolType.MsSqlServer, "DATEPART", [unitExpr; Literal(ScalarValue.Text raw)] when target = SqlAgentToolType.Oracle ->
                match (keywordValue "DATEPART field" unitExpr).ToUpperInvariant(), RewriteScalarTypeEvidence.tryCivilStamp "yyyy-MM-dd'T'HH:mm:ss" raw with
                | (("HOUR" | "MINUTE" | "SECOND") as unitName), Some stamp ->
                    Some(Extract(ExtractField.create unitName, Literal(ScalarValue.LocalDateTime stamp)))
                | _ -> None
            | SqlAgentToolType.MySQL, "JSON_EXTRACT", args when extraction ->
                jsonText true args
            | SqlAgentToolType.Postgres, "JSON_EXTRACT_PATH_TEXT", [doc; Literal(ScalarValue.Text key)]
                when extraction && not (key.Contains('[')) ->
                jsonText false [doc; text ("$." + key)]
            | SqlAgentToolType.Postgres, "JSON_EXTRACT_PATH_TEXT", [doc; Literal(ScalarValue.Text key); Literal(ScalarValue.Text index)]
                when extraction && not (key.Contains('[')) ->
                jsonText false [doc; text ("$." + key + "[" + index + "]")]
            | SqlAgentToolType.MySQL, "JSON_SET", args when jsonTarget ->
                RewriteScalarTypeEvidence.trySingletonUpdate false args
            | SqlAgentToolType.MsSqlServer, "JSON_MODIFY", args when jsonTarget ->
                RewriteScalarTypeEvidence.trySingletonUpdate true args
            | SqlAgentToolType.Postgres, "JSONB_SET", [doc; Literal(ScalarValue.Text path); Literal(ScalarValue.Text raw)]
                when jsonTarget && path.StartsWith("{", StringComparison.Ordinal) && path.EndsWith("}", StringComparison.Ordinal) ->
                match Int64.TryParse(raw, Globalization.NumberStyles.AllowLeadingSign, Globalization.CultureInfo.InvariantCulture) with
                | true, n when n.ToString(Globalization.CultureInfo.InvariantCulture) = raw ->
                    RewriteScalarTypeEvidence.trySingletonUpdate false [doc; text ("$." + path.Substring(1, path.Length - 2)); Literal(ScalarValue.Integer n)]
                | _ -> None
            | _ -> None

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
        | Binary(op, left, right) when sourceProvider source = SqlAgentToolType.Postgres
                                      && TargetRuntime.provider target <> SqlAgentToolType.Postgres ->
            RewriteScalarTypeEvidence.tryFixedIntervalArithmetic op left right |> Option.defaultValue rebuilt
        | Extract(field, operand) ->
            lowerCivilDatePart (sourceProvider source) (TargetRuntime.provider target) field operand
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
            let closed =
                match sourceName with
                | "STRFTIME" | "FORMAT" | "DATEPART" | "JSON_EXTRACT" | "JSON_EXTRACT_PATH_TEXT"
                | "JSON_SET" | "JSON_MODIFY" | "JSONB_SET" when sourceTool <> targetTool ->
                    closedScalar sourceTool targetTool sourceName call
                | _ -> None
            match currentKind with
            | None when closed.IsSome -> closed.Value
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
            | None when (sourceTool = SqlAgentToolType.Postgres || sourceTool = SqlAgentToolType.Sqlite)
                        && (targetTool = SqlAgentToolType.MsSqlServer || targetTool = SqlAgentToolType.MySQL)
                        && (sourceName = "LAG" || sourceName = "LEAD")
                        && (arguments.Length = 2 || arguments.Length = 3)
                        && not call.IsDistinct && call.AggregateOrderBy.IsEmpty
                        && call.AggregateSeparator.IsNone ->
                // PostgreSQL and SQLite evaluate adjacent negative offsets in the
                // opposite navigation direction. Lower only an exact int4
                // literal whose absolute value is representable as int4.
                match arguments with
                | value :: offset :: rest ->
                    match Expr.unspan offset with
                    | Literal(ScalarValue.Integer n) when n < 0L && n >= -(int64 Int32.MaxValue) && (sourceTool <> SqlAgentToolType.Sqlite || n = -1L || sourceName = "LEAD") ->
                        let opposite = if sourceName = "LAG" then "LEAD" else "LAG"
                        canonicalCall call opposite (value :: Literal(ScalarValue.Integer(-n)) :: rest)
                    | _ -> FunctionCall call
                | _ -> FunctionCall call
            | None when RewriteScalarTypeEvidence.isIsoParseTarget targetTool
                        && ((sourceTool = SqlAgentToolType.MySQL && sourceName = "STR_TO_DATE")
                            || ((sourceTool = SqlAgentToolType.Postgres || sourceTool = SqlAgentToolType.Oracle) && sourceName = "TO_DATE"))
                        && arguments.Length = 2 && not call.IsDistinct && call.AggregateOrderBy.IsEmpty
                        && call.AggregateSeparator.IsNone && RewriteScalarTypeEvidence.exactIsoDate arguments.Head
                        && textLiteral "date format" arguments[1] = (if sourceTool = SqlAgentToolType.MySQL then "%Y-%m-%d" else "YYYY-MM-DD") ->
                canonicalCall call "CORE_DATE_PARSE" [arguments.Head; Literal(ScalarValue.Text "YYYY-MM-DD")]
            | None when targetTool = SqlAgentToolType.Firebird && arguments.Length = 2
                        && not call.IsDistinct && call.AggregateOrderBy.IsEmpty && call.AggregateSeparator.IsNone
                        && ((sourceTool = SqlAgentToolType.MySQL && sourceName = "DATE_FORMAT"
                             && textLiteral "format" arguments[1] = "%Y-%m-%d")
                            || ((sourceTool = SqlAgentToolType.Oracle || sourceTool = SqlAgentToolType.Postgres)
                                && sourceName = "TO_CHAR" && textLiteral "format" arguments[1] = "YYYY-MM-DD"))
                        && RewriteScalarTypeEvidence.isoFormat targetTool [arguments.Head; Literal(ScalarValue.Text "YYYY-MM-DD")] ->
                canonicalCall call "CORE_DATE_FORMAT" [arguments.Head; Literal(ScalarValue.Text "YYYY-MM-DD")]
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
                    lowerCivilDatePart sourceTool targetTool (ExtractField.create part) arguments[1]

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
                    if sourceTool <> SqlAgentToolType.Sqlite && (RewriteScalarTypeEvidence.integerJsonPath targetTool arguments).IsSome then
                        compilationError "JSON result-domain conversion requires a SQLite scalar source."
                    if sourceTool = SqlAgentToolType.Sqlite
                       && (targetTool = SqlAgentToolType.Firebird)
                       && not call.IsDistinct && call.AggregateOrderBy.IsEmpty && call.AggregateSeparator.IsNone then
                        match RewriteScalarTypeEvidence.tryFoldJson true arguments with
                        | Some (Literal ScalarValue.Null) ->
                            Cast(Literal ScalarValue.Null, CastType.forTarget targetTool SqlType.SqlInteger "INTEGER")
                        | Some folded -> folded
                        | None -> canonicalCall call "CORE_JSON_EXTRACT" arguments
                    else canonicalCall call "CORE_JSON_EXTRACT" arguments

                | SqlSourceFunctionCanonicalizationKind.JsonSet ->
                    if arguments.Length <> 3 then compilationError "JSON_SET requires exactly 3 arguments."
                    if sourceTool = SqlAgentToolType.Sqlite
                       && (targetTool = SqlAgentToolType.Firebird || targetTool = SqlAgentToolType.Oracle)
                       && not call.IsDistinct && call.AggregateOrderBy.IsEmpty && call.AggregateSeparator.IsNone then
                        match RewriteScalarTypeEvidence.tryFoldJson false arguments with
                        | Some folded -> folded
                        | None -> canonicalCall call "CORE_JSON_SET" arguments
                    else canonicalCall call "CORE_JSON_SET" arguments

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

    and private normalizeCteAliases target (cte: Cte) =
        // The Query has already been normalized by the mixed post-order
        // mapper, so aliases are lowered after the CTE body completes.
        if cte.ColumnAliases.IsEmpty || (cte.RecursiveScope && TargetRuntime.provider target = SqlAgentToolType.Oracle) then cte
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
                RewriteAstTraversal.mapQueryGraphPostOrderWithJoins
                    (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
                    (normalizeScalarNode sourceDialect target)
                    (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
                    (normalizeCteAliases target)
                    (normalizeJoin sourceDialect target)
                    query

    and private normalizeSource sourceDialect target (source: TableSource) =
        RewriteAstTraversal.mapSourceGraphPostOrderWithJoins
            (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
            (normalizeScalarNode sourceDialect target)
            (fun _ -> RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation)
            (normalizeCteAliases target)
            (normalizeJoin sourceDialect target)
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

    // The portable multiset rewrite is confined to a single root binary
    // set operation on two filtered scans of the same physical table and
    // the same numeric columns. This is a genuine duplicate-preserving
    // rowset operation, not DISTINCT or a comparison of row counts alone.
    // Other shapes (collation-dependent text, coercion, nested/tail queries,
    // unknown schema, volatile predicates) retain the native capability fence.
    let private lowerSetAllRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        let targetSupported =
            target = SqlAgentToolType.Firebird || target = SqlAgentToolType.MsSqlServer || target = SqlAgentToolType.Sqlite
        let sourceSupported = source = SqlAgentToolType.Postgres || source = SqlAgentToolType.MySQL
        let plain (query: Query) =
            query.OrderBy.IsEmpty && query.Limit.IsNone && query.Offset.IsNone
            && query.FetchPercent.IsNone && not query.FetchWithTies
            && query.Head.Ctes.IsEmpty && query.Head.DistinctMode = SelectDistinct.AllRows
            && query.Head.Joins.IsEmpty && query.Head.GroupBy.IsEmpty && query.Head.Having.IsNone
        let direct expression =
            match Expr.unspan expression with
            | BoundColumn(identifier, LocalRowSource) -> Some(Identifier.parts identifier |> List.last)
            | _ -> None
        let name (part: IdentifierPart) =
            if source = SqlAgentToolType.Postgres && not part.WasQuoted && not part.PreserveSpelling
            then part.Value.ToLowerInvariant()
            else part.Value
        let simpleName (part: IdentifierPart) =
            RewriteCatalogIdentifierProof.isSimpleAsciiIdentifier (name part)
        let generated value =
            { Value = value; WasQuoted = false; PreserveSpelling = false; Span = Span.unknown }
        let reference alias part =
            BoundColumn(Identifier.create [alias; part], LocalRowSource)
        let combine op expressions = expressions |> List.reduce (fun left right -> Binary(op, left, right))
        match document.Statement, schema with
        | QueryStatement query, proof when targetSupported && sourceSupported && not (isNull proof)
                                             && (nonNull proof).Provider = source && plain query ->
            match query.SetOperations with
            | [branch] when (branch.Operator = SetOperator.ExceptAll || branch.Operator = SetOperator.IntersectAll)
                            && plain branch.Query && branch.Query.SetOperations.IsEmpty ->
                match query.Head.From, branch.Query.Head.From with
                | Some(NamedTable(leftTable, _)), Some(NamedTable(rightTable, _))
                    when Identifier.equivalent leftTable rightTable
                         && (Identifier.parts leftTable |> List.forall simpleName) ->
                    let tableName = Identifier.parts leftTable |> List.map name |> String.concat "."
                    let table = (nonNull proof).Tables |> Seq.tryFind (fun t -> t.Name = tableName)
                    match table with
                    | None -> document
                    | Some table ->
                        let numeric part =
                            simpleName part && (table.TypedColumns |> Seq.exists (fun c -> c.Name = name part && c.Kind = SqlSchemaValueKind.Numeric))
                        let safePredicate =
                            function
                            | Spanned _ -> false // traverse the inner expression
                            | BoundColumn(identifier, LocalRowSource) ->
                                not (numeric (Identifier.parts identifier |> List.last))
                            | Literal(ScalarValue.Integer _) | Literal(ScalarValue.Decimal _)
                            | Literal ScalarValue.Null | Literal(ScalarValue.Boolean _) -> false
                            | IsNull _ | InList _ | Between _ -> false
                            | Unary(UnaryOperator.Not, _) -> false
                            | Binary(op, _, _) ->
                                match op with
                                | BinaryOperator.Equal | BinaryOperator.NotEqual | BinaryOperator.GreaterThan
                                | BinaryOperator.GreaterThanOrEqual | BinaryOperator.LessThan | BinaryOperator.LessThanOrEqual
                                | BinaryOperator.And | BinaryOperator.Or -> false
                                | _ -> true
                            | _ -> true
                        let safeWhere (select: Select) =
                            select.Where |> Option.forall (fun predicate -> not (RewriteAstTraversal.exists true safePredicate predicate))
                        let leftItems = query.Head.Projection
                        let rightItems = branch.Query.Head.Projection
                        let leftColumns = leftItems |> List.map (fun item -> direct item.Expression)
                        let rightColumns = rightItems |> List.map (fun item -> direct item.Expression)
                        let sameColumns =
                            leftColumns.Length = rightColumns.Length
                            && List.forall2 (fun left right ->
                                match left, right with
                                | Some l, Some r -> numeric l && numeric r && name l = name r
                                | _ -> false) leftColumns rightColumns
                        if not sameColumns || not (safeWhere query.Head && safeWhere branch.Query.Head) then document
                        else
                            let columns = leftItems |> List.mapi (fun index _ -> generated ("_sa_c" + string index))
                            let ordinal = generated "_sa_n"
                            let leftAlias = generated "_sa_l"
                            let rightAlias = generated "_sa_r"
                            let numbered (input: Query) =
                                let values = input.Head.Projection |> List.map (fun item -> item.Expression)
                                let rank =
                                    Windowed(FunctionCall(emptyFunction "ROW_NUMBER" []),
                                        { PartitionBy = values
                                          OrderBy = values |> List.map (fun value ->
                                              { Expression = value; Descending = false; NullOrdering = NullOrdering.Default })
                                          Frame = None
                                          NullTreatment = WindowNullTreatment.DefaultNullTreatment })
                                let projected =
                                    List.map2 (fun (item: SelectItem) alias -> { item with Alias = Some alias }) input.Head.Projection columns
                                    @ [{ Expression = rank; Alias = Some ordinal }]
                                { input with Head = { input.Head with ProjectionItems = NonEmpty.ofList "set all ordinal projection" projected }
                                             SetOperations = [] }
                            let equalValue part =
                                let l, r = reference leftAlias part, reference rightAlias part
                                Binary(BinaryOperator.Or, Binary(BinaryOperator.Equal, l, r),
                                    Binary(BinaryOperator.And, IsNull(l, false), IsNull(r, false)))
                            let predicate =
                                Binary(BinaryOperator.And,
                                    Binary(BinaryOperator.Equal, reference leftAlias ordinal, reference rightAlias ordinal),
                                    columns |> List.map equalValue |> combine BinaryOperator.And)
                            let isExcept = branch.Operator = SetOperator.ExceptAll
                            let outputs =
                                List.map2 (fun (item: SelectItem) part ->
                                    { Expression = reference leftAlias part
                                      Alias = item.Alias |> Option.orElseWith (fun () -> direct item.Expression) }) leftItems columns
                            let rewritten =
                                { query with
                                    Head =
                                        { query.Head with
                                            From = Some(DerivedTable(numbered query, leftAlias))
                                            ProjectionItems = NonEmpty.ofList "set all output" outputs
                                            Joins = [OnJoin((if isExcept then OnJoinKind.Left else OnJoinKind.Inner),
                                                                DerivedTable(numbered branch.Query, rightAlias), predicate)]
                                            Where = if isExcept then Some(IsNull(reference rightAlias ordinal, false)) else None }
                                    SetOperations = [] }
                            { document with Statement = QueryStatement rewritten }
                | _ -> document
            | _ -> document
        | _ -> document

    // DISTINCT ON chooses the first row in each partition. Here every
    // visible value is a direct numeric column and participates in the
    // source ORDER BY: ties cannot change any visible value. Preserve the
    // source's NULL ordering both inside the window and on the visible tail.
    let private lowerDistinctOnRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement, schema with
        | QueryStatement query, proof when source = SqlAgentToolType.Postgres
                                             && target <> SqlAgentToolType.Postgres
                                             && not (isNull proof) && (nonNull proof).Provider = source
                                             && query.SetOperations.IsEmpty && query.Limit.IsNone
                                             && query.Offset.IsNone && query.FetchPercent.IsNone && not query.FetchWithTies
                                             && query.Head.Ctes.IsEmpty && query.Head.Joins.IsEmpty
                                             && query.Head.GroupBy.IsEmpty && query.Head.Having.IsNone ->
            match query.Head.DistinctMode, query.Head.From with
            | SelectDistinct.DistinctOn distinct, Some(NamedTable(tableId, _)) ->
                let name (part: IdentifierPart) =
                    if part.WasQuoted || part.PreserveSpelling then part.Value else part.Value.ToLowerInvariant()
                let simple part = RewriteCatalogIdentifierProof.isSimpleAsciiIdentifier (name part)
                let tableName = Identifier.parts tableId |> List.map name |> String.concat "."
                match (nonNull proof).Tables |> Seq.tryFind (fun t -> t.Name = tableName) with
                | Some table when Identifier.parts tableId |> List.forall simple ->
                    let direct expression =
                        match Expr.unspan expression with
                        | BoundColumn(identifier, LocalRowSource) ->
                            let part = Identifier.parts identifier |> List.last
                            if simple part && (table.TypedColumns |> Seq.exists (fun c -> c.Name = name part && c.Kind = SqlSchemaValueKind.Numeric))
                            then Some part else None
                        | _ -> None
                    let items = query.Head.Projection
                    let fields = items |> List.map (fun item -> direct item.Expression)
                    let keys = distinct |> NonEmpty.toList |> List.map direct
                    let orders = query.OrderBy |> List.map (fun order -> direct order.Expression)
                    let same a b =
                        match a,b with
                        | Some a, Some b -> name a = name b
                        | _ -> false
                    let allProven values = values |> List.forall Option.isSome
                    let prefix = orders |> List.truncate keys.Length
                    let orderCoversProjection =
                        fields |> List.forall (fun field -> orders |> List.exists (same field))
                    let projectionCoversOrder =
                        orders |> List.forall (fun order -> fields |> List.exists (same order))
                    if not (allProven fields && allProven keys && allProven orders
                            && prefix.Length = keys.Length && List.forall2 same keys prefix
                            && orderCoversProjection && projectionCoversOrder) then document
                    else
                        let generated value = { Value = value; WasQuoted = false; PreserveSpelling = false; Span = Span.unknown }
                        let alias = generated "_do_rows"
                        let ordinal = generated "_do_n"
                        let columns = items |> List.mapi (fun index _ -> generated ("_do_c" + string index))
                        let reference part = BoundColumn(Identifier.create [alias; part], LocalRowSource)
                        let withPgNullOrder (order: OrderBy) =
                            if order.NullOrdering = NullOrdering.Default then
                                { order with NullOrdering = if order.Descending then NullOrdering.NullsFirst else NullOrdering.NullsLast }
                            else order
                        let sourceOrders = query.OrderBy |> List.map withPgNullOrder
                        let rank =
                            Windowed(FunctionCall(emptyFunction "ROW_NUMBER" []),
                                { PartitionBy = distinct |> NonEmpty.toList
                                  OrderBy = sourceOrders; Frame = None
                                  NullTreatment = WindowNullTreatment.DefaultNullTreatment })
                        let innerProjection =
                            List.map2 (fun (item: SelectItem) column -> { item with Alias = Some column }) items columns
                            @ [{ Expression = rank; Alias = Some ordinal }]
                        let inner =
                            { query with
                                Head = { query.Head with DistinctMode = SelectDistinct.AllRows
                                                         ProjectionItems = NonEmpty.ofList "distinct on rank" innerProjection }
                                OrderBy = [] }
                        let outputs =
                            List.map2 (fun (item: SelectItem) column ->
                                { Expression = reference column; Alias = item.Alias |> Option.orElseWith (fun () -> direct item.Expression) }) items columns
                        let outerOrder =
                            List.map2 (fun (order: OrderBy) key ->
                                let index = fields |> List.findIndex (same key)
                                { order with Expression = reference columns.[index] }) sourceOrders orders
                        let rewritten =
                            { query with
                                Head = { query.Head with DistinctMode = SelectDistinct.AllRows
                                                         From = Some(DerivedTable(inner, alias))
                                                         ProjectionItems = NonEmpty.ofList "distinct on output" outputs
                                                         Where = Some(Binary(BinaryOperator.Equal, reference ordinal, Literal(ScalarValue.Integer 1L))) }
                                OrderBy = outerOrder }
                        { document with Statement = QueryStatement rewritten }
                | _ -> document
            | _ -> document
        | _ -> document

    // Move only nonrecursive, single-use, collision-free CTE definitions
    // to the statement root. Binder has already resolved CteTable versus
    // NamedTable, and CTE bodies cannot access parent correlation scope.
    // Hoisting in lexical postorder preserves dependencies, including
    // nested definitions that refer to earlier definitions.
    let private lowerNestedCtes source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement with
        | QueryStatement root when not (isNull schema) && source <> target
                                   && SqlNestedCteCapabilityRules.SupportsTarget(source)
                                   && not (SqlNestedCteCapabilityRules.SupportsTarget(target)) ->
            let reserved = HashSet<string>(StringComparer.OrdinalIgnoreCase)
            let mutable valid = true
            let mutable count = 0
            // Repeated reads require deterministic definitions with no row limits.
            RewriteAstTraversal.iterIncludingQueries (function
                | RewriteAstTraversal.SelectNode select ->
                    for cte in select.Ctes do
                        count <- count + 1
                        if cte.RecursiveScope || cte.Name.WasQuoted then valid <- false
                        reserved.Add cte.Name.Value |> ignore
                | RewriteAstTraversal.SourceNode(NamedTable(name, _)) ->
                    reserved.Add((Identifier.parts name |> List.last).Value) |> ignore
                | RewriteAstTraversal.SourceNode(ModifiedTable _ | JsonRecords _ | OracleRows _ | LateralDerivedTable _) ->
                    valid <- false
                | RewriteAstTraversal.ExprNode expr ->
                    match Expr.unspan expr with
                    | Column _ | BoundColumn _ | Literal _ | Wildcard _ | OrderOrdinal _
                    | Binary((BinaryOperator.Equal | BinaryOperator.NotEqual | BinaryOperator.LessThan
                             | BinaryOperator.GreaterThan | BinaryOperator.LessThanOrEqual
                             | BinaryOperator.GreaterThanOrEqual | BinaryOperator.And | BinaryOperator.Or), _, _)
                    | IsNull _ | ScalarSubquery _ | Exists _ | InSubquery _ -> ()
                    | _ -> valid <- false
                | _ -> ()) (RewriteAstTraversal.QueryNode root)
            let nested = count > root.Head.Ctes.Length
            if not nested || not valid then document
            else
                let hoisted = ResizeArray<Cte>()
                let scopes = Stack<Map<string,IdentifierPart>>()
                let mutable active = Map.empty<string,IdentifierPart>
                let used = HashSet<string>(StringComparer.OrdinalIgnoreCase)
                let mutable serial = 0
                let enter (query: Query) =
                    scopes.Push active
                    if scopes.Count > 1 && (query.Limit.IsSome || query.Offset.IsSome || query.FetchPercent.IsSome) then
                        valid <- false
                // Install each binding after its body. This keeps earlier
                // siblings visible without capturing an outer reference.
                let define (cte: Cte) =
                    serial <- serial + 1
                    let mutable fresh = "hs_cte_" + string serial
                    while not (reserved.Add fresh) do
                        serial <- serial + 1
                        fresh <- "hs_cte_" + string serial
                    let name = { cte.Name with Value = fresh }
                    active <- active.Add(cte.Name.Value.ToUpperInvariant(), name)
                    let renamed = { cte with Name = name }
                    hoisted.Add renamed
                    renamed
                let bind = function
                    | CteTable(id, alias) as original ->
                        let part = Identifier.parts id |> List.last
                        match active.TryFind(part.Value.ToUpperInvariant()) with
                        | Some name when not part.WasQuoted ->
                            used.Add name.Value |> ignore
                            // Preserve qualified column references verbatim.
                            CteTable(Identifier.create [name], Some(defaultArg alias part))
                        | _ ->
                            valid <- false
                            original
                    | source -> source
                let bindJoin = function
                    | CrossJoin t -> CrossJoin(bind t)
                    | OnJoin(k,t,p) -> OnJoin(k,bind t,p)
                    | NaturalJoin(k,t) -> NaturalJoin(k,bind t)
                    | UsingJoin(k,t,c) -> UsingJoin(k,bind t,c)
                    | ApplyJoin(k,t) -> ApplyJoin(k,bind t)
                let leave (query: Query) =
                    let head = { query.Head with Ctes = []; From = Option.map bind query.Head.From }
                    active <- scopes.Pop()
                    { query with Head = head }
                let rewritten =
                    RewriteAstTraversal.mapQueryGraphPostOrderWithQueries ignore id enter leave define bindJoin root
                if not valid || used.Count <> count then document
                else
                    { document with
                        Statement = QueryStatement { rewritten with Head = { rewritten.Head with Ctes = List.ofSeq hoisted } } }
        | _ -> document

    // SQL Server predicates are not scalar bit values. Lower only pure,
    // schema-proven numeric comparisons in a root projection, preserving
    // three-valued logic rather than conflating UNKNOWN with FALSE.
    let private lowerBooleanProjection source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement, schema with
        | QueryStatement query, proof when target = SqlAgentToolType.MsSqlServer
                                             && source <> target && not (isNull proof)
                                             && (nonNull proof).Provider = source
                                             && query.SetOperations.IsEmpty && query.Head.Ctes.IsEmpty
                                             && query.Head.Joins.IsEmpty && query.Head.GroupBy.IsEmpty
                                             && query.Head.Having.IsNone
                                             && query.Head.DistinctMode = SelectDistinct.AllRows ->
            match query.Head.From with
            | Some(NamedTable(tableId, _)) ->
                let name (part: IdentifierPart) =
                    if source = SqlAgentToolType.Firebird && not part.WasQuoted && not part.PreserveSpelling then part.Value.ToUpperInvariant()
                    elif source = SqlAgentToolType.Postgres && not part.WasQuoted && not part.PreserveSpelling then part.Value.ToLowerInvariant()
                    else part.Value
                let tableName = Identifier.parts tableId |> List.map name |> String.concat "."
                match (nonNull proof).Tables |> Seq.tryFind (fun t -> t.Name = tableName) with
                | Some table ->
                    let numeric expr =
                        match Expr.unspan expr with
                        | Literal(ScalarValue.Integer _) | Literal ScalarValue.Null -> true
                        | BoundColumn(id, LocalRowSource) ->
                            let columnName = (Identifier.parts id |> List.last) |> name
                            table.TypedColumns |> Seq.exists (fun c -> c.Name = columnName && c.Kind = SqlSchemaValueKind.Numeric)
                        | _ -> false
                    let comparison expr =
                        match Expr.unspan expr with
                        | Binary((BinaryOperator.Equal | BinaryOperator.NotEqual | BinaryOperator.GreaterThan
                                 | BinaryOperator.LessThan | BinaryOperator.GreaterThanOrEqual | BinaryOperator.LessThanOrEqual),
                                 l,r) -> numeric l && numeric r
                        | IsNull(value, _) -> numeric value
                        | _ -> false
                    let lower (item: SelectItem) =
                        if item.Alias.IsSome && comparison item.Expression then
                            let branches : SearchedCaseBranch list =
                                [{ Condition = item.Expression; Result = Literal(ScalarValue.Integer 1L) }
                                 { Condition = Unary(UnaryOperator.Not, item.Expression); Result = Literal(ScalarValue.Integer 0L) }]
                            let value = SearchedCase(NonEmpty.ofList "boolean scalar" branches, Some(Literal ScalarValue.Null))
                            { item with Expression = Cast(value, CastType.forTarget target SqlType.SqlBoolean "BIT") }
                        else item
                    { document with
                        Statement = QueryStatement { query with Head = { query.Head with ProjectionItems = NonEmpty.map lower query.Head.ProjectionItems } } }
                | _ -> document
            | _ -> document
        | _ -> document

    // For simple numeric rowsets without OFFSET, ties are exactly RANK <= n.
    // Oracle integral percentage uses the strict inequality
    // (row_number - 1)*100 < total_rows*percent, i.e. ceiling of the
    // requested fraction. No LIMIT is substituted for a tied result.
    let private lowerFetchRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement, schema with
        | QueryStatement query, proof when source <> target && not (isNull proof)
                                             && (nonNull proof).Provider = source
                                             && query.SetOperations.IsEmpty
                                             && query.Head.Ctes.IsEmpty && query.Head.Joins.IsEmpty
                                             && query.Head.GroupBy.IsEmpty && query.Head.Having.IsNone
                                             && query.Head.DistinctMode = SelectDistinct.AllRows
                                             && not query.OrderBy.IsEmpty ->
            let percent = query.FetchPercent |> Option.map NonNegativePercentage.value
            let percentage = source = SqlAgentToolType.Oracle && target <> SqlAgentToolType.Oracle
                             && query.Offset.IsNone && not query.FetchWithTies
                             && (percent |> Option.exists (fun n -> n = Decimal.Truncate n && n <= 100M))
            let ties = (source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Postgres)
                       && target <> SqlAgentToolType.Oracle && target <> SqlAgentToolType.Postgres
                       && query.FetchWithTies && percent.IsNone && query.Limit.IsSome
            match query.Head.From with
            | Some(NamedTable(tableId, _)) when percentage || ties ->
                let name (part: IdentifierPart) =
                    if part.WasQuoted || part.PreserveSpelling then part.Value
                    elif source = SqlAgentToolType.Oracle then part.Value.ToUpperInvariant()
                    else part.Value.ToLowerInvariant()
                let tableName = Identifier.parts tableId |> List.map name |> String.concat "."
                match (nonNull proof).Tables |> Seq.tryFind (fun table -> table.Name = tableName) with
                | Some table ->
                    let direct expr =
                        match Expr.unspan expr with
                        | BoundColumn(id, LocalRowSource) ->
                            let part = Identifier.parts id |> List.last
                            if table.TypedColumns |> Seq.exists (fun c -> c.Name = name part && c.Kind = SqlSchemaValueKind.Numeric)
                            then Some part else None
                        | _ -> None
                    let items = query.Head.Projection
                    let fields = items |> List.map (fun item -> direct item.Expression)
                    let orders = query.OrderBy |> List.map (fun order -> direct order.Expression)
                    let same a b = match a,b with Some a,Some b -> name a = name b | _ -> false
                    let skip = query.Offset |> Option.map (NonNegativeRowCount.value >> int64) |> Option.defaultValue 0L
                    // An offset can split peers. Only allow indistinguishable projected rows at that boundary.
                    if not (fields |> List.forall Option.isSome) || not (orders |> List.forall Option.isSome)
                       || not (orders |> List.forall (fun o -> fields |> List.exists (same o)))
                       || ((percentage || skip > 0L) && not (fields |> List.forall (fun f -> orders |> List.exists (same f)))) then document
                    else
                        let generated value = { Value = value; WasQuoted = false; PreserveSpelling = false; Span = Span.unknown }
                        let alias = generated "_fetch_rows"
                        let rankName = generated "_fetch_rank"
                        let rowName = generated "_fetch_position"
                        let countName = generated "_fetch_total"
                        let columns = items |> List.mapi (fun i _ -> generated ("_fetch_c" + string i))
                        let reference part = BoundColumn(Identifier.create [alias; part], LocalRowSource)
                        let sourceOrders = query.OrderBy |> List.map (fun order ->
                            if order.NullOrdering = NullOrdering.Default then
                                { order with NullOrdering = if order.Descending then NullOrdering.NullsFirst else NullOrdering.NullsLast }
                            else order)
                        let window order = { PartitionBy = []; OrderBy = order; Frame = None; NullTreatment = WindowNullTreatment.DefaultNullTreatment }
                        let rank = Windowed(FunctionCall(emptyFunction (if ties then "RANK" else "ROW_NUMBER") []), window sourceOrders)
                        let number n = Literal(ScalarValue.Integer n)
                        // SUM of BIGINT ones avoids SQL Server COUNT's int
                        // transport overflow. Wide exact decimal comparisons
                        // preserve integer arithmetic on fixed-precision targets.
                        let count = Windowed(FunctionCall(emptyFunction "SUM" [Cast(number 1L, CastType.forTarget target SqlType.SqlBigInteger (if target = SqlAgentToolType.MySQL then "SIGNED" else "BIGINT"))]), window [])
                        let innerItems =
                            List.map2 (fun (item: SelectItem) col -> { item with Alias = Some col }) items columns
                            @ [{ Expression = rank; Alias = Some rankName }]
                            @ (if ties && skip > 0L then [{ Expression = Windowed(FunctionCall(emptyFunction "ROW_NUMBER" []),window sourceOrders); Alias = Some rowName }] else [])
                            @ (if percentage then [{ Expression = count; Alias = Some countName }] else [])
                        let inner =
                            { query with
                                Head = { query.Head with ProjectionItems = NonEmpty.ofList "fetch rows" innerItems }
                                OrderBy = []; Limit = None; Offset = None; FetchPercent = None; FetchWithTies = false }
                        let outerItems = List.map2 (fun (item: SelectItem) col ->
                            { Expression = reference col; Alias = item.Alias |> Option.orElseWith (fun () -> direct item.Expression) }) items columns
                        let outerOrder = List.map2 (fun (order: OrderBy) key ->
                            let index = fields |> List.findIndex (same key)
                            { order with Expression = reference columns.[index] }) sourceOrders orders
                        let predicate =
                            if ties then
                                let take = int64 (NonNegativeRowCount.value query.Limit.Value)
                                // Oracle applies the rank cutoff even for FETCH 0:
                                // an offset inside a tied group leaves its remaining rows.
                                // PostgreSQL returns an empty set for FETCH 0.
                                let cutoff = if take = 0L && source = SqlAgentToolType.Postgres then 0L else skip + take
                                let endRank = Binary(BinaryOperator.LessThanOrEqual,reference rankName,number cutoff)
                                if skip = 0L then endRank
                                else Binary(BinaryOperator.And,Binary(BinaryOperator.GreaterThan,reference rowName,number skip),endRank)
                            else
                                let wide expr = Cast(expr, CastType.forTarget target (SqlType.SqlDecimal(Some 38, Some 0)) "DECIMAL(38,0)")
                                let left = Binary(BinaryOperator.Multiply, wide (Binary(BinaryOperator.Subtract, reference rankName, number 1L)), number 100L)
                                let right = Binary(BinaryOperator.Multiply, wide (reference countName), number (int64 percent.Value))
                                Binary(BinaryOperator.LessThan, left, right)
                        let rewritten =
                            { inner with Head = { inner.Head with From = Some(DerivedTable(inner, alias))
                                                                  ProjectionItems = NonEmpty.ofList "fetch output" outerItems
                                                                  Where = Some predicate }
                                         OrderBy = outerOrder }
                        { document with Statement = QueryStatement rewritten }
                | _ -> document
            | _ -> document
        | _ -> document

    // Named-column joins merge their output namespace. SQL Server ON
    // joins do not. Only translate when no merged column or wildcard is
    // observed and each equality key is proven numeric by source metadata.
    let private lowerNamedJoinRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement, schema with
        | QueryStatement query, proof when target = SqlAgentToolType.MsSqlServer
                                             && source <> target && not (isNull proof)
                                             && (nonNull proof).Provider = source
                                             && query.SetOperations.IsEmpty && query.Head.Ctes.IsEmpty
                                             && query.Head.GroupBy.IsEmpty && query.Head.Having.IsNone
                                             && query.Head.Where.IsNone && query.Head.DistinctMode = SelectDistinct.AllRows ->
            let name (part: IdentifierPart) =
                if part.WasQuoted || part.PreserveSpelling then part.Value
                elif source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Firebird then part.Value.ToUpperInvariant()
                elif source = SqlAgentToolType.Postgres then part.Value.ToLowerInvariant()
                else part.Value
            let resolveTable id =
                let key = Identifier.parts id |> List.map name |> String.concat "."
                (nonNull proof).Tables |> Seq.tryFind (fun t -> t.Name = key)
            let part value = { Value = value; WasQuoted = false; PreserveSpelling = true; Span = Span.unknown }
            let namedShape = function
                | NamedTable(id, Some alias) ->
                    resolveTable id |> Option.map (fun table ->
                        alias, table.TypedColumns |> Seq.map (fun col -> part col.Name, col.Kind) |> List.ofSeq)
                | DerivedTable(inner, alias) when inner.SetOperations.IsEmpty
                                                  && inner.Head.Ctes.IsEmpty && inner.Head.Joins.IsEmpty
                                                  && inner.Head.GroupBy.IsEmpty && inner.Head.Having.IsNone
                                                  && inner.Head.DistinctMode = SelectDistinct.AllRows ->
                    match inner.Head.From with
                    | Some(NamedTable(id, _)) ->
                        resolveTable id |> Option.bind (fun table ->
                            let columns = inner.Head.Projection |> List.map (fun item ->
                                match Expr.unspan item.Expression, item.Alias with
                                | BoundColumn(column, LocalRowSource), Some output ->
                                    let key = Identifier.parts column |> List.last |> name
                                    table.TypedColumns |> Seq.tryFind (fun col -> col.Name = key)
                                    |> Option.map (fun col -> output, col.Kind)
                                | _ -> None)
                            if columns |> List.forall Option.isSome then Some(alias, List.choose (fun x -> x) columns) else None)
                    | _ -> None
                | _ -> None
            match query.Head.From, query.Head.Joins with
            | Some left, [join] ->
                let shape =
                    match join with
                    | UsingJoin(kind, right, keys) -> Some(kind, right, Some(NonEmpty.toList keys |> List.map name))
                    | NaturalJoin(kind, right) -> Some(kind, right, None)
                    | _ -> None
                match shape, namedShape left with
                | Some(kind,right,explicitKeys), Some(la,lc) ->
                    match namedShape right with
                    | Some(ra,rc) ->
                        let same a b =
                            if source = SqlAgentToolType.MySQL || source = SqlAgentToolType.Sqlite then
                                StringComparer.OrdinalIgnoreCase.Equals(a,b)
                            else StringComparer.Ordinal.Equals(a,b)
                        let unique columns = columns |> List.map (fst >> name >> fun s -> s.ToUpperInvariant()) |> List.distinct |> List.length = columns.Length
                        let find key columns = columns |> List.tryFind (fun (p,_) -> same (name p) key)
                        let keys = explicitKeys |> Option.defaultWith (fun () ->
                            lc |> List.map (fst >> name) |> List.filter (fun key -> (find key rc).IsSome))
                        let comparisons = keys |> List.map (fun key ->
                            match find key lc, find key rc with
                            | Some(l,SqlSchemaValueKind.Numeric), Some(r,SqlSchemaValueKind.Numeric) ->
                                Some(Binary(BinaryOperator.Equal, BoundColumn(Identifier.create [la;l],LocalRowSource), BoundColumn(Identifier.create [ra;r],LocalRowSource)))
                            | _ -> None)
                        let projectionSafe expr =
                            match Expr.unspan expr with
                            | BoundColumn(id,LocalRowSource) ->
                                match Identifier.parts id with
                                | [qualifier; column] ->
                                    let key = name column
                                    not (keys |> List.exists (same key))
                                    && (if same (name qualifier) (name la) then (find key lc).IsSome
                                        elif same (name qualifier) (name ra) then (find key rc).IsSome
                                        else false)
                                | _ -> false
                            | _ -> false
                        if StringComparer.OrdinalIgnoreCase.Equals(name la, name ra) || not (unique lc && unique rc)
                           || comparisons.IsEmpty || not (comparisons |> List.forall Option.isSome)
                           || not (query.Head.Projection |> List.forall (fun item -> projectionSafe item.Expression))
                           || not (query.OrderBy |> List.forall (fun item -> projectionSafe item.Expression)) then document
                        else
                            let predicate = comparisons |> List.choose id |> List.reduce (fun l r -> Binary(BinaryOperator.And,l,r))
                            { document with Statement = QueryStatement { query with Head = { query.Head with Joins = [OnJoin(kind,right,predicate)] } } }
                    | _ -> document
                | _ -> document
            | _ -> document
        | _ -> document

    let private stableWindowFilter numeric (query: Query) =
        // A ranked input can be evaluated twice. Volatile
        // predicates would produce different partitions.
        let unsafeNode = function
            | Spanned _ | IsNull _ | InList _ | Between _ | Unary(UnaryOperator.Not, _) -> false
            | BoundColumn(_,LocalRowSource) as expr -> not (numeric expr)
            | Literal(ScalarValue.Integer _) | Literal(ScalarValue.Decimal _) | Literal ScalarValue.Null -> false
            | Binary((BinaryOperator.Equal | BinaryOperator.NotEqual | BinaryOperator.GreaterThan
                     | BinaryOperator.GreaterThanOrEqual | BinaryOperator.LessThan | BinaryOperator.LessThanOrEqual
                     | BinaryOperator.And | BinaryOperator.Or),_,_) -> false
            | _ -> true
        query.Head.Where |> Option.forall (fun p -> not (RewriteAstTraversal.exists true unsafeNode p))

    // Number rows once per partition. An unbounded start selects a fixed
    // ordinal, while a moving start selects relative to the current row.
    // Require that order keys cover the value so tied orderings cannot
    // choose different visible nth values.
    let private lowerNthValueRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement, schema with
        | QueryStatement query, proof when target = SqlAgentToolType.MsSqlServer
                                             && source <> target && not (isNull proof)
                                             && (nonNull proof).Provider = source
                                             && query.SetOperations.IsEmpty && query.Head.Ctes.IsEmpty
                                             && query.Head.Joins.IsEmpty && query.Head.GroupBy.IsEmpty
                                             && query.Head.Having.IsNone && query.Head.DistinctMode = SelectDistinct.AllRows
                                             && query.Limit.IsNone && query.Offset.IsNone
                                             && query.FetchPercent.IsNone && not query.FetchWithTies ->
            match query.Head.From with
            | Some(NamedTable(tableId, _)) ->
                let name (part: IdentifierPart) =
                    if part.WasQuoted || part.PreserveSpelling then part.Value
                    elif source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Firebird then part.Value.ToUpperInvariant()
                    elif source = SqlAgentToolType.Postgres then part.Value.ToLowerInvariant()
                    else part.Value
                let tableName = Identifier.parts tableId |> List.map name |> String.concat "."
                match (nonNull proof).Tables |> Seq.tryFind (fun table -> table.Name = tableName) with
                | Some table ->
                    let direct expr =
                        match Expr.unspan expr with
                        | BoundColumn(id, LocalRowSource) ->
                            let part = Identifier.parts id |> List.last
                            if table.TypedColumns |> Seq.exists (fun c -> c.Name = name part && c.Kind = SqlSchemaValueKind.Numeric)
                            then Some part else None
                        | _ -> None
                    let items = query.Head.Projection
                    let windows = items |> List.choose (fun item ->
                        match Expr.unspan item.Expression with
                        | Windowed(value,window) ->
                            match Expr.unspan value with
                            | FunctionCall call when FunctionName.value call.Name = "NTH_VALUE" -> Some(item,call,window)
                            | _ -> None
                        | _ -> None)
                    match windows with
                    | [item,call,window] when window.NullTreatment = WindowNullTreatment.DefaultNullTreatment
                                              && not window.OrderBy.IsEmpty && item.Alias.IsSome ->
                        let frame =
                            defaultArg window.Frame
                                { Unit = WindowFrameUnit.Range
                                  Extent = WindowFrameExtent.BetweenBounds(WindowFrameBound.UnboundedPreceding,WindowFrameBound.CurrentRow)
                                  Exclusion = None }
                        let peers = frame.Unit = WindowFrameUnit.Range && not frame.HasNumericOffset
                        match call.Arguments with
                        | [value; offset] when (frame.Unit = WindowFrameUnit.Rows || peers)
                                               && (frame.Start = WindowFrameBound.UnboundedPreceding || stableWindowFilter (direct >> Option.isSome) query)
                                               && frame.Exclusion.IsNone ->
                            match direct value, Expr.unspan offset with
                            | Some valuePart, Literal(ScalarValue.Integer n) when n > 0L && n <= int64 Int32.MaxValue ->
                                let ordinary = items |> List.filter (fun x -> not (obj.ReferenceEquals(x,item)))
                                let hidden = window.PartitionBy @ [value] @ (query.OrderBy |> List.map (fun o -> o.Expression))
                                let projected = ordinary @ (hidden |> List.map (fun e -> { Expression = e; Alias = None }))
                                let fields = projected |> List.map (fun x -> direct x.Expression)
                                let partition = window.PartitionBy |> List.map direct
                                let ordering = window.OrderBy |> List.map (fun x -> direct x.Expression)
                                let tail = query.OrderBy |> List.map (fun x -> direct x.Expression)
                                let same a b = match a,b with Some a,Some b -> name a = name b | _ -> false
                                let covered parts = parts |> List.forall (fun part -> fields |> List.exists (same part))
                                if not (fields |> List.forall Option.isSome) || not (covered (partition @ tail)) || not (ordering |> List.forall Option.isSome)
                                   || not (ordering |> List.exists (same (Some valuePart))) then document
                                else
                                    let generated value = { Value = value; WasQuoted = false; PreserveSpelling = false; Span = Span.unknown }
                                    let alias = generated "_nth_rows"
                                    let ordinal = generated "_nth_rank"
                                    let columns = projected |> List.mapi (fun i _ -> generated ("_nth_c" + string i))
                                    let reference part = BoundColumn(Identifier.create [alias;part],LocalRowSource)
                                    let byField field = reference columns.[fields |> List.findIndex (same field)]
                                    let sourceOrder order =
                                        if order.NullOrdering = NullOrdering.Default then
                                            let nullsFirst = (source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Postgres) = order.Descending
                                            { order with NullOrdering = if nullsFirst then NullOrdering.NullsFirst else NullOrdering.NullsLast }
                                        else order
                                    let rankSpec = { window with Frame = None; OrderBy = window.OrderBy |> List.map sourceOrder }
                                    let rank = Windowed(FunctionCall(emptyFunction "ROW_NUMBER" []),rankSpec)
                                    // RANK gives the first ordinal of a peer group, including ties.
                                    let peerStart = generated "_nth_peer"
                                    let extra : SelectItem list =
                                        if peers then
                                            [{ Expression = Windowed(FunctionCall(emptyFunction "RANK" []),rankSpec); Alias = Some peerStart }]
                                        else []
                                    let innerItems = List.map2 (fun (i: SelectItem) col -> { i with Alias = Some col }) projected columns
                                                     @ [{ Expression = rank; Alias = Some ordinal }] @ extra
                                    let inner =
                                        { query with Head = { query.Head with ProjectionItems = NonEmpty.ofList "nth rank" innerItems }
                                                     OrderBy = [] }
                                    let pick = SearchedCase(NonEmpty.ofList "nth value"
                                                    [{ Condition = Binary(BinaryOperator.Equal, reference ordinal, Literal(ScalarValue.Integer n))
                                                       Result = byField (Some valuePart) }], Some(Literal ScalarValue.Null))
                                    let nth =
                                        let number n = Literal(ScalarValue.Integer n)
                                        let finish = defaultArg frame.End WindowFrameBound.CurrentRow
                                        if frame.Start = WindowFrameBound.UnboundedPreceding then
                                            let complete = finish = WindowFrameBound.UnboundedFollowing
                                            let order =
                                                if complete then []
                                                else [{ Expression = reference (if peers then peerStart else ordinal); Descending = false; NullOrdering = NullOrdering.Default }]
                                            Windowed(FunctionCall(emptyFunction "MAX" [pick]),
                                                { PartitionBy = partition |> List.map byField; OrderBy = order
                                                  Frame = if complete then None else Some frame
                                                  NullTreatment = WindowNullTreatment.DefaultNullTreatment })
                                        else
                                            // Compare row-number differences to avoid adding a
                                            // positive offset to a potentially large row number.
                                            let memberAlias = generated "_nth_member"
                                            let local part = BoundColumn(Identifier.create [memberAlias;part],LocalRowSource)
                                            let current part = BoundColumn(Identifier.create [alias;part],OuterRowSource)
                                            let column field = columns.[fields |> List.findIndex (same field)]
                                            let partitionMatch field =
                                                let l,r = local (column field), current (column field)
                                                Binary(BinaryOperator.Or,Binary(BinaryOperator.Equal,l,r),
                                                    Binary(BinaryOperator.And,IsNull(l,false),IsNull(r,false)))
                                            let distance = Binary(BinaryOperator.Subtract,local ordinal,current (if peers then peerStart else ordinal))
                                            let offset = function
                                                | WindowFrameBound.Preceding v -> -(int64 (FrameOffset.value v))
                                                | WindowFrameBound.Following v -> int64 (FrameOffset.value v)
                                                | WindowFrameBound.CurrentRow -> 0L
                                                | _ -> invalidOp "Expected finite ROWS boundary."
                                            let start = offset frame.Start
                                            let relative = Binary(BinaryOperator.Equal,distance,number (start + n - 1L))
                                            let selected =
                                                if start >= 0L then relative
                                                else
                                                    // A frame beginning before row 1 is clipped to
                                                    // row 1, so the requested ordinal becomes n.
                                                    let clipped = Binary(BinaryOperator.LessThanOrEqual,current ordinal,number (-start))
                                                    Binary(BinaryOperator.Or,
                                                        Binary(BinaryOperator.And,clipped,Binary(BinaryOperator.Equal,local ordinal,number n)),
                                                        Binary(BinaryOperator.And,Unary(UnaryOperator.Not,clipped),relative))
                                            let within =
                                                if finish = WindowFrameBound.UnboundedFollowing then selected
                                                elif peers then Binary(BinaryOperator.And,selected,Binary(BinaryOperator.Equal,local peerStart,current peerStart))
                                                else Binary(BinaryOperator.And,selected,Binary(BinaryOperator.LessThanOrEqual,distance,number (offset finish)))
                                            let predicate = List.fold (fun acc field -> Binary(BinaryOperator.And,acc,partitionMatch field)) within partition
                                            let result : SelectItem = { Expression = local (column (Some valuePart)); Alias = None }
                                            ScalarSubquery { inner with
                                                                Head = { inner.Head with
                                                                            From = Some(DerivedTable(inner,memberAlias))
                                                                            Where = Some predicate
                                                                            ProjectionItems = NonEmpty.ofList "nth member" [result] } }
                                    let outerItems = items |> List.map (fun x ->
                                        if obj.ReferenceEquals(x,item) then { x with Expression = nth }
                                        else { Expression = byField (direct x.Expression); Alias = x.Alias |> Option.orElseWith (fun () -> direct x.Expression) })
                                    let outerOrder = List.map2 (fun (o:OrderBy) field -> { sourceOrder o with Expression = byField field }) query.OrderBy tail
                                    let outer =
                                        { query with
                                            Head =
                                                { query.Head with
                                                    From = Some(DerivedTable(inner,alias))
                                                    Where = None
                                                    ProjectionItems = NonEmpty.ofList "nth output" outerItems }
                                            OrderBy = outerOrder }
                                    { document with Statement = QueryStatement outer }
                            | _ -> document
                        | _ -> document
                    | _ -> document
                | _ -> document
            | _ -> document
        | _ -> document

    // A full numeric equijoin on two visible table aliases is the bag
    // union of its left join and the unmatched rows from its right join.
    // Equality is null-rejecting, so the left key is NULL for precisely
    // the unmatched right rows in that second branch. UNION ALL is vital.
    let private lowerFullJoinRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        match document.Statement, schema with
        | QueryStatement query, proof when target = SqlAgentToolType.MySQL && source <> target
                                             && not (isNull proof) && (nonNull proof).Provider = source
                                             && query.SetOperations.IsEmpty && query.Head.Ctes.IsEmpty
                                             && query.Head.Where.IsNone && query.Head.GroupBy.IsEmpty && query.Head.Having.IsNone
                                             && query.Head.DistinctMode = SelectDistinct.AllRows
                                             && query.OrderBy.IsEmpty && query.Limit.IsNone && query.Offset.IsNone
                                             && query.FetchPercent.IsNone && not query.FetchWithTies ->
            match query.Head.From, query.Head.Joins with
            | Some(NamedTable(leftTable,Some leftAlias)), [OnJoin(OnJoinKind.Full,(NamedTable(rightTable,Some rightAlias) as right),on)] ->
                let name (part: IdentifierPart) =
                    if part.WasQuoted || part.PreserveSpelling then part.Value
                    elif source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Firebird then part.Value.ToUpperInvariant()
                    elif source = SqlAgentToolType.Postgres then part.Value.ToLowerInvariant()
                    else part.Value
                let findTable id =
                    let key = Identifier.parts id |> List.map name |> String.concat "."
                    (nonNull proof).Tables |> Seq.tryFind (fun t -> t.Name = key)
                match findTable leftTable, findTable rightTable with
                | Some left, Some rightColumns when name leftAlias <> name rightAlias ->
                    let belongs alias (table: SqlSchemaTable) expr =
                        match Expr.unspan expr with
                        | BoundColumn(id,LocalRowSource) ->
                            match Identifier.parts id with
                            | [qualifier; column] when name qualifier = name alias ->
                                table.TypedColumns |> Seq.exists (fun c -> c.Name = name column && c.Kind = SqlSchemaValueKind.Numeric)
                            | _ -> false
                        | _ -> false
                    let leftKey = belongs leftAlias left
                    let rightKey = belongs rightAlias rightColumns
                    let projected =
                        query.Head.Projection |> List.forall (fun item ->
                            item.Alias.IsSome && (leftKey item.Expression || rightKey item.Expression))
                    match Expr.unspan on with
                    | Binary(BinaryOperator.Equal,l,r) when projected && ((leftKey l && rightKey r) || (leftKey r && rightKey l)) ->
                        let marker = if leftKey l then l else r
                        let head = { query.Head with Joins = [OnJoin(OnJoinKind.Left,right,on)] }
                        let unmatched =
                            { query with
                                Head =
                                    { query.Head with
                                        Joins = [OnJoin(OnJoinKind.Right,right,on)]
                                        Where = Some(IsNull(marker,false)) } }
                        { document with Statement = QueryStatement { query with Head = head; SetOperations = [{ Operator = SetOperator.UnionAll; Query = unmatched }] } }
                    | _ -> document
                | _ -> document
            | _ -> document
        | _ -> document

    // Peer-aligned GROUPS boundaries without offsets denote the same rows as
    // RANGE. EXCLUDE NO OTHERS is the default, and excluding the current row
    // from a complete ROWS partition reduces COUNT(*) by exactly one.
    // Scope this proof to direct numeric partition/order keys in a single
    // schema-attested table, and retain all native source version checks.
    let private lowerPeerFramesRoot source target (schema: SqlSchemaSnapshot | null) (document: Document) =
        let peerSource = source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Postgres || source = SqlAgentToolType.Sqlite
        let zeroRangeSource = source <> SqlAgentToolType.MsSqlServer && target = SqlAgentToolType.MsSqlServer
        let proved = HashSet<WindowSpec>(HashIdentity.Reference)
        let lowered =
            match document.Statement, schema with
            | QueryStatement query, proof when
                (peerSource || zeroRangeSource)
                && (target = SqlAgentToolType.Firebird || target = SqlAgentToolType.MsSqlServer || target = SqlAgentToolType.MySQL)
                && not (isNull proof) && (nonNull proof).Provider = source
                && query.Head.Ctes.IsEmpty && query.Head.Joins.IsEmpty && query.SetOperations.IsEmpty
                && query.Head.GroupBy.IsEmpty && query.Head.Having.IsNone ->
                match query.Head.From with
                | Some(NamedTable(tableId,_)) ->
                    let name (part: IdentifierPart) =
                        if part.WasQuoted || part.PreserveSpelling then part.Value
                        elif source = SqlAgentToolType.Oracle || source = SqlAgentToolType.Firebird then part.Value.ToUpperInvariant()
                        elif source = SqlAgentToolType.Postgres then part.Value.ToLowerInvariant()
                        else part.Value
                    let tableName = Identifier.parts tableId |> List.map name |> String.concat "."
                    match (nonNull proof).Tables |> Seq.tryFind (fun t -> t.Name = tableName) with
                    | Some table ->
                        let numeric expr =
                            match Expr.unspan expr with
                            | BoundColumn(id,LocalRowSource) ->
                                let part = Identifier.parts id |> List.last
                                table.TypedColumns |> Seq.exists (fun c -> c.Name = name part && c.Kind = SqlSchemaValueKind.Numeric)
                            | _ -> false
                        let orderFromSource order =
                            if order.NullOrdering = NullOrdering.Default then
                                let nullsFirst = (source = SqlAgentToolType.Postgres || source = SqlAgentToolType.Oracle) = order.Descending
                                { order with NullOrdering = if nullsFirst then NullOrdering.NullsFirst else NullOrdering.NullsLast }
                            else order
                        // COUNT can subtract excluded rows. MIN and MAX can only
                        // reuse a frame whose membership is unchanged.
                        let supportedAggregate value =
                            match Expr.unspan value with
                            | FunctionCall call when not (FunctionName.requiresNativeIdentifierSemantics call.Name)
                                                     && not call.IsDistinct && call.AggregateOrderBy.IsEmpty
                                                     && call.AggregateSeparator.IsNone ->
                                match FunctionName.value call.Name, call.Arguments with
                                | "COUNT", [] -> Some(true,None)
                                | "COUNT", [arg] when numeric arg -> Some(true,Some arg)
                                | "COUNT", [arg] ->
                                    match Expr.unspan arg with
                                    | Wildcard None -> Some(true,None)
                                    | _ -> None
                                | ("MIN" | "MAX"), [arg] when numeric arg -> Some(false,Some arg)
                                | _ -> None
                            | _ -> None
                        // GROUPS bounds include every current peer or none.
                        // An exclusion cannot remove a row outside the frame.
                        let effectiveExclusion (frame: WindowFrame) =
                            match frame.Start, defaultArg frame.End WindowFrameBound.CurrentRow with
                            | WindowFrameBound.Following n, _ when FrameOffset.value n > 0 -> None
                            | _, WindowFrameBound.Preceding n when FrameOffset.value n > 0 -> None
                            | _ ->
                                match frame.Exclusion with
                                | Some WindowFrameExclusion.ExcludeNoOthers -> None
                                | other -> other
                        // When the current peer group is an endpoint, EXCLUDE GROUP
                        // can move that endpoint by one rank even for MIN and MAX.
                        let rankedFrame (frame: WindowFrame) =
                            let one = FrameOffset.create 1
                            let before = WindowFrameBound.Preceding one
                            let after = WindowFrameBound.Following one
                            let trim first last =
                                { frame with Extent = WindowFrameExtent.BetweenBounds(first,last); Exclusion = None }
                            match frame.Exclusion, frame.Start, defaultArg frame.End WindowFrameBound.CurrentRow with
                            | Some WindowFrameExclusion.ExcludeGroup, (WindowFrameBound.Preceding n as first), WindowFrameBound.CurrentRow
                                when FrameOffset.value n > 0 -> trim first before
                            | Some WindowFrameExclusion.ExcludeGroup, WindowFrameBound.CurrentRow, (WindowFrameBound.Following n as last)
                                when FrameOffset.value n > 0 -> trim after last
                            | _ -> frame
                        let adjustCount exclusion argument total peerCount =
                            let one = Literal(ScalarValue.Integer 1L)
                            let contribution =
                                match argument with
                                | None -> one
                                | Some arg ->
                                    let cases : SearchedCaseBranch list =
                                        [{ Condition = IsNull(arg,false); Result = Literal(ScalarValue.Integer 0L) }]
                                    SearchedCase(NonEmpty.ofList "nullable count" cases, Some one)
                            match exclusion with
                            | Some WindowFrameExclusion.ExcludeCurrentRow ->
                                Binary(BinaryOperator.Subtract,total,contribution)
                            | Some WindowFrameExclusion.ExcludeGroup ->
                                Binary(BinaryOperator.Subtract,total,peerCount ())
                            | Some WindowFrameExclusion.ExcludeTies ->
                                let others = Binary(BinaryOperator.Subtract,total,peerCount ())
                                Binary(BinaryOperator.Add,others,contribution)
                            | _ -> total
                        let stableFilter = stableWindowFilter numeric query
                        // DENSE_RANK gives contiguous, non-null group numbers.
                        // A numeric RANGE over those numbers moves in peer groups,
                        // including when the original ordering contains NULLs.
                        // Unlike scalar LEAST/GREATEST, SQL window extrema ignore
                        // NULLs. A missing side must not erase the other side.
                        let combineExtrema op left right =
                            let cases : SearchedCaseBranch list =
                                [{ Condition = IsNull(left,false); Result = right }
                                 { Condition = IsNull(right,false); Result = left }
                                 { Condition = Binary(op,left,right); Result = left }]
                            SearchedCase(NonEmpty.ofList "combine window extrema" cases, Some right)
                        let rankedGroups () =
                            let items = query.Head.Projection
                            let windows = items |> List.choose (fun item ->
                                match Expr.unspan item.Expression with
                                | Windowed(value,w) -> Some(item,value,w)
                                | _ -> None)
                            match windows with
                            | [item,value,w] when peerSource && (target <> SqlAgentToolType.MsSqlServer || stableFilter)
                                                  && query.Head.DistinctMode = SelectDistinct.AllRows
                                                  && query.Limit.IsNone && query.Offset.IsNone
                                                  && query.FetchPercent.IsNone && not query.FetchWithTies
                                                  && w.NullTreatment = WindowNullTreatment.DefaultNullTreatment
                                                  && not w.OrderBy.IsEmpty && item.Alias.IsSome ->
                                match Option.map rankedFrame w.Frame, supportedAggregate value with
                                | Some frame, Some(isCount,argument)
                                    when (frame.Unit = WindowFrameUnit.Groups || (frame.Unit = WindowFrameUnit.Range && not frame.HasNumericOffset))
                                         && ((frame.Unit = WindowFrameUnit.Groups && frame.HasNumericOffset)
                                             || (not isCount && frame.Exclusion.IsSome))
                                         && (isCount || effectiveExclusion frame <> Some WindowFrameExclusion.ExcludeCurrentRow || stableFilter) ->
                                    let ordinary = items |> List.filter (fun i -> not (obj.ReferenceEquals(i,item)))
                                    let field expr =
                                        match Expr.unspan expr with
                                        | BoundColumn(id,LocalRowSource) when numeric expr -> Some(Identifier.parts id |> List.last)
                                        | _ -> None
                                    // Carry hidden partition, value and sort columns
                                    // through the derived table without exporting them.
                                    let required = w.PartitionBy @ (query.OrderBy |> List.map (fun o -> o.Expression)) @ Option.toList argument
                                    let carried =
                                        let seen = HashSet<string>(StringComparer.Ordinal)
                                        (ordinary @ (required |> List.map (fun e -> { Expression = e; Alias = None })))
                                        |> List.filter (fun i ->
                                            match field i.Expression with
                                            | Some p -> seen.Add(name p)
                                            | None -> true)
                                    let fields = carried |> List.map (fun i -> field i.Expression)
                                    let index expr =
                                        match field expr with
                                        | None -> None
                                        | Some part -> fields |> List.tryFindIndex (function Some p -> name p = name part | None -> false)
                                    if not (fields |> List.forall Option.isSome)
                                       || not (required |> List.forall (fun e -> (index e).IsSome))
                                       || not (w.OrderBy |> List.forall (fun o -> numeric o.Expression)) then None
                                    else
                                        let generated text = { Value = text; WasQuoted = false; PreserveSpelling = false; Span = Span.unknown }
                                        let alias = generated "peer_rows"
                                        let ordinal = generated "peer_rank"
                                        let columns = carried |> List.mapi (fun i _ -> generated ("peer_c" + string i))
                                        let reference part = BoundColumn(Identifier.create [alias;part],LocalRowSource)
                                        let mapped expr = reference columns.[(index expr).Value]
                                        let rank = Windowed(FunctionCall(emptyFunction "DENSE_RANK" []),
                                                            { w with Frame = None; OrderBy = w.OrderBy |> List.map orderFromSource })
                                        // MySQL returns an unsigned rank. PRECEDING can
                                        // cross zero before the frame is clipped to the partition.
                                        let position =
                                            if target = SqlAgentToolType.MySQL then
                                                Cast(rank, CastType.forTarget source SqlType.SqlBigInteger "BIGINT")
                                            else rank
                                        let exclusion = effectiveExclusion frame
                                        let omitRow = not isCount && exclusion = Some WindowFrameExclusion.ExcludeCurrentRow
                                        let rowId = generated "peer_row_number"
                                        // Keep the group rank independent of the value. For row
                                        // exclusion, break ties by the aggregate argument so that
                                        // repeated scans can only swap indistinguishable values.
                                        let identity : SelectItem list =
                                            if omitRow then
                                                let tie = { Expression = argument.Value; Descending = false; NullOrdering = NullOrdering.Default }
                                                let order = w.OrderBy |> List.map orderFromSource
                                                let hasValue = order |> List.exists (fun o -> index o.Expression = index argument.Value)
                                                let spec = { w with Frame = None; OrderBy = if hasValue then order else order @ [tie] }
                                                [{ Expression = Windowed(FunctionCall(emptyFunction "ROW_NUMBER" []),spec); Alias = Some rowId }]
                                            else []
                                        let innerItems =
                                            List.map2 (fun (i: SelectItem) col -> { i with Alias = Some col }) carried columns
                                            @ [{ Expression = position; Alias = Some ordinal }] @ identity
                                        let inner = { query with Head = { query.Head with ProjectionItems = NonEmpty.ofList "peer ranks" innerItems }; OrderBy = [] }
                                        let aggregateAt remap =
                                            match Expr.unspan value, argument with
                                            | FunctionCall call, Some arg -> FunctionCall { call with Arguments = [remap arg] }
                                            | _ -> value
                                        let omitPeers = not isCount && exclusion.IsSome
                                        let compareOp =
                                            match Expr.unspan value with
                                            | FunctionCall call when FunctionName.value call.Name = "MIN" -> BinaryOperator.LessThan
                                            | _ -> BinaryOperator.GreaterThan
                                        let combine = combineExtrema compareOp
                                        let total, sources, relation =
                                            if target <> SqlAgentToolType.MsSqlServer && not omitRow then
                                                let spec =
                                                    { w with
                                                        PartitionBy = List.map mapped w.PartitionBy
                                                        OrderBy = [{ Expression = reference ordinal; Descending = false; NullOrdering = NullOrdering.Default }]
                                                        Frame = Some { frame with Unit = WindowFrameUnit.Range; Exclusion = None } }
                                                let aggregate = aggregateAt mapped
                                                // Project each window once before using its value
                                                // in CASE predicates. The outer query sees columns.
                                                let sides = ResizeArray<SelectItem>()
                                                let ranged first last =
                                                    let bounds = WindowFrameExtent.BetweenBounds(first,last)
                                                    let side = { frame with Extent = bounds; Unit = WindowFrameUnit.Range; Exclusion = None }
                                                    let part = generated ("peer_extreme" + string sides.Count)
                                                    let expr = Windowed(aggregate,{ spec with Frame = Some side })
                                                    sides.Add({ Expression = expr; Alias = Some part })
                                                    reference part
                                                let total =
                                                    if not omitPeers then Windowed(aggregate,spec)
                                                    else
                                                        // Each rank represents one complete peer group.
                                                        // Split around rank zero relative to the current row.
                                                        let one = FrameOffset.create 1
                                                        let left =
                                                            match frame.Start with
                                                            | WindowFrameBound.UnboundedPreceding -> Some(ranged frame.Start (WindowFrameBound.Preceding one))
                                                            | WindowFrameBound.Preceding n when FrameOffset.value n > 0 ->
                                                                Some(ranged frame.Start (WindowFrameBound.Preceding one))
                                                            | _ -> None
                                                        let right =
                                                            match frame.End with
                                                            | Some WindowFrameBound.UnboundedFollowing ->
                                                                Some(ranged (WindowFrameBound.Following one) WindowFrameBound.UnboundedFollowing)
                                                            | Some(WindowFrameBound.Following n) when FrameOffset.value n > 0 ->
                                                                Some(ranged (WindowFrameBound.Following one) (WindowFrameBound.Following n))
                                                            | _ -> None
                                                        match left,right with
                                                        | Some a, Some b -> combine a b
                                                        | Some side, None | None, Some side -> side
                                                        | None, None ->
                                                            // Use a typed NULL even on Firebird.
                                                            let arg = mapped argument.Value
                                                            let cases : SearchedCaseBranch list = [{ Condition = IsNull(arg,false); Result = arg }]
                                                            SearchedCase(NonEmpty.ofList "empty peer frame" cases, Some(Literal ScalarValue.Null))
                                                let rows =
                                                    if sides.Count = 0 then inner
                                                    else
                                                        let passthrough : SelectItem list =
                                                            columns |> List.map (fun part -> { Expression = reference part; Alias = Some part })
                                                        let projection = NonEmpty.ofList "window extrema" (passthrough @ List.ofSeq sides)
                                                        { inner with
                                                            Head = { inner.Head with
                                                                        From = Some(DerivedTable(inner,alias))
                                                                        Where = None
                                                                        ProjectionItems = projection } }
                                                total, [], DerivedTable(rows,alias)
                                            else
                                                // SQL Server has no numeric RANGE. Compare rank
                                                // differences, never rank + offset, to avoid overflow.
                                                let taken = Identifier.parts tableId |> List.last |> name
                                                let cteName = generated (if StringComparer.OrdinalIgnoreCase.Equals(taken,"peer_input") then "peer_input2" else "peer_input")
                                                let cte = { Name = cteName; ColumnAliases = []; Query = inner; RecursiveScope = false; Span = Span.unknown }
                                                let useCte = target = SqlAgentToolType.MsSqlServer
                                                let sourceAs part =
                                                    if useCte then CteTable(Identifier.create [cteName],Some part)
                                                    else DerivedTable(inner,part)
                                                let other = generated "peer_member"
                                                let local part = BoundColumn(Identifier.create [other;part],LocalRowSource)
                                                let current part = BoundColumn(Identifier.create [alias;part],OuterRowSource)
                                                let col expr = columns.[(index expr).Value]
                                                let samePartition expr =
                                                    let l,r = local (col expr), current (col expr)
                                                    Binary(BinaryOperator.Or, Binary(BinaryOperator.Equal,l,r),
                                                        Binary(BinaryOperator.And,IsNull(l,false),IsNull(r,false)))
                                                let distance = Binary(BinaryOperator.Subtract,local ordinal,current ordinal)
                                                let bound op boundary =
                                                    let limit =
                                                        match boundary with
                                                        | WindowFrameBound.CurrentRow -> Some 0L
                                                        | WindowFrameBound.Preceding n -> Some(-(int64 (FrameOffset.value n)))
                                                        | WindowFrameBound.Following n -> Some(int64 (FrameOffset.value n))
                                                        | _ -> None
                                                    limit |> Option.map (fun n -> Binary(op,distance,Literal(ScalarValue.Integer n)))
                                                let limits =
                                                    [ bound BinaryOperator.GreaterThanOrEqual frame.Start
                                                      bound BinaryOperator.LessThanOrEqual (defaultArg frame.End WindowFrameBound.CurrentRow) ]
                                                    |> List.choose id
                                                let restrictions =
                                                    if omitRow then Binary(BinaryOperator.NotEqual,local rowId,current rowId) :: limits
                                                    elif omitPeers then Binary(BinaryOperator.NotEqual,local ordinal,current ordinal) :: limits
                                                    else limits
                                                let filter =
                                                    match restrictions @ List.map samePartition w.PartitionBy with
                                                    | [] -> None
                                                    | conditions -> Some(List.reduce (fun l r -> Binary(BinaryOperator.And,l,r)) conditions)
                                                let scalar : SelectItem = { Expression = aggregateAt (col >> local); Alias = None }
                                                let members =
                                                    { inner with
                                                        Head = { inner.Head with
                                                                    From = Some(sourceAs other)
                                                                    Where = filter
                                                                    ProjectionItems = NonEmpty.ofList "peer aggregate" [scalar] } }
                                                ScalarSubquery members, (if useCte then [cte] else []), sourceAs alias
                                        let peerCount () =
                                            let partition = reference ordinal :: List.map mapped w.PartitionBy
                                            Windowed(aggregateAt mapped, { w with PartitionBy = partition; OrderBy = []; Frame = None })
                                        let result =
                                            if isCount then adjustCount exclusion (Option.map mapped argument) total peerCount
                                            elif exclusion = Some WindowFrameExclusion.ExcludeTies then
                                                combine (mapped argument.Value) total
                                            else total
                                        let output = items |> List.map (fun i ->
                                            if obj.ReferenceEquals(i,item) then { i with Expression = result }
                                            else { Expression = mapped i.Expression; Alias = i.Alias |> Option.orElseWith (fun () -> field i.Expression) })
                                        let outer =
                                            { query with
                                                Head = { query.Head with From = Some relation; Ctes = sources; Where = None
                                                                         ProjectionItems = NonEmpty.ofList "group window" output }
                                                OrderBy = query.OrderBy |> List.map (fun o -> { orderFromSource o with Expression = mapped o.Expression }) }
                                        proved.Add w |> ignore
                                        Some { document with Statement = QueryStatement outer }
                                | _ -> None
                            | _ -> None
                        let rewrite (item: SelectItem) =
                            match Expr.unspan item.Expression with
                            | Windowed(value,window) when item.Alias.IsSome
                                                           && window.NullTreatment = WindowNullTreatment.DefaultNullTreatment
                                                           && not window.OrderBy.IsEmpty
                                                           && (window.PartitionBy |> List.forall numeric)
                                                           && (window.OrderBy |> List.forall (fun o -> numeric o.Expression))
                                                           && (supportedAggregate value).IsSome ->
                                match window.Frame with
                                | Some frame ->
                                    let noExclusion =
                                        frame.Exclusion.IsNone || frame.Exclusion = Some WindowFrameExclusion.ExcludeNoOthers
                                    let normalized next =
                                        Windowed(value,{ window with Frame = Some next; OrderBy = window.OrderBy |> List.map orderFromSource })
                                    let boundary = function
                                        | WindowFrameBound.Preceding offset | WindowFrameBound.Following offset
                                            when FrameOffset.value offset = 0 -> WindowFrameBound.CurrentRow
                                        | bound -> bound
                                    let first = boundary frame.Start
                                    let last = boundary (defaultArg frame.End WindowFrameBound.CurrentRow)
                                    let aligned =
                                        (first = WindowFrameBound.UnboundedPreceding || first = WindowFrameBound.CurrentRow)
                                        && (last = WindowFrameBound.UnboundedFollowing || last = WindowFrameBound.CurrentRow)
                                    let extent = WindowFrameExtent.BetweenBounds(first,last)
                                    let whole = first = WindowFrameBound.UnboundedPreceding && last = WindowFrameBound.UnboundedFollowing
                                    let replacement =
                                        if zeroRangeSource && frame.Unit = WindowFrameUnit.Range && frame.HasNumericOffset
                                           && window.OrderBy.Length = 1 && frame.Exclusion.IsNone && aligned then
                                            Some(normalized { frame with Extent = extent })
                                        elif peerSource && aligned && (frame.Unit = WindowFrameUnit.Groups || frame.Exclusion.IsSome)
                                             && (frame.Unit <> WindowFrameUnit.Rows || whole || first = last || noExclusion) then
                                            let unit = if frame.Unit = WindowFrameUnit.Groups then WindowFrameUnit.Range else frame.Unit
                                            let plain = { frame with Unit = unit; Extent = extent; Exclusion = None }
                                            let total = normalized plain
                                            if noExclusion then Some total
                                            else
                                                match supportedAggregate value with
                                                | None | Some(false,_) -> None
                                                | Some(true,argument) ->
                                                    let peerCount () =
                                                        normalized { plain with Unit = WindowFrameUnit.Range; Extent = WindowFrameExtent.BetweenBounds(WindowFrameBound.CurrentRow,WindowFrameBound.CurrentRow) }
                                                    // A single-row ROWS frame contains only this row,
                                                    // even when other rows share its ordering key.
                                                    let exclusion =
                                                        if unit = WindowFrameUnit.Rows && not whole then
                                                            match frame.Exclusion with
                                                            | Some WindowFrameExclusion.ExcludeGroup -> Some WindowFrameExclusion.ExcludeCurrentRow
                                                            | Some WindowFrameExclusion.ExcludeTies -> None
                                                            | other -> other
                                                        else frame.Exclusion
                                                    Some(adjustCount exclusion argument total peerCount)
                                        else None
                                    match replacement with
                                    | Some expr -> proved.Add window |> ignore; { item with Expression = expr }
                                    | None -> item
                                | None -> item
                            | _ -> item
                        let items = query.Head.Projection |> List.map rewrite
                        if proved.Count = 0 then rankedGroups () |> Option.defaultValue document
                        else
                            { document with Statement = QueryStatement { query with Head = { query.Head with ProjectionItems = NonEmpty.ofList "peer frame projection" items } } }
                    | None -> document
                | _ -> document
            | _ -> document
        lowered, proved

    let normalize bindings enforceDialectSyntax sourceDialect targetRuntime sourceRegexProof sourceOrdering mySqlPipes sourceProfile targetProfile liveKeyAssurance sqlServerLiveProof schemaSnapshot allowCardinalityLowering bound =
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
                let peerLowered, provedPeerFrames = lowerPeerFramesRoot source target schemaSnapshot document

                withCompilationDiagnostic
                    "SQL_SEMANTIC_VALIDATION_FAILED"
                    SqlDiagnosticStage.SemanticValidation
                    SqlDiagnosticCategory.Semantic
                    document.Span
                    (fun () ->
                        let canLowerFetch =
                            allowCardinalityLowering &&
                            not (obj.ReferenceEquals(document, lowerFetchRoot source target schemaSnapshot document))
                        AggregateValidation.validateDocument
                            canLowerFetch
                            provedPeerFrames
                            enforceDialectSyntax
                            source
                            sourceProfile
                            target
                            targetProfile
                            liveKeyAssurance
                            sqlServerLiveProof
                            schemaSnapshot
                            document
                        // Revalidate the transformed tree with no exemptions.
                        // This prevents a shared structured AST node elsewhere
                        // in the query from inheriting the projection proof.
                        if provedPeerFrames.Count > 0 then
                            AggregateValidation.validateDocument
                                canLowerFetch
                                (HashSet<WindowSpec>(HashIdentity.Reference))
                                enforceDialectSyntax
                                source
                                sourceProfile
                                target
                                targetProfile
                                liveKeyAssurance
                                sqlServerLiveProof
                                schemaSnapshot
                                peerLowered)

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
                        bindExtensions bindings source target peerLowered
                        |> normalizeDocument sourceDialect targetRuntime
                        |> lowerSetAllRoot source target schemaSnapshot
                        |> lowerDistinctOnRoot source target schemaSnapshot
                        |> lowerNestedCtes source target schemaSnapshot
                        |> lowerBooleanProjection source target schemaSnapshot
                        |> lowerNamedJoinRoot source target schemaSnapshot
                        |> lowerNthValueRoot source target schemaSnapshot
                        |> lowerFullJoinRoot source target schemaSnapshot
                        |> (if allowCardinalityLowering then lowerFetchRoot source target schemaSnapshot else id)))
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
