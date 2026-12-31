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

module internal SemanticValidation =

    type private ClauseContext =
        | ProjectionClause
        | PredicateClause
        | GroupByClause
        | HavingClause
        | OrderByClause
        | WindowSpecificationClause
        | AssignmentClause
        | InsertValueClause

    let private clauseName = function
        | ProjectionClause -> "SELECT"
        | PredicateClause -> "WHERE/ON/FILTER"
        | GroupByClause -> "GROUP BY"
        | HavingClause -> "HAVING"
        | OrderByClause -> "ORDER BY"
        | WindowSpecificationClause -> "window specification"
        | AssignmentClause -> "UPDATE SET"
        | InsertValueClause -> "UPDATE SET/INSERT VALUES"

    // Boolean CASE classification only needs to inspect result expressions.
    // Use explicit work frames rather than recursive CASE -> CASE calls. Do
    // not inspect branch WHEN predicates: this is a result-type proof, not
    // full semantic validation.
    let private isDefinitelyBoolean targetRuntime expression =
        let pending = ResizeArray<Expr>()
        pending.Add expression
        let mutable valid = true
        while valid && pending.Count > 0 do
            let last = pending.Count - 1
            let current = Expr.unspan pending.[last]
            pending.RemoveAt(last)
            match current with
            | Literal(ScalarValue.Boolean _) -> ()
            | IsNull _ | InList _ | InSubquery _ | Between _
            | Exists _ | Like _ -> ()
            | RegexMatch _ ->
                valid <- SqlRegexCapabilityRules.SupportsTarget(TargetRuntime.provider targetRuntime, null)
            | Unary(UnaryOperator.Not, _) -> ()
            | Binary(operator, _, _) ->
                valid <-
                    match operator with
                    | BinaryOperator.Equal | BinaryOperator.NotEqual
                    | BinaryOperator.GreaterThan | BinaryOperator.LessThan
                    | BinaryOperator.GreaterThanOrEqual | BinaryOperator.LessThanOrEqual
                    | BinaryOperator.DistinctFrom | BinaryOperator.NotDistinctFrom
                    | BinaryOperator.And | BinaryOperator.Or -> true
                    | _ -> false
            | SimpleCase(_, branches, fallback) ->
                let mutable nonNull = 0
                let pushResult value =
                    match Expr.unspan value with
                    | Literal ScalarValue.Null -> ()
                    | _ ->
                        nonNull <- nonNull + 1
                        pending.Add value
                fallback |> Option.iter pushResult
                NonEmpty.iterReverse (fun (branch: SimpleCaseBranch) ->
                    pushResult branch.Result) branches
                if nonNull = 0 then valid <- false
            | SearchedCase(branches, fallback) ->
                let mutable nonNull = 0
                let pushResult value =
                    match Expr.unspan value with
                    | Literal ScalarValue.Null -> ()
                    | _ ->
                        nonNull <- nonNull + 1
                        pending.Add value
                fallback |> Option.iter pushResult
                NonEmpty.iterReverse (fun (branch: SearchedCaseBranch) ->
                    pushResult branch.Result) branches
                if nonNull = 0 then valid <- false
            | _ -> valid <- false
        valid

    let private validateBooleanScalar targetRuntime capability expression =
        if isDefinitelyBoolean targetRuntime expression then
            match SqlScalarBooleanCapabilityRules.TargetValidationError(TargetRuntime.provider targetRuntime, capability) with
            | null -> ()
            | message -> raise (SqlCompilationException(message))

    let private canonicalFunctionKind (call: FunctionCall) =
        let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
        if FunctionName.requiresNativeIdentifierSemantics call.Name then
            name, false, false
        else
            name, SqlCanonicalFunctionRegistry.IsAggregate(name), SqlCanonicalFunctionRegistry.IsWindow(name)

    let private targetCapabilityError provider capability =
        SqlCompilationException(
            "SQL capability '" + capability + "' is not supported by provider "
            + string provider + " for this Core plan.")

    let private integerLiteral expression =
        match Expr.unspan expression with
        | Literal(ScalarValue.Integer value) -> Some value
        | Literal(ScalarValue.Decimal value)
            when value = Decimal.Truncate(value)
                 && value >= decimal Int64.MinValue
                 && value <= decimal Int64.MaxValue ->
            Some(int64 value)
        | Literal(ScalarValue.Floating value)
            when Double.IsFinite(value)
                 && value = Math.Truncate(value)
                 && value >= float Int64.MinValue
                 && value <= float Int64.MaxValue ->
            Some(int64 value)
        | _ -> None

    let private validateJsonPath provider canonicalName arguments =
        let path =
            match arguments |> List.tryItem 1 |> Option.map Expr.unspan with
            | Some(Literal(ScalarValue.Text value)) -> value
            | _ -> raise (targetCapabilityError provider "json.path.constant")
        let parsedPath =
            match JsonPath.tryParse path with
            | Ok value -> value
            | Error _ ->
                raise (SqlCompilationException(
                    "JSON path '" + path + "' is outside the portable Core property/array-index subset. "
                    + "SQL capability 'json.path.property_chain' is not supported by provider "
                    + string provider + " for this Core plan."))
        if JsonPath.hasArrayIndex parsedPath then
            match canonicalName with
            | "CORE_MYSQL_JSON_TEXT" when provider = SqlAgentToolType.MySQL -> ()
            | "CORE_JSON_EXTRACT"
                when provider = SqlAgentToolType.Postgres
                     || provider = SqlAgentToolType.MySQL
                     || provider = SqlAgentToolType.Sqlite -> ()
            | "CORE_JSON_SET" ->
                raise (targetCapabilityError provider "json.path.mutation_array_index")
            | _ ->
                raise (targetCapabilityError provider "json.path.array_index_extract")

    let private validateCanonicalFunction targetRuntime withinWindow (call: FunctionCall) =
        let provider = TargetRuntime.provider targetRuntime
        let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
        let nativeIdentifierIdentity = FunctionName.requiresNativeIdentifierSemantics call.Name
        if nativeIdentifierIdentity
           && (call.IsDistinct || not call.AggregateOrderBy.IsEmpty || call.AggregateSeparator.IsSome) then
            raise (SqlCompilationException(
                "Native quoted or qualified function '" + name
                + "' cannot use DISTINCT or aggregate-local modifiers until its aggregate semantics are explicitly modeled."))
        let contract =
            if nativeIdentifierIdentity then None
            else SqlCanonicalFunctionRegistry.Find(name) |> Option.ofObj
        match contract with
        | None ->
            if call.IsDistinct then
                raise (SqlCompilationException(
                    "Function '" + name + "' has no Core DISTINCT capability declaration."))
        | Some contract ->
            if not (contract.AcceptsArgumentCount(call.Arguments.Length)) then
                let expected =
                    if contract.MinArguments = contract.MaxArguments then string contract.MinArguments
                    else string contract.MinArguments + "-" + string contract.MaxArguments
                raise (SqlCompilationException(
                    "Function '" + name + "' requires " + expected + " argument(s); received "
                    + string call.Arguments.Length + "."))
            if call.IsDistinct && not contract.AllowDistinct then
                raise (SqlCompilationException(
                    "Function '" + name + "' does not support DISTINCT in the Core pipeline."))
            if contract.RequireWindow && not withinWindow then
                raise (SqlCompilationException("Function '" + name + "' requires an OVER clause."))

            contract.PlanShapeRules
            |> Seq.iter (fun rule ->
                if rule.ArgumentIndex < 0 || call.Arguments.Length <= rule.ArgumentIndex then
                    raise (SqlCompilationException(
                        "Canonical function '" + contract.Name
                        + "' declares an invalid plan-shape argument index "
                        + string rule.ArgumentIndex + "."))
                let argument =
                    call.Arguments
                    |> List.item rule.ArgumentIndex
                    |> Expr.unspan
                match rule.Kind with
                | SqlCanonicalPlanShapeValidationKind.DistinctWildcardForbidden ->
                    if call.IsDistinct then
                        match argument with
                        | Wildcard None ->
                            let message =
                                rule.ValidationMessage
                                |> Option.ofObj
                                |> Option.filter (String.IsNullOrWhiteSpace >> not)
                                |> Option.defaultValue (
                                    "Canonical function '" + contract.Name
                                    + "' does not allow DISTINCT wildcard arguments.")
                            raise (SqlCompilationException(message))
                        | _ -> ()
                | SqlCanonicalPlanShapeValidationKind.LiteralStringRequired ->
                    match argument with
                    | Literal(ScalarValue.Text _) -> ()
                    | _ ->
                        match rule.CapabilityId |> Option.ofObj |> Option.filter (String.IsNullOrWhiteSpace >> not) with
                        | Some capability -> raise (targetCapabilityError provider capability)
                        | None ->
                            let message =
                                rule.ValidationMessage
                                |> Option.ofObj
                                |> Option.filter (String.IsNullOrWhiteSpace >> not)
                                |> Option.defaultValue (
                                    "Canonical function '" + contract.Name
                                    + "' requires a literal string argument at position "
                                    + string (rule.ArgumentIndex + 1) + ".")
                            raise (SqlCompilationException(message))
                | value ->
                    raise (SqlCompilationException(
                        "Unsupported canonical plan-shape rule '" + string value
                        + "' for function '" + contract.Name + "'.")))

            match contract.TargetCapabilityFamily with
            | SqlCanonicalTargetCapabilityFamily.None -> ()
            | SqlCanonicalTargetCapabilityFamily.WindowFunction ->
                match SqlWindowCapabilityRules.FunctionValidationError(contract.Name, provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SqlCanonicalTargetCapabilityFamily.TemporalFormat when contract.Name = "CORE_DATE_PARSE"
                                                                   && RewriteScalarTypeEvidence.isoParse provider call.Arguments -> ()
            | SqlCanonicalTargetCapabilityFamily.TemporalFormat when contract.Name = "CORE_DATE_FORMAT"
                                                                   && RewriteScalarTypeEvidence.isoFormat provider call.Arguments -> ()
            | SqlCanonicalTargetCapabilityFamily.TemporalFormat ->
                match SqlTemporalFormatCapabilityRules.TargetValidationError(contract.Name, provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SqlCanonicalTargetCapabilityFamily.Json when contract.Name = "CORE_JSON_EXTRACT"
                                                         && (RewriteScalarTypeEvidence.integerJsonPath provider call.Arguments).IsSome -> ()
            | SqlCanonicalTargetCapabilityFamily.Json ->
                match SqlJsonCapabilityRules.TargetValidationError(contract.Name, provider) with
                | null -> validateJsonPath provider contract.Name call.Arguments
                | message -> raise (SqlCompilationException(message))
            | SqlCanonicalTargetCapabilityFamily.Regex ->
                match SqlRegexCapabilityRules.ProviderValidationError(provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SqlCanonicalTargetCapabilityFamily.DatePart ->
                match call.Arguments |> List.tryHead with
                | Some(Literal(ScalarValue.Text rawPart)) ->
                    match SqlDatePartCapabilityRules.TargetValidationError(rawPart, provider) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                | _ -> raise (SqlCompilationException(
                            "Canonical function 'CORE_DATE_PART' requires a literal date-part unit."))
            | SqlCanonicalTargetCapabilityFamily.DateMath ->
                match call.Arguments |> List.tryHead with
                | Some(Literal(ScalarValue.Text rawUnit)) ->
                    let unit = SqlDateMathUnit.Parse(rawUnit, contract.Name)
                    match SqlDateMathCapabilityRules.TargetValidationError(unit, provider, contract.Name) with
                    | null -> ()
                    | message -> raise (SqlCompilationException(message))
                | _ -> raise (SqlCompilationException(
                            "Canonical function '" + contract.Name
                            + "' requires a literal date-part unit."))
            | SqlCanonicalTargetCapabilityFamily.DateOnly ->
                match SqlDateOnlyCapabilityRules.TargetValidationError(provider, RewriteScalarTypeEvidence.provesDateOnly call.Arguments) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SqlCanonicalTargetCapabilityFamily.CurrentTemporal ->
                if not contract.CurrentTemporalKind.HasValue then
                    raise (SqlCompilationException(
                        "Canonical function '" + contract.Name
                        + "' declares the current-temporal target family without a temporal kind."))
                match SqlCurrentTemporalCapabilityRules.TargetValidationError(
                          contract.CurrentTemporalKind.Value,
                          provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SqlCanonicalTargetCapabilityFamily.OracleSysdate ->
                if provider <> SqlAgentToolType.Oracle then
                    raise (SqlCompilationException(
                        "SQL capability 'function.oracle_sysdate' is native-only because Oracle SYSDATE uses server-clock DATE semantics that are not equivalent to CURRENT_TIMESTAMP on provider "
                        + string provider + "."))
            | value ->
                raise (SqlCompilationException(
                    "Unsupported canonical target capability family '" + string value
                    + "' for function '" + contract.Name + "'."))

            contract.LiteralArgumentRules
            |> Seq.iter (fun rule ->
                if rule.ArgumentIndex < 0 then
                    raise (SqlCompilationException(
                        "Canonical function '" + contract.Name
                        + "' declares an invalid literal argument index "
                        + string rule.ArgumentIndex + "."))
                match call.Arguments |> List.tryItem rule.ArgumentIndex |> Option.bind integerLiteral with
                | None -> ()
                | Some value ->
                    match rule.Kind with
                    | SqlCanonicalLiteralArgumentValidationKind.PositiveInteger ->
                        if value <= 0L then
                            let message =
                                rule.ValidationMessage
                                |> Option.ofObj
                                |> Option.filter (String.IsNullOrWhiteSpace >> not)
                                |> Option.defaultValue (
                                    "Canonical function '" + contract.Name
                                    + "' requires a positive integer argument.")
                            raise (SqlCompilationException(message))
                    | SqlCanonicalLiteralArgumentValidationKind.WindowOffset ->
                        match SqlWindowCapabilityRules.LiteralOffsetValidationError(
                                  contract.Name, value, provider) with
                        | null -> ()
                        | message -> raise (SqlCompilationException(message))
                    | value ->
                        raise (SqlCompilationException(
                            "Unsupported canonical literal argument rule '" + string value
                            + "' for function '" + contract.Name + "'.")))

    let private windowBoundPosition = function
        | WindowFrameBound.UnboundedPreceding -> Int64.MinValue
        | WindowFrameBound.Preceding offset -> -(int64 (FrameOffset.value offset))
        | WindowFrameBound.CurrentRow -> 0L
        | WindowFrameBound.Following offset -> int64 (FrameOffset.value offset)
        | WindowFrameBound.UnboundedFollowing -> Int64.MaxValue

    let private validateWindowFrameShape (frame: WindowFrame) =
        match frame.Extent with
        | WindowFrameExtent.SingleBound WindowFrameBound.UnboundedFollowing ->
            raise (SqlCompilationException("Window frame cannot start with UNBOUNDED FOLLOWING."))
        | WindowFrameExtent.SingleBound _ -> ()
        | WindowFrameExtent.BetweenBounds(start, finish) ->
            if start = WindowFrameBound.UnboundedFollowing then
                raise (SqlCompilationException("Window frame cannot start with UNBOUNDED FOLLOWING."))
            if finish = WindowFrameBound.UnboundedPreceding then
                raise (SqlCompilationException("Window frame cannot end with UNBOUNDED PRECEDING."))
            if windowBoundPosition start > windowBoundPosition finish then
                raise (SqlCompilationException(
                    "Window frame start must not be logically after its end bound."))

    let private directWindowFunction expression =
        match Expr.unspan expression with
        | FunctionCall call -> Some call
        | FilteredAggregate(value, _) ->
            match Expr.unspan value with
            | FunctionCall call -> Some call
            | _ -> None
        | _ -> None

    let private validateFilterTarget expression =
        match Expr.unspan expression with
        | FunctionCall call ->
            let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
            if FunctionName.requiresNativeIdentifierSemantics call.Name then
                raise (SqlCompilationException(
                    "Native quoted or qualified function '" + name
                    + "' cannot use FILTER until its aggregate semantics are explicitly modeled."))
            match SqlCanonicalFunctionRegistry.Find(name) |> Option.ofObj with
            | Some contract when contract.AllowFilter -> ()
            | _ ->
                raise (SqlCompilationException(
                    "Function '" + name + "' does not support FILTER in the Core pipeline."))
        | _ ->
            raise (SqlCompilationException(
                "FILTER must modify a directly modeled aggregate function."))

    let private validateWindowTarget targetRuntime value (window: WindowSpec) =
        let provider = TargetRuntime.provider targetRuntime
        match directWindowFunction value with
        | None -> raise (SqlCompilationException(
                    "OVER must modify a directly modeled aggregate or window function."))
        | Some call ->
            let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
            if FunctionName.requiresNativeIdentifierSemantics call.Name then
                raise (SqlCompilationException(
                    "Native quoted or qualified function '" + name
                    + "' cannot use OVER until its aggregate/window semantics are explicitly modeled."))
            let contract =
                match SqlCanonicalFunctionRegistry.Find(name) |> Option.ofObj with
                | Some contract when contract.AllowWindow -> contract
                | _ ->
                    raise (SqlCompilationException(
                        "Function '" + name + "' does not support OVER in the Core pipeline."))
            if call.IsDistinct then
                raise (SqlCompilationException(
                    "DISTINCT window aggregate '" + name
                    + "' is not a portable Core capability and is rejected before lowering."))
            if name = "CORE_INVENTORY_ORACLE_RATIO_TO_REPORT" && (not window.OrderBy.IsEmpty || window.Frame.IsSome) then
                raise (SqlCompilationException("Oracle RATIO_TO_REPORT only accepts an optional PARTITION BY in OVER."))
            match window.Frame with
            | Some frame ->
                validateWindowFrameShape frame
                if frame.Unit = WindowFrameUnit.Groups then
                    // GROUPS counts ORDER BY peer groups, not rows or numeric ranges.
                    if window.OrderBy.IsEmpty then
                        raise (SqlCompilationException(
                            "SQL capability 'window.groups.order_by' requires an explicit ORDER BY peer key."))
                    if provider <> SqlAgentToolType.Postgres
                       && provider <> SqlAgentToolType.Sqlite
                       && provider <> SqlAgentToolType.Oracle then
                        raise (targetCapabilityError provider "window.groups")
                if contract.IsWindowFrameInsensitive
                   && (provider = SqlAgentToolType.MsSqlServer
                       || provider = SqlAgentToolType.Oracle) then
                    raise (targetCapabilityError provider (
                        "window.frame." + name.ToLowerInvariant()))
                if not (SqlWindowCapabilityRules.SupportsRangeOffset provider)
                   && frame.Unit = WindowFrameUnit.Range
                   && frame.HasNumericOffset then
                    raise (targetCapabilityError provider "window.range_offset")
            | None -> ()
            if provider = SqlAgentToolType.MsSqlServer
               && contract.Kind = SqlCanonicalFunctionKind.Window
               && window.OrderBy.IsEmpty then
                raise (targetCapabilityError provider "window.order_by")

    let private validateScalarSubqueryShape (query: Query) =
        let projection = query.Head.Projection
        if projection
           |> List.exists (fun item ->
               match Expr.unspan item.Expression with
               | Wildcard _ -> true
               | _ -> false) then
            raise (SqlCompilationException(
                "Scalar subquery projection width must be statically known and cannot contain a wildcard."))
        if projection.Length <> 1 then
            raise (SqlCompilationException(
                "Scalar subquery must project exactly one expression; projected "
                + string projection.Length + "."))

    let private identifierPartEquivalent targetRuntime (left: IdentifierPart) (right: IdentifierPart) =
        let normalize (part: IdentifierPart) =
            if part.WasQuoted || part.PreserveSpelling then
                part.Value
            else
                match TargetRuntime.provider targetRuntime with
                | SqlAgentToolType.Postgres -> part.Value.ToLowerInvariant()
                | SqlAgentToolType.Oracle | SqlAgentToolType.Firebird -> part.Value.ToUpperInvariant()
                | _ -> part.Value
        let comparer =
            match TargetRuntime.provider targetRuntime with
            | SqlAgentToolType.Postgres | SqlAgentToolType.Oracle | SqlAgentToolType.Firebird ->
                StringComparer.Ordinal
            | _ -> StringComparer.OrdinalIgnoreCase
        comparer.Equals(normalize left, normalize right)

    let private projectionOutputNames (select: Select) =
        let names =
            select.Projection
            |> List.map (fun item ->
                match item.Alias, Expr.unspan item.Expression with
                | Some alias, _ -> Some alias
                | None, Column identifier
                | None, BoundColumn(identifier, _) -> Identifier.parts identifier |> List.tryLast
                | None, _ -> None)
        if names |> List.exists Option.isNone then None
        else Some(names |> List.choose id)

    let private validateSetOrderReference targetRuntime outputNames identifier =
        let parts = Identifier.parts identifier
        if parts.Length <> 1 then
            raise (SqlCompilationException(
                "Set-operation ORDER BY can reference combined output columns only; branch-qualified reference '"
                + Identifier.text identifier + "' is not valid after combination."))
        match outputNames with
        | None -> ()
        | Some names ->
            let reference = parts.Head
            let matches = names |> List.filter (identifierPartEquivalent targetRuntime reference)
            if matches.IsEmpty then
                raise (SqlCompilationException(
                    "Set-operation ORDER BY reference '" + reference.Value
                    + "' is not present in the combined output projection."))
            if matches.Length > 1 then
                raise (SqlCompilationException(
                    "Set-operation ORDER BY reference '" + reference.Value
                    + "' is ambiguous in the combined output projection; use an output position."))

    // One explicit frame machine validates Expr, Query, Select and source
    // subgraphs. In particular, a scalar subquery no longer recursively
    // enters validateSemanticQuery -> validateSemanticSelect -> Expr.
    // Continuation frames preserve the old diagnostic-first order.
    [<Struct>]
    type private SemanticFrame =
        | SemanticExpr of clause: ClauseContext * inSet: bool * inWindow: bool * expression: Expr
        | SemanticTable of tableSource: TableSource
        | SemanticSelect of selectBody: Select
        | SemanticAfterCtes of selectTail: Select
        | SemanticQuery of queryBody: Query
        | SemanticAfterHead of queryTail: Query
        | SemanticAfterBranch of expectedWidth: int option * branchQuery: Query
        | SemanticAfterBranches of queryTail: Query
        | SemanticOrder of orderQuery: Query * outputNames: IdentifierPart list option * headHasWildcard: bool * order: OrderBy
        | SemanticInSubquery of queryBody: Query

    let private validateSemanticWalk targetRuntime (root: SemanticFrame) =
        let pending = ResizeArray<SemanticFrame>()
        let inline push frame = pending.Add frame
        let inline pushExpr context inSet inWindow expression =
            push (SemanticExpr(context, inSet, inWindow, expression))
        let pushExprs context inSet inWindow (values: Expr list) =
            let ordered = List.toArray values
            for index = ordered.Length - 1 downto 0 do
                pushExpr context inSet inWindow ordered.[index]
        let pushOrders context inSet inWindow (orders: OrderBy list) =
            let ordered = List.toArray orders
            for index = ordered.Length - 1 downto 0 do
                pushExpr context inSet inWindow ordered.[index].Expression
        let hasWildcard (select: Select) =
            select.Projection |> List.exists (fun item ->
                match Expr.unspan item.Expression with
                | Wildcard _ -> true
                | _ -> false)
        push root
        while pending.Count > 0 do
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt last
            match frame with
            | SemanticExpr(context, insideSetFunction, withinWindow, expression) ->
                RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation
                match context with
                | ProjectionClause ->
                    validateBooleanScalar targetRuntime "expression.boolean_select" expression
                | AssignmentClause ->
                    validateBooleanScalar targetRuntime "dml.update.boolean_assignment" expression
                | InsertValueClause ->
                    validateBooleanScalar targetRuntime "dml.insert.boolean_value" expression
                | _ -> ()
                let inline visit expr = pushExpr context insideSetFunction withinWindow expr
                match expression with
                | Spanned(_, inner) -> visit inner
                | Column _ | BoundColumn _ | Wildcard _ | OrderOrdinal _
                | Literal _ | Interval _ -> ()
                | DateAdd(_, amount, value)
                | DateDiff(_, amount, value)
                | Binary(_, amount, value)
                | Like(amount, value, _, _, _)
                | RegexMatch(amount, value) ->
                    visit value
                    visit amount
                | Unary(_, operand)
                | PostgresJsonAccess(operand, _, _)
                | Cast(operand, _) | Extract(_, operand)
                | IsNull(operand, _) -> visit operand
                | RawRegexCall(arguments, _) ->
                    pushExprs context insideSetFunction withinWindow arguments
                | FunctionCall call ->
                    validateCanonicalFunction targetRuntime withinWindow call
                    let name, isAggregate, isWindowFunction = canonicalFunctionKind call
                    if isAggregate then
                        let allowed =
                            if withinWindow then
                                context = ProjectionClause || context = OrderByClause
                            else
                                context = ProjectionClause
                                || context = HavingClause
                                || context = OrderByClause
                                || (context = WindowSpecificationClause
                                    && SqlWindowCapabilityRules.SupportsAggregateInWindowSpecification(TargetRuntime.provider targetRuntime))
                        if not allowed then
                            raise (SqlCompilationException(
                                "Aggregate function '" + name + "' is not allowed in SQL clause '" + clauseName context + "'."))
                        if insideSetFunction then
                            raise (SqlCompilationException(
                                "Aggregate function '" + name + "' cannot be nested inside another aggregate or window function."))
                    if isWindowFunction then
                        if context <> ProjectionClause && context <> OrderByClause then
                            raise (SqlCompilationException(
                                "Window function '" + name + "' is not allowed in SQL clause '" + clauseName context + "'."))
                        if insideSetFunction then
                            raise (SqlCompilationException(
                                "Window function '" + name + "' cannot be nested inside another aggregate or window function."))
                    let nested = insideSetFunction || isAggregate || isWindowFunction
                    pushOrders OrderByClause nested false call.AggregateOrderBy
                    pushExprs context nested false call.Arguments
                | FilteredAggregate(value, predicate) ->
                    validateFilterTarget value
                    pushExpr PredicateClause false false predicate
                    visit value
                | Windowed(value, window) ->
                    validateWindowTarget targetRuntime value window
                    if context <> ProjectionClause && context <> OrderByClause then
                        raise (SqlCompilationException(
                            "Window expressions are not allowed in SQL clause '" + clauseName context + "'."))
                    if insideSetFunction then
                        raise (SqlCompilationException("Window functions cannot be nested inside aggregate or window functions."))
                    pushOrders WindowSpecificationClause false false window.OrderBy
                    pushExprs WindowSpecificationClause false false window.PartitionBy
                    pushExpr context false true value
                | SimpleCase(input, branches, fallback) ->
                    fallback |> Option.iter visit
                    NonEmpty.iterReverse (fun (branch: SimpleCaseBranch) ->
                        visit branch.Result
                        visit branch.Match) branches
                    visit input
                | SearchedCase(branches, fallback) ->
                    fallback |> Option.iter visit
                    NonEmpty.iterReverse (fun (branch: SearchedCaseBranch) ->
                        visit branch.Result
                        pushExpr PredicateClause false false branch.Condition) branches
                | InList(value, items, _) ->
                    NonEmpty.iterReverse visit items
                    visit value
                | InSubquery(value, query, _) ->
                    push (SemanticInSubquery query)
                    visit value
                | Between(value, lower, upper, _) ->
                    visit upper
                    visit lower
                    visit value
                | ScalarSubquery query ->
                    validateScalarSubqueryShape query
                    push (SemanticQuery query)
                | Exists(query, _) -> push (SemanticQuery query)
            | SemanticInSubquery query ->
                validateScalarSubqueryShape query
                push (SemanticQuery query)
            | SemanticTable source ->
                match source with
                | ModifiedTable(input, _) -> push (SemanticTable input)
                | OracleRows _ | JsonRecords _ | NamedTable _ | CteTable _ -> ()
                | DerivedTable(query, _) | LateralDerivedTable(query, _) ->
                    push (SemanticQuery query)
            | SemanticSelect select ->
                push (SemanticAfterCtes select)
                let ctes = List.toArray select.Ctes
                for index = ctes.Length - 1 downto 0 do
                    push (SemanticQuery ctes.[index].Query)
            | SemanticAfterCtes select ->
                // FROM, JOIN source/predicate, DISTINCT, projection, WHERE,
                // GROUP, HAVING -- identical order to original validator.
                select.Having |> Option.iter (pushExpr HavingClause false false)
                pushExprs GroupByClause false false select.GroupBy
                select.Where |> Option.iter (pushExpr PredicateClause false false)
                NonEmpty.iterReverse (fun item ->
                    pushExpr ProjectionClause false false item.Expression) select.ProjectionItems
                match select.DistinctMode with
                | SelectDistinct.DistinctOn values ->
                    NonEmpty.iterReverse (pushExpr ProjectionClause false false) values
                | SelectDistinct.AllRows | SelectDistinct.DistinctRows -> ()
                let joins = List.toArray select.Joins
                for index = joins.Length - 1 downto 0 do
                    match joins.[index].Predicate with
                    | Some predicate -> pushExpr PredicateClause false false predicate
                    | None -> ()
                    push (SemanticTable joins.[index].Source)
                select.From |> Option.iter (fun source -> push (SemanticTable source))
            | SemanticQuery query ->
                RewriteStackSafety.compile SqlDiagnosticStage.SemanticValidation
                push (SemanticAfterHead query)
                push (SemanticSelect query.Head)
            | SemanticAfterHead query ->
                let width =
                    if hasWildcard query.Head then None
                    else Some query.Head.Projection.Length
                push (SemanticAfterBranches query)
                let branches = List.toArray query.SetOperations
                for index = branches.Length - 1 downto 0 do
                    push (SemanticAfterBranch(width, branches.[index].Query))
                    push (SemanticQuery branches.[index].Query)
            | SemanticAfterBranch(expectedWidth, query) ->
                match expectedWidth with
                | Some expected ->
                    if not (hasWildcard query.Head)
                       && query.Head.Projection.Length <> expected then
                        raise (SqlCompilationException(
                            "Set operation projection width " + string query.Head.Projection.Length
                            + " does not match head projection width " + string expected + "."))
                | None -> ()
            | SemanticAfterBranches query ->
                let headWildcard = hasWildcard query.Head
                let names = projectionOutputNames query.Head
                let orders = List.toArray query.OrderBy
                for index = orders.Length - 1 downto 0 do
                    push (SemanticOrder(query, names, headWildcard, orders.[index]))
            | SemanticOrder(query, outputNames, headHasWildcard, order) ->
                match Expr.unspan order.Expression with
                | OrderOrdinal ordinal
                    when not headHasWildcard
                         && PositiveRowCount.value ordinal > query.Head.Projection.Length ->
                    raise (SqlCompilationException(
                        "ORDER BY output position " + string (PositiveRowCount.value ordinal)
                        + " exceeds projection width " + string query.Head.Projection.Length + "."))
                | BoundColumn(identifier, ColumnBinding.ProjectionAlias)
                    when not query.SetOperations.IsEmpty ->
                    validateSetOrderReference targetRuntime outputNames identifier
                | BoundColumn(identifier, ColumnBinding.ProjectionAlias) ->
                    let aliases = query.Head.Projection |> List.choose (fun item -> item.Alias)
                    match Identifier.parts identifier |> List.tryHead with
                    | Some reference when aliases |> List.exists (identifierPartEquivalent targetRuntime reference) -> ()
                    | Some reference when query.Head.From.IsNone ->
                        raise (SqlCompilationException(
                            "Column reference '" + reference.Value
                            + "' requires a FROM source in the portable Core query model."))
                    | Some reference ->
                        raise (SqlCompilationException(
                            "ORDER BY projection alias '" + reference.Value
                            + "' does not resolve under target identifier semantics."))
                    | None -> ()
                | Column identifier
                | BoundColumn(identifier, _)
                    when not query.SetOperations.IsEmpty ->
                    validateSetOrderReference targetRuntime outputNames identifier
                | _ -> ()
                pushExpr OrderByClause false false order.Expression

    let private validateSemanticExpr targetRuntime context insideSetFunction withinWindow expression =
        validateSemanticWalk targetRuntime
            (SemanticExpr(context, insideSetFunction, withinWindow, expression))

    let private validateSemanticTable targetRuntime source =
        validateSemanticWalk targetRuntime (SemanticTable source)

    let private validateSemanticQuery targetRuntime query =
        validateSemanticWalk targetRuntime (SemanticQuery query)

    // The EXISTS-style traversal short-circuits at the first known volatile
    // function. As before, scalar-subquery bodies are not inspected here.
    let private containsVolatileRandom expression =
        RewriteAstTraversal.exists true (function
            | FunctionCall call ->
                let name = FunctionName.value call.Name |> fun value -> value.Trim().ToUpperInvariant()
                not (FunctionName.hasQuotedParts call.Name)
                && (name = "RAND" || name = "RANDOM")
            | _ -> false) expression

    let private rejectVolatileMutationPredicate expression =
        if containsVolatileRandom expression then
            raise (SqlCompilationException(
                "Nondeterministic function in UPDATE/DELETE predicate is not allowed before mutation because the approved row set must be deterministic."))

    let validateDocument targetRuntime document =
        match document.Statement with
        | QueryStatement query -> validateSemanticQuery targetRuntime query
        | InsertStatement insert ->
            match insert.Input with
            | Values rows ->
                rows
                |> NonEmpty.iter (NonEmpty.iter (
                    validateSemanticExpr targetRuntime InsertValueClause false false))
            | QuerySource query -> validateSemanticQuery targetRuntime query
            | DefaultValues -> ()
            insert.Returning
            |> List.iter (fun item ->
                validateSemanticExpr targetRuntime ProjectionClause false false item.Expression)
        | UpdateStatement update ->
            update.Ctes |> List.iter (fun cte -> validateSemanticQuery targetRuntime cte.Query)
            update.AssignmentItems
            |> NonEmpty.iter (fun item ->
                validateSemanticExpr targetRuntime AssignmentClause false false item.Value)
            update.From |> List.iter (validateSemanticTable targetRuntime)
            update.Where
            |> Option.iter (fun predicate ->
                rejectVolatileMutationPredicate predicate
                validateSemanticExpr targetRuntime PredicateClause false false predicate)
            update.Returning
            |> List.iter (fun item ->
                validateSemanticExpr targetRuntime ProjectionClause false false item.Expression)
        | DeleteStatement delete ->
            delete.Ctes |> List.iter (fun cte -> validateSemanticQuery targetRuntime cte.Query)
            delete.Using |> List.iter (validateSemanticTable targetRuntime)
            delete.Where
            |> Option.iter (fun predicate ->
                rejectVolatileMutationPredicate predicate
                validateSemanticExpr targetRuntime PredicateClause false false predicate)
            delete.Returning
            |> List.iter (fun item ->
                validateSemanticExpr targetRuntime ProjectionClause false false item.Expression)
        | MergeStatement merge ->
            merge.Source.SourceValues
            |> NonEmpty.iter (validateSemanticExpr targetRuntime InsertValueClause false false)
            rejectVolatileMutationPredicate merge.MatchPredicate
            validateSemanticExpr targetRuntime PredicateClause false false merge.MatchPredicate
            merge.Matched
            |> Option.iter (function
                | MergeDelete -> ()
                | MergeUpdate assignments ->
                    assignments
                    |> NonEmpty.iter (fun item ->
                        validateSemanticExpr targetRuntime AssignmentClause false false item.Value))
            merge.NotMatched
            |> Option.iter (fun mergeInsert ->
                mergeInsert.InsertValues
                |> NonEmpty.iter (validateSemanticExpr targetRuntime InsertValueClause false false))
