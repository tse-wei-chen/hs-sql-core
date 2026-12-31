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

module internal AggregateValidation =

    let private profileVersion (profile: SqlProviderCapabilityProfile | null) =
        match profile with
        | null -> None
        | value -> Option.ofObj value.ServerVersion

    let private profileCompatibility (profile: SqlProviderCapabilityProfile | null) =
        match profile with
        | null -> None
        | value when value.CompatibilityLevel.HasValue -> Some value.CompatibilityLevel.Value
        | _ -> None

    let private versionCapabilityError profile minimum providerName side =
        match profileVersion profile with
        | None ->
            Some(
                "SQL capability 'aggregate.string.ordering' requires a declared "
                + providerName + " " + side
                + " capability profile with ServerVersion " + string minimum + "+.")
        | Some declared when declared.CompareTo(minimum) < 0 ->
            Some(
                "SQL capability 'aggregate.string.ordering' requires "
                + providerName + " " + side + " ServerVersion " + string minimum
                + "+; declared version is " + string declared + ".")
        | Some _ -> None

    let private sqlServerOrderingProfileError profile side =
        match versionCapabilityError profile (Version(14, 0)) "SQL Server" side with
        | Some message -> Some message
        | None ->
            match profileCompatibility profile with
            | None ->
                Some(
                    "SQL capability 'aggregate.string.ordering' requires a declared SQL Server "
                    + side + " capability profile with CompatibilityLevel 110+.")
            | Some level when level < 110 ->
                Some(
                    "SQL capability 'aggregate.string.ordering' requires SQL Server "
                    + side + " CompatibilityLevel 110+; declared level is " + string level + ".")
            | Some _ -> None

    let private orderingTargetError target targetProfile =
        match target with
        | SqlAgentToolType.Postgres | SqlAgentToolType.MySQL -> None
        | SqlAgentToolType.Sqlite ->
            versionCapabilityError targetProfile (Version(3, 44)) "SQLite" "target"
        | SqlAgentToolType.MsSqlServer ->
            sqlServerOrderingProfileError targetProfile "target"
        | SqlAgentToolType.Oracle ->
            versionCapabilityError targetProfile (Version(11, 2)) "Oracle" "target"
        | provider ->
            Some(
                "SQL capability 'aggregate.string.ordering' is not supported by provider "
                + string provider + " for this Core plan; aggregate-local ORDER BY remains fail-closed.")

    let private orderingSourceError source sourceProfile functionName syntax =
        let syntaxError expected =
            Some(
                string source + " raw " + functionName
                + " aggregate ordering must use " + expected + ".")
        match source, functionName, syntax with
        | SqlAgentToolType.Postgres, "STRING_AGG", InlineAggregateOrder -> None
        | SqlAgentToolType.Postgres, "STRING_AGG", _ ->
            syntaxError "inline ORDER BY inside the function call"
        | SqlAgentToolType.Sqlite, ("GROUP_CONCAT" | "STRING_AGG"), InlineAggregateOrder ->
            versionCapabilityError sourceProfile (Version(3, 44)) "SQLite" "source"
        | SqlAgentToolType.Sqlite, "GROUP_CONCAT", _ ->
            syntaxError "inline ORDER BY inside the function call"
        | SqlAgentToolType.MsSqlServer, "STRING_AGG", WithinGroupAggregateOrder ->
            sqlServerOrderingProfileError sourceProfile "source"
        | SqlAgentToolType.MsSqlServer, "STRING_AGG", _ ->
            syntaxError "WITHIN GROUP (ORDER BY ...)"
        | SqlAgentToolType.Oracle, "LISTAGG", WithinGroupAggregateOrder ->
            versionCapabilityError sourceProfile (Version(11, 2)) "Oracle" "source"
        | SqlAgentToolType.Oracle, "LISTAGG", _ ->
            syntaxError "WITHIN GROUP (ORDER BY ...)"
        | SqlAgentToolType.MySQL, "GROUP_CONCAT", InlineAggregateOrder -> None
        | SqlAgentToolType.MySQL, "GROUP_CONCAT", _ ->
            syntaxError "inline ORDER BY inside the function call"
        | _ ->
            Some(
                "SQL capability 'aggregate.string.ordering' rejects this raw aggregate-local ORDER BY source shape; "
                + "provider-specific aggregate ordering remains fail-closed.")

    // Aggregate ordering asks whether an expression contains a row-column
    // reference. As before, subquery bodies are not searched and BETWEEN
    // only checks its value operand for this specific proof.
    let private expressionReferencesColumn expression =
        RewriteAstTraversal.exists false (function
            | Column _ | BoundColumn _ | ScalarSubquery _ | Exists _ -> true
            | _ -> false) expression

    let private validateAggregateCall enforceSource source sourceProfile target targetProfile (call: FunctionCall) =
        let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
        if enforceSource && source = SqlAgentToolType.Sqlite && (name = "STRING_AGG" || name = "FORMAT")
           && not (FunctionName.requiresNativeIdentifierSemantics call.Name) then
            let minimum = if name = "FORMAT" then Version(3,38) else Version(3,44)
            if not (CapabilityProfile.profileAtLeast source sourceProfile minimum) then
                raise (SqlCompilationException("SQLite " + name + " requires a source profile of " + string minimum + "+."))
            if name = "FORMAT" && not (CapabilityProfile.profileAtLeast target targetProfile minimum) then
                raise (SqlCompilationException("SQLite FORMAT requires a target profile of 3.38+."))
        if name = "JSON_UNQUOTE" && not (FunctionName.requiresNativeIdentifierSemantics call.Name) then
            for side, provider, profile in [ "source", source, sourceProfile; "target", target, targetProfile ] do
                match SqlJsonCapabilityRules.MySqlTextArrowValidationError(provider, profile, side) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
        match call.AggregateSeparator with
        | Some _ when enforceSource && not (source = SqlAgentToolType.MySQL && name = "GROUP_CONCAT") ->
            raise (SqlCompilationException(
                "SEPARATOR clause is source syntax owned by MySQL GROUP_CONCAT; this source dialect remains fail-closed."))
        | _ -> ()

        if NativeFunctionRules.isOrderedSet name && not (FunctionName.requiresNativeIdentifierSemantics call.Name) then
            if call.AggregateOrderSyntax <> WithinGroupAggregateOrder || call.AggregateOrderBy.Length <> 1
               || call.IsDistinct || call.AggregateSeparator.IsSome then
                raise (SqlCompilationException(name + " requires WITHIN GROUP (ORDER BY expression) without DISTINCT."))
        elif not call.AggregateOrderBy.IsEmpty then
            match orderingTargetError target targetProfile with
            | Some message -> raise (SqlCompilationException(message))
            | None -> ()

            if enforceSource then
                match orderingSourceError source sourceProfile name call.AggregateOrderSyntax with
                | Some message -> raise (SqlCompilationException(message))
                | None -> ()

            if call.IsDistinct then
                raise (SqlCompilationException(
                    "String aggregation DISTINCT with aggregate-local ORDER BY remains fail-closed until provider-specific restrictions are modeled explicitly."))

            if target = SqlAgentToolType.MsSqlServer
               && call.AggregateOrderBy
                  |> List.exists (fun order -> not (expressionReferencesColumn order.Expression)) then
                raise (SqlCompilationException(
                    "SQL Server STRING_AGG WITHIN GROUP ordering requires non-constant expressions; Core requires each ordering expression to reference a column."))

    // Aggregate capability validation must walk the complete query graph,
    // including scalar/derived subqueries, without recursive CLR frames.
    // This stage has a deliberately different visitation order from table
    // policy validation. Keep that order and its first-failure diagnostics.
    [<Struct>]
    type private AggregateFrame =
        | AggregateExpr of expression: Expr
        | AggregateSource of sourceBody: TableSource
        | AggregateQuery of queryBody: Query
        | AggregateSelect of selectBody: Select
        | AggregateSelectAfterCtes of selectionBody: Select

    // One source/target proof owner for native GROUPS frames and EXCLUDE.
    // An absent profile uses the current-supported-release baseline;
    // explicitly older engines cannot mint either plan.
    let private peerFrameVersionError capability side provider (profile: SqlProviderCapabilityProfile | null) =
        let minimum =
            match provider with
            | SqlAgentToolType.Postgres -> Some(Version(11, 0))
            | SqlAgentToolType.Sqlite -> Some(Version(3, 28))
            | _ -> None
        match minimum with
        | None when provider = SqlAgentToolType.Oracle ->
            SqlWindowCapabilityRules.OraclePeerFrameValidationError(provider, profile, side)
            |> Option.ofObj
        | None ->
            Some("SQL capability '" + capability + "' has no proven " + side
                 + " semantics for provider " + string provider + ".")
        | Some required ->
            match profileVersion profile with
            | Some declared when declared.CompareTo(required) < 0 ->
                Some("SQL capability '" + capability + "' requires " + side
                     + " ServerVersion " + string required
                     + "+; declared version is " + string declared + ".")
            | _ -> None

    // A monotonically increasing integer series terminates within SQL Server's
    // default 100 iterations and cannot revisit an Oracle cycle key.
    let private boundedSeries target (select: Select) =
        let plain (q: Query) =
            q.OrderBy.IsEmpty && q.Limit.IsNone && q.Offset.IsNone && q.FetchPercent.IsNone
            && not q.FetchWithTies && q.Head.Ctes.IsEmpty && q.Head.Joins.IsEmpty
            && q.Head.GroupBy.IsEmpty && q.Head.Having.IsNone && q.Head.DistinctMode = SelectDistinct.AllRows
        let column name expr =
            match Expr.unspan expr with
            | Column id | BoundColumn(id, LocalRowSource) ->
                match Identifier.parts id with
                | [part] -> part.Value = name
                | _ -> false
            | _ -> false
        match select.Ctes with
        | [cte] when (target = SqlAgentToolType.Oracle || target = SqlAgentToolType.MsSqlServer)
                     && plain cte.Query ->
            let anchor = cte.Query.Head
            match cte.Query.SetOperations, anchor.Projection, anchor.From, anchor.Where with
            | [branch], [seed], fromTable, filter when branch.Operator = SetOperator.UnionAll
                                               && plain branch.Query && branch.Query.SetOperations.IsEmpty ->
                let safeAnchor =
                    match fromTable, filter with
                    | None, None -> true
                    | Some(NamedTable(_, _)), Some condition ->
                        match Expr.unspan condition with
                        | Binary(BinaryOperator.Equal, key, literal) ->
                            match Expr.unspan key, Expr.unspan literal with
                            | BoundColumn(_, LocalRowSource), Literal(ScalarValue.Integer _)
                            | Column _, Literal(ScalarValue.Integer _) -> true
                            | _ -> false
                        | _ -> false
                    | _ -> false
                let step = branch.Query.Head
                let alias =
                    match cte.ColumnAliases with
                    | [name] -> Some name
                    | [] -> seed.Alias
                    | _ -> None
                match alias, step.From, step.Projection, step.Where with
                | Some name, Some(CteTable(table, None)), [item], Some predicate
                    when safeAnchor && (Identifier.parts table |> List.last).Value = cte.Name.Value ->
                    match Expr.unspan seed.Expression, Expr.unspan item.Expression, Expr.unspan predicate with
                    | Literal(ScalarValue.Integer start), Binary(BinaryOperator.Add, value, delta),
                      Binary(BinaryOperator.LessThan, test, limit) when column name.Value value && column name.Value test ->
                        match Expr.unspan delta, Expr.unspan limit with
                        | Literal(ScalarValue.Integer 1L), Literal(ScalarValue.Integer stop) ->
                            start >= 0L && start <= 2147483547L && stop >= start && stop - start < 100L
                        | _ -> false
                    | _ -> false
                | _ -> false
            | _ -> false
        | _ -> false

    let private validateAggregateWalk allowRootFetchLowering (provedPeerFrames: HashSet<WindowSpec>) enforceSource source sourceProfile target targetProfile root =
        let pending = ResizeArray<AggregateFrame>()
        let inline push frame = pending.Add frame
        let pushExprs (values: Expr list) =
            let values = List.toArray values
            for index = values.Length - 1 downto 0 do
                push (AggregateExpr values.[index])
        let pushOrders (orders: OrderBy list) =
            let orders = List.toArray orders
            for index = orders.Length - 1 downto 0 do
                push (AggregateExpr orders.[index].Expression)
        push root
        while pending.Count > 0 do
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt(last)
            match frame with
            | AggregateExpr expression ->
                match expression with
                | Spanned(_, inner) -> push (AggregateExpr inner)
                | FunctionCall call ->
                    validateAggregateCall enforceSource source sourceProfile target targetProfile call
                    pushOrders call.AggregateOrderBy
                    pushExprs call.Arguments
                | Unary(_, value)
                | Cast(value, _)
                | Extract(_, value)
                | IsNull(value, _) ->
                    push (AggregateExpr value)
                | Binary(_, left, right)
                | RegexMatch(left, right)
                | Like(left, right, _, _, _)
                | FilteredAggregate(left, right)
                | DateAdd(_, left, right)
                | DateDiff(_, left, right) ->
                    push (AggregateExpr right)
                    push (AggregateExpr left)
                | PostgresJsonAccess(value, _, _) ->
                    match SqlJsonCapabilityRules.PostgresArrowSourceValidationError(source, sourceProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                    match SqlJsonCapabilityRules.PostgresArrowTargetValidationError(target, targetProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                    push (AggregateExpr value)
                | RawRegexCall(arguments, _) -> pushExprs arguments
                | Windowed(value, window) ->
                    if window.NullTreatment <> WindowNullTreatment.DefaultNullTreatment then
                        let functionName =
                            match Expr.unspan value with
                            | FunctionCall call
                                when not call.IsDistinct
                                     && call.AggregateOrderBy.IsEmpty
                                     && not (FunctionName.requiresNativeIdentifierSemantics call.Name)
                                     && (let name = FunctionName.value call.Name
                                         String.Equals(name, "LAG", StringComparison.OrdinalIgnoreCase)
                                         || String.Equals(name, "LEAD", StringComparison.OrdinalIgnoreCase)
                                         || String.Equals(name, "FIRST_VALUE", StringComparison.OrdinalIgnoreCase)
                                         || String.Equals(name, "LAST_VALUE", StringComparison.OrdinalIgnoreCase)) ->
                                FunctionName.value call.Name
                            | _ -> raise (SqlCompilationException(
                                        "SQL capability 'window.null_treatment' permits LAG/LEAD/FIRST_VALUE/LAST_VALUE only."))
                        // SQL Server CU4 repaired LAG/LEAD IGNORE NULLS specifically.
                        // FIRST/LAST retain the SQL Server 2022 RTM version gate.
                        // Structured CLR windows use the same source/target capability proof.
                        let offsetFunction =
                            String.Equals(functionName, "LAG", StringComparison.OrdinalIgnoreCase)
                            || String.Equals(functionName, "LEAD", StringComparison.OrdinalIgnoreCase)
                        let frameFunction = not offsetFunction
                        // Oracle and SQL Server differ in default NULL ordering,
                        // which can change the first/last selected frame value.
                        // No cross-provider equivalence proof is available yet.
                        if frameFunction && source <> target then
                            raise (SqlCompilationException(
                                "SQL capability 'window.null_treatment.first_last' requires the same source and target provider until cross-provider frame/NULL-order equivalence is proven."))
                        let validateTreatment provider profile side =
                            if offsetFunction && window.NullTreatment = WindowNullTreatment.IgnoreNulls then
                                SqlWindowNullTreatmentCapabilityRules.IgnoreNullsValidationError(provider, profile, side)
                            else
                                SqlWindowNullTreatmentCapabilityRules.ValidationError(provider, profile, side)
                        match validateTreatment source sourceProfile "source" with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                        match validateTreatment target targetProfile "target" with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    match window.Frame with
                    | Some frame ->
                        let prove capability =
                            let oracleNative = source = SqlAgentToolType.Oracle || target = SqlAgentToolType.Oracle
                            let lowered = provedPeerFrames.Contains window
                            if oracleNative && source <> target && not lowered then
                                raise (SqlCompilationException(
                                    "SQL capability '" + capability + "' is native-only when Oracle participates."))
                            if enforceSource || oracleNative || lowered then
                                match peerFrameVersionError capability "source" source sourceProfile with
                                | Some message -> raise (SqlCompilationException(message))
                                | None -> ()
                            if not lowered then
                                match peerFrameVersionError capability "target" target targetProfile with
                                | Some message -> raise (SqlCompilationException(message))
                                | None -> ()
                        // A CLR/structured statement cannot bypass the source grammar
                        // simply by selecting a target which supports numeric RANGE.
                        // Structured CLR statements must satisfy this source
                        // grammar rule even when legacy lexical enforcement is off.
                        if not (SqlWindowCapabilityRules.SupportsRangeOffset source)
                           && frame.Unit = WindowFrameUnit.Range
                           && frame.HasNumericOffset then
                            raise (SqlCompilationException(
                                "SQL capability 'window.range_offset' is not valid for SQL Server source RANGE frames."))
                        if frame.Unit = WindowFrameUnit.Groups then prove "window.groups"
                        if frame.Exclusion.IsSome then prove "window.exclude"
                    | None -> ()
                    pushOrders window.OrderBy
                    pushExprs window.PartitionBy
                    push (AggregateExpr value)
                | SimpleCase(input, branches, fallback) ->
                    fallback |> Option.iter (fun value -> push (AggregateExpr value))
                    NonEmpty.iterReverse (fun (branch: SimpleCaseBranch) ->
                        push (AggregateExpr branch.Result)
                        push (AggregateExpr branch.Match)) branches
                    push (AggregateExpr input)
                | SearchedCase(branches, fallback) ->
                    fallback |> Option.iter (fun value -> push (AggregateExpr value))
                    NonEmpty.iterReverse (fun (branch: SearchedCaseBranch) ->
                        push (AggregateExpr branch.Result)
                        push (AggregateExpr branch.Condition)) branches
                | InList(value, items, _) ->
                    NonEmpty.iterReverse (fun item ->
                        push (AggregateExpr item)) items
                    push (AggregateExpr value)
                | InSubquery(value, query, _) ->
                    push (AggregateQuery query)
                    push (AggregateExpr value)
                | Between(value, lower, upper, _) ->
                    push (AggregateExpr upper)
                    push (AggregateExpr lower)
                    push (AggregateExpr value)
                | ScalarSubquery query
                | Exists(query, _) -> push (AggregateQuery query)
                | Column _ | BoundColumn _ | Wildcard _ | OrderOrdinal _
                | Literal _ | Interval _ -> ()
            | AggregateSource table ->
                match table with
                | ModifiedTable(input, _) -> push (AggregateSource input)
                | OracleRows _ | JsonRecords _ | NamedTable _ | CteTable _ -> ()
                | DerivedTable(query, _) -> push (AggregateQuery query)
                | LateralDerivedTable(query, _) ->
                    // The native providers share a typed lateral
                    // shape, but provider-specific correlation, cardinality
                    // and row-source visibility do not imply translation.
                    if source <> target
                       && not (SqlLateralDerivedTableCapabilityRules.CanLowerToApply(source, target))
                       && (source = SqlAgentToolType.MySQL
                           || target = SqlAgentToolType.MySQL
                           || source = SqlAgentToolType.Oracle
                           || target = SqlAgentToolType.Oracle
                           || source = SqlAgentToolType.Firebird
                           || target = SqlAgentToolType.Firebird) then
                        raise (SqlCompilationException(
                            "SQL capability 'select.lateral_derived' is native-only for Oracle/MySQL/Firebird; cross-provider LATERAL lowering remains fail-closed. Source provider "
                            + string source + ", target provider " + string target + "."))
                    if enforceSource || source = SqlAgentToolType.Firebird then
                        match SqlLateralDerivedTableCapabilityRules.SourceValidationError(source, sourceProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    let targetError =
                        if SqlLateralDerivedTableCapabilityRules.CanLowerToApply(source, target) then
                            SqlApplyJoinCapabilityRules.TargetValidationError(target, targetProfile)
                        else SqlLateralDerivedTableCapabilityRules.TargetValidationError(target, targetProfile)
                    match targetError with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                    push (AggregateQuery query)
            | AggregateSelect select ->
                if SqlLateralDerivedTableCapabilityRules.CanLowerToApply(source, target) then
                    let reject () =
                        raise (SqlCompilationException(
                            "SQL capability 'select.lateral_derived' can lower to APPLY only for a joined derived SELECT and an absent or literal TRUE ON predicate."))
                    match select.From with
                    | Some (LateralDerivedTable _) -> reject ()
                    | _ -> ()
                    for join in select.Joins do
                        match join with
                        | CrossJoin(LateralDerivedTable _) -> ()
                        | OnJoin((OnJoinKind.Inner | OnJoinKind.Left), LateralDerivedTable _, predicate) ->
                            match Expr.unspan predicate with
                            | Literal(ScalarValue.Boolean true) -> ()
                            | _ -> reject ()
                        | _ ->
                            match join.Source with
                            | LateralDerivedTable _ -> reject ()
                            | _ -> ()
                if (source = SqlAgentToolType.Firebird || target = SqlAgentToolType.Firebird)
                   && (select.Joins |> List.exists (function NaturalJoin _ -> true | _ -> false)) then
                    if source <> target then
                        raise (SqlCompilationException(
                            "SQL capability 'join.natural' is native-only when Firebird participates."))
                    match SqlNaturalJoinCapabilityRules.SourceValidationError(source, sourceProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                    match SqlNaturalJoinCapabilityRules.TargetValidationError(target, targetProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                // Ordinary WITH is a native MySQL 8.0.1+ grammar capability.
                // Check both sides here as well as at parsing so a parsed
                // statement cannot bypass version proof through a CLR adapter.
                if not select.Ctes.IsEmpty
                   && target = SqlAgentToolType.MySQL
                   && not (select.Ctes |> List.exists (fun cte -> cte.RecursiveScope)) then
                    if enforceSource then
                        match SqlMySqlOrdinaryCteCapabilityRules.SourceValidationError(source, sourceProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    match SqlMySqlOrdinaryCteCapabilityRules.TargetValidationError(target, targetProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                if select.Joins |> List.exists (function ApplyJoin _ -> true | _ -> false) then
                    if select.From.IsNone then
                        raise (SqlCompilationException(
                            "SQL capability 'select.apply_join' requires a preceding FROM source."))
                    let lowerToLateral = SqlApplyJoinCapabilityRules.CanLowerToLateral(source, target)
                    if source <> target && not lowerToLateral then
                        raise (SqlCompilationException(
                            "SQL capability 'select.apply_join' is native-only; cross-provider APPLY semantics are not proven. Source provider "
                            + string source + ", target provider " + string target + "."))
                    if enforceSource then
                        match SqlApplyJoinCapabilityRules.SourceValidationError(source, sourceProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    let targetError =
                        if lowerToLateral then
                            SqlLateralDerivedTableCapabilityRules.TargetValidationError(target, targetProfile)
                        else
                            SqlApplyJoinCapabilityRules.TargetValidationError(target, targetProfile)
                    match targetError with
                    | null -> ()
                    | message -> raise (SqlCompilationException("select.apply_join: " + message))
                    for join in select.Joins do
                        match join with
                        | ApplyJoin(_, DerivedTable _) -> ()
                        | ApplyJoin _ ->
                            raise (SqlCompilationException(
                                "SQL capability 'select.apply_join' accepts only a derived SELECT as the APPLY source."))
                        | _ -> ()
                if select.Ctes |> List.exists (fun cte -> cte.RecursiveScope) then
                    if enforceSource then
                        match SqlRecursiveCteCapabilityRules.SourceValidationError(source, sourceProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    if source <> target && not (boundedSeries target select) then
                        raise (SqlCompilationException(
                            "SQL capability 'select.recursive_cte' is currently native-only; cross-provider recursive evaluation semantics are not proven. Source provider "
                            + string source + ", target provider " + string target + "."))
                    match SqlRecursiveCteCapabilityRules.TargetValidationError(target, targetProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                push (AggregateSelectAfterCtes select)
                let ctes = List.toArray select.Ctes
                for index = ctes.Length - 1 downto 0 do
                    push (AggregateQuery ctes.[index].Query)
            | AggregateSelectAfterCtes select ->
                // Original visitation order: distinct, projection, FROM,
                // JOIN source/predicate, WHERE, GROUP BY, HAVING.
                select.Having |> Option.iter (fun value -> push (AggregateExpr value))
                pushExprs select.GroupBy
                select.Where |> Option.iter (fun value -> push (AggregateExpr value))
                let joins = List.toArray select.Joins
                for index = joins.Length - 1 downto 0 do
                    match joins.[index].Predicate with
                    | Some predicate -> push (AggregateExpr predicate)
                    | None -> ()
                    push (AggregateSource joins.[index].Source)
                select.From |> Option.iter (fun table -> push (AggregateSource table))
                NonEmpty.iterReverse (fun item ->
                    push (AggregateExpr item.Expression)) select.ProjectionItems
                match select.DistinctMode with
                | SelectDistinct.DistinctOn values ->
                    NonEmpty.iterReverse (fun value ->
                        push (AggregateExpr value)) values
                | SelectDistinct.AllRows | SelectDistinct.DistinctRows -> ()
            | AggregateQuery query ->
                let mayLower =
                    allowRootFetchLowering &&
                    (match root with AggregateQuery first -> obj.ReferenceEquals(first, query) | _ -> false)
                if query.FetchPercent.IsSome then
                    if query.Limit.IsSome then
                        raise (SqlCompilationException(
                            "FETCH row count and FETCH percentage cannot coexist in one canonical Query."))
                    if enforceSource then
                        match SqlFetchPercentCapabilityRules.SourceValidationError(source, sourceProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    // Cross-provider root lowering may remove the percentage.
                    // Any residual target syntax is rejected after normalization.
                    if not mayLower || source = target || target = SqlAgentToolType.Oracle then
                        match SqlFetchPercentCapabilityRules.TargetValidationError(target, targetProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                if query.FetchWithTies then
                    if query.Limit.IsNone && query.FetchPercent.IsNone then
                        raise (SqlCompilationException(
                            "SQL capability 'select.fetch_with_ties' requires a FETCH row count or percentage."))
                    if query.OrderBy.IsEmpty then
                        raise (SqlCompilationException(
                            "SQL capability 'select.fetch_with_ties' requires ORDER BY so tie equality has a defined sort key."))
                    if enforceSource then
                        match SqlFetchWithTiesCapabilityRules.SourceValidationError(source, sourceProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    // Preserve native version validation; other providers must
                    // remove WITH TIES before the target capability boundary.
                    if not mayLower || source = target || target = SqlAgentToolType.Oracle || target = SqlAgentToolType.Postgres then
                        match SqlFetchWithTiesCapabilityRules.TargetValidationError(target, targetProfile) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                pushOrders query.OrderBy
                let branches = List.toArray query.SetOperations
                for index = branches.Length - 1 downto 0 do
                    push (AggregateQuery branches.[index].Query)
                push (AggregateSelect query.Head)

    let private validateAggregateExpr enforceSource source sourceProfile target targetProfile expression =
        validateAggregateWalk false (HashSet<WindowSpec>(HashIdentity.Reference)) enforceSource source sourceProfile target targetProfile
            (AggregateExpr expression)

    let private validateAggregateSource enforceSource source sourceProfile target targetProfile table =
        validateAggregateWalk false (HashSet<WindowSpec>(HashIdentity.Reference)) enforceSource source sourceProfile target targetProfile
            (AggregateSource table)

    let private validateAggregateQuery enforceSource source sourceProfile target targetProfile query =
        validateAggregateWalk false (HashSet<WindowSpec>(HashIdentity.Reference)) enforceSource source sourceProfile target targetProfile
            (AggregateQuery query)

    let private hasRichReturning items =
        items
        |> List.exists (function
            | ReturningExpression _ -> true
            | ReturningColumn _
            | ReturningWildcard _ -> false)

    let private requireNativeSqliteRichReturning source target items =
        if source <> target
           && hasRichReturning items
           && (source = SqlAgentToolType.Sqlite || target = SqlAgentToolType.Sqlite) then
            raise (SqlCompilationException(
                "SQL capability 'dml.returning.expression' is native-only for SQLite and remains fail-closed cross-provider because RETURNING row-source visibility and expression semantics are provider-bound. Source provider "
                + string source + ", target provider " + string target + "."))

    let validateDocument allowRootFetchLowering provedPeerFrames enforceSource source sourceProfile target targetProfile liveKeyAssurance sqlServerLiveProof schemaSnapshot document =
        match document.Statement with
        | QueryStatement query ->
            validateAggregateWalk allowRootFetchLowering provedPeerFrames enforceSource source sourceProfile target targetProfile (AggregateQuery query)
        | InsertStatement insert ->
            requireNativeSqliteRichReturning source target insert.Returning
            match insert.Input with
            | Values rows ->
                if insert.Columns.IsEmpty && source <> target then
                    raise (SqlCompilationException(
                        "SQL capability 'dml.insert_implicit_columns' is native-only because omitted INSERT target columns depend on provider table-column order. Source provider "
                        + string source + ", target provider " + string target + "."))
                rows |> NonEmpty.iter (NonEmpty.iter (validateAggregateExpr enforceSource source sourceProfile target targetProfile))
            | QuerySource query ->
                if insert.Columns.IsEmpty && source <> target then
                    raise (SqlCompilationException(
                        "SQL capability 'dml.insert_implicit_columns' is native-only because omitted INSERT target columns depend on provider table-column order. Source provider "
                        + string source + ", target provider " + string target + "."))
                // A SQL Server target requires the native statement-level CTE
                // grammar, even when the typed source came from PostgreSQL
                // or SQLite. Source proof is owned by the parser; target
                // proof must not be bypassed by cross-provider compilation.
                if target = SqlAgentToolType.MsSqlServer && not query.Head.Ctes.IsEmpty then
                    match SqlSqlServerWithMutationCteCapabilityRules.TargetValidationError(target, targetProfile) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                    // SQL Server can resolve an unqualified INSERT target
                    // against a directly updatable CTE alias. A syntactic
                    // CTE name is never an attested physical write target.
                    match Identifier.parts insert.Target with
                    | [ part ] when query.Head.Ctes |> List.exists (fun cte ->
                        StringComparer.OrdinalIgnoreCase.Equals(part.Value, cte.Name.Value)) ->
                        raise (SqlCompilationException(
                            "SQL Server CTE name is not a verified physical INSERT target; CTE-target writes require separate catalog lineage proof."))
                    | _ -> ()
                validateAggregateQuery enforceSource source sourceProfile target targetProfile query
            | DefaultValues -> ()
            insert.Returning |> List.iter (fun item -> validateAggregateExpr enforceSource source sourceProfile target targetProfile item.Expression)
        | UpdateStatement update ->
            if not update.Ctes.IsEmpty then
                let nativePostgres =
                    source = SqlAgentToolType.Postgres && target = SqlAgentToolType.Postgres
                let nativeSqlite =
                    source = SqlAgentToolType.Sqlite && target = SqlAgentToolType.Sqlite
                let nativeMySql =
                    source = SqlAgentToolType.MySQL && target = SqlAgentToolType.MySQL
                let nativeSqlServer =
                    source = SqlAgentToolType.MsSqlServer && target = SqlAgentToolType.MsSqlServer
                if not nativePostgres && not nativeSqlite && not nativeMySql && not nativeSqlServer then
                    raise (SqlCompilationException(
                        "Statement-level WITH UPDATE is proven only for native PostgreSQL, SQLite, MySQL or SQL Server source and target; cross-provider lowering remains fail-closed."))
                if nativeSqlServer then
                    RewriteDmlCardinalityProof.requireSqlServerPhysicalCteTarget update.Ctes update.Target
                    if not update.From.IsEmpty
                       && not (RewriteDmlCardinalityProof.singletonCteSource SqlAgentToolType.MsSqlServer update.Ctes update.From)
                       && not (RewriteDmlCardinalityProof.sqlServerLiveIntCteProof sqlServerLiveProof sourceProfile targetProfile schemaSnapshot update.Ctes update.Target update.TargetAlias update.From update.Where) then
                        raise (SqlCompilationException(
                            "SQL capability 'sqlserver.with_update.from' requires an at-most-one-row read-only CTE source for every target row; unproven joined cardinality remains fail-closed."))
                    for side, profile in [ "source", sourceProfile; "target", targetProfile ] do
                        let error =
                            if side = "source" then
                                SqlSqlServerWithMutationCteCapabilityRules.SourceValidationError(source, profile)
                            else
                                SqlSqlServerWithMutationCteCapabilityRules.TargetValidationError(target, profile)
                        match error with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                if nativeMySql then
                    if not update.From.IsEmpty then
                        raise (SqlCompilationException(
                            "SQL capability 'mysql.with_update.from' is not proven for CTE-prefixed MySQL UPDATE; joined mutation cardinality remains fail-closed."))
                    for side, profile in [ "source", sourceProfile; "target", targetProfile ] do
                        match profileVersion profile with
                        | Some declared when declared.CompareTo(Version(8, 0)) < 0 ->
                            raise (SqlCompilationException(
                                "SQL capability 'mysql.with_update' requires MySQL "
                                + side + " ServerVersion 8.0+; declared version is "
                                + string declared + "."))
                        | _ -> ()
                if nativeSqlite then
                    if not update.From.IsEmpty
                       && not (RewriteDmlCardinalityProof.singletonCteSource SqlAgentToolType.Sqlite update.Ctes update.From)
                       && not (RewriteDmlCardinalityProof.sqliteLivePkUpdateFromProof liveKeyAssurance schemaSnapshot sourceProfile targetProfile update) then
                        raise (SqlCompilationException(
                            "SQL capability 'sqlite.with_update.from' requires a single singleton CTE, or a live-attested SQLite INTEGER primary-key match bound to the schema snapshot; unproven sources remain fail-closed."))
                    for side, profile in [ "source", sourceProfile; "target", targetProfile ] do
                        match profileVersion profile with
                        | Some declared when declared.CompareTo(Version(3, 8, 3)) < 0 ->
                            raise (SqlCompilationException(
                                "SQL capability 'sqlite.with_update' requires SQLite "
                                + side + " ServerVersion 3.8.3+; declared version is "
                                + string declared + "."))
                        | _ -> ()
                update.Ctes |> List.iter (fun cte ->
                    validateAggregateQuery enforceSource source sourceProfile target targetProfile cte.Query)
            requireNativeSqliteRichReturning source target update.Returning
            if not update.From.IsEmpty
               && source <> target
               && (source = SqlAgentToolType.MsSqlServer
                   || target = SqlAgentToolType.MsSqlServer
                   || source = SqlAgentToolType.Sqlite
                   || target = SqlAgentToolType.Sqlite
                   || source = SqlAgentToolType.Oracle
                   || target = SqlAgentToolType.Oracle) then
                raise (SqlCompilationException(
                    "SQL capability 'dml.update.from' is native-only and remains fail-closed cross-provider when SQL Server, SQLite, or Oracle participates because duplicate-match and target-row selection semantics are not proven equivalent across providers. Source provider "
                    + string source + ", target provider " + string target + "."))
            update.AssignmentItems |> NonEmpty.iter (fun item -> validateAggregateExpr enforceSource source sourceProfile target targetProfile item.Value)
            update.From |> List.iter (validateAggregateSource enforceSource source sourceProfile target targetProfile)
            update.Where |> Option.iter (validateAggregateExpr enforceSource source sourceProfile target targetProfile)
            update.Returning |> List.iter (fun item -> validateAggregateExpr enforceSource source sourceProfile target targetProfile item.Expression)
        | DeleteStatement delete ->
            if not delete.Ctes.IsEmpty then
                let nativePostgres =
                    source = SqlAgentToolType.Postgres && target = SqlAgentToolType.Postgres
                let nativeSqlite =
                    source = SqlAgentToolType.Sqlite && target = SqlAgentToolType.Sqlite
                let nativeMySql =
                    source = SqlAgentToolType.MySQL && target = SqlAgentToolType.MySQL
                let nativeSqlServer =
                    source = SqlAgentToolType.MsSqlServer && target = SqlAgentToolType.MsSqlServer
                if not nativePostgres && not nativeSqlite && not nativeMySql && not nativeSqlServer then
                    raise (SqlCompilationException(
                        "Statement-level WITH DELETE is proven only for native PostgreSQL, SQLite, MySQL or SQL Server source and target; cross-provider lowering remains fail-closed."))
                if nativeSqlServer then
                    RewriteDmlCardinalityProof.requireSqlServerPhysicalCteTarget delete.Ctes delete.Target
                    if not delete.Using.IsEmpty
                       && not (RewriteDmlCardinalityProof.singletonCteSource SqlAgentToolType.MsSqlServer delete.Ctes delete.Using)
                       && not (RewriteDmlCardinalityProof.sqlServerLiveIntCteProof sqlServerLiveProof sourceProfile targetProfile schemaSnapshot delete.Ctes delete.Target delete.TargetAlias delete.Using delete.Where) then
                        raise (SqlCompilationException(
                            "SQL capability 'sqlserver.with_delete.from' requires an at-most-one-row read-only CTE source for every target row; unproven joined cardinality remains fail-closed."))
                    for side, profile in [ "source", sourceProfile; "target", targetProfile ] do
                        let error =
                            if side = "source" then
                                SqlSqlServerWithMutationCteCapabilityRules.SourceValidationError(source, profile)
                            else
                                SqlSqlServerWithMutationCteCapabilityRules.TargetValidationError(target, profile)
                        match error with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                if nativeMySql then
                    if not delete.Using.IsEmpty then
                        raise (SqlCompilationException(
                            "SQL capability 'mysql.with_delete.using' is not proven for CTE-prefixed MySQL DELETE; only a single physical delete target is supported."))
                    for side, profile in [ "source", sourceProfile; "target", targetProfile ] do
                        match profileVersion profile with
                        | Some declared when declared.CompareTo(Version(8, 0)) < 0 ->
                            raise (SqlCompilationException(
                                "SQL capability 'mysql.with_delete' requires MySQL "
                                + side + " ServerVersion 8.0+; declared version is "
                                + string declared + "."))
                        | _ -> ()
                if nativeSqlite then
                    for side, profile in [ "source", sourceProfile; "target", targetProfile ] do
                        match profileVersion profile with
                        | Some declared when declared.CompareTo(Version(3, 8, 3)) < 0 ->
                            raise (SqlCompilationException(
                                "SQL capability 'sqlite.with_delete' requires SQLite "
                                + side + " ServerVersion 3.8.3+; declared version is "
                                + string declared + "."))
                        | _ -> ()
                delete.Ctes |> List.iter (fun cte ->
                    validateAggregateQuery enforceSource source sourceProfile target targetProfile cte.Query)
            requireNativeSqliteRichReturning source target delete.Returning
            delete.Using |> List.iter (validateAggregateSource enforceSource source sourceProfile target targetProfile)
            delete.Where |> Option.iter (validateAggregateExpr enforceSource source sourceProfile target targetProfile)
            delete.Returning |> List.iter (fun item -> validateAggregateExpr enforceSource source sourceProfile target targetProfile item.Expression)
        | MergeStatement merge ->
            merge.Source.SourceValues |> NonEmpty.iter (validateAggregateExpr enforceSource source sourceProfile target targetProfile)
            validateAggregateExpr enforceSource source sourceProfile target targetProfile merge.MatchPredicate
            merge.Matched
            |> Option.iter (function
                | MergeDelete -> ()
                | MergeUpdate assignments ->
                    assignments |> NonEmpty.iter (fun item -> validateAggregateExpr enforceSource source sourceProfile target targetProfile item.Value))
            merge.NotMatched
            |> Option.iter (fun mergeInsert ->
                mergeInsert.InsertValues |> NonEmpty.iter (validateAggregateExpr enforceSource source sourceProfile target targetProfile))
