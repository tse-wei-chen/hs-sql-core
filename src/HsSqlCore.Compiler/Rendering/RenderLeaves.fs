namespace HsSqlCore.Compiler.Rewrite

open System
open System.Text
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.RenderSupport

/// Provider-specific leaf emission: identifiers, literal bindings and
/// operator spellings. No recursive expression/query traversal or policy.
module internal RenderLeaves =

    let private quotePart (ctx: RenderContext) (part: IdentifierPart) =
        let provider = ctx.Provider
        let value = part.Value
        ctx.CheckDocumentLength(int64 value.Length + 2L)
        let escaped = match provider with MySql -> '`' | SqlServer -> ']' | _ -> '"'
        let mutable length = int64 value.Length + 2L
        let mutable index = 0
        while index < value.Length do
            let finish = min value.Length (index + 256)
            RewriteResourceBudget.charge (int64 (finish - index))
            for position = index to finish - 1 do
                if value.[position] = escaped then length <- length + 1L
            ctx.CheckDocumentLength length
            index <- finish
        // Reserve copied identifier text before case folding / escaping.
        ctx.CheckAppend(0, int length)
        let raw =
            if part.WasQuoted || part.PreserveSpelling then part.Value
            else
                match provider with
                | PostgreSql -> part.Value.ToLowerInvariant()
                | Oracle | Firebird -> part.Value.ToUpperInvariant()
                | _ -> part.Value
        let quoted =
            match provider with
            | MySql -> "`" + raw.Replace("`", "``") + "`"
            | SqlServer -> "[" + raw.Replace("]", "]]" ) + "]"
            | _ -> "\"" + raw.Replace("\"", "\"\"") + "\""
        SqlDocument.ReservedText(ctx, quoted)

    let renderIdentifier ctx identifier =
        identifier |> Identifier.parts |> List.map (quotePart ctx) |> joinDocuments ctx "."
    let renderAlias ctx alias = quotePart ctx alias

    let renderFunctionName (ctx: RenderContext) functionName =
        functionName
        |> FunctionName.parts
        |> List.map (fun part ->
            if part.WasQuoted || part.PreserveSpelling then quotePart ctx part
            else
                ctx.CheckAppend(0, part.Value.Length)
                let value =
                    match ctx.Provider with
                    | PostgreSql | Oracle | Firebird -> part.Value.ToUpperInvariant()
                    | MySql | SqlServer | SQLite -> part.Value
                SqlDocument.ReservedText(ctx, value))
        |> joinDocuments ctx "."
    let quoteSqlLiteral (ctx: RenderContext) (value: string) =
        ctx.CheckDocumentLength(int64 value.Length + 2L)
        let mutable quotedLength = int64 value.Length + 2L
        let mutable needsHex = false
        let mutable index = 0
        while index < value.Length do
            let finish = min value.Length (index + 256)
            RewriteResourceBudget.charge (int64 (finish - index))
            for position = index to finish - 1 do
                let character = value.[position]
                if character = '\'' then quotedLength <- quotedLength + 1L
                if character = '\\' || Char.IsControl(character) then needsHex <- true
            ctx.CheckDocumentLength quotedLength
            index <- finish
        if ctx.Provider = MySql && needsHex then
            ctx.CheckDocumentLength(2L + 2L * int64 value.Length)
            let byteCount = Encoding.UTF8.GetByteCount(value)
            let length = 2L + 2L * int64 byteCount
            ctx.CheckDocumentLength length
            ctx.CheckAppend(0, int length - 2)
            ctx.CheckAppend(0, int length)
            let bytes = Encoding.UTF8.GetBytes(value)
            SqlDocument.ReservedText(ctx, String.Concat("0x", Convert.ToHexString(bytes)))
        else
            if quotedLength > int64 value.Length + 2L then
                ctx.CheckAppend(0, int quotedLength - 2)
            ctx.CheckAppend(0, int quotedLength)
            SqlDocument.ReservedText(ctx, String.Concat("'", value.Replace("'", "''", StringComparison.Ordinal), "'"))

    let tableAliasPrefix = function Oracle -> " " | _ -> " AS "
    let renderTableModifier (ctx: RenderContext) (modifier: TableModifier) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let part = renderAlias ctx
        let alias prefix = function
            | Some value -> prefix + part value
            | None -> doc ctx ""
        let pivotItem = function
            | PivotColumn name -> part name
            | PivotNumber(n, name) -> n.ToString(Globalization.CultureInfo.InvariantCulture) + alias " AS " name
            // Oracle's pivot IN list defines result columns and cannot contain binds.
            | PivotText(value, name) -> quoteSqlLiteral ctx value + alias " AS " name
        let clause =
            match modifier.Clause with
            | MatchRecognize pattern ->
                let argument =
                    match pattern.Measure with
                    | PatternMeasure.CLASSIFIER | PatternMeasure.MATCH_NUMBER -> doc ctx ""
                    | PatternMeasure.FIRST value | PatternMeasure.LAST value
                    | PatternMeasure.PREV value | PatternMeasure.NEXT value -> part value
                let variable = part pattern.Variable
                let variables = List.replicate pattern.Repetitions variable |> joinDocuments ctx " "
                " MATCH_RECOGNIZE (ORDER BY " + part pattern.Order + " MEASURES "
                + pattern.Measure.FunctionName + "(" + argument + ") AS " + part pattern.Output
                + " ALL ROWS PER MATCH PATTERN (" + variables + ") DEFINE " + variable
                + " AS " + part pattern.Column + " > " + ctx.Bind(box pattern.Threshold) + ")"
            | OracleQueryTail _ -> invalidDocument ctx "Expected a query block around this Oracle clause."
            | FactRows -> doc ctx " FACT ROWS"
            | AnalyticView _ -> invalidDocument ctx "Analytic views require a named source."
            | TableSample(method, amount, seed) ->
                let prefix, unit =
                    match method with
                    | SampleMethod.SystemRows -> " TABLESAMPLE SYSTEM (", " ROWS)"
                    // PostgreSQL resolves sampling methods using the function search path.
                    | SampleMethod.System when ctx.Provider = PostgreSql -> " TABLESAMPLE pg_catalog.system (", ")"
                    | SampleMethod.Bernoulli when ctx.Provider = PostgreSql -> " TABLESAMPLE pg_catalog.bernoulli (", ")"
                    | SampleMethod.System when ctx.Provider = SqlServer -> " TABLESAMPLE SYSTEM (", " PERCENT)"
                    | SampleMethod.System -> " TABLESAMPLE SYSTEM (", ")"
                    | SampleMethod.Bernoulli -> " TABLESAMPLE BERNOULLI (", ")"
                    | SampleMethod.Row -> " SAMPLE (", ")"
                    | SampleMethod.Block -> " SAMPLE BLOCK (", ")"
                let repeat =
                    match seed with
                    | None -> doc ctx ""
                    | Some n ->
                        (if ctx.Provider = Oracle then " SEED (" else " REPEATABLE (")
                        + n.ToString(Globalization.CultureInfo.InvariantCulture) + ")"
                prefix + amount.ToString(Globalization.CultureInfo.InvariantCulture) + unit + repeat
            | Pivot(aggregate, measure, key, items) ->
                let columns = items |> NonEmpty.toList |> List.map pivotItem |> joinDocuments ctx ", "
                " PIVOT (" + (string aggregate).ToUpperInvariant() + "(" + part measure
                + ") FOR " + part key + " IN (" + columns + "))"
            | Unpivot(value, key, inputs, includeNulls) ->
                let columns = inputs |> NonEmpty.toList |> List.map part |> joinDocuments ctx ", "
                (if includeNulls then " UNPIVOT INCLUDE NULLS (" else " UNPIVOT (")
                + part value + " FOR " + part key + " IN (" + columns + "))"
        clause + alias (tableAliasPrefix ctx.Provider) modifier.Alias

    let renderAnalyticView ctx input hierarchy (calculation: AnalyticMeasure) output =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let part = renderAlias ctx
        let h = part hierarchy
        let name = calculation.FunctionName
        let expression =
            match calculation with
            | CurrentMember metric ->
                let memberExpr =
                    match metric with
                    | MemberMetric.HIER_POSITION -> "CURRENT MEMBER IN HIER_MEMBER_SET(CURRENT MEMBER)"
                    | MemberMetric.HIER_COUNT -> "HIER_MEMBER_SET(CURRENT MEMBER)"
                    | _ -> "CURRENT MEMBER"
                name + "(" + memberExpr + " WITHIN HIERARCHY " + h + ")"
            | ParentMeasure(measure, leaf) ->
                "CASE WHEN HIER_HAS_CHILDREN(CURRENT MEMBER WITHIN HIERARCHY " + h
                + ") THEN " + part measure + " ELSE " + leaf.ToString(Globalization.CultureInfo.InvariantCulture) + " END"
            | ShareOfParent value -> name + "(" + part value + " HIERARCHY " + h + " PARENT)"
            | AverageRankDescending value ->
                name + "() OVER (HIERARCHY " + h + " ORDER BY " + part value + " DESC)"
            | Difference(value, _, _, offset) ->
                name + "(" + part value + ") OVER (HIERARCHY " + h + " OFFSET "
                + offset.ToString(Globalization.CultureInfo.InvariantCulture) + ")"
        "ANALYTIC VIEW (USING " + renderIdentifier ctx input + " HIERARCHIES (" + h
        + ") ADD MEASURES (" + part output + " AS (" + expression + ")))"

    let private providerName = function
        | PostgreSql -> "Postgres"
        | MySql -> "MySQL"
        | SqlServer -> "MsSqlServer"
        | SQLite -> "Sqlite"
        | Oracle -> "Oracle"
        | Firebird -> "Firebird"

    let providerTool = function
        | PostgreSql -> SqlAgentToolType.Postgres
        | MySql -> SqlAgentToolType.MySQL
        | SqlServer -> SqlAgentToolType.MsSqlServer
        | SQLite -> SqlAgentToolType.Sqlite
        | Oracle -> SqlAgentToolType.Oracle
        | Firebird -> SqlAgentToolType.Firebird

    let capabilityError provider capability =
        "SQL capability '" + capability + "' is not supported by provider " + providerName provider + " for this Core plan."

    let private scalarObject value : obj | null =
        match value with
        | ScalarValue.Null -> null
        | ScalarValue.Boolean value -> box value
        | ScalarValue.Integer value when value >= int64 Int32.MinValue && value <= int64 Int32.MaxValue -> box (int value)
        | ScalarValue.Integer value -> box (decimal value)
        | ScalarValue.Decimal value -> box value
        | ScalarValue.ExactNumeric _ ->
            raise (SqlCompilationException(
                "Exact NUMERIC values require a provider-proven, explicitly cast bound-text parameter."))
        | ScalarValue.Floating value -> box value
        | ScalarValue.Text value -> box value
        | ScalarValue.Date value -> box (value.ToDateTime(TimeOnly.MinValue))
        | ScalarValue.Time value -> box (value.ToTimeSpan())
        | ScalarValue.LocalDateTime value -> box (DateTime.SpecifyKind(value, DateTimeKind.Unspecified))
        | ScalarValue.OffsetDateTime value -> box value
        | ScalarValue.Duration value -> box value
        | ScalarValue.Bytes value -> box value

    let renderLiteral (ctx: RenderContext) value =
        let bind scalar = ctx.Bind(scalarObject scalar)
        match ctx.Provider, value with
        | PostgreSql, ScalarValue.ExactNumeric number ->
            // PostgreSQL's unbounded NUMERIC uses the original verified
            // value in a text parameter; no CLR floating-point conversion.
            "CAST(" + ctx.Bind(box (ExactNumeric.bindingText number)) + " AS NUMERIC)"
        | Oracle, ScalarValue.ExactNumeric number ->
            match ExactNumeric.tryBoundedDecimal 38 38 number with
            | Some(text, precision, scale) ->
                // Oracle's implicit CAST(VARCHAR2 AS NUMBER) depends on
                // NLS_NUMERIC_CHARACTERS. Bind the fixed-decimal lexeme,
                // then parse it with a generated locale-invariant number
                // format before applying the exact NUMBER(p,s) shape.
                let integerPositions = max 1 (precision - scale)
                let format =
                    "FM" + String('9', integerPositions)
                    + (if scale = 0 then "" else "D" + String('9', scale))
                "CAST(TO_NUMBER("
                + ctx.Bind(box text)
                + ", '" + format + "', 'NLS_NUMERIC_CHARACTERS=''.,''') AS NUMBER("
                + string precision + "," + string scale + "))"
            | None ->
                raise (SqlCompilationException(
                    capabilityError ctx.Provider "numeric.exact_literal"
                    + " Exact value exceeds the Oracle NUMBER precision/scale envelope."))
        | Firebird, ScalarValue.ExactNumeric number ->
            // The real Firebird ADO.NET provider converts string-valued
            // NUMERIC parameters through CLR Decimal, which can round or
            // overflow even when the server supports INT128. Bind a typed
            // BigInteger directly to an explicit INT128 input instead.
            // Fractional values remain unsupported until a verified
            // scaled-INT128 parameter representation is available.
            match ExactNumeric.tryBoundedDecimal 38 0 number with
            | Some(text, precision, 0) ->
                let exactInteger =
                    System.Numerics.BigInteger.Parse(
                        text, Globalization.NumberStyles.AllowLeadingSign,
                        Globalization.CultureInfo.InvariantCulture)
                "CAST(CAST(" + ctx.Bind(box exactInteger) + " AS INT128) AS NUMERIC("
                + string precision + ",0))"
            | _ ->
                raise (SqlCompilationException(
                    capabilityError ctx.Provider "numeric.exact_literal"
                    + " Firebird INT128 bindings require exact scale-0 integers, <=38 digits."))
        | (MySql | SqlServer), ScalarValue.ExactNumeric number ->
            // A derived DECIMAL(p,s) must fit *every* nonzero digit, including
            // fractional-leading zeroes and exponent shifts. A plain-decimal
            // string parameter avoids provider-dependent scientific-notation
            // parsing; neither parameter text nor CAST shape is user SQL.
            let maximumPrecision, maximumScale =
                if ctx.Provider = MySql then 65, 30 else 38, 38
            match ExactNumeric.tryBoundedDecimal maximumPrecision maximumScale number with
            | Some(text, precision, scale) ->
                "CAST(" + ctx.Bind(box text) + " AS DECIMAL("
                + string precision + "," + string scale + "))"
            | None ->
                raise (SqlCompilationException(
                    capabilityError ctx.Provider "numeric.exact_literal"
                    + " Exact value exceeds the target DECIMAL precision/scale envelope."))
        | _, ScalarValue.ExactNumeric _ ->
            raise (SqlCompilationException(capabilityError ctx.Provider "numeric.exact_literal"))
        | PostgreSql, ScalarValue.OffsetDateTime offset ->
            ctx.Bind(box (offset.ToUniversalTime()))
        | Firebird, ScalarValue.Text text ->
            if text.Length > 8191 then invalidOp "Firebird string literal exceeds the safe UTF8 VARCHAR limit of 8191 characters."
            let placeholder = bind value
            "CAST(" + placeholder + " AS VARCHAR(" + string (max 1 text.Length) + "))"
        | Firebird, ScalarValue.Boolean _ ->
            "CAST(" + bind value + " AS BOOLEAN)"
        | Firebird, ScalarValue.Integer integer when integer >= int64 Int32.MinValue && integer <= int64 Int32.MaxValue ->
            "CAST(" + bind value + " AS INTEGER)"
        | Firebird, ScalarValue.Integer _ ->
            "CAST(" + bind value + " AS BIGINT)"
        | Firebird, ScalarValue.Decimal decimalValue ->
            "CAST(" + bind value + " AS " + SqlFirebirdDecimalCapabilityRules.FirebirdCastType(decimalValue) + ")"
        | Firebird, ScalarValue.Floating _ ->
            "CAST(" + bind value + " AS DOUBLE PRECISION)"
        | Firebird, ScalarValue.Date _ ->
            "CAST(" + bind value + " AS DATE)"
        | Firebird, ScalarValue.Time _ ->
            "CAST(" + bind value + " AS TIME)"
        | Firebird, ScalarValue.LocalDateTime _ ->
            "CAST(" + bind value + " AS TIMESTAMP)"
        | Firebird, ScalarValue.OffsetDateTime _ ->
            "CAST(" + bind value + " AS TIMESTAMP WITH TIME ZONE)"
        | _ -> bind value

    let renderOracleRows (ctx: RenderContext) (rows: OracleRowExpression) alias =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let part = renderAlias ctx
        let name = renderIdentifier ctx
        let number (n: int64) = n.ToString(Globalization.CultureInfo.InvariantCulture)
        let expression =
            match rows with
            | MiningRows(kind, model, x, y) ->
                "TABLE(" + (string kind) + "(" + name model + " USING " + name x + ", " + name y + "))"
            | PowerRows(collection, cardinality) ->
                let size = cardinality |> Option.map (fun n -> ", " + number n) |> Option.defaultValue (doc ctx "")
                "TABLE(" + rows.FunctionName + "(" + name collection + size + "))"
            | JsonNumberRows(json, output) ->
                "JSON_TABLE(" + renderLiteral ctx (ScalarValue.Text json)
                + ", '$[*]' COLUMNS (" + part output + " NUMBER PATH '$'))"
            | GraphBindings(graph, vertex, edge, endpoint, maximum, output) ->
                "GRAPH_TABLE (" + name graph + " MATCH (" + part vertex + ") (-[" + part edge + "]->("
                + part endpoint + ")){1," + number maximum + "} COLUMNS (BINDING_COUNT("
                + part endpoint + ") AS " + part output + "))"
        expression + " " + part alias

    let renderOracleClause (ctx: RenderContext) (clause: OracleQueryClause) =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let part = renderAlias ctx
        let bind n = renderLiteral ctx (ScalarValue.Integer n)
        let number (n: int64) = n.ToString(Globalization.CultureInfo.InvariantCulture)
        match clause with
        | QualifyRowNumber(order, position) ->
            " QUALIFY ROW_NUMBER() OVER (ORDER BY " + renderIdentifier ctx order + ") = " + bind position
        | HierarchyPath(root, value, prior, parent) ->
            " START WITH " + part root + " = " + bind value + " CONNECT BY PRIOR " + part prior + " = " + part parent
        | CellModel(dimension, measure, index, rule) ->
            let cell = part measure + "[" + number index + "]"
            let head =
                " MODEL DIMENSION BY (" + part dimension + ") MEASURES (" + part measure + ") RULES "
            match rule with
            | DimensionValue -> head + "(" + cell + " = CV(" + part dimension + "))"
            | Presence(_, yes, no) ->
                head + "(" + cell + " = " + clause.FunctionName + "(" + cell + ", " + bind yes + ", " + bind no + "))"
            | PreviousUntil(count, stop, increment) ->
                head + "ITERATE (" + number count + ") UNTIL (PREVIOUS(" + cell + ") = " + bind stop
                + ") (" + cell + " = " + cell + " + " + bind increment + ")"

    let renderLikeEscape provider escape =
        let value = LikeEscape.value escape
        let escaped = (string value).Replace("'", "''", StringComparison.Ordinal)
        match value, provider with
        | '\\', PostgreSql -> "E'\\\\'"
        | '\\', MySql -> "CHAR(92)"
        | _ -> "'" + escaped + "'"

    let binaryText = function
        | BinaryOperator.Add -> "+" | BinaryOperator.Subtract -> "-" | BinaryOperator.Multiply -> "*"
        | BinaryOperator.Divide -> "/" | BinaryOperator.Modulo -> "%" | BinaryOperator.Concat -> "||"
        | BinaryOperator.Equal -> "=" | BinaryOperator.NotEqual -> "<>" | BinaryOperator.GreaterThan -> ">"
        | BinaryOperator.LessThan -> "<" | BinaryOperator.GreaterThanOrEqual -> ">=" | BinaryOperator.LessThanOrEqual -> "<="
        | BinaryOperator.DistinctFrom -> "IS DISTINCT FROM" | BinaryOperator.NotDistinctFrom -> "IS NOT DISTINCT FROM"
        | BinaryOperator.And -> "AND" | BinaryOperator.Or -> "OR"

    let joinText = function
        | JoinKind.Inner -> "INNER JOIN" | JoinKind.Left -> "LEFT JOIN" | JoinKind.Right -> "RIGHT JOIN"
        | JoinKind.Full -> "FULL OUTER JOIN" | JoinKind.Cross -> "CROSS JOIN"

    let naturalJoinText = function
        | OnJoinKind.Inner -> "NATURAL JOIN"
        | OnJoinKind.Left -> "NATURAL LEFT JOIN"
        | OnJoinKind.Right -> "NATURAL RIGHT JOIN"
        | OnJoinKind.Full -> "NATURAL FULL OUTER JOIN"

    let setText provider operator =
        match provider, operator with
        | Oracle, SetOperator.Except -> "MINUS"
        | Oracle, SetOperator.ExceptAll -> "MINUS ALL"
        | _, SetOperator.Union -> "UNION"
        | _, SetOperator.UnionAll -> "UNION ALL"
        | _, SetOperator.Intersect -> "INTERSECT"
        | _, SetOperator.IntersectAll -> "INTERSECT ALL"
        | _, SetOperator.Except -> "EXCEPT"
        | _, SetOperator.ExceptAll -> "EXCEPT ALL"

    let frameBoundText = function
        | WindowFrameBound.UnboundedPreceding -> "UNBOUNDED PRECEDING"
        | WindowFrameBound.Preceding value -> string (FrameOffset.value value) + " PRECEDING"
        | WindowFrameBound.CurrentRow -> "CURRENT ROW"
        | WindowFrameBound.Following value -> string (FrameOffset.value value) + " FOLLOWING"
        | WindowFrameBound.UnboundedFollowing -> "UNBOUNDED FOLLOWING"
