
namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open System.Collections.Immutable
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlParsing
open HsSqlCore.Compiler.Rewrite.CoreModel
open HsSqlCore.Compiler.Rewrite.Typestate

/// Projection from the closed F# parser DU to the temporary CLR compatibility AST.
/// Compiler stages never consume this projection for parser-native SQL; it exists only for
/// approval/audit callers that still inspect statement shape.
module internal ClrAstProjection =

    let private unknown = HsSqlCore.Compiler.Core.Ast.SourceSpan.Unknown

    let private spanOf (span: Span) : HsSqlCore.Compiler.Core.Ast.SourceSpan =
        { Start = span.Start
          End = if span.Start < 0 then -1 else span.Start + max 0 span.Length }

    let private partOf (part: IdentifierPart) =
        HsSqlCore.Compiler.Core.Ast.IdentifierPart(
            part.Value,
            part.WasQuoted,
            spanOf part.Span,
            part.PreserveSpelling)

    let private identifierOf identifier =
        HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
            identifier
            |> Identifier.parts
            |> List.map partOf
            |> ImmutableArray.CreateRange,
            unknown)

    let private identifierFromText (value: string) =
        value.Split('.', StringSplitOptions.RemoveEmptyEntries)
        |> Seq.map (fun part -> HsSqlCore.Compiler.Core.Ast.IdentifierPart(part, false, unknown))
        |> ImmutableArray.CreateRange
        |> fun parts -> HsSqlCore.Compiler.Core.Ast.SqlIdentifier(parts, unknown)

    let private functionIdentifierOf functionName =
        HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
            functionName
            |> FunctionName.parts
            |> List.map partOf
            |> ImmutableArray.CreateRange,
            unknown)

    let private scalarValue = function
        | ScalarValue.Null -> null
        | ScalarValue.Boolean value -> box value
        | ScalarValue.Integer value when value >= int64 Int32.MinValue && value <= int64 Int32.MaxValue -> box (int value)
        | ScalarValue.Integer value -> box (decimal value)
        | ScalarValue.Decimal value -> box value
        | ScalarValue.ExactNumeric _ ->
            raise (SqlCompilationException(
                "Exact NUMERIC cannot be projected into the legacy CLR decimal AST without a lossless type."))
        | ScalarValue.Floating value -> box value
        | ScalarValue.Text value -> box value
        | ScalarValue.Date value -> box (SqlDateValue(value))
        | ScalarValue.Time value -> box (SqlTimeValue(value))
        | ScalarValue.LocalDateTime value -> box (SqlLocalDateTimeValue(value))
        | ScalarValue.OffsetDateTime value -> box (SqlOffsetDateTimeValue(value))
        | ScalarValue.Duration value -> box value
        | ScalarValue.Bytes value -> box value

    let private binaryOperator = function
        | BinaryOperator.Add -> "+"
        | BinaryOperator.Subtract -> "-"
        | BinaryOperator.Multiply -> "*"
        | BinaryOperator.Divide -> "/"
        | BinaryOperator.Modulo -> "%"
        | BinaryOperator.Concat -> "||"
        | BinaryOperator.Equal -> "="
        | BinaryOperator.NotEqual -> "<>"
        | BinaryOperator.GreaterThan -> ">"
        | BinaryOperator.LessThan -> "<"
        | BinaryOperator.GreaterThanOrEqual -> ">="
        | BinaryOperator.LessThanOrEqual -> "<="
        | BinaryOperator.DistinctFrom -> "IS DISTINCT FROM"
        | BinaryOperator.NotDistinctFrom -> "IS NOT DISTINCT FROM"
        | BinaryOperator.And -> "AND"
        | BinaryOperator.Or -> "OR"

    let private nullOrdering = function
        | NullOrdering.Default -> HsSqlCore.Compiler.Core.Ast.NullOrderingKind.Default
        | NullOrdering.NullsFirst -> HsSqlCore.Compiler.Core.Ast.NullOrderingKind.First
        | NullOrdering.NullsLast -> HsSqlCore.Compiler.Core.Ast.NullOrderingKind.Last

    let private aggregateOrderSyntax = function
        | AggregateOrderSyntax.NoAggregateOrder -> HsSqlCore.Compiler.Core.Ast.AggregateOrderSyntaxKind.None
        | AggregateOrderSyntax.InlineAggregateOrder -> HsSqlCore.Compiler.Core.Ast.AggregateOrderSyntaxKind.Inline
        | AggregateOrderSyntax.WithinGroupAggregateOrder -> HsSqlCore.Compiler.Core.Ast.AggregateOrderSyntaxKind.WithinGroup

    let private frameBound = function
        | WindowFrameBound.UnboundedPreceding ->
            HsSqlCore.Compiler.Core.Ast.WindowFrameBoundCore(
                HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.UnboundedPreceding,
                Nullable(),
                unknown)
        | WindowFrameBound.Preceding offset ->
            HsSqlCore.Compiler.Core.Ast.WindowFrameBoundCore(
                HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.Preceding,
                Nullable(FrameOffset.value offset),
                unknown)
        | WindowFrameBound.CurrentRow ->
            HsSqlCore.Compiler.Core.Ast.WindowFrameBoundCore(
                HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.CurrentRow,
                Nullable(),
                unknown)
        | WindowFrameBound.Following offset ->
            HsSqlCore.Compiler.Core.Ast.WindowFrameBoundCore(
                HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.Following,
                Nullable(FrameOffset.value offset),
                unknown)
        | WindowFrameBound.UnboundedFollowing ->
            HsSqlCore.Compiler.Core.Ast.WindowFrameBoundCore(
                HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.UnboundedFollowing,
                Nullable(),
                unknown)

    /// Per-projection identity maps; no ambient/global cache or recursive
    /// CLR traversal is needed to build the public compatibility AST.
    let private createProjection () =
        let expressions = Dictionary<Expr, HsSqlCore.Compiler.Core.Ast.SqlExpr>(HashIdentity.Reference)
        let queries = Dictionary<Query, HsSqlCore.Compiler.Core.Ast.SqlStatement>(HashIdentity.Reference)
        let rec exprOf expression : HsSqlCore.Compiler.Core.Ast.SqlExpr =
            match expressions.TryGetValue expression with
            | true, value -> value
            | _ ->
                prepare (RewriteAstTraversal.ExprNode expression)
                expressions.[expression]

        and exprOfCore expression : HsSqlCore.Compiler.Core.Ast.SqlExpr =
            let expressionSpan = expression |> Expr.span |> spanOf
            match Expr.unspan expression with
            | Expr.Column identifier
            | Expr.BoundColumn(identifier, _) ->
                HsSqlCore.Compiler.Core.Ast.ColumnExpr(identifierOf identifier, expressionSpan)

            | Expr.Wildcard qualifier ->
                let parts =
                    match qualifier with
                    | None -> []
                    | Some value -> value |> Identifier.parts |> List.map partOf
                let parts =
                    parts @ [ HsSqlCore.Compiler.Core.Ast.IdentifierPart("*", false, expressionSpan) ]
                    |> ImmutableArray.CreateRange
                HsSqlCore.Compiler.Core.Ast.ColumnExpr(
                    HsSqlCore.Compiler.Core.Ast.SqlIdentifier(parts, expressionSpan),
                    expressionSpan)

            | Expr.OrderOrdinal ordinal ->
                HsSqlCore.Compiler.Core.Ast.LiteralExpr(
                    HsSqlCore.Compiler.Core.Ast.OrderByOrdinalValue(PositiveRowCount.value ordinal),
                    expressionSpan)

            | Expr.Literal value ->
                HsSqlCore.Compiler.Core.Ast.LiteralExpr(scalarValue value, expressionSpan)

            | Expr.Interval literal ->
                HsSqlCore.Compiler.Core.Ast.IntervalExpr(IntervalLiteral.value literal, expressionSpan)

            | Expr.DateAdd(unit, amount, value) ->
                HsSqlCore.Compiler.Core.Ast.FunctionCallExpr(
                    identifierFromText "CORE_DATE_ADD",
                    [ HsSqlCore.Compiler.Core.Ast.LiteralExpr(
                          SqlDateMathUnit.Keyword unit,
                          expressionSpan) :> HsSqlCore.Compiler.Core.Ast.SqlExpr
                      exprOf amount
                      exprOf value ]
                    |> ImmutableArray.CreateRange,
                    false,
                    expressionSpan)

            | Expr.DateDiff(unit, startValue, finishValue) ->
                HsSqlCore.Compiler.Core.Ast.FunctionCallExpr(
                    identifierFromText "CORE_DATE_DIFF",
                    [ HsSqlCore.Compiler.Core.Ast.LiteralExpr(
                          SqlDateMathUnit.Keyword unit,
                          expressionSpan) :> HsSqlCore.Compiler.Core.Ast.SqlExpr
                      exprOf startValue
                      exprOf finishValue ]
                    |> ImmutableArray.CreateRange,
                    false,
                    expressionSpan)

            | Expr.Unary(operator, operand) ->
                let text =
                    match operator with
                    | UnaryOperator.Not -> "NOT"
                    | UnaryOperator.Negate -> "-"
                    | UnaryOperator.Positive -> "+"
                HsSqlCore.Compiler.Core.Ast.UnaryExpr(text, exprOf operand, expressionSpan)

            | Expr.Binary(operator, left, right) ->
                HsSqlCore.Compiler.Core.Ast.BinaryExpr(
                    exprOf left,
                    binaryOperator operator,
                    exprOf right,
                    expressionSpan)

            | Expr.Like(value, pattern, escape, negated, insensitive) ->
                let op = if insensitive then "ILIKE" else "LIKE"
                let escapeText =
                    escape
                    |> Option.map (LikeEscape.value >> string)
                    |> Option.defaultValue (Unchecked.defaultof<_>)
                let like =
                    HsSqlCore.Compiler.Core.Ast.BinaryExpr(
                        exprOf value,
                        op,
                        exprOf pattern,
                        expressionSpan,
                        escapeText) :> HsSqlCore.Compiler.Core.Ast.SqlExpr
                if negated then
                    HsSqlCore.Compiler.Core.Ast.UnaryExpr("NOT", like, expressionSpan)
                    :> HsSqlCore.Compiler.Core.Ast.SqlExpr
                else
                    like

            | Expr.RawRegexCall(arguments, distinct) ->
                HsSqlCore.Compiler.Core.Ast.FunctionCallExpr(
                    identifierFromText "REGEXP_LIKE",
                    arguments |> List.map exprOf |> ImmutableArray.CreateRange,
                    distinct,
                    expressionSpan)

            | Expr.RegexMatch(value, pattern) ->
                HsSqlCore.Compiler.Core.Ast.RegexExpr(
                    exprOf value,
                    exprOf pattern,
                    expressionSpan)

            | Expr.PostgresJsonAccess(value, selector, resultKind) ->
                let selectorKind, propertyKey, arrayIndex =
                    match selector with
                    | PostgresJsonProperty key ->
                        HsSqlCore.Compiler.Core.Ast.PostgresJsonSelectorKind.Property,
                        (key : string | null),
                        Nullable<int>()
                    | PostgresJsonArrayIndex index ->
                        HsSqlCore.Compiler.Core.Ast.PostgresJsonSelectorKind.ArrayIndex,
                        (null : string | null),
                        Nullable<int>(index)
                let result =
                    match resultKind with
                    | JsonResult -> HsSqlCore.Compiler.Core.Ast.JsonExtractionResultKind.Json
                    | TextResult -> HsSqlCore.Compiler.Core.Ast.JsonExtractionResultKind.Text
                HsSqlCore.Compiler.Core.Ast.PostgresJsonAccessExpr(
                    exprOf value,
                    selectorKind,
                    propertyKey,
                    arrayIndex,
                    result,
                    expressionSpan)

            | Expr.FunctionCall call ->
                let result =
                    HsSqlCore.Compiler.Core.Ast.FunctionCallExpr(
                        functionIdentifierOf call.Name,
                        call.Arguments |> List.map exprOf |> ImmutableArray.CreateRange,
                        call.IsDistinct,
                        expressionSpan)
                result.AggregateOrderBy <- call.AggregateOrderBy |> List.map orderByOf |> ImmutableArray.CreateRange
                result.AggregateOrderSyntax <- aggregateOrderSyntax call.AggregateOrderSyntax
                result.AggregateSeparatorClause <- call.AggregateSeparator |> Option.defaultValue (Unchecked.defaultof<_>)
                result

            | Expr.FilteredAggregate(value, predicate) ->
                HsSqlCore.Compiler.Core.Ast.FilterExpr(exprOf value, exprOf predicate, expressionSpan)

            | Expr.Windowed(value, window) ->
                HsSqlCore.Compiler.Core.Ast.WindowedExpr(exprOf value, windowOf window, expressionSpan)

            | Expr.Cast(value, typeName) ->
                HsSqlCore.Compiler.Core.Ast.CastExpr(exprOf value, CastType.value typeName, expressionSpan)

            | Expr.Extract(field, value) ->
                HsSqlCore.Compiler.Core.Ast.ExtractExpr(ExtractField.value field, exprOf value, expressionSpan)

            | Expr.SimpleCase(input, branches, fallback) ->
                let inputExpr = exprOf input
                let mapped =
                    branches
                    |> NonEmpty.toList
                    |> List.map (fun branch ->
                        let condition =
                            HsSqlCore.Compiler.Core.Ast.BinaryExpr(
                                inputExpr,
                                "=",
                                exprOf branch.Match,
                                expressionSpan)
                        HsSqlCore.Compiler.Core.Ast.CaseBranch(condition, exprOf branch.Result))
                    |> ImmutableArray.CreateRange
                HsSqlCore.Compiler.Core.Ast.SimpleCaseExpr(
                    mapped,
                    fallback |> Option.map exprOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    expressionSpan)

            | Expr.SearchedCase(branches, fallback) ->
                HsSqlCore.Compiler.Core.Ast.CaseExpr(
                    branches
                    |> NonEmpty.toList
                    |> List.map (fun branch ->
                        HsSqlCore.Compiler.Core.Ast.CaseBranch(
                            exprOf branch.Condition,
                            exprOf branch.Result))
                    |> ImmutableArray.CreateRange,
                    fallback |> Option.map exprOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    expressionSpan)

            | Expr.InList(value, items, negated) ->
                HsSqlCore.Compiler.Core.Ast.InExpr(
                    exprOf value,
                    items |> NonEmpty.toList |> List.map exprOf |> ImmutableArray.CreateRange,
                    negated,
                    expressionSpan)

            | Expr.InSubquery(value, query, negated) ->
                HsSqlCore.Compiler.Core.Ast.BinaryExpr(
                    exprOf value,
                    (if negated then "NOT IN" else "IN"),
                    HsSqlCore.Compiler.Core.Ast.SubqueryExpr(queryOf query, expressionSpan),
                    expressionSpan)

            | Expr.Between(value, lower, upper, negated) ->
                HsSqlCore.Compiler.Core.Ast.BetweenExpr(
                    exprOf value,
                    exprOf lower,
                    exprOf upper,
                    negated,
                    expressionSpan)

            | Expr.IsNull(value, negated) ->
                HsSqlCore.Compiler.Core.Ast.IsNullExpr(exprOf value, negated, expressionSpan)

            | Expr.ScalarSubquery query ->
                HsSqlCore.Compiler.Core.Ast.SubqueryExpr(queryOf query, expressionSpan)

            | Expr.Exists(query, negated) ->
                HsSqlCore.Compiler.Core.Ast.ExistsExpr(queryOf query, negated, expressionSpan)

            | Expr.Spanned _ ->
                invalidOp "Expr.unspan returned a spanned expression."

        and orderByOf (order: OrderBy) =
            HsSqlCore.Compiler.Core.Ast.OrderByItem(
                exprOf order.Expression,
                order.Descending,
                nullOrdering order.NullOrdering,
                unknown)

        and windowOf (window: WindowSpec) =
            let frame =
                window.Frame
                |> Option.map (fun value ->
                    let unit =
                        match value.Unit with
                        | WindowFrameUnit.Rows -> HsSqlCore.Compiler.Core.Ast.WindowFrameUnitKind.Rows
                        | WindowFrameUnit.Range -> HsSqlCore.Compiler.Core.Ast.WindowFrameUnitKind.Range
                        | WindowFrameUnit.Groups -> HsSqlCore.Compiler.Core.Ast.WindowFrameUnitKind.Groups
                    let exclusion =
                        match value.Exclusion with
                        | None -> HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.Unspecified
                        | Some WindowFrameExclusion.ExcludeCurrentRow -> HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.CurrentRow
                        | Some WindowFrameExclusion.ExcludeGroup -> HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.Group
                        | Some WindowFrameExclusion.ExcludeTies -> HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.Ties
                        | Some WindowFrameExclusion.ExcludeNoOthers -> HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.NoOthers
                    let start = frameBound value.Start
                    let finish = value.End |> Option.map frameBound |> Option.defaultValue (Unchecked.defaultof<_>)
                    HsSqlCore.Compiler.Core.Ast.WindowFrame(unit, start, finish, exclusion, unknown))
                |> Option.defaultValue (Unchecked.defaultof<_>)
            let result =
                HsSqlCore.Compiler.Core.Ast.WindowSpec(
                    window.PartitionBy |> List.map exprOf |> ImmutableArray.CreateRange,
                    window.OrderBy |> List.map orderByOf |> ImmutableArray.CreateRange,
                    frame,
                    unknown)
            result.NullTreatment <-
                match window.NullTreatment with
                | WindowNullTreatment.DefaultNullTreatment -> HsSqlCore.Compiler.Core.Ast.WindowNullTreatmentKind.Unspecified
                | WindowNullTreatment.IgnoreNulls -> HsSqlCore.Compiler.Core.Ast.WindowNullTreatmentKind.IgnoreNulls
                | WindowNullTreatment.RespectNulls -> HsSqlCore.Compiler.Core.Ast.WindowNullTreatmentKind.RespectNulls
            result

        and tableSourceOf source : HsSqlCore.Compiler.Core.Ast.TableSource =
            match source with
            | TableSource.NamedTable(identifier, alias)
            | TableSource.CteTable(identifier, alias) ->
                HsSqlCore.Compiler.Core.Ast.NamedTableSource(
                    identifierOf identifier,
                    alias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    unknown)
            | TableSource.DerivedTable(query, alias) ->
                HsSqlCore.Compiler.Core.Ast.DerivedTableSource(
                    queryOf query,
                    partOf alias,
                    unknown)
            | TableSource.LateralDerivedTable(query, alias) ->
                let result =
                    HsSqlCore.Compiler.Core.Ast.DerivedTableSource(
                        queryOf query,
                        partOf alias,
                        unknown)
                result.IsLateral <- true
                result

        and joinOf join =
            match join with
            | Join.ApplyJoin(kind, source) ->
                HsSqlCore.Compiler.Core.Ast.JoinSource(
                    (match kind with
                     | ApplyKind.CrossApply -> "CROSS APPLY"
                     | ApplyKind.OuterApply -> "OUTER APPLY"),
                    tableSourceOf source,
                    Unchecked.defaultof<_>,
                    unknown)
            | Join.CrossJoin source ->
                HsSqlCore.Compiler.Core.Ast.JoinSource(
                    "CROSS",
                    tableSourceOf source,
                    Unchecked.defaultof<_>,
                    unknown)
            | Join.NaturalJoin(kind, source) ->
                let text =
                    match kind with
                    | OnJoinKind.Inner -> "INNER"
                    | OnJoinKind.Left -> "LEFT"
                    | OnJoinKind.Right -> "RIGHT"
                    | OnJoinKind.Full -> "FULL"
                let result =
                    HsSqlCore.Compiler.Core.Ast.JoinSource(
                        text,
                        tableSourceOf source,
                        Unchecked.defaultof<_>,
                        unknown)
                result.IsNatural <- true
                result
            | Join.OnJoin(kind, source, predicate) ->
                let text =
                    match kind with
                    | OnJoinKind.Inner -> "INNER"
                    | OnJoinKind.Left -> "LEFT"
                    | OnJoinKind.Right -> "RIGHT"
                    | OnJoinKind.Full -> "FULL"
                HsSqlCore.Compiler.Core.Ast.JoinSource(
                    text,
                    tableSourceOf source,
                    exprOf predicate,
                    unknown)
            | Join.UsingJoin(kind, source, columns) ->
                let text =
                    match kind with
                    | OnJoinKind.Inner -> "INNER"
                    | OnJoinKind.Left -> "LEFT"
                    | OnJoinKind.Right -> "RIGHT"
                    | OnJoinKind.Full -> "FULL"
                let result =
                    HsSqlCore.Compiler.Core.Ast.JoinSource(
                        text,
                        tableSourceOf source,
                        Unchecked.defaultof<_>,
                        unknown)
                result.UsingColumns <-
                    columns
                    |> NonEmpty.toList
                    |> List.map (fun column ->
                        HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
                            ImmutableArray.Create(partOf column),
                            unknown))
                    |> ImmutableArray.CreateRange
                result

        and selectItemOf (item: SelectItem) =
            HsSqlCore.Compiler.Core.Ast.SelectItem(
                exprOf item.Expression,
                item.Alias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                unknown)

        and cteOf (cte: Cte) =
            let result =
                HsSqlCore.Compiler.Core.Ast.CteDefinition(
                    HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
                        ImmutableArray.Create(partOf cte.Name),
                        unknown),
                    cte.ColumnAliases
                    |> List.map (fun alias ->
                        HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
                            ImmutableArray.Create(partOf alias),
                            unknown))
                    |> ImmutableArray.CreateRange,
                    queryOf cte.Query,
                    spanOf cte.Span)
            result.RecursiveScope <- cte.RecursiveScope
            result

        and selectOf (select: Select) orderBy limit offset fetchPercent fetchWithTies selectSpan =
            let result =
                HsSqlCore.Compiler.Core.Ast.SelectStatement(
                    select.Ctes |> List.map cteOf |> ImmutableArray.CreateRange,
                    select.Distinct,
                    select.Projection |> List.map selectItemOf |> ImmutableArray.CreateRange,
                    select.From |> Option.map tableSourceOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    select.Joins |> List.map joinOf |> ImmutableArray.CreateRange,
                    select.Where |> Option.map exprOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    select.GroupBy |> List.map exprOf |> ImmutableArray.CreateRange,
                    select.Having |> Option.map exprOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    orderBy |> List.map orderByOf |> ImmutableArray.CreateRange,
                    limit |> Option.map (NonNegativeRowCount.value >> Nullable) |> Option.defaultValue (Nullable()),
                    offset |> Option.map (NonNegativeRowCount.value >> Nullable) |> Option.defaultValue (Nullable()),
                    selectSpan)
            result.DistinctOn <-
                select.DistinctOn
                |> Option.map (List.map exprOf >> ImmutableArray.CreateRange)
                |> Option.defaultValue ImmutableArray<HsSqlCore.Compiler.Core.Ast.SqlExpr>.Empty
            result.FetchPercent <-
                fetchPercent
                |> Option.map (NonNegativePercentage.value >> Nullable)
                |> Option.defaultValue (Nullable())
            result.FetchWithTies <- fetchWithTies
            result

        and setOperator = function
            | SetOperator.Union -> HsSqlCore.Compiler.Core.Ast.SetOperationKind.Union
            | SetOperator.UnionAll -> HsSqlCore.Compiler.Core.Ast.SetOperationKind.UnionAll
            | SetOperator.Intersect -> HsSqlCore.Compiler.Core.Ast.SetOperationKind.Intersect
            | SetOperator.IntersectAll -> HsSqlCore.Compiler.Core.Ast.SetOperationKind.IntersectAll
            | SetOperator.Except -> HsSqlCore.Compiler.Core.Ast.SetOperationKind.Except
            | SetOperator.ExceptAll -> HsSqlCore.Compiler.Core.Ast.SetOperationKind.ExceptAll

        and queryOf (query: Query) : HsSqlCore.Compiler.Core.Ast.SqlStatement =
            match queries.TryGetValue query with
            | true, value -> value
            | _ ->
                prepare (RewriteAstTraversal.QueryNode query)
                queries.[query]

        and queryOfCore (current: Query) : HsSqlCore.Compiler.Core.Ast.SqlStatement =
            match current.SetOperations with
            | [] ->
                selectOf current.Head current.OrderBy current.Limit current.Offset
                    current.FetchPercent current.FetchWithTies (spanOf current.Span)
                :> HsSqlCore.Compiler.Core.Ast.SqlStatement
            | operations ->
                let head = selectOf current.Head [] None None None false (spanOf current.Head.Span)
                let result =
                    HsSqlCore.Compiler.Core.Ast.QueryStatement(
                        head,
                        operations
                        |> List.map (fun branch ->
                            HsSqlCore.Compiler.Core.Ast.SetOperation(
                                setOperator branch.Operator, queryOf branch.Query, unknown))
                        |> ImmutableArray.CreateRange,
                        current.OrderBy |> List.map orderByOf |> ImmutableArray.CreateRange,
                        current.Limit |> Option.map (NonNegativeRowCount.value >> Nullable) |> Option.defaultValue (Nullable()),
                        current.Offset |> Option.map (NonNegativeRowCount.value >> Nullable) |> Option.defaultValue (Nullable()),
                        spanOf current.Span)
                result.FetchPercent <-
                    current.FetchPercent
                    |> Option.map (NonNegativePercentage.value >> Nullable)
                    |> Option.defaultValue (Nullable())
                result.FetchWithTies <- current.FetchWithTies
                result :> HsSqlCore.Compiler.Core.Ast.SqlStatement

        and prepare root =
            // A reverse preorder is a child-before-parent topological order for
            // this immutable graph. All conversion callbacks below are cache
            // lookups, including Query <-> Expr <-> Source boundaries.
            let frames = ResizeArray<RewriteAstTraversal.Frame>()
            RewriteAstTraversal.iterIncludingQueries (fun frame ->
                match frame with
                | RewriteAstTraversal.ExprNode _ | RewriteAstTraversal.QueryNode _ -> frames.Add frame
                | _ -> ()) root
            for index = frames.Count - 1 downto 0 do
                RewriteResourceBudget.checkpoint ()
                match frames.[index] with
                | RewriteAstTraversal.ExprNode expression when not (expressions.ContainsKey expression) ->
                    expressions.[expression] <- exprOfCore expression
                | RewriteAstTraversal.QueryNode query when not (queries.ContainsKey query) ->
                    queries.[query] <- queryOfCore query
                | _ -> ()
        let returningOf item : HsSqlCore.Compiler.Core.Ast.DmlReturningItem =
            match item with
            | ReturningItem.ReturningColumn(identifier, None) ->
                HsSqlCore.Compiler.Core.Ast.DmlReturningColumnItem(identifierOf identifier, unknown)
            | ReturningItem.ReturningWildcard None ->
                HsSqlCore.Compiler.Core.Ast.DmlReturningWildcardItem(unknown)
            | ReturningItem.ReturningColumn(identifier, alias) ->
                HsSqlCore.Compiler.Core.Ast.DmlReturningExpressionItem(
                    HsSqlCore.Compiler.Core.Ast.ColumnExpr(identifierOf identifier, unknown),
                    alias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    unknown)
            | ReturningItem.ReturningWildcard alias ->
                HsSqlCore.Compiler.Core.Ast.DmlReturningExpressionItem(
                    exprOf (Expr.Wildcard None),
                    alias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    unknown)
            | ReturningItem.ReturningExpression(expression, alias) ->
                HsSqlCore.Compiler.Core.Ast.DmlReturningExpressionItem(
                    exprOf expression,
                    alias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                    unknown)

        let conflictOf (conflict: InsertConflict) =
            let action, assignments =
                match conflict.Action with
                | InsertConflictAction.DoNothing ->
                    HsSqlCore.Compiler.Core.Ast.InsertConflictActionKind.DoNothing,
                    ImmutableArray<HsSqlCore.Compiler.Core.Ast.InsertConflictAssignment>.Empty
                | InsertConflictAction.UpdateProposedValues values ->
                    HsSqlCore.Compiler.Core.Ast.InsertConflictActionKind.UpdateProposedValues,
                    (values
                     |> NonEmpty.toList
                     |> List.map (fun assignment ->
                        let proposed =
                            assignment.Value
                            |> ConflictValue.trySimpleProposed
                            |> Option.map identifierOf
                            |> Option.defaultValue (Unchecked.defaultof<_>)
                        let result =
                            HsSqlCore.Compiler.Core.Ast.InsertConflictAssignment(
                                identifierOf assignment.Target,
                                proposed,
                                unknown)
                        if Option.isNone (ConflictValue.trySimpleProposed assignment.Value) then
                            result.Value <- assignment.Value |> ConflictValue.toExpression |> exprOf
                        result)
                     |> ImmutableArray.CreateRange)
            HsSqlCore.Compiler.Core.Ast.InsertConflictClause(
                conflict.TargetColumns
                |> Option.map (NonEmpty.toList >> List.map identifierOf >> ImmutableArray.CreateRange)
                |> Option.defaultValue ImmutableArray<HsSqlCore.Compiler.Core.Ast.SqlIdentifier>.Empty,
                action,
                assignments,
                unknown)

        let statementOf statementSpan = function
            | Statement.QueryStatement query ->
                queryOf query

            | Statement.InsertStatement insert ->
                let source =
                    match insert.Input with
                    | InsertInput.Values rows ->
                        HsSqlCore.Compiler.Core.Ast.InsertValuesSource(
                            rows
                            |> NonEmpty.toList
                            |> List.map (fun row ->
                                row |> NonEmpty.toList |> List.map exprOf |> ImmutableArray.CreateRange)
                            |> ImmutableArray.CreateRange,
                            unknown)
                        :> HsSqlCore.Compiler.Core.Ast.InsertSource
                    | InsertInput.QuerySource query ->
                        HsSqlCore.Compiler.Core.Ast.InsertQuerySource(queryOf query, unknown)
                        :> HsSqlCore.Compiler.Core.Ast.InsertSource
                    | InsertInput.DefaultValues ->
                        raise (SqlParseException(
                            "INSERT DEFAULT VALUES is parsed by the F# core but is not exposed through the temporary legacy AST compatibility surface."))

                let result =
                    HsSqlCore.Compiler.Core.Ast.InsertStatement(
                        HsSqlCore.Compiler.Core.Ast.NamedTableSource(
                            identifierOf insert.Target,
                            null,
                            unknown),
                        insert.Columns
                        |> List.map (fun column ->
                            HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
                                ImmutableArray.Create(partOf column),
                                unknown))
                        |> ImmutableArray.CreateRange,
                        source,
                        statementSpan)
                result.Conflict <- insert.Conflict |> Option.map conflictOf |> Option.defaultValue (Unchecked.defaultof<_>)
                result.Returning <- insert.Returning |> List.map returningOf |> ImmutableArray.CreateRange
                result :> HsSqlCore.Compiler.Core.Ast.SqlStatement

            | Statement.UpdateStatement update ->
                let result =
                    HsSqlCore.Compiler.Core.Ast.UpdateStatement(
                        HsSqlCore.Compiler.Core.Ast.NamedTableSource(
                            identifierOf update.Target,
                            update.TargetAlias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                            unknown),
                        update.Assignments
                        |> List.map (fun assignment ->
                            HsSqlCore.Compiler.Core.Ast.Assignment(
                                identifierOf assignment.Target,
                                exprOf assignment.Value,
                                unknown))
                        |> ImmutableArray.CreateRange,
                        update.Where |> Option.map exprOf |> Option.defaultValue (Unchecked.defaultof<_>),
                        statementSpan)
                result.Ctes <- update.Ctes |> List.map cteOf |> ImmutableArray.CreateRange
                let fromSources = update.From |> List.map tableSourceOf
                result.FromSources <- fromSources |> ImmutableArray.CreateRange
                if fromSources |> List.forall (fun source -> source :? HsSqlCore.Compiler.Core.Ast.NamedTableSource) then
                    result.From <-
                        fromSources
                        |> List.map (fun source -> source :?> HsSqlCore.Compiler.Core.Ast.NamedTableSource)
                        |> ImmutableArray.CreateRange
                result.Returning <- update.Returning |> List.map returningOf |> ImmutableArray.CreateRange
                result :> HsSqlCore.Compiler.Core.Ast.SqlStatement

            | Statement.MergeStatement merge ->
                let matched =
                    merge.Matched
                    |> Option.map (function
                        | MergeDelete ->
                            HsSqlCore.Compiler.Core.Ast.MergeMatchedClause(
                                HsSqlCore.Compiler.Core.Ast.MergeMatchedActionKind.Delete,
                                ImmutableArray<HsSqlCore.Compiler.Core.Ast.Assignment>.Empty,
                                unknown)
                        | MergeUpdate assignments ->
                            HsSqlCore.Compiler.Core.Ast.MergeMatchedClause(
                                HsSqlCore.Compiler.Core.Ast.MergeMatchedActionKind.Update,
                                assignments
                                |> NonEmpty.toList
                                |> List.map (fun assignment ->
                                    HsSqlCore.Compiler.Core.Ast.Assignment(
                                        identifierOf assignment.Target,
                                        exprOf assignment.Value,
                                        unknown))
                                |> ImmutableArray.CreateRange,
                                unknown))
                    |> Option.defaultValue (Unchecked.defaultof<_>)
                let notMatched =
                    merge.NotMatched
                    |> Option.map (fun insert ->
                        HsSqlCore.Compiler.Core.Ast.MergeInsertClause(
                            insert.InsertColumns |> NonEmpty.toList |> List.map identifierOf |> ImmutableArray.CreateRange,
                            insert.InsertValues |> NonEmpty.toList |> List.map exprOf |> ImmutableArray.CreateRange,
                            unknown))
                    |> Option.defaultValue (Unchecked.defaultof<_>)
                HsSqlCore.Compiler.Core.Ast.MergeStatement(
                    HsSqlCore.Compiler.Core.Ast.NamedTableSource(
                        identifierOf merge.Target,
                        partOf merge.TargetAlias,
                        unknown),
                    partOf merge.Source.Alias,
                    merge.Source.SourceColumns
                    |> NonEmpty.toList
                    |> List.map (fun column ->
                        HsSqlCore.Compiler.Core.Ast.SqlIdentifier(
                            ImmutableArray.Create(partOf column),
                            unknown))
                    |> ImmutableArray.CreateRange,
                    merge.Source.SourceValues |> NonEmpty.toList |> List.map exprOf |> ImmutableArray.CreateRange,
                    exprOf merge.MatchPredicate,
                    matched,
                    notMatched,
                    statementSpan)
                :> HsSqlCore.Compiler.Core.Ast.SqlStatement

            | Statement.DeleteStatement delete ->
                let result =
                    HsSqlCore.Compiler.Core.Ast.DeleteStatement(
                        HsSqlCore.Compiler.Core.Ast.NamedTableSource(
                            identifierOf delete.Target,
                            delete.TargetAlias |> Option.map partOf |> Option.defaultValue (Unchecked.defaultof<_>),
                            unknown),
                        delete.Where |> Option.map exprOf |> Option.defaultValue (Unchecked.defaultof<_>),
                        statementSpan)
                result.Ctes <- delete.Ctes |> List.map cteOf |> ImmutableArray.CreateRange
                let usingSources = delete.Using |> List.map tableSourceOf
                result.UsingSources <- usingSources |> ImmutableArray.CreateRange
                if usingSources |> List.forall (fun source -> source :? HsSqlCore.Compiler.Core.Ast.NamedTableSource) then
                    result.Using <-
                        usingSources
                        |> List.map (fun source -> source :?> HsSqlCore.Compiler.Core.Ast.NamedTableSource)
                        |> ImmutableArray.CreateRange
                result.Returning <- delete.Returning |> List.map returningOf |> ImmutableArray.CreateRange
                result :> HsSqlCore.Compiler.Core.Ast.SqlStatement


        statementOf

    let toStatement (parsed: ParsedSql) =
        let document = Parsed.value parsed
        let statement = (createProjection ()) (spanOf document.Span) document.Statement
        // Preserve the full statement source span at the public boundary.
        match statement with
        | :? HsSqlCore.Compiler.Core.Ast.SelectStatement as select ->
            select :> HsSqlCore.Compiler.Core.Ast.SqlStatement
        | value -> value

    let kind (parsed: ParsedSql) =
        match (Parsed.value parsed).Statement with
        | Statement.QueryStatement _ -> SqlStatementKind.Query
        | Statement.InsertStatement _ -> SqlStatementKind.Insert
        | Statement.UpdateStatement _ -> SqlStatementKind.Update
        | Statement.DeleteStatement _ -> SqlStatementKind.Delete
        | Statement.MergeStatement _ -> SqlStatementKind.Merge
