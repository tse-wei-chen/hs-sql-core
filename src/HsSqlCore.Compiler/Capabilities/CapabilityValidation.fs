namespace HsSqlCore.Compiler.Rewrite

open System
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.Typestate

/// Capability-proof traversal over the normalized closed F# AST.
/// This module proves expression/filter/target capabilities only; stage ordering and
/// diagnostic wrapping remain owned by RewriteStages.
module internal RewriteCapabilityValidation =

    let private targetCapabilityMessage =
        RewriteCapabilityProvenance.targetMessage "target capability validation"

    let private iterDistinctOn action (select: Select) =
        match select.DistinctMode with
        | SelectDistinct.DistinctOn expressions -> expressions |> NonEmpty.iter action
        | SelectDistinct.AllRows
        | SelectDistinct.DistinctRows -> ()

    let private proveTargetLiteral targetRuntime (proofs: ExpressionProofs) value =
        let requireProof proof =
            match proof with
            | ProvenCapability -> ()
            | RejectedCapability rejection ->
                raise (SqlCompilationException(targetCapabilityMessage rejection))
        match targetRuntime, value with
        | PostgreSqlRuntime, ScalarValue.ExactNumeric _ -> ()
        | MySqlRuntime, ScalarValue.ExactNumeric number ->
            match ExactNumeric.tryBoundedDecimal 65 30 number with
            | Some _ -> ()
            | None ->
                raise (SqlCompilationException(
                    "SQL capability 'numeric.exact_literal' cannot preserve this value "
                    + "as MySQL DECIMAL: maximum precision 65 and scale 30."))
        | SqlServerRuntime _, ScalarValue.ExactNumeric number ->
            match ExactNumeric.tryBoundedDecimal 38 38 number with
            | Some _ -> ()
            | None ->
                raise (SqlCompilationException(
                    "SQL capability 'numeric.exact_literal' cannot preserve this value "
                    + "as SQL Server DECIMAL: maximum precision 38 and scale 38."))
        | OracleRuntime _, ScalarValue.ExactNumeric number ->
            // Oracle NUMBER is exact up to 38 decimal digits. Never assume
            // that an unconstrained cast can carry more or silently round.
            // Oracle's independent NLS decimal parsing is explicitly fixed
            // at the bound-text renderer.
            match ExactNumeric.tryBoundedDecimal 38 38 number with
            | Some _ -> ()
            | None ->
                raise (SqlCompilationException(
                    "SQL capability 'numeric.exact_literal' cannot preserve this value "
                    + "as Oracle NUMBER: maximum precision 38 and portable scale 38."))
        | FirebirdRuntime, ScalarValue.ExactNumeric number ->
            // Only integer-scale INT128 bindings are proven by the
            // pinned ADO.NET driver. VARCHAR -> NUMERIC(p,s) was observed
            // rounding and overflowing for scale >0 and wide integers.
            // Do not substitute DECFLOAT(34) or implicit CLR Decimal.
            match ExactNumeric.tryBoundedDecimal 38 0 number with
            | None ->
                raise (SqlCompilationException(
                    "SQL capability 'numeric.exact_literal' cannot preserve this value "
                    + "via the Firebird INT128 driver binding: only exact integer scale 0 "
                    + "and maximum precision 38 are proven; fractional values remain fail-closed."))
            | Some(_, precision, _) when precision > 18 ->
                match proofs.FirebirdExtendedDecimal with
                | ProvenCapability -> ()
                | RejectedCapability _ ->
                    raise (SqlCompilationException(
                        "SQL capability 'numeric.decimal_extended' requires an explicit Firebird "
                        + "ServerVersion 4.0+ target profile to prove INT128-backed NUMERIC."))
            | Some _ -> ()

        | _, ScalarValue.ExactNumeric _ ->
            raise (SqlCompilationException(
                "SQL capability 'numeric.exact_literal' requires a proven exact "
                + "text-parameter DECIMAL CAST target; no lossless proof exists for this provider."))
        | FirebirdRuntime, ScalarValue.Text text when text.Length > 8191 ->
            raise (SqlCompilationException(
                "Firebird string literal exceeds the safe UTF8 VARCHAR limit of 8191 characters."))
        | _, ScalarValue.OffsetDateTime _ ->
            requireProof proofs.OffsetTimestamp
        | _, ScalarValue.Time _ ->
            requireProof proofs.StandaloneTime
        | FirebirdRuntime, ScalarValue.Decimal value ->
            let shape = SqlFirebirdDecimalCapabilityRules.Shape(value)
            if shape.Precision > SqlFirebirdDecimalCapabilityRules.LegacyMaximumPrecision then
                match proofs.FirebirdExtendedDecimal with
                | ProvenCapability -> ()
                | RejectedCapability _ ->
                    raise (SqlCompilationException(
                        "SQL capability 'numeric.decimal_extended' requires an explicit Firebird target "
                        + "capability profile with ServerVersion 4.0 or newer for exact decimal precision "
                        + "above 18; this value requires "
                        + SqlFirebirdDecimalCapabilityRules.FirebirdCastType(value)
                        + "."))
        | _ -> ()

    let private proveSqlServerConcat targetRuntime =
        match targetRuntime with
        | SqlServerRuntime(Proven _) -> ()
        | SqlServerRuntime(Unproven message) -> invalidOp message
        | _ -> ()

    let private requireExpressionCapability = function
        | ProvenCapability -> ()
        | RejectedCapability rejection -> invalidOp (targetCapabilityMessage rejection)

    let private requireFilterCapability capabilityMessage = function
        | ProvenCapability -> ()
        | RejectedCapability rejection ->
            raise (SqlCompilationException(capabilityMessage rejection))

    // FILTER aggregate predicates can be deep Boolean/expression trees.
    // Keep the original left-to-right validation order without recursion,
    // including the post-operand Subquery proof for IN (SELECT ...).
    type private FilterPredicateFrame =
        | VisitFilterPredicate of Expr
        | CheckFilterSubquery

    let private proveFilterPredicate capabilityMessage (proofs: FilterPredicateProofs) root =
        let pending = ResizeArray<FilterPredicateFrame>()
        let push value = pending.Add(VisitFilterPredicate value)
        let pushReverse (expressions: Expr list) =
            for expression in List.rev expressions do push expression
        push root
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt last
            match frame with
            | CheckFilterSubquery ->
                requireFilterCapability capabilityMessage proofs.Subquery
            | VisitFilterPredicate expression ->
                match expression with
                | Spanned(_, inner) -> push inner
                | BoundColumn(_, OuterRowSource) ->
                    requireFilterCapability capabilityMessage proofs.OuterReference
                | Column _ | BoundColumn(_, LocalRowSource)
                | BoundColumn(_, ProjectionAlias) | Wildcard _
                | OrderOrdinal _ | Literal _ | Interval _ -> ()
                | DateAdd(_, left, right) | DateDiff(_, left, right)
                | Binary(_, left, right) | Like(left, right, _, _, _)
                | RegexMatch(left, right) | FilteredAggregate(left, right) ->
                    push right
                    push left
                | Unary(_, inner) | Cast(inner, _)
                | Extract(_, inner) | PostgresJsonAccess(inner, _, _)
                | IsNull(inner, _) -> push inner
                | RawRegexCall(arguments, _) -> pushReverse arguments
                | FunctionCall call ->
                    pushReverse (call.AggregateOrderBy |> List.map (fun order -> order.Expression))
                    pushReverse call.Arguments
                | Windowed(value, window) ->
                    requireFilterCapability capabilityMessage proofs.WindowFunction
                    pushReverse (window.OrderBy |> List.map (fun order -> order.Expression))
                    pushReverse window.PartitionBy
                    push value
                | SimpleCase(input, branches, fallback) ->
                    fallback |> Option.iter push
                    NonEmpty.iterReverse (fun (branch: SimpleCaseBranch) ->
                        push branch.Result
                        push branch.Match) branches
                    push input
                | SearchedCase(branches, fallback) ->
                    fallback |> Option.iter push
                    NonEmpty.iterReverse (fun (branch: SearchedCaseBranch) ->
                        push branch.Result
                        push branch.Condition) branches
                | InList(value, items, _) ->
                    NonEmpty.iterReverse push items
                    push value
                | InSubquery(value, _, _) ->
                    pending.Add CheckFilterSubquery
                    push value
                | Between(value, lower, upper, _) ->
                    push upper
                    push lower
                    push value
                | ScalarSubquery _ | Exists _ ->
                    requireFilterCapability capabilityMessage proofs.Subquery

    // A capability traversal never needs to rebuild the tree or propagate
    // query scope. Keep *all* Query/Expr/CTE/Source/JOIN edges on one heap
    // stack instead of re-entering a Query from expression/source callbacks.
    // Pre-order source diagnostics and per-query SET-tail order are stable.
    type private CapabilityGraphFrame =
        | VisitCapabilityExpr of Expr
        | VisitCapabilityQuery of Query
        | VisitCapabilitySource of TableSource
        | VisitCapabilityJoin of Join
        | VisitCapabilityDistinct of SelectDistinct
        | VisitCapabilitySetBranch of SetBranch
        | VisitCapabilityTail of Query

    let private walkCapabilityGraph
        onExpr onQuery onSelect onDistinct onSource onJoin onSet root =
        let pending = ResizeArray<CapabilityGraphFrame>()
        let pushExpr value = pending.Add(VisitCapabilityExpr value)
        let pushExprs (values: Expr list) =
            for value in List.rev values do pushExpr value
        let pushOrders (values: OrderBy list) =
            for order in List.rev values do pushExpr order.Expression
        pending.Add(root)
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let frame = pending.[last]
            pending.RemoveAt last
            match frame with
            | VisitCapabilityExpr expression ->
                onExpr expression
                match expression with
                | Spanned(_, inner) -> pushExpr inner
                | DateAdd(_, left, right) | DateDiff(_, left, right)
                | Binary(_, left, right) | Like(left, right, _, _, _)
                | RegexMatch(left, right) | FilteredAggregate(left, right) ->
                    pushExpr right
                    pushExpr left
                | Unary(_, inner) | Cast(inner, _) | Extract(_, inner)
                | PostgresJsonAccess(inner, _, _) | IsNull(inner, _) ->
                    pushExpr inner
                | RawRegexCall(args, _) -> pushExprs args
                | FunctionCall call ->
                    pushOrders call.AggregateOrderBy
                    pushExprs call.Arguments
                | Windowed(value, window) ->
                    pushOrders window.OrderBy
                    pushExprs window.PartitionBy
                    pushExpr value
                | SimpleCase(input, branches, fallback) ->
                    fallback |> Option.iter pushExpr
                    NonEmpty.iterReverse (fun (branch: SimpleCaseBranch) ->
                        pushExpr branch.Result
                        pushExpr branch.Match) branches
                    pushExpr input
                | SearchedCase(branches, fallback) ->
                    fallback |> Option.iter pushExpr
                    NonEmpty.iterReverse (fun (branch: SearchedCaseBranch) ->
                        pushExpr branch.Result
                        pushExpr branch.Condition) branches
                | InList(value, items, _) ->
                    NonEmpty.iterReverse pushExpr items
                    pushExpr value
                | InSubquery(value, query, _) ->
                    pending.Add(VisitCapabilityQuery query)
                    pushExpr value
                | Between(value, lower, upper, _) ->
                    pushExpr upper
                    pushExpr lower
                    pushExpr value
                | ScalarSubquery query | Exists(query, _) ->
                    pending.Add(VisitCapabilityQuery query)
                | Column _ | BoundColumn _ | Wildcard _ | OrderOrdinal _
                | Literal _ | Interval _ -> ()
            | VisitCapabilityQuery query ->
                // Target-only FETCH and recursive-CTE checks execute before
                // SELECT proof, as before. The Filter pass supplies no-ops.
                onQuery query
                let select = query.Head
                onSelect select
                pending.Add(VisitCapabilityTail query)
                for branch in List.rev query.SetOperations do
                    pending.Add(VisitCapabilitySetBranch branch)
                select.Having |> Option.iter pushExpr
                pushExprs select.GroupBy
                select.Where |> Option.iter pushExpr
                for join in List.rev select.Joins do
                    pending.Add(VisitCapabilityJoin join)
                select.From |> Option.iter (VisitCapabilitySource >> pending.Add)
                for item in List.rev select.Projection do
                    pushExpr item.Expression
                pending.Add(VisitCapabilityDistinct select.DistinctMode)
                for cte in List.rev select.Ctes do
                    pending.Add(VisitCapabilityQuery cte.Query)
            | VisitCapabilityDistinct mode ->
                onDistinct mode
                match mode with
                | SelectDistinct.DistinctOn expressions ->
                    NonEmpty.iterReverse pushExpr expressions
                | SelectDistinct.AllRows | SelectDistinct.DistinctRows -> ()
            | VisitCapabilitySource source ->
                onSource source
                match source with
                | ModifiedTable(input, _) -> pending.Add(VisitCapabilitySource input)
                | OracleRows _ | JsonRecords _ | NamedTable _ | CteTable _ -> ()
                | DerivedTable(query, _) | LateralDerivedTable(query, _) ->
                    pending.Add(VisitCapabilityQuery query)
            | VisitCapabilityJoin join ->
                onJoin join
                join.Predicate |> Option.iter pushExpr
                pending.Add(VisitCapabilitySource join.Source)
            | VisitCapabilitySetBranch branch ->
                onSet branch.Operator
                pending.Add(VisitCapabilityQuery branch.Query)
            | VisitCapabilityTail query ->
                pushOrders query.OrderBy

    let private proveFilterNode capabilityMessage (expressionProofs: ExpressionProofs) allowFilteredCount node =
        match node with
        | Interval _ ->
            requireFilterCapability capabilityMessage expressionProofs.IntervalLiteral
        | Binary((BinaryOperator.DistinctFrom | BinaryOperator.NotDistinctFrom), _, _) ->
            requireFilterCapability capabilityMessage expressionProofs.DistinctFrom
        | Like(_, _, _, _, true) ->
            requireFilterCapability capabilityMessage expressionProofs.ILike
        | FunctionCall call ->
            if FunctionName.hasQuotedParts call.Name then
                requireFilterCapability capabilityMessage expressionProofs.QuotedFunction
            if FunctionName.isQualified call.Name then
                requireFilterCapability capabilityMessage expressionProofs.QualifiedFunction
        | FilteredAggregate(value, predicate) ->
            let countLoweringIsProven =
                allowFilteredCount
                && (match Expr.tryFilteredCountArgument value with
                    | Some _ -> Expr.isBoundedCountFilterPredicate predicate
                    | None -> false)
            if not countLoweringIsProven then
                requireFilterCapability capabilityMessage expressionProofs.AggregateFilter
            // Predicate check precedes the scalar-operand traversal.
            proveFilterPredicate capabilityMessage expressionProofs.FilterPredicate predicate
        | _ -> ()

    let private proveFilterGraph capabilityMessage expressionProofs allowFilteredCount frame =
        walkCapabilityGraph
            (proveFilterNode capabilityMessage expressionProofs allowFilteredCount)
            (fun _ -> ()) (fun _ -> ()) (fun _ -> ())
            (fun _ -> ()) (fun _ -> ()) (fun _ -> ()) frame

    let private proveFilterExpr capabilityMessage expressionProofs allowFilteredCount expression =
        proveFilterGraph capabilityMessage expressionProofs allowFilteredCount (VisitCapabilityExpr expression)

    let private proveFilterSource capabilityMessage expressionProofs allowFilteredCount source =
        proveFilterGraph capabilityMessage expressionProofs allowFilteredCount (VisitCapabilitySource source)

    let private proveFilterQuery capabilityMessage expressionProofs allowFilteredCount query =
        proveFilterGraph capabilityMessage expressionProofs allowFilteredCount (VisitCapabilityQuery query)

    /// This pass only requires capabilities; it does not construct semantic
    /// evidence, normalize expressions or perform policy checks. If every
    /// capability checked by proveFilterNode/Predicate is already proven, the
    /// visitor cannot reject anything and its full-graph walk is redundant.
    /// Rejected proofs still use the exact original first-error walk.
    let private allFilterCapabilitiesProven (proofs: ExpressionProofs) =
        let accepted = function
            | ProvenCapability -> true
            | RejectedCapability _ -> false
        accepted proofs.ILike
        && accepted proofs.DistinctFrom
        && accepted proofs.IntervalLiteral
        && accepted proofs.AggregateFilter
        && accepted proofs.QuotedFunction
        && accepted proofs.QualifiedFunction
        && accepted proofs.FilterPredicate.OuterReference
        && accepted proofs.FilterPredicate.Subquery
        && accepted proofs.FilterPredicate.WindowFunction

    let private proveFilterDocumentWhenRequired capabilityMessage expressionProofs allowFilteredCount document =
        match document.Statement with
        | QueryStatement query ->
            proveFilterQuery capabilityMessage expressionProofs allowFilteredCount query
        | InsertStatement insert ->
            match insert.Input with
            | Values rows -> rows |> NonEmpty.iter (NonEmpty.iter (proveFilterExpr capabilityMessage expressionProofs allowFilteredCount))
            | QuerySource query -> proveFilterQuery capabilityMessage expressionProofs allowFilteredCount query
            | DefaultValues -> ()
            insert.Returning |> List.iter (fun item -> proveFilterExpr capabilityMessage expressionProofs allowFilteredCount item.Expression)
        | UpdateStatement update ->
            update.Ctes |> List.iter (fun cte -> proveFilterQuery capabilityMessage expressionProofs allowFilteredCount cte.Query)
            update.AssignmentItems |> NonEmpty.iter (fun assignment -> proveFilterExpr capabilityMessage expressionProofs allowFilteredCount assignment.Value)
            update.From |> List.iter (proveFilterSource capabilityMessage expressionProofs allowFilteredCount)
            update.Where |> Option.iter (proveFilterExpr capabilityMessage expressionProofs allowFilteredCount)
            update.Returning |> List.iter (fun item -> proveFilterExpr capabilityMessage expressionProofs allowFilteredCount item.Expression)
        | DeleteStatement delete ->
            delete.Ctes |> List.iter (fun cte -> proveFilterQuery capabilityMessage expressionProofs allowFilteredCount cte.Query)
            delete.Using |> List.iter (proveFilterSource capabilityMessage expressionProofs allowFilteredCount)
            delete.Where |> Option.iter (proveFilterExpr capabilityMessage expressionProofs allowFilteredCount)
            delete.Returning |> List.iter (fun item -> proveFilterExpr capabilityMessage expressionProofs allowFilteredCount item.Expression)
        | MergeStatement merge ->
            merge.Source.SourceValues |> NonEmpty.iter (proveFilterExpr capabilityMessage expressionProofs allowFilteredCount)
            proveFilterExpr capabilityMessage expressionProofs allowFilteredCount merge.MatchPredicate
            merge.Matched
            |> Option.iter (function
                | MergeDelete -> ()
                | MergeUpdate assignments ->
                    assignments |> NonEmpty.iter (fun item -> proveFilterExpr capabilityMessage expressionProofs allowFilteredCount item.Value))
            merge.NotMatched
            |> Option.iter (fun mergeInsert ->
                mergeInsert.InsertValues |> NonEmpty.iter (proveFilterExpr capabilityMessage expressionProofs allowFilteredCount))

    let proveFilterDocument capabilityMessage expressionProofs allowFilteredCount document =
        if not (allFilterCapabilitiesProven expressionProofs) then
            proveFilterDocumentWhenRequired capabilityMessage expressionProofs allowFilteredCount document

    // Oracle CASE-based null-safe lowering may evaluate operands more
    // than once. Reject any unproven/volatile construct, but traverse
    // arbitrarily deep *proven* arithmetic/cast operands without CLR recursion.
    let private isRepeatableDistinctOperand root =
        let pending = ResizeArray<Expr>()
        pending.Add(root)
        let mutable repeatable = true
        while repeatable && pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let node = pending.[last]
            pending.RemoveAt last
            match node with
            | Spanned(_, inner) -> pending.Add(inner)
            | Column _ | BoundColumn _ | OrderOrdinal _ | Literal _ -> ()
            | DateAdd(_, left, right) | DateDiff(_, left, right)
            | Binary((BinaryOperator.Add
                     | BinaryOperator.Subtract
                     | BinaryOperator.Multiply
                     | BinaryOperator.Divide
                     | BinaryOperator.Modulo
                     | BinaryOperator.Concat), left, right) ->
                pending.Add(right)
                pending.Add(left)
            | Unary(_, inner) | Cast(inner, _) | Extract(_, inner) ->
                pending.Add(inner)
            | _ -> repeatable <- false
        repeatable

    let private proveTargetNode targetRuntime targetProfile (expressionProofs: ExpressionProofs) node =
        match node with
        | Literal value -> proveTargetLiteral targetRuntime expressionProofs value
        | Interval _ -> requireExpressionCapability expressionProofs.IntervalLiteral
        | DateAdd(unit, _, _) ->
            match SqlDateMathCapabilityRules.TargetValidationError(
                      unit, TargetRuntime.provider targetRuntime, "CORE_DATE_ADD") with
            | null -> ()
            | message -> raise (SqlCompilationException(message))
        | DateDiff(unit, _, _) ->
            match SqlDateMathCapabilityRules.TargetValidationError(
                      unit, TargetRuntime.provider targetRuntime, "CORE_DATE_DIFF") with
            | null -> ()
            | message -> raise (SqlCompilationException(message))
        | Extract(field, _) when (TargetRuntime.provider targetRuntime = SqlAgentToolType.MsSqlServer
                                  || TargetRuntime.provider targetRuntime = SqlAgentToolType.Firebird)
                                 && String.Equals((ExtractField.value field).Trim(), "ISOYEAR", StringComparison.OrdinalIgnoreCase) ->
            match SqlDatePartCapabilityRules.IsoYearTargetValidationError(TargetRuntime.provider targetRuntime, targetProfile) with
            | null -> ()
            | message -> raise (SqlCompilationException(message))
        | Binary(BinaryOperator.Concat, _, _) -> proveSqlServerConcat targetRuntime
        | Binary((BinaryOperator.DistinctFrom | BinaryOperator.NotDistinctFrom), left, right) ->
            requireExpressionCapability expressionProofs.DistinctFrom
            if TargetRuntime.provider targetRuntime = SqlAgentToolType.Oracle
               && (not (isRepeatableDistinctOperand left)
                   || not (isRepeatableDistinctOperand right)) then
                raise (SqlCompilationException(
                    "Oracle null-safe distinct lowering requires repeatable scalar operands because the proven CASE lowering may reference each operand more than once; volatile functions, windows, and subqueries remain fail-closed."))
        | Like(_, _, _, _, true) ->
            requireExpressionCapability expressionProofs.ILike
        | RawRegexCall _ ->
            invalidOp "Raw REGEXP_LIKE reached target validation before canonicalization."
        | RegexMatch _ -> requireExpressionCapability expressionProofs.RegexMatch
        | FunctionCall call ->
            let provider = TargetRuntime.provider targetRuntime
            if FunctionName.requiresNativeIdentifierSemantics call.Name then
                // Opaque identifiers bypass canonicalization. Check quoted
                // built-ins and built-in schemas without claiming app UDFs.
                let parts = FunctionName.parts call.Name
                let builtin =
                    match parts with
                    | [_] -> true
                    | [schema; _] ->
                        match provider, schema.Value.ToUpperInvariant() with
                        | SqlAgentToolType.Oracle, "SYS"
                        | SqlAgentToolType.Postgres, "PG_CATALOG" -> true
                        | _ -> false
                    | _ -> false
                let leaf = (List.last parts).Value
                if builtin && InventoryCalls.blocked provider leaf then
                    raise (SqlCompilationException("Unavailable native inventory function " + leaf))
            else
                let name = (FunctionName.value call.Name).ToUpperInvariant()
                let error : string | null =
                    if InventoryCalls.byCanonical.ContainsKey name then
                        let owner, original, counts = InventoryCalls.byCanonical[name]
                        if owner <> provider || not (List.contains call.Arguments.Length counts) then
                            "Invalid provider or argument count for " + original
                        else
                            match InventoryCalls.targetError provider original targetProfile with
                            | null when provider = SqlAgentToolType.Oracle && InventoryCalls.oracle2326 targetProfile
                                        && (original = "VECTOR_RANDOM" || original = "VECTOR_RANDOM_PER_ROW"
                                            || original = "SYS_CONNECT_BY_PATH") ->
                                match original, List.map Expr.unspan call.Arguments with
                                | "SYS_CONNECT_BY_PATH", [_; Literal(ScalarValue.Text separator)] when separator.Length > 0 -> null
                                | "SYS_CONNECT_BY_PATH", _ -> original + " requires a nonempty literal separator."
                                | _, [Literal(ScalarValue.Integer n)] when n >= 1L && n <= 65535L -> null
                                | _ -> original + " requires a literal dimension between 1 and 65535."
                            | null when provider = SqlAgentToolType.Oracle && InventoryCalls.oracle2326 targetProfile
                                        && (original = "JSON_TEXTCONTAINS2" || original = "SYS_OPTXICMP") ->
                                // The historical all-column calls are diagnostics only.
                                match original, List.map Expr.unspan call.Arguments with
                                | "SYS_OPTXICMP", [_; _; Literal(ScalarValue.Integer 2L)] -> null
                                | "SYS_OPTXICMP", _ -> original + " requires literal node comparison mode 2."
                                | _, [_; Literal(ScalarValue.Text _); _] -> null
                                | _, [_; Literal(ScalarValue.Text _); _; Literal(ScalarValue.Integer n)] when n = 1L || n = 2L -> null
                                | _ -> original + " requires a literal path and an optional literal label 1 or 2."
                            | null when provider = SqlAgentToolType.Oracle && InventoryCalls.usesDeepSec targetProfile
                                        && not (InventoryCalls.accessCounts original).IsEmpty ->
                                // Table aliases and column references cannot be replaced by data expressions.
                                let reference = function
                                    | Column _ | BoundColumn _ -> true
                                    | _ -> false
                                match original, List.map Expr.unspan call.Arguments with
                                | "ORA_END_USER_CONTEXT", [Literal(ScalarValue.Text "USERNAME")] -> null
                                | "SYS_GET_ACLIDS", [obj]
                                | "SYS_GET_ACLIDS", [obj; Literal(ScalarValue.Text "SELECT")] when reference obj -> null
                                | "SYS_GET_COL_ACLIDS", [obj; col] when reference obj && reference col -> null
                                | "SYS_GET_COL_ACLIDS", _ -> original + " requires a table alias and a column reference."
                                | "ORA_IS_COLUMN_AUTHORIZED", [col]
                                | "ORA_IS_COLUMN_AUTHORIZED", [col; Literal(ScalarValue.Text "SELECT")] when reference col -> null
                                | "ORA_CHECK_DATA_PRIVILEGE", [obj; Literal(ScalarValue.Text "SELECT")] when reference obj -> null
                                | "ORA_CHECK_DATA_PRIVILEGE", [obj; Literal(ScalarValue.Text "SELECT"); col]
                                    when reference obj && reference col -> null
                                | _ -> original + " requires direct references and the SELECT privilege."
                            | null when not (InventoryCalls.keyVectorCounts original).IsEmpty && InventoryCalls.oracle2326 targetProfile ->
                                match call.Arguments with
                                | id::_ ->
                                    match Expr.unspan id with
                                    | Literal(ScalarValue.Integer 1L) -> null
                                    | _ -> original + " requires a grouped key vector expression with literal ID 1."
                                | _ -> original + " requires a key vector ID."
                            | null when not (List.contains call.Arguments.Length (InventoryCalls.targetCounts owner original counts targetProfile)) ->
                                if not (InventoryCalls.jsonArrayCounts original).IsEmpty then
                                    original + " has no signature for this argument count under the selected Oracle profile."
                                else original + " has no verified Oracle 23.26 signature for this argument count."
                            | null -> null
                            | reason -> "SQL capability 'function." + original.ToLowerInvariant() + "' " + reason
                    elif NativeFunctionRules.contracts.ContainsKey name then NativeFunctionRules.targetError name provider targetProfile
                    elif provider = SqlAgentToolType.Sqlite && List.contains name SqlMathCapabilityRules.unary then
                        SqlMathCapabilityRules.targetError name provider targetProfile
                    else null
                match error with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            if FunctionName.hasQuotedParts call.Name then
                requireExpressionCapability expressionProofs.QuotedFunction
            if FunctionName.isQualified call.Name then
                requireExpressionCapability expressionProofs.QualifiedFunction
        | Cast(_, targetType) ->
            // Validate invariant decimal bounds before optional/versioned
            // Firebird feature proofs, so a 39-digit shape reports the
            // actual 38-digit type limit even when the profile is absent.
            RewriteCastTypes.validateTarget (TargetRuntime.provider targetRuntime) targetType
            match targetRuntime, CastType.semantic targetType with
            | FirebirdRuntime, Some(SqlDecimal(Some precision, _)) when precision > 18 ->
                // Firebird 3 and older lack extended exact-numeric types.
                // Do not confuse syntactically modeled DECIMAL(20,4) with
                // a target capability proven by an explicit 4.0+ profile.
                match expressionProofs.FirebirdExtendedDecimal with
                | ProvenCapability -> ()
                | RejectedCapability _ ->
                    raise (SqlCompilationException(
                        "SQL capability 'numeric.decimal_extended' requires a Firebird target "
                        + "ServerVersion 4.0+ profile for DECIMAL precision above 18."))
            | FirebirdRuntime, Some(SqlTime(_, true))
            | FirebirdRuntime, Some(SqlTimestamp(_, true)) ->
                requireExpressionCapability expressionProofs.FirebirdTimeZoneType
            | _, Some _ -> ()
            | _, None ->
                invalidOp "Compatibility raw CAST type reached target capability validation before semantic normalization."
        | _ -> ()

    // Vector syntax is local to a projection and its matching GROUP BY.
    // Only the historical, column-only probes use the old scalar notation.
    let private keyVectorCall expression =
        match Expr.unspan expression with
        | FunctionCall call ->
            match FunctionName.value call.Name with
            | "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_CREATE"
            | "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_USE"
            | "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_PAYLOAD"
            | "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_SUCCEEDED" ->
                match call.Arguments with
                | id::_ ->
                    match Expr.unspan id with
                    | Literal(ScalarValue.Integer 1L) -> Some call
                    | _ -> None
                | _ -> None
            | _ -> None
        | _ -> None

    let private proveTargetGraph targetRuntime targetProfile expressionProofs root =
        let provider = TargetRuntime.provider targetRuntime
        let mutable projectedSlots = 0
        let mutable vectorCalls = 0
        let mutable creates = false
        let mutable uses = false
        let mutable loads = false
        let mutable payload = false
        let mutable status = false
        let checkVectorProjection (select: Select) =
            for item in select.Projection do
                match keyVectorCall item.Expression with
                | None -> ()
                | Some call ->
                    let operation = FunctionName.value call.Name
                    if operation = "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_SUCCEEDED" then
                        status <- true
                        projectedSlots <- projectedSlots + 1
                    else
                        if not (List.exists (Expr.equivalent item.Expression) select.GroupBy) then
                            raise (SqlCompilationException("Oracle key vector projection requires the same GROUP BY expression."))
                        projectedSlots <- projectedSlots + 2
                        match operation with
                        | "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_CREATE" ->
                            creates <- true
                            loads <- loads || call.Arguments.Length = 4
                        | "CORE_INVENTORY_ORACLE_SYS_OP_KEY_VECTOR_USE" -> uses <- true
                        | _ -> payload <- true
        let onQuery (node: Query) =
            if node.FetchPercent.IsSome then
                match SqlFetchPercentCapabilityRules.TargetValidationError(provider, null) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            if node.FetchWithTies then
                match SqlFetchWithTiesCapabilityRules.TargetValidationError(provider, null) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
        let oracleClause name =
            if provider <> SqlAgentToolType.Oracle || not (InventoryCalls.oracle2326 targetProfile) then
                raise (SqlCompilationException("This clause requires an Oracle 23.26 profile."))
            match InventoryCalls.targetError provider name targetProfile with
            | null -> ()
            | message -> raise (SqlCompilationException(message))
        let onSelect (select: Select) =
            if provider = SqlAgentToolType.Oracle then checkVectorProjection select
            if select.Ctes |> List.exists (fun cte -> cte.RecursiveScope) then
                if not (SqlRecursiveCteCapabilityRules.SupportsWithRecursiveSyntax(provider)) then
                    raise (SqlCompilationException(
                        "SQL capability 'select.recursive_cte' is not supported by target provider "
                        + string provider + "; this provider does not use the modeled WITH RECURSIVE syntax contract."))
        let onDistinct mode =
            match mode with
            | SelectDistinct.DistinctOn _ ->
                match SqlDistinctOnCapabilityRules.TargetValidationError(provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SelectDistinct.AllRows | SelectDistinct.DistinctRows -> ()
        let onSource source =
            match source with
            | OracleRows(rows, _) ->
                oracleClause rows.FunctionName
                match rows with
                | MiningRows _ when not (InventoryCalls.usesModel targetProfile) ->
                    raise (SqlCompilationException("A mining row source requires a configured model."))
                | _ -> ()
            | JsonRecords source ->
                if provider <> SqlAgentToolType.Postgres then
                    raise (SqlCompilationException("JSON record sources require PostgreSQL."))
                match InventoryCalls.targetError provider source.FunctionName targetProfile with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | LateralDerivedTable _ ->
                match SqlLateralDerivedTableCapabilityRules.SyntaxEmissionValidationError(provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | ModifiedTable(_, modifier) ->
                if modifier.Provider <> provider then
                    raise (SqlCompilationException("Table sampling, PIVOT and UNPIVOT cannot be translated across providers."))
                let error =
                    match modifier.Clause with
                    | MatchRecognize pattern ->
                        if InventoryCalls.oracle2326 targetProfile then
                            InventoryCalls.targetError provider pattern.Measure.FunctionName targetProfile
                        else "Row pattern measures require the Oracle 23.26 profile."
                    | AnalyticView(measure, _) -> InventoryCalls.analyticError provider measure.FunctionName targetProfile
                    | OracleQueryTail clause ->
                        oracleClause clause.FunctionName
                        null
                    | FactRows -> InventoryCalls.analyticError provider "AV_AGGREGATE" targetProfile
                    | TableSample _ -> SqlTableClauseRules.sampleError provider targetProfile
                    | Pivot _ | Unpivot _ -> SqlTableClauseRules.rotationError provider targetProfile
                match error with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | NamedTable _ | CteTable _ | DerivedTable _ -> ()
        let onJoin join =
            match join with
            | NaturalJoin _ ->
                match SqlNaturalJoinCapabilityRules.TargetValidationError(provider, targetProfile) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | UsingJoin _ ->
                match SqlUsingJoinCapabilityRules.TargetValidationError(provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | ApplyJoin _ ->
                match SqlApplyJoinCapabilityRules.TargetSyntaxValidationError(provider) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | CrossJoin _ | OnJoin _ -> ()
        let onSet operator =
            match operator with
            | SetOperator.IntersectAll ->
                match SqlSetAllCapabilityRules.TargetValidationError("INTERSECT", provider, targetProfile) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SetOperator.ExceptAll ->
                match SqlSetAllCapabilityRules.TargetValidationError("EXCEPT", provider, targetProfile) with
                | null -> ()
                | message -> raise (SqlCompilationException(message))
            | SetOperator.Union | SetOperator.UnionAll
            | SetOperator.Intersect | SetOperator.Except -> ()
        let onExpr expression =
            proveTargetNode targetRuntime targetProfile expressionProofs expression
            match expression with
            | FunctionCall _ when provider = SqlAgentToolType.Oracle && Option.isSome (keyVectorCall expression) ->
                vectorCalls <- vectorCalls + 1
            | _ -> ()
        walkCapabilityGraph onExpr onQuery onSelect onDistinct onSource onJoin onSet root
        if vectorCalls <> projectedSlots || (uses && not creates) || (status && not (uses && creates))
           || (payload && not (loads && uses)) then
            raise (SqlCompilationException("Oracle key vector operators require matching grouped producers and consumers."))

    let private proveTargetExpr targetRuntime targetProfile expressionProofs expression =
        proveTargetGraph targetRuntime targetProfile expressionProofs (VisitCapabilityExpr expression)

    let private proveTargetSource targetRuntime targetProfile expressionProofs source =
        proveTargetGraph targetRuntime targetProfile expressionProofs (VisitCapabilitySource source)

    let private proveTargetQuery targetRuntime targetProfile expressionProofs query =
        proveTargetGraph targetRuntime targetProfile expressionProofs (VisitCapabilityQuery query)

    let proveTargetDocument targetRuntime targetProfile expressionProofs document =
        match document.Statement with
        | QueryStatement query -> proveTargetQuery targetRuntime targetProfile expressionProofs query
        | InsertStatement insert ->
            match insert.Input with
            | Values rows -> rows |> NonEmpty.iter (NonEmpty.iter (proveTargetExpr targetRuntime targetProfile expressionProofs))
            | QuerySource query -> proveTargetQuery targetRuntime targetProfile expressionProofs query
            | DefaultValues -> ()
            insert.Returning |> List.iter (fun item -> proveTargetExpr targetRuntime targetProfile expressionProofs item.Expression)
        | UpdateStatement update ->
            update.Ctes |> List.iter (fun cte -> proveTargetQuery targetRuntime targetProfile expressionProofs cte.Query)
            update.AssignmentItems |> NonEmpty.iter (fun assignment -> proveTargetExpr targetRuntime targetProfile expressionProofs assignment.Value)
            update.From |> List.iter (proveTargetSource targetRuntime targetProfile expressionProofs)
            update.Where |> Option.iter (proveTargetExpr targetRuntime targetProfile expressionProofs)
            update.Returning |> List.iter (fun item -> proveTargetExpr targetRuntime targetProfile expressionProofs item.Expression)
        | DeleteStatement delete ->
            delete.Ctes |> List.iter (fun cte -> proveTargetQuery targetRuntime targetProfile expressionProofs cte.Query)
            delete.Using |> List.iter (proveTargetSource targetRuntime targetProfile expressionProofs)
            delete.Where |> Option.iter (proveTargetExpr targetRuntime targetProfile expressionProofs)
            delete.Returning |> List.iter (fun item -> proveTargetExpr targetRuntime targetProfile expressionProofs item.Expression)
        | MergeStatement merge ->
            merge.Source.SourceValues |> NonEmpty.iter (proveTargetExpr targetRuntime targetProfile expressionProofs)
            proveTargetExpr targetRuntime targetProfile expressionProofs merge.MatchPredicate
            merge.Matched
            |> Option.iter (function
                | MergeDelete -> ()
                | MergeUpdate assignments ->
                    assignments |> NonEmpty.iter (fun item -> proveTargetExpr targetRuntime targetProfile expressionProofs item.Value))
            merge.NotMatched
            |> Option.iter (fun mergeInsert ->
                mergeInsert.InsertValues |> NonEmpty.iter (proveTargetExpr targetRuntime targetProfile expressionProofs))
        document


