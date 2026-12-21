
namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open System.Text.Json
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Rewrite.CoreModel
open HsSqlCore.Compiler.Rewrite.Typestate

/// One-way compatibility seam from the historical public CLR AST into the closed rewrite DU.
/// No compiler stage is implemented here: after conversion every path uses the same typestate pipeline.
module internal ClrAstImport =

    let private failClosed context (node: obj | null) =
        let nodeName =
            match node with
            | null -> "<null>"
            | value -> value.GetType().Name
        raise (SqlCompilationException(
            "Unsupported " + context + " at the legacy AST compatibility boundary: " + nodeName))

    let private spanOf (span: HsSqlCore.Compiler.Core.Ast.SourceSpan) : Span =
        { Start = span.Start
          Length = if span.Start < 0 || span.End < span.Start then 0 else span.End - span.Start }

    let private partOf (part: HsSqlCore.Compiler.Core.Ast.IdentifierPart) : IdentifierPart =
        { Value = part.Value
          WasQuoted = part.WasQuoted
          PreserveSpelling = part.PreserveSpelling
          Span = spanOf part.Span }

    let private identifierOf (identifier: HsSqlCore.Compiler.Core.Ast.SqlIdentifier) =
        identifier.Parts
        |> Seq.map partOf
        |> Seq.toList
        |> Identifier.create

    let private singlePart context (identifier: HsSqlCore.Compiler.Core.Ast.SqlIdentifier) =
        match identifier.Parts |> Seq.toList with
        | [ part ] -> partOf part
        | _ -> raise (SqlCompilationException(context + " requires a single-part identifier."))

    let private identifierText (identifier: HsSqlCore.Compiler.Core.Ast.SqlIdentifier) =
        identifier.Parts |> Seq.map (fun part -> part.Value) |> String.concat "."

    let private jsonScalar (json: JsonElement) =
        match json.ValueKind with
        | JsonValueKind.Null
        | JsonValueKind.Undefined -> ScalarValue.Null
        | JsonValueKind.True -> ScalarValue.Boolean true
        | JsonValueKind.False -> ScalarValue.Boolean false
        | JsonValueKind.String ->
            match json.GetString() with
            | null -> ScalarValue.Null
            | value -> ScalarValue.Text value
        | JsonValueKind.Number ->
            let mutable integer = 0L
            let mutable number = 0M
            if json.TryGetInt64(&integer) then ScalarValue.Integer integer
            elif json.TryGetDecimal(&number) then ScalarValue.Decimal number
            else ScalarValue.Floating(json.GetDouble())
        | _ ->
            raise (SqlCompilationException(
                "Legacy AST JSON literals must be scalar SQL values."))

    let private scalarValueOf (value: obj | null) =
        match value with
        | null -> ScalarValue.Null
        | :? bool as value -> ScalarValue.Boolean value
        | :? byte as value -> ScalarValue.Integer(int64 value)
        | :? sbyte as value -> ScalarValue.Integer(int64 value)
        | :? int16 as value -> ScalarValue.Integer(int64 value)
        | :? uint16 as value -> ScalarValue.Integer(int64 value)
        | :? int as value -> ScalarValue.Integer(int64 value)
        | :? uint32 as value -> ScalarValue.Integer(int64 value)
        | :? int64 as value -> ScalarValue.Integer value
        | :? uint64 as value when value <= uint64 Int64.MaxValue -> ScalarValue.Integer(int64 value)
        | :? uint64 as value -> ScalarValue.Decimal(decimal value)
        | :? decimal as value -> ScalarValue.Decimal value
        | :? double as value -> ScalarValue.Floating value
        | :? single as value -> ScalarValue.Floating(double value)
        | :? string as value -> ScalarValue.Text value
        | :? char as value -> ScalarValue.Text(string value)
        | :? DateOnly as value -> ScalarValue.Date value
        | :? TimeOnly as value -> ScalarValue.Time value
        | :? DateTime as value -> ScalarValue.LocalDateTime value
        | :? DateTimeOffset as value -> ScalarValue.OffsetDateTime value
        | :? TimeSpan as value -> ScalarValue.Duration value
        | :? (byte array) as value -> ScalarValue.Bytes value
        | :? SqlDateValue as value -> ScalarValue.Date value.Value
        | :? SqlTimeValue as value -> ScalarValue.Time value.Value
        | :? SqlLocalDateTimeValue as value -> ScalarValue.LocalDateTime value.Value
        | :? SqlOffsetDateTimeValue as value -> ScalarValue.OffsetDateTime value.Value
        | :? JsonElement as value -> jsonScalar value
        | value -> failClosed "literal value" value

    let private wildcardOf (identifier: HsSqlCore.Compiler.Core.Ast.SqlIdentifier) =
        let parts = identifier.Parts |> Seq.toList
        match List.rev parts with
        | star :: reversedQualifier when star.Value = "*" && not star.WasQuoted ->
            match List.rev reversedQualifier with
            | [] -> Some(Wildcard None)
            | qualifier ->
                qualifier
                |> List.map partOf
                |> Identifier.create
                |> Some
                |> Wildcard
                |> Some
        | _ -> None

    let private escapeOf (escape: string | null) =
        match escape with
        | null -> None
        | value when value.Length = 1 -> Some(LikeEscape.create value[0])
        | _ -> raise (SqlCompilationException("LIKE ESCAPE requires exactly one non-control character."))

    let private binaryOperator (value: string) =
        match value.ToUpperInvariant() with
        | "+" -> Some BinaryOperator.Add
        | "-" -> Some BinaryOperator.Subtract
        | "*" -> Some BinaryOperator.Multiply
        | "/" -> Some BinaryOperator.Divide
        | "%" -> Some BinaryOperator.Modulo
        | "||"
        | "__CORE_MYSQL_PIPES_AS_CONCAT__" -> Some BinaryOperator.Concat
        | "=" -> Some BinaryOperator.Equal
        | "<>"
        | "!=" -> Some BinaryOperator.NotEqual
        | ">" -> Some BinaryOperator.GreaterThan
        | "<" -> Some BinaryOperator.LessThan
        | ">=" -> Some BinaryOperator.GreaterThanOrEqual
        | "<=" -> Some BinaryOperator.LessThanOrEqual
        | "IS DISTINCT FROM" -> Some BinaryOperator.DistinctFrom
        | "IS NOT DISTINCT FROM" -> Some BinaryOperator.NotDistinctFrom
        | "AND" -> Some BinaryOperator.And
        | "OR" -> Some BinaryOperator.Or
        | _ -> None

    let private joinKind (value: string) =
        match value.ToUpperInvariant() with
        | "INNER" -> Choice1Of2 OnJoinKind.Inner
        | "LEFT" -> Choice1Of2 OnJoinKind.Left
        | "RIGHT" -> Choice1Of2 OnJoinKind.Right
        | "FULL" -> Choice1Of2 OnJoinKind.Full
        | "CROSS" -> Choice2Of2 ()
        | _ -> raise (SqlCompilationException("Unsupported JOIN kind '" + value + "'."))

    let private nullOrdering = function
        | HsSqlCore.Compiler.Core.Ast.NullOrderingKind.Default -> NullOrdering.Default
        | HsSqlCore.Compiler.Core.Ast.NullOrderingKind.First -> NullOrdering.NullsFirst
        | HsSqlCore.Compiler.Core.Ast.NullOrderingKind.Last -> NullOrdering.NullsLast
        | value -> raise (SqlCompilationException("Unsupported NULL ordering '" + string value + "'."))

    let private aggregateOrderSyntax = function
        | HsSqlCore.Compiler.Core.Ast.AggregateOrderSyntaxKind.None -> AggregateOrderSyntax.NoAggregateOrder
        | HsSqlCore.Compiler.Core.Ast.AggregateOrderSyntaxKind.Inline -> AggregateOrderSyntax.InlineAggregateOrder
        | HsSqlCore.Compiler.Core.Ast.AggregateOrderSyntaxKind.WithinGroup -> AggregateOrderSyntax.WithinGroupAggregateOrder
        | value -> raise (SqlCompilationException("Unsupported aggregate ORDER BY syntax '" + string value + "'."))

    let private frameBound (bound: HsSqlCore.Compiler.Core.Ast.WindowFrameBoundCore) =
        let offset () =
            if not bound.Offset.HasValue then
                raise (SqlCompilationException("Window frame PRECEDING/FOLLOWING requires an offset."))
            FrameOffset.create bound.Offset.Value
        match bound.Kind with
        | HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.UnboundedPreceding -> WindowFrameBound.UnboundedPreceding
        | HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.Preceding -> WindowFrameBound.Preceding(offset ())
        | HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.CurrentRow -> WindowFrameBound.CurrentRow
        | HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.Following -> WindowFrameBound.Following(offset ())
        | HsSqlCore.Compiler.Core.Ast.WindowFrameBoundKindCore.UnboundedFollowing -> WindowFrameBound.UnboundedFollowing
        | value -> raise (SqlCompilationException("Unsupported window frame bound '" + string value + "'."))

    type private LegacySetFrame =
        | VisitLegacySet of HsSqlCore.Compiler.Core.Ast.SqlStatement
        | ValidateLegacySetOperator of HsSqlCore.Compiler.Core.Ast.SetOperationKind
        | FinishLegacySet of HsSqlCore.Compiler.Core.Ast.QueryStatement * Select

    type private ConversionResult =
        | ConvertedExpression of Expr
        | ConvertedQuery of Query

    type private LegacySuspension(node: obj) =
        inherit Exception()
        member _.Node = node

    let private createConversion () =
        let completed = Dictionary<obj, ConversionResult>(HashIdentity.Reference)
        let mutable scheduling = false
        let rec exprOf (expression: HsSqlCore.Compiler.Core.Ast.SqlExpr) : Expr =
            RewriteResourceBudget.checkpoint ()
            match expression with
            // Leaves cannot cross a Query/Expr edge or form a cycle. Convert
            // directly so a wide projection does not suspend/replay once per
            // terminal column, allocating every previous projection again.
            | :? HsSqlCore.Compiler.Core.Binding.BoundColumnExpr
            | :? HsSqlCore.Compiler.Core.Ast.LiteralExpr
            | :? HsSqlCore.Compiler.Core.Ast.ColumnExpr
            | :? HsSqlCore.Compiler.Core.Ast.IntervalExpr -> exprOfCore expression
            | _ ->
                match resolve (expression :> obj) with
                | ConvertedExpression value -> value
                | _ -> invalidOp "Legacy expression continuation returned a Query."

        and exprOfCore (expression: HsSqlCore.Compiler.Core.Ast.SqlExpr) : Expr =
            (match expression with
            | :? HsSqlCore.Compiler.Core.Binding.BoundColumnExpr as column ->
                BoundColumn(
                    identifierOf column.Name,
                    if column.IsOuterReference then ColumnBinding.OuterRowSource else ColumnBinding.LocalRowSource)

            | :? HsSqlCore.Compiler.Core.Ast.LiteralExpr as literal ->
                match literal.Value with
                | :? HsSqlCore.Compiler.Core.Ast.OrderByOrdinalValue as ordinal ->
                    if ordinal.Position <= 0 then
                        raise (SqlCompilationException(
                            "ORDER BY output position must be positive; received " + string ordinal.Position + "."))
                    OrderOrdinal(PositiveRowCount.create ordinal.Position)
                | _ ->
                    Literal(scalarValueOf literal.Value)

            | :? HsSqlCore.Compiler.Core.Ast.ColumnExpr as column ->
                wildcardOf column.Name
                |> Option.defaultWith (fun () -> Column(identifierOf column.Name))

            | :? HsSqlCore.Compiler.Core.Ast.IntervalExpr as interval ->
                Interval(IntervalLiteral.create interval.Literal)

            | :? HsSqlCore.Compiler.Core.Ast.UnaryExpr as unary ->
                let operand = exprOf unary.Operand
                match unary.Operator.ToUpperInvariant() with
                | "NOT" -> Unary(UnaryOperator.Not, operand)
                | "-" -> Unary(UnaryOperator.Negate, operand)
                | "+" -> Unary(UnaryOperator.Positive, operand)
                | _ -> failClosed ("unary operator '" + unary.Operator + "'") unary

            | :? HsSqlCore.Compiler.Core.Ast.BinaryExpr as binary ->
                let left = exprOf binary.Left
                let right = exprOf binary.Right
                match binary.Operator.ToUpperInvariant(), binaryOperator binary.Operator with
                | "LIKE", _ -> Like(left, right, escapeOf binary.LikeEscape, false, false)
                | "NOT LIKE", _ -> Like(left, right, escapeOf binary.LikeEscape, true, false)
                | "ILIKE", _ -> Like(left, right, escapeOf binary.LikeEscape, false, true)
                | "NOT ILIKE", _ -> Like(left, right, escapeOf binary.LikeEscape, true, true)
                | "IN", _ ->
                    match binary.Right with
                    | :? HsSqlCore.Compiler.Core.Ast.SubqueryExpr as subquery ->
                        InSubquery(left, queryOfStatement subquery.Query, false)
                    | _ ->
                        raise (SqlCompilationException(
                            "Canonical binary IN/NOT IN requires a scalar subquery RHS; expression lists must use InExpr."))
                | "NOT IN", _ ->
                    match binary.Right with
                    | :? HsSqlCore.Compiler.Core.Ast.SubqueryExpr as subquery ->
                        InSubquery(left, queryOfStatement subquery.Query, true)
                    | _ ->
                        raise (SqlCompilationException(
                            "Canonical binary IN/NOT IN requires a scalar subquery RHS; expression lists must use InExpr."))
                | _, Some operator -> Binary(operator, left, right)
                | _ -> failClosed ("binary operator '" + binary.Operator + "'") binary

            | :? HsSqlCore.Compiler.Core.Ast.RegexExpr as regex ->
                RegexMatch(exprOf regex.Value, exprOf regex.Pattern)

            | :? HsSqlCore.Compiler.Core.Ast.PostgresJsonAccessExpr as json ->
                let selector =
                    match json.SelectorKind with
                    | HsSqlCore.Compiler.Core.Ast.PostgresJsonSelectorKind.Property ->
                        match json.PropertyKey with
                        | null ->
                            raise (SqlCompilationException("Invalid PostgreSQL JSON selector compatibility shape."))
                        | key when json.ArrayIndex.HasValue ->
                            raise (SqlCompilationException("Invalid PostgreSQL JSON selector compatibility shape."))
                        | key ->
                            if key.IndexOf('\u0000') >= 0 then
                                raise (SqlCompilationException("PostgreSQL JSON property selector cannot contain NUL."))
                            PostgresJsonProperty key
                    | HsSqlCore.Compiler.Core.Ast.PostgresJsonSelectorKind.ArrayIndex ->
                        match json.PropertyKey, json.ArrayIndex.HasValue with
                        | null, true -> PostgresJsonArrayIndex json.ArrayIndex.Value
                        | _ ->
                            raise (SqlCompilationException("Invalid PostgreSQL JSON selector compatibility shape."))
                    | _ ->
                        raise (SqlCompilationException("Invalid PostgreSQL JSON selector compatibility shape."))
                let result =
                    match json.ResultKind with
                    | HsSqlCore.Compiler.Core.Ast.JsonExtractionResultKind.Json -> JsonResult
                    | HsSqlCore.Compiler.Core.Ast.JsonExtractionResultKind.Text -> TextResult
                    | value ->
                        raise (SqlCompilationException(
                            "Unsupported PostgreSQL JSON result kind '" + string value + "'."))
                PostgresJsonAccess(exprOf json.Value, selector, result)

            | :? HsSqlCore.Compiler.Core.Ast.FunctionCallExpr as functionCall ->
                let arguments = functionCall.Arguments |> Seq.map exprOf |> Seq.toList
                let identifier = identifierOf functionCall.Name
                let name = Identifier.text identifier
                if name.Equals("REGEXP_LIKE", StringComparison.OrdinalIgnoreCase)
                   && (functionCall.Name.Parts |> Seq.forall (fun part -> not part.WasQuoted)) then
                    RawRegexCall(arguments, functionCall.IsDistinct)
                else
                    FunctionCall
                        { Name = FunctionName.ofIdentifier identifier
                          Arguments = arguments
                          IsDistinct = functionCall.IsDistinct
                          AggregateOrderBy = functionCall.AggregateOrderBy |> Seq.map orderByOf |> Seq.toList
                          AggregateOrderSyntax = aggregateOrderSyntax functionCall.AggregateOrderSyntax
                          AggregateSeparator = Option.ofObj functionCall.AggregateSeparatorClause }

            | :? HsSqlCore.Compiler.Core.Ast.FilterExpr as filter ->
                FilteredAggregate(exprOf filter.Expression, exprOf filter.Predicate)

            | :? HsSqlCore.Compiler.Core.Ast.WindowedExpr as windowed ->
                Windowed(exprOf windowed.Expression, windowOf windowed.Window)

            | :? HsSqlCore.Compiler.Core.Ast.CastExpr as cast ->
                Cast(exprOf cast.Expression, CastType.compatibilityRaw cast.TypeName)

            | :? HsSqlCore.Compiler.Core.Ast.ExtractExpr as extract ->
                Extract(ExtractField.create extract.Field, exprOf extract.Expression)

            | :? HsSqlCore.Compiler.Core.Ast.SimpleCaseExpr as simpleCase ->
                simpleCaseOf simpleCase

            | :? HsSqlCore.Compiler.Core.Ast.CaseExpr as searchedCase ->
                let converted =
                    searchedCase.Branches
                    |> Seq.map (fun branch ->
                        { SearchedCaseBranch.Condition = exprOf branch.Condition
                          Result = exprOf branch.Value })
                    |> Seq.toList
                let branches =
                    match converted with
                    | [] -> raise (SqlCompilationException("Searched CASE requires at least one WHEN branch."))
                    | head :: tail -> NonEmpty.create head tail
                SearchedCase(branches, Option.ofObj searchedCase.ElseExpression |> Option.map exprOf)

            | :? HsSqlCore.Compiler.Core.Ast.InExpr as inExpression ->
                InList(
                    exprOf inExpression.Value,
                    inExpression.Items |> Seq.map exprOf |> Seq.toList |> NonEmpty.ofList "items",
                    inExpression.IsNegated)

            | :? HsSqlCore.Compiler.Core.Ast.BetweenExpr as between ->
                Between(
                    exprOf between.Value,
                    exprOf between.Lower,
                    exprOf between.Upper,
                    between.IsNegated)

            | :? HsSqlCore.Compiler.Core.Ast.IsNullExpr as isNull ->
                IsNull(exprOf isNull.Value, isNull.IsNegated)

            | :? HsSqlCore.Compiler.Core.Ast.SubqueryExpr as subquery ->
                ScalarSubquery(queryOfStatement subquery.Query)

            | :? HsSqlCore.Compiler.Core.Ast.ExistsExpr as exists ->
                Exists(queryOfStatement exists.Query, exists.IsNegated)

            | _ -> failClosed "expression node" expression)
            |> Expr.withSpan (spanOf expression.Span)

        and simpleCaseOf (simpleCase: HsSqlCore.Compiler.Core.Ast.SimpleCaseExpr) =
            let converted =
                simpleCase.Branches
                |> Seq.map (fun branch ->
                    match branch.Condition with
                    | :? HsSqlCore.Compiler.Core.Ast.BinaryExpr as equality
                        when equality.Operator.Equals("=", StringComparison.OrdinalIgnoreCase) ->
                        equality.Left, exprOf equality.Left, exprOf equality.Right, exprOf branch.Value
                    | _ -> failClosed "simple CASE compatibility branch" branch.Condition)
                |> Seq.toList

            match converted with
            | [] -> raise (SqlCompilationException("Simple CASE requires at least one WHEN branch."))
            | (legacyInput, input, firstMatch, firstResult) :: tail ->
                let branches =
                    { SimpleCaseBranch.Match = firstMatch; Result = firstResult }
                    :: (tail
                        |> List.map (fun (candidateLegacyInput, candidateInput, matchValue, result) ->
                            if not (Object.Equals(legacyInput, candidateLegacyInput))
                               && not (Expr.equivalent input candidateInput) then
                                raise (SqlCompilationException(
                                    "Simple CASE branches must share one canonical operand."))
                            { SimpleCaseBranch.Match = matchValue; Result = result }))
                    |> NonEmpty.ofList "branches"
                SimpleCase(
                    input,
                    branches,
                    Option.ofObj simpleCase.ElseExpression |> Option.map exprOf)

        and orderByOf (order: HsSqlCore.Compiler.Core.Ast.OrderByItem) =
            { OrderBy.Expression = exprOf order.Expression
              Descending = order.Descending
              NullOrdering = nullOrdering order.NullOrdering }

        and windowOf (window: HsSqlCore.Compiler.Core.Ast.WindowSpec) =
            let frame =
                Option.ofObj window.Frame
                |> Option.map (fun frame ->
                    let unit =
                        match frame.Unit with
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameUnitKind.Rows -> WindowFrameUnit.Rows
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameUnitKind.Range -> WindowFrameUnit.Range
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameUnitKind.Groups -> WindowFrameUnit.Groups
                        | value -> raise (SqlCompilationException("Unsupported window frame unit '" + string value + "'."))
                    let start = frameBound frame.Start
                    let extent =
                        match Option.ofObj frame.End with
                        | None -> WindowFrameExtent.SingleBound start
                        | Some finish -> WindowFrameExtent.BetweenBounds(start, frameBound finish)
                    let exclusion =
                        match frame.Exclusion with
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.Unspecified -> None
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.CurrentRow -> Some WindowFrameExclusion.ExcludeCurrentRow
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.Group -> Some WindowFrameExclusion.ExcludeGroup
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.Ties -> Some WindowFrameExclusion.ExcludeTies
                        | HsSqlCore.Compiler.Core.Ast.WindowFrameExclusionKind.NoOthers -> Some WindowFrameExclusion.ExcludeNoOthers
                        | value -> raise (SqlCompilationException("Unsupported window frame exclusion '" + string value + "'."))
                    { WindowFrame.Unit = unit; Extent = extent; Exclusion = exclusion })
            let treatment =
                match window.NullTreatment with
                | HsSqlCore.Compiler.Core.Ast.WindowNullTreatmentKind.Unspecified -> WindowNullTreatment.DefaultNullTreatment
                | HsSqlCore.Compiler.Core.Ast.WindowNullTreatmentKind.IgnoreNulls -> WindowNullTreatment.IgnoreNulls
                | HsSqlCore.Compiler.Core.Ast.WindowNullTreatmentKind.RespectNulls -> WindowNullTreatment.RespectNulls
                | value -> raise (SqlCompilationException("Unsupported window null treatment '" + string value + "'."))
            { WindowSpec.PartitionBy = window.PartitionBy |> Seq.map exprOf |> Seq.toList
              OrderBy = window.OrderBy |> Seq.map orderByOf |> Seq.toList
              Frame = frame
              NullTreatment = treatment }

        and tableSourceOf (source: HsSqlCore.Compiler.Core.Ast.TableSource) : TableSource =
            match source with
            | :? HsSqlCore.Compiler.Core.Ast.NamedTableSource as table ->
                NamedTable(identifierOf table.Name, Option.ofObj table.Alias |> Option.map partOf)
            | :? HsSqlCore.Compiler.Core.Ast.DerivedTableSource as derived ->
                if derived.IsLateral then
                    LateralDerivedTable(queryOfStatement derived.Query, partOf derived.Alias)
                else
                    DerivedTable(queryOfStatement derived.Query, partOf derived.Alias)
            | _ -> failClosed "table source" source

        and joinOf (join: HsSqlCore.Compiler.Core.Ast.JoinSource) =
            let source = tableSourceOf join.Source
            let usingColumns =
                if join.UsingColumns.IsDefaultOrEmpty then []
                else join.UsingColumns |> Seq.map (singlePart "JOIN USING column") |> Seq.toList
            match join.Kind with
            | "CROSS APPLY" | "OUTER APPLY" as apply ->
                match source, Option.ofObj join.Predicate, usingColumns with
                | DerivedTable _, None, [] when not join.IsNatural ->
                    ApplyJoin((if apply = "CROSS APPLY" then ApplyKind.CrossApply else ApplyKind.OuterApply), source)
                | _ ->
                    raise (SqlCompilationException(
                        "APPLY requires a derived SELECT without LATERAL, ON, USING or NATURAL."))
            | _ ->
                let parsedKind = joinKind join.Kind
                if join.IsNatural then
                    match parsedKind, Option.ofObj join.Predicate, usingColumns with
                    | Choice1Of2 kind, None, [] -> NaturalJoin(kind, source)
                    | Choice2Of2 (), _, _ ->
                        raise (SqlCompilationException("NATURAL CROSS JOIN is not represented by the Core join model."))
                    | _, _, _ ->
                        raise (SqlCompilationException("NATURAL JOIN cannot carry ON or USING predicates."))
                else
                    match parsedKind, Option.ofObj join.Predicate, usingColumns with
                    | Choice2Of2 (), None, [] -> CrossJoin source
                    | Choice2Of2 (), _, _ ->
                        raise (SqlCompilationException("CROSS JOIN cannot carry ON or USING predicates."))
                    | Choice1Of2 kind, Some predicate, [] -> OnJoin(kind, source, exprOf predicate)
                    | Choice1Of2 kind, None, head :: tail ->
                        UsingJoin(kind, source, NonEmpty.create head tail)
                    | Choice1Of2 _, Some _, _ :: _ ->
                        raise (SqlCompilationException(join.Kind + " JOIN cannot carry both ON and USING predicates."))
                    | Choice1Of2 _, None, [] ->
                        raise (SqlCompilationException(join.Kind + " JOIN requires an ON or USING predicate."))
    
        and selectItemOf (item: HsSqlCore.Compiler.Core.Ast.SelectItem) =
            { SelectItem.Expression = exprOf item.Expression
              Alias = Option.ofObj item.Alias |> Option.map partOf }

        and cteOf (cte: HsSqlCore.Compiler.Core.Ast.CteDefinition) =
            { Cte.Name = singlePart "CTE name" cte.Name
              ColumnAliases = cte.ColumnAliases |> Seq.map (singlePart "CTE column alias") |> Seq.toList
              Query = queryOfStatement cte.Query
              RecursiveScope = cte.RecursiveScope
              Span = spanOf cte.Span }

        and selectOf (select: HsSqlCore.Compiler.Core.Ast.SelectStatement) =
            let projection =
                select.Select
                |> Seq.map selectItemOf
                |> Seq.toList
            let projectionItems =
                match projection with
                | [] ->
                    NonEmpty.create
                        { SelectItem.Expression = Wildcard None
                          Alias = None }
                        []
                | head :: tail -> NonEmpty.create head tail
            let distinctMode =
                if not select.DistinctOn.IsDefaultOrEmpty then
                    select.DistinctOn
                    |> Seq.map exprOf
                    |> Seq.toList
                    |> NonEmpty.ofList "DISTINCT ON expressions"
                    |> SelectDistinct.DistinctOn
                elif select.Distinct then
                    SelectDistinct.DistinctRows
                else
                    SelectDistinct.AllRows
            { Select.Ctes = select.Ctes |> Seq.map cteOf |> Seq.toList
              DistinctMode = distinctMode
              ProjectionItems = projectionItems
              From = Option.ofObj select.From |> Option.map tableSourceOf
              Joins = select.Joins |> Seq.map joinOf |> Seq.toList
              Where = Option.ofObj select.Where |> Option.map exprOf
              GroupBy = select.GroupBy |> Seq.map exprOf |> Seq.toList
              Having = Option.ofObj select.Having |> Option.map exprOf
              Span = spanOf select.Span }

        and setOperator = function
            | HsSqlCore.Compiler.Core.Ast.SetOperationKind.Union -> SetOperator.Union
            | HsSqlCore.Compiler.Core.Ast.SetOperationKind.UnionAll -> SetOperator.UnionAll
            | HsSqlCore.Compiler.Core.Ast.SetOperationKind.Intersect -> SetOperator.Intersect
            | HsSqlCore.Compiler.Core.Ast.SetOperationKind.IntersectAll -> SetOperator.IntersectAll
            | HsSqlCore.Compiler.Core.Ast.SetOperationKind.Except -> SetOperator.Except
            | HsSqlCore.Compiler.Core.Ast.SetOperationKind.ExceptAll -> SetOperator.ExceptAll
            | value -> raise (SqlCompilationException("Unsupported set operator '" + string value + "'."))

        and rowCount argumentName (value: int Nullable) =
            if value.HasValue then Some(NonNegativeRowCount.create value.Value)
            else None

        and percentage argumentName (value: decimal Nullable) =
            if value.HasValue then Some(NonNegativePercentage.create value.Value)
            else None

        and queryOfStatement (statement: HsSqlCore.Compiler.Core.Ast.SqlStatement) : Query =
            RewriteResourceBudget.checkpoint ()
            match resolve (statement :> obj) with
            | ConvertedQuery value -> value
            | _ -> invalidOp "Legacy Query continuation returned an expression."

        and queryOfStatementCore (statement: HsSqlCore.Compiler.Core.Ast.SqlStatement) : Query =
            // The public CLR AST may carry a deeply nested parenthesized SET
            // tree even when all its SELECT heads are shallow. Convert the SET
            // graph in DFS postorder without a CLR call per set-operation level.
            // Other Query/Expr/Source edges suspend through the enclosing
            // reference-identity worklist. Retrying a prefix preserves the
            // original left-to-right validation and first-error order.
            let converted =
                Dictionary<HsSqlCore.Compiler.Core.Ast.SqlStatement, Query>(HashIdentity.Reference)
            let pending = ResizeArray<LegacySetFrame>()
            pending.Add(VisitLegacySet statement)
            while pending.Count > 0 do
                RewriteStackSafety.compile SqlDiagnosticStage.Binding
                let last = pending.Count - 1
                let frame = pending.[last]
                pending.RemoveAt(last)
                match frame with
                | VisitLegacySet node ->
                    match node with
                    | :? HsSqlCore.Compiler.Core.Ast.SelectStatement as select ->
                        converted.[node] <-
                            { Query.Head = selectOf select
                              SetOperations = []
                              OrderBy = select.OrderBy |> Seq.map orderByOf |> Seq.toList
                              Limit = rowCount "limit" select.Limit
                              Offset = rowCount "offset" select.Offset
                              FetchPercent = percentage "fetchPercent" select.FetchPercent
                              FetchWithTies = select.FetchWithTies
                              Span = spanOf select.Span }
                    | :? HsSqlCore.Compiler.Core.Ast.QueryStatement as query ->
                        let head = selectOf query.Head
                        pending.Add(FinishLegacySet(query, head))
                        for index = query.SetOperations.Length - 1 downto 0 do
                            let operation = query.SetOperations.[index]
                            pending.Add(VisitLegacySet operation.Query)
                            // Preserve the original left-to-right failure order:
                            // validate branch operator before visiting its body.
                            pending.Add(ValidateLegacySetOperator operation.Kind)
                    | _ -> failClosed "query statement" node
                | ValidateLegacySetOperator kind ->
                    setOperator kind |> ignore
                | FinishLegacySet(query, head) ->
                    converted.[query] <-
                        { Query.Head = head
                          SetOperations =
                            query.SetOperations
                            |> Seq.map (fun operation ->
                                { SetBranch.Operator = setOperator operation.Kind
                                  Query = converted.[operation.Query] })
                            |> Seq.toList
                          OrderBy = query.OrderBy |> Seq.map orderByOf |> Seq.toList
                          Limit = rowCount "limit" query.Limit
                          Offset = rowCount "offset" query.Offset
                          FetchPercent = percentage "fetchPercent" query.FetchPercent
                          FetchWithTies = query.FetchWithTies
                          Span = spanOf query.Span }
            converted.[statement]

        and returningItemOf (item: HsSqlCore.Compiler.Core.Ast.DmlReturningItem) =
            match item with
            | :? HsSqlCore.Compiler.Core.Ast.DmlReturningColumnItem as column ->
                let identifier = identifierOf column.Identifier
                if Identifier.parts identifier |> List.length = 1 then
                    ReturningColumn(identifier, None)
                else
                    ReturningExpression(Column identifier, None)
            | :? HsSqlCore.Compiler.Core.Ast.DmlReturningWildcardItem ->
                ReturningWildcard None
            | :? HsSqlCore.Compiler.Core.Ast.DmlReturningExpressionItem as expression ->
                ReturningExpression(
                    exprOf expression.Expression,
                    Option.ofObj expression.Alias |> Option.map partOf)
            | _ -> failClosed "DML RETURNING item" item

        and insertConflictOf (conflict: HsSqlCore.Compiler.Core.Ast.InsertConflictClause) =
            let targetColumns =
                match conflict.TargetColumns |> Seq.map identifierOf |> Seq.toList with
                | [] -> None
                | values -> Some(NonEmpty.ofList "conflictTargetColumns" values)
            let action =
                match conflict.Action with
                | HsSqlCore.Compiler.Core.Ast.InsertConflictActionKind.DoNothing ->
                    InsertConflictAction.DoNothing
                | HsSqlCore.Compiler.Core.Ast.InsertConflictActionKind.UpdateProposedValues ->
                    let assignments =
                        conflict.Assignments
                        |> Seq.map (fun assignment ->
                            let value =
                                match assignment.Value with
                                | null ->
                                    match assignment.ProposedColumn with
                                    | null ->
                                        raise (SqlCompilationException(
                                            "INSERT conflict assignment requires either a direct proposed-row column or a structured deterministic Value expression."))
                                    | proposedColumn ->
                                        ConflictProposedColumn(identifierOf proposedColumn)
                                | expression ->
                                    match expression |> exprOf |> ConflictValue.tryOfExpression with
                                    | Ok deterministic -> deterministic
                                    | Error message -> raise (SqlCompilationException(message))
                            { ConflictAssignment.Target = identifierOf assignment.Column
                              Value = value })
                        |> Seq.toList
                        |> NonEmpty.ofList "conflictAssignments"
                    InsertConflictAction.UpdateProposedValues assignments
                | value ->
                    raise (SqlCompilationException("Unsupported INSERT conflict action '" + string value + "'."))
            { InsertConflict.TargetColumns = targetColumns
              Action = action }

        and insertInputOf (source: HsSqlCore.Compiler.Core.Ast.InsertSource) =
            match source with
            | :? HsSqlCore.Compiler.Core.Ast.InsertValuesSource as values ->
                values.Rows
                |> Seq.map (fun row ->
                    row
                    |> Seq.map exprOf
                    |> Seq.toList
                    |> NonEmpty.ofList "insertRow")
                |> Seq.toList
                |> NonEmpty.ofList "insertRows"
                |> InsertInput.Values
            | :? HsSqlCore.Compiler.Core.Ast.InsertQuerySource as query ->
                InsertInput.QuerySource(queryOfStatement query.Query)
            | _ -> failClosed "INSERT source" source

        and statementOf (statement: HsSqlCore.Compiler.Core.Ast.SqlStatement) =
            match statement with
            | :? HsSqlCore.Compiler.Core.Ast.SelectStatement
            | :? HsSqlCore.Compiler.Core.Ast.QueryStatement ->
                Statement.QueryStatement(queryOfStatement statement)

            | :? HsSqlCore.Compiler.Core.Ast.InsertStatement as insert ->
                Statement.InsertStatement
                    { Insert.Target = identifierOf insert.Target.Name
                      Columns = insert.Columns |> Seq.map (singlePart "INSERT column") |> Seq.toList
                      Input = insertInputOf insert.Source
                      Conflict = Option.ofObj insert.Conflict |> Option.map insertConflictOf
                      Returning = insert.Returning |> Seq.map returningItemOf |> Seq.toList }

            | :? HsSqlCore.Compiler.Core.Ast.UpdateStatement as update ->
                Statement.UpdateStatement
                    { Update.Target = identifierOf update.Target.Name
                      Ctes = update.Ctes |> Seq.map cteOf |> Seq.toList
                      TargetAlias = Option.ofObj update.Target.Alias |> Option.map partOf
                      AssignmentItems =
                        update.Assignments
                        |> Seq.map (fun assignment ->
                            { Assignment.Target = identifierOf assignment.Column
                              Value = exprOf assignment.Value })
                        |> Seq.toList
                        |> NonEmpty.ofList "assignments"
                      From =
                        (if update.FromSources.IsDefaultOrEmpty then
                            update.From |> Seq.map (fun source -> source :> HsSqlCore.Compiler.Core.Ast.TableSource)
                         else
                            update.FromSources :> seq<HsSqlCore.Compiler.Core.Ast.TableSource>)
                        |> Seq.map tableSourceOf
                        |> Seq.toList
                      Where = Option.ofObj update.Predicate |> Option.map exprOf
                      Returning = update.Returning |> Seq.map returningItemOf |> Seq.toList }

            | :? HsSqlCore.Compiler.Core.Ast.MergeStatement as merge ->
                let targetAlias =
                    Option.ofObj merge.Target.Alias
                    |> Option.map partOf
                    |> Option.defaultWith (fun () ->
                        raise (SqlCompilationException("MERGE target alias is required by the canonical Core model.")))
                let sourceAlias = partOf merge.SourceAlias
                let sourceColumns =
                    merge.SourceColumns
                    |> Seq.map (singlePart "MERGE source column")
                    |> Seq.toList
                    |> NonEmpty.ofList "merge source columns"
                let sourceValues =
                    merge.SourceValues
                    |> Seq.map exprOf
                    |> Seq.toList
                    |> NonEmpty.ofList "merge source values"
                let matched =
                    match Option.ofObj merge.Matched with
                    | None -> None
                    | Some clause ->
                        match clause.Kind with
                        | HsSqlCore.Compiler.Core.Ast.MergeMatchedActionKind.Delete -> Some MergeDelete
                        | HsSqlCore.Compiler.Core.Ast.MergeMatchedActionKind.Update ->
                            clause.Assignments
                            |> Seq.map (fun assignment ->
                                { Assignment.Target = identifierOf assignment.Column
                                  Value = exprOf assignment.Value })
                            |> Seq.toList
                            |> NonEmpty.ofList "merge update assignments"
                            |> MergeUpdate
                            |> Some
                        | value -> raise (SqlCompilationException("Unsupported MERGE matched action '" + string value + "'."))
                let notMatched =
                    match Option.ofObj merge.NotMatched with
                    | None -> None
                    | Some insert ->
                        Some
                            { MergeInsertAction.InsertColumns =
                                insert.Columns
                                |> Seq.map identifierOf
                                |> Seq.toList
                                |> NonEmpty.ofList "merge insert columns"
                              InsertValues =
                                insert.Values
                                |> Seq.map exprOf
                                |> Seq.toList
                                |> NonEmpty.ofList "merge insert values" }
                Statement.MergeStatement
                    { Merge.Target = identifierOf merge.Target.Name
                      TargetAlias = targetAlias
                      Source =
                        { Alias = sourceAlias
                          SourceColumns = sourceColumns
                          SourceValues = sourceValues }
                      MatchPredicate = exprOf merge.MatchPredicate
                      Matched = matched
                      NotMatched = notMatched }

            | :? HsSqlCore.Compiler.Core.Ast.DeleteStatement as delete ->
                Statement.DeleteStatement
                    { Delete.Target = identifierOf delete.Target.Name
                      Ctes = delete.Ctes |> Seq.map cteOf |> Seq.toList
                      TargetAlias = Option.ofObj delete.Target.Alias |> Option.map partOf
                      Using =
                        (if delete.UsingSources.IsDefaultOrEmpty then
                            delete.Using |> Seq.map (fun source -> source :> HsSqlCore.Compiler.Core.Ast.TableSource)
                         else
                            delete.UsingSources :> seq<HsSqlCore.Compiler.Core.Ast.TableSource>)
                        |> Seq.map tableSourceOf
                        |> Seq.toList
                      Where = Option.ofObj delete.Predicate |> Option.map exprOf
                      Returning = delete.Returning |> Seq.map returningItemOf |> Seq.toList }

            | _ -> failClosed "statement node" statement

        and resolve (node: obj) =
            if Object.ReferenceEquals(node, null) then failClosed "continuation node" node
            match completed.TryGetValue node with
            | true, result -> result
            | _ when scheduling -> raise (LegacySuspension node)
            | _ ->
                let pending = ResizeArray<obj>()
                let active = HashSet<obj>(HashIdentity.Reference)
                pending.Add node
                active.Add node |> ignore
                scheduling <- true
                try
                    while pending.Count > 0 do
                        RewriteResourceBudget.checkpoint ()
                        let last = pending.Count - 1
                        let current = pending.[last]
                        try
                            let result =
                                match current with
                                | :? HsSqlCore.Compiler.Core.Ast.SqlExpr as expression ->
                                    ConvertedExpression(exprOfCore expression)
                                | :? HsSqlCore.Compiler.Core.Ast.SqlStatement as query ->
                                    ConvertedQuery(queryOfStatementCore query)
                                | _ -> failClosed "continuation node" current
                            completed.[current] <- result
                            active.Remove current |> ignore
                            pending.RemoveAt last
                        with :? LegacySuspension as suspension ->
                            let child = suspension.Node
                            if not (active.Add child) then
                                let message = "The public SQL AST contains a cyclic Query/Expr/Source graph."
                                raise (SqlCompilationException(message,
                                    SqlDiagnostic("SQL_COMPILER_AST_CYCLE", SqlDiagnosticStage.Binding,
                                        SqlDiagnosticCategory.Resource, message,
                                        Unchecked.defaultof<SqlDiagnosticSpan>)))
                            pending.Add child
                    completed.[node]
                finally scheduling <- false

        statementOf

    let toParsed (statement: HsSqlCore.Compiler.Core.Ast.SqlStatement) =
        ArgumentNullException.ThrowIfNull(statement)
        try
            Parsed.create
                { Document.Statement = (createConversion ()) statement
                  Span = spanOf statement.Span }
        with
        | :? SqlCompilationException -> reraise()
        | :? ArgumentException as ex ->
            raise (SqlCompilationException(ex.Message, ex))
