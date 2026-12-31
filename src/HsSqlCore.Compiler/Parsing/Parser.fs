namespace HsSqlCore.Compiler.Rewrite

open System
open System.Globalization
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlParsing
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.RewriteLexer
open HsSqlCore.Compiler.Rewrite.Typestate
open HsSqlCore.Compiler.Rewrite.SourceDialectConfig
open HsSqlCore.Compiler.Rewrite.ParserState
open HsSqlCore.Compiler.Rewrite.ParserPrimitives
open HsSqlCore.Compiler.Rewrite.ParserTypedLiterals

module internal RewriteParser =

    // Oracle MINUS is a contextual set-boundary operator. Do not reserve
    // an identifier token in the five other source dialects.
    let private isOracleMinusSet (cursor: Cursor) =
        match cursor.Current.Kind with
        | Identifier(value, false) when cursor.Dialect = SourceDialect.Oracle ->
            value.Equals("MINUS", StringComparison.OrdinalIgnoreCase)
        | _ -> false

    let private acceptOracleWord (cursor: Cursor) (word: string) =
        match cursor.Current.Kind with
        | Identifier(raw, false) | Keyword raw when raw.Equals(word, StringComparison.OrdinalIgnoreCase) ->
            cursor.Advance()
            true
        | _ -> false

    let private oracleExpression name arguments =
        FunctionCall
            { Name = FunctionName.create name
              Arguments = arguments
              IsDistinct = false
              AggregateOrderBy = []
              AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
              AggregateSeparator = None }

    let private expectOracleWord cursor word =
        if not (acceptOracleWord cursor word) then fail cursor.Current ("Expected " + word)

    let rec private parseExpression (cursor: Cursor) : Expr =
        RewriteResourceBudget.checkpoint ()
        let boundary = ExpressionBoundary cursor.Position
        match cursor.CompletedBoundaries.TryGetValue boundary with
        | true, ExpressionResult(value, finish) -> cursor.Position <- finish; value
        | _ when cursor.SchedulingBoundaries && not cursor.EvaluatingExpression ->
            // Shallow expressions in a scheduled Query can finish inline.
            // Any child Expr/Query suspends before entering another grammar
            // frame; only its source-position continuation is retained.
            cursor.EvaluatingExpression <- true
            try
                RewriteStackSafety.parse cursor.Current.Start
                let value = parseOr cursor
                cursor.CompletedBoundaries.[boundary] <- ExpressionResult(value, cursor.Position)
                value
            finally cursor.EvaluatingExpression <- false
        | _ ->
            match resolveBoundary cursor boundary with
            | ExpressionResult(value, _) -> value
            | _ -> invalidOp "Expression continuation produced a Query."

    and private resolveBoundary (cursor: Cursor) boundary =
        RewriteResourceBudget.checkpoint ()
        let resume = function
            | (ExpressionResult(_, finish) | QueryResult(_, finish)) as result ->
                cursor.Position <- finish
                result
        match cursor.CompletedBoundaries.TryGetValue boundary with
        | true, result -> resume result
        | _ when cursor.SchedulingBoundaries -> raise (BoundarySuspension boundary)
        | _ ->
            let pending = ResizeArray<ParseBoundary>()
            pending.Add boundary
            cursor.SchedulingBoundaries <- true
            try
                while pending.Count > 0 do
                    RewriteResourceBudget.checkpoint ()
                    let last = pending.Count - 1
                    let current = pending.[last]
                    cursor.Position <-
                        match current with
                        | ExpressionBoundary position | PositionNeedleBoundary position
                        | QueryBoundary position -> position
                    try
                        let result =
                            match current with
                            | ExpressionBoundary _ ->
                                RewriteStackSafety.parse cursor.Current.Start
                                cursor.EvaluatingExpression <- true
                                let expression = parseOr cursor
                                ExpressionResult(expression, cursor.Position)
                            | PositionNeedleBoundary _ ->
                                // IN separates POSITION operands here. Parse up to comparison
                                // precedence, scheduling nested calls on the same work stack.
                                RewriteStackSafety.parse cursor.Current.Start
                                cursor.EvaluatingExpression <- true
                                let needle = parseAdd cursor
                                ExpressionResult(needle, cursor.Position)
                            | QueryBoundary _ ->
                                cursor.EvaluatingExpression <- false
                                let query = parseQueryCore cursor
                                QueryResult(query, cursor.Position)
                        cursor.CompletedBoundaries.[current] <- result
                        pending.RemoveAt last
                    with :? BoundarySuspension as suspension ->
                        // Retry only the suspended grammar prefix after the
                        // child completes. Completed children are O(1) cache
                        // resumes. Token advances still charge actual work,
                        // including any replay, to the same compilation quota.
                        pending.Add suspension.Boundary
                resume cursor.CompletedBoundaries.[boundary]
            finally
                cursor.EvaluatingExpression <- false
                cursor.SchedulingBoundaries <- false

    and private parseOr (cursor: Cursor) =
        let start = cursor.Current.Start
        let mutable left = parseAnd cursor
        while acceptKeyword "OR" cursor do left <- Binary(BinaryOperator.Or, left, parseAnd cursor)
        markExpr start cursor left

    and private parseAnd (cursor: Cursor) =
        let start = cursor.Current.Start
        let mutable left = parseNot cursor
        while acceptKeyword "AND" cursor do left <- Binary(BinaryOperator.And, left, parseNot cursor)
        markExpr start cursor left

    and private parseNot (cursor: Cursor) =
        let start = cursor.Current.Start
        let mutable negations = 0
        while acceptKeyword "NOT" cursor do
            negations <- negations + 1

        let predicate = parseComparison cursor
        // SQL three-valued logic obeys NOT (NOT x) = x, including UNKNOWN.
        // Collapsing an even prefix chain avoids both recursive parser calls
        // and an arbitrarily deep Unary AST that Binder/Renderer must traverse.
        // Preserve the complete source span for diagnostics and inspection.
        if negations = 0 then predicate
        elif negations % 2 = 0 then markExpr start cursor predicate
        else Unary(UnaryOperator.Not, predicate) |> markExpr start cursor

    and private parseComparison (cursor: Cursor) =
        let start = cursor.Current.Start
        let left = parseAdd cursor
        let result =
            match cursor.Current.Kind with
            | Operator "=" -> cursor.Advance(); Binary(BinaryOperator.Equal, left, parseAdd cursor)
            | Operator "<>" | Operator "!=" -> cursor.Advance(); Binary(BinaryOperator.NotEqual, left, parseAdd cursor)
            | Operator ">" -> cursor.Advance(); Binary(BinaryOperator.GreaterThan, left, parseAdd cursor)
            | Operator "<" -> cursor.Advance(); Binary(BinaryOperator.LessThan, left, parseAdd cursor)
            | Operator ">=" -> cursor.Advance(); Binary(BinaryOperator.GreaterThanOrEqual, left, parseAdd cursor)
            | Operator "<=" -> cursor.Advance(); Binary(BinaryOperator.LessThanOrEqual, left, parseAdd cursor)
            | Operator "<=>" ->
                let token = cursor.Current
                requireSourceCapability token cursor.SourceMySqlNullSafeEqualitySyntax
                cursor.Advance()
                Binary(BinaryOperator.NotDistinctFrom, left, parseAdd cursor)
            | Operator "~"
            | Operator "!~" ->
                let token = cursor.Current
                let negated = isOperator "!~" token
                let spelling = if negated then "!~" else "~"
                requireRegexSourceDialect cursor token SourceDialect.PostgreSql ("PostgreSQL '" + spelling + "'")
                cursor.Advance()
                let regex = RegexMatch(left, parseAdd cursor)
                if negated then Unary(UnaryOperator.Not, regex) else regex
            | Identifier(value, false)
                when value.Equals("REGEXP", StringComparison.OrdinalIgnoreCase)
                     || value.Equals("RLIKE", StringComparison.OrdinalIgnoreCase) ->
                let token = cursor.Current
                requireRegexSourceDialect cursor token SourceDialect.MySql ("MySQL " + value.ToUpperInvariant())
                cursor.Advance()
                RegexMatch(left, parseAdd cursor)
            | _ when cursor.Dialect = SourceDialect.Oracle && acceptOracleWord cursor "SUBMULTISET" ->
                expectOracleWord cursor "OF"
                oracleExpression "SUBMULTISET" [left; parseAdd cursor; Literal(ScalarValue.Text "OF")]
            | Keyword "LIKE" -> cursor.Advance(); parseLikeTail cursor left false false
            | Keyword "ILIKE" ->
                requireSourceCapability cursor.Current cursor.SourceExpressions.ILike
                cursor.Advance()
                parseLikeTail cursor left false true
            | Keyword "IS" ->
                let token = cursor.Current
                cursor.Advance()
                let negated = acceptKeyword "NOT" cursor
                if acceptKeyword "DISTINCT" cursor then
                    requireSourceCapability token cursor.SourceDistinctFromSyntax
                    expectKeyword "FROM" cursor
                    let operator =
                        if negated then BinaryOperator.NotDistinctFrom
                        else BinaryOperator.DistinctFrom
                    Binary(operator, left, parseAdd cursor)
                elif cursor.Dialect = SourceDialect.Oracle && acceptOracleWord cursor "JSON" then
                    expectOracleWord cursor "STRICT"
                    let predicate =
                        FunctionCall
                            { Name = FunctionName.create "IS_JSON_STRICT"
                              Arguments = [left]
                              IsDistinct = false
                              AggregateOrderBy = []
                              AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                              AggregateSeparator = None }
                    if negated then Unary(UnaryOperator.Not, predicate) else predicate
                else
                    expectKeyword "NULL" cursor
                    IsNull(left, negated)
            | Keyword "IN" -> cursor.Advance(); parseInTail cursor left false
            | Keyword "BETWEEN" -> cursor.Advance(); parseBetweenTail cursor left false
            | Keyword "NOT" when isKeyword "IN" (cursor.Peek 1) -> cursor.Advance(); cursor.Advance(); parseInTail cursor left true
            | Keyword "NOT" when isKeyword "BETWEEN" (cursor.Peek 1) -> cursor.Advance(); cursor.Advance(); parseBetweenTail cursor left true
            | Keyword "NOT" when isMySqlRegexOperator (cursor.Peek 1) ->
                let token = cursor.Peek 1
                let spelling =
                    match token.Kind with
                    | Identifier(value, false) -> value.ToUpperInvariant()
                    | _ -> invalidOp "MySQL regex operator guard admitted a non-identifier token."
                requireRegexSourceDialect cursor token SourceDialect.MySql ("MySQL NOT " + spelling)
                cursor.Advance()
                cursor.Advance()
                Unary(UnaryOperator.Not, RegexMatch(left, parseAdd cursor))
            | Keyword "NOT" when isKeyword "LIKE" (cursor.Peek 1) -> cursor.Advance(); cursor.Advance(); parseLikeTail cursor left true false
            | Keyword "NOT" when isKeyword "ILIKE" (cursor.Peek 1) ->
                requireSourceCapability cursor.Current cursor.SourceExpressions.ILike
                cursor.Advance()
                cursor.Advance()
                parseLikeTail cursor left true true
            | _ -> left
        markExpr start cursor result

    and private parseLikeTail cursor value negated caseInsensitive =
        let pattern = parseAdd cursor
        let hasExplicitEscape = acceptKeyword "ESCAPE" cursor
        if cursor.MySqlNoBackslashEscapes && not hasExplicitEscape then
            fail cursor.Current
                "MySQL source profile declares NO_BACKSLASH_ESCAPES; LIKE requires an explicit single-character ESCAPE so source semantics remain fail-closed"
        let escape =
            if not hasExplicitEscape then
                None
            else
                let token = cursor.Take()
                match token.Kind with
                | StringLiteral text when text.Length = 1 && not (Char.IsControl(text[0])) ->
                    Some(LikeEscape.create text[0])
                | StringLiteral _ ->
                    fail token "LIKE ESCAPE requires exactly one non-control character"
                | _ ->
                    fail token "LIKE ESCAPE requires a single-character string literal in the portable Core grammar"
        Like(value, pattern, escape, negated, caseInsensitive)

    and private parseInTail cursor value negated =
        expectSymbol '(' cursor
        if isKeyword "SELECT" cursor.Current || isKeyword "WITH" cursor.Current then
            let query = parseQuery cursor
            expectSymbol ')' cursor
            InSubquery(value, query, negated)
        else
            if acceptSymbol ')' cursor then fail cursor.Current "IN list cannot be empty"
            let items = ResizeArray<Expr>()
            items.Add(parseExpression cursor)
            while acceptSymbol ',' cursor do items.Add(parseExpression cursor)
            expectSymbol ')' cursor
            InList(value, items |> Seq.toList |> NonEmpty.ofList "items", negated)

    and private parseBetweenTail cursor value negated =
        let lower = parseAdd cursor
        expectKeyword "AND" cursor
        let upper = parseAdd cursor
        Between(value, lower, upper, negated)

    and private parseAdd (cursor: Cursor) =
        let start = cursor.Current.Start
        let mutable left = parseMultiply cursor
        let mutable keepGoing = true
        while keepGoing do
            match cursor.Current.Kind with
            | Operator "+" -> cursor.Advance(); left <- Binary(BinaryOperator.Add, left, parseMultiply cursor)
            | Operator "-" -> cursor.Advance(); left <- Binary(BinaryOperator.Subtract, left, parseMultiply cursor)
            | Operator "||" ->
                if cursor.Dialect = SourceDialect.MySql then
                    let message =
                        match SqlConcatCapabilityRules.SourceSemanticValidationError(SqlAgentToolType.MySQL) with
                        | null -> "MySQL '||' semantics require an explicit PIPES_AS_CONCAT or ANSI source-session contract."
                        | value -> value
                    raise (SqlCompilationException(message))
                cursor.Advance()
                left <- Binary(BinaryOperator.Concat, left, parseMultiply cursor)
            | _ -> keepGoing <- false
        markExpr start cursor left

    and private parseMultiply cursor =
        let start = cursor.Current.Start
        let mutable left = parseProfiledConcat cursor
        let mutable keepGoing = true
        while keepGoing do
            match cursor.Current.Kind with
            | Operator "*" -> cursor.Advance(); left <- Binary(BinaryOperator.Multiply, left, parseProfiledConcat cursor)
            | Operator "/" -> cursor.Advance(); left <- Binary(BinaryOperator.Divide, left, parseProfiledConcat cursor)
            | Operator "%" -> cursor.Advance(); left <- Binary(BinaryOperator.Modulo, left, parseProfiledConcat cursor)
            | _ -> keepGoing <- false
        markExpr start cursor left

    and private parseProfiledConcat cursor =
        let start = cursor.Current.Start
        let mutable left = parseUnary cursor
        if cursor.Dialect = SourceDialect.MySql && cursor.MySqlPipesAsConcat then
            while acceptOperator "||" cursor do
                left <- Binary(BinaryOperator.Concat, left, parseUnary cursor)
        markExpr start cursor left

    and private tryParsePostfixCast (cursor: Cursor) (expression: Expr) =
        if not (isOperator "::" cursor.Current) then None
        else
            let token = cursor.Current
            if cursor.Dialect <> SourceDialect.PostgreSql then
                let finish = token.Start + max token.Length 1
                let message =
                    "PostgreSQL '::' CAST shorthand is not valid for source dialect "
                    + sourceDialectName cursor.Dialect
                    + "; use CAST(... AS ...). Position "
                    + string token.Start + ", span ["
                    + string token.Start + ".." + string finish + ")."
                raise (
                    SqlParseException(
                        message,
                        tokenDiagnostic
                            "SQL_SOURCE_DIALECT_SYNTAX"
                            SqlDiagnosticStage.SourceValidation
                            SqlDiagnosticCategory.DialectSyntax
                            token
                            message))
            cursor.Advance()
            let target = parsePostfixCastType cursor
            Some(applyTypedCast cursor expression target)

    and private parsePostgresJsonSelector (cursor: Cursor) =
        let token = cursor.Current
        match token.Kind with
        | StringLiteral value ->
            if value.IndexOf(' ') >= 0 then
                fail token "PostgreSQL JSON property selector cannot contain NUL"
            cursor.Advance()
            PostgresJsonProperty value
        | IntegerLiteral value when value >= int64 Int32.MinValue && value <= int64 Int32.MaxValue ->
            cursor.Advance()
            PostgresJsonArrayIndex(int value)
        | Operator "-" ->
            let magnitude = cursor.Peek 1
            match magnitude.Kind with
            | IntegerLiteral value when value <= int64 Int32.MaxValue + 1L ->
                cursor.Advance()
                cursor.Advance()
                PostgresJsonArrayIndex(int (-value))
            | _ -> fail token "PostgreSQL JSON array selector requires a 32-bit integer"
        | _ -> fail token "PostgreSQL JSON ->/->> requires a text property key or 32-bit integer array index"

    and private parseUnary cursor =
        // Prefix +/- chains are right-associative, but they do not need a
        // recursive parseUnary call per operator. Preserve signed numeric
        // literal folding (and its postfix CAST handling) at the innermost
        // sign before rebuilding outer SourceSpan-wrapped unary nodes.
        let signs = ResizeArray<struct (int * UnaryOperator)>()
        let mutable scanning = true
        while scanning do
            match cursor.Current.Kind with
            | Operator "-" ->
                let token = cursor.Take()
                signs.Add(struct (token.Start, UnaryOperator.Negate))
            | Operator "+" ->
                let token = cursor.Take()
                signs.Add(struct (token.Start, UnaryOperator.Positive))
            | _ -> scanning <- false
        if signs.Count = 0 then
            parsePostfix cursor
        else
            let struct (start, innermost) = signs.[signs.Count - 1]
            let inner =
                match cursor.Current.Kind with
                | IntegerLiteral value ->
                    cursor.Advance()
                    let signed = if innermost = UnaryOperator.Negate then -value else value
                    let mutable expression = Literal(ScalarValue.Integer signed)
                    let mutable scanningCast = true
                    while scanningCast do
                        match tryParsePostfixCast cursor expression with
                        | Some casted -> expression <- casted
                        | None -> scanningCast <- false
                    expression
                | DecimalLiteral value ->
                    cursor.Advance()
                    let signed = if innermost = UnaryOperator.Negate then -value else value
                    let mutable expression = Literal(ScalarValue.Decimal signed)
                    let mutable scanningCast = true
                    while scanningCast do
                        match tryParsePostfixCast cursor expression with
                        | Some casted -> expression <- casted
                        | None -> scanningCast <- false
                    expression
                | ExactNumericLiteral text ->
                    cursor.Advance()
                    let value = ExactNumeric.create text
                    let signed =
                        if innermost = UnaryOperator.Negate then ExactNumeric.negate value
                        else value
                    let mutable expression = Literal(ScalarValue.ExactNumeric signed)
                    let mutable scanningCast = true
                    while scanningCast do
                        match tryParsePostfixCast cursor expression with
                        | Some casted -> expression <- casted
                        | None -> scanningCast <- false
                    expression
                | _ ->
                    markExpr start cursor (Unary(innermost, parsePostfix cursor))
            let mutable expression = inner
            for index = signs.Count - 2 downto 0 do
                let struct (start, operation) = signs.[index]
                expression <- markExpr start cursor (Unary(operation, expression))
            expression

    and private parsePostfix cursor =
        let directFunctionSyntax =
            let nextIsCall = isSymbol '(' (cursor.Peek 1)
            match cursor.Current.Kind with
            | Identifier _ -> nextIsCall
            | Keyword "LEFT"
            | Keyword "RIGHT"
            | Keyword "TIME"
            | Keyword "TIMESTAMP" -> nextIsCall
            | Keyword value when isContextualIdentifierKeyword value -> nextIsCall
            | _ -> false

        let mutable expression = parsePrimary cursor
        let mutable scanning = true
        let mutable withinSeen = false
        let mutable filterSeen = false
        let mutable overSeen = false
        let mutable castSeen = false
        let mutable nullTreatment = WindowNullTreatment.DefaultNullTreatment

        while scanning do
            match cursor.Current.Kind with
            | _ when cursor.Dialect = SourceDialect.Oracle && acceptOracleWord cursor "COLLATE" ->
                let collation =
                    if acceptOracleWord cursor "BINARY_CI" then "BINARY_CI"
                    elif acceptOracleWord cursor "BINARY" then "BINARY"
                    else fail cursor.Current "Expected BINARY or BINARY_CI"
                expression <- oracleExpression "COLLATE" [expression; Literal(ScalarValue.Text collation); Literal(ScalarValue.Text "COLLATE")]
            | Operator "->"
            | Operator "->>" ->
                let operatorToken = cursor.Current
                let textResult = isOperator "->>" operatorToken
                match cursor.Dialect with
                | SourceDialect.MySql ->
                    let spelling = if textResult then "'->>'" else "'->'"
                    requireMySqlJsonArrowSourceDialect cursor operatorToken spelling
                    requireSourceParseCapability operatorToken
                        (if textResult then cursor.SourceMySqlJsonTextArrowSyntax else cursor.SourceMySqlJsonArrowSyntax)
                    match Expr.unspan expression with
                    | Column _ -> ()
                    | _ ->
                        rejectSourceParseCapability
                            operatorToken
                            "SQL capability 'json.operator.mysql_arrow' requires the MySQL source left operand to be a JSON column identifier; general expression operands are not admitted by the proven source grammar."
                    cursor.Advance()
                    let pathToken = cursor.Take()
                    let pathExpression =
                        match pathToken.Kind with
                        | StringLiteral path ->
                            Literal(ScalarValue.Text path)
                            |> Expr.withSpan { Start = pathToken.Start; Length = pathToken.Length }
                        | _ -> fail pathToken "MySQL JSON -> requires a string-literal JSON path"
                    let extracted =
                        { Name = FunctionName.create "JSON_EXTRACT"
                          Arguments = [ expression; pathExpression ]
                          IsDistinct = false
                          AggregateOrderBy = []
                          AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                          AggregateSeparator = None }
                    expression <-
                        if textResult then
                            FunctionCall
                                { extracted with
                                    Name = FunctionName.create "JSON_UNQUOTE"
                                    Arguments = [ FunctionCall extracted ] }
                        else FunctionCall extracted
                | SourceDialect.PostgreSql ->
                    requireSourceParseCapability operatorToken cursor.SourcePostgresJsonArrowSyntax
                    cursor.Advance()
                    expression <-
                        PostgresJsonAccess(
                            expression,
                            parsePostgresJsonSelector cursor,
                            if textResult then TextResult else JsonResult)
                | _ ->
                    let finish = operatorToken.Start + max operatorToken.Length 1
                    let message =
                        "JSON arrow operator "
                        + (if textResult then "'->>'" else "'->'")
                        + " is not valid for source dialect "
                        + sourceDialectName cursor.Dialect
                        + " in the Core source profile. Position "
                        + string operatorToken.Start
                        + ", span ["
                        + string operatorToken.Start
                        + ".."
                        + string finish
                        + ")."
                    raise (
                        SqlParseException(
                            message,
                            tokenDiagnostic
                                "SQL_SOURCE_DIALECT_SYNTAX"
                                SqlDiagnosticStage.SourceValidation
                                SqlDiagnosticCategory.DialectSyntax
                                operatorToken
                                message))
            | Operator "::" ->
                match tryParsePostfixCast cursor expression with
                | Some casted ->
                    expression <- casted
                    castSeen <- true
                | None ->
                    scanning <- false
            | Keyword "WITHIN" ->
                if not directFunctionSyntax then
                    fail cursor.Current "WITHIN GROUP must directly modify a function call"
                if withinSeen || filterSeen || overSeen || castSeen then
                    fail cursor.Current "WITHIN GROUP must precede FILTER, OVER, and postfix CAST"
                cursor.Advance()
                expectKeyword "GROUP" cursor
                expectSymbol '(' cursor
                let ordering : OrderBy list = parseOrderBy false cursor
                if ordering.IsEmpty then fail cursor.Current "WITHIN GROUP requires ORDER BY"
                expectSymbol ')' cursor
                match expression with
                | FunctionCall call when call.AggregateOrderBy.IsEmpty ->
                    expression <-
                        FunctionCall
                            { call with
                                AggregateOrderBy = ordering
                                AggregateOrderSyntax = AggregateOrderSyntax.WithinGroupAggregateOrder }
                    withinSeen <- true
                | FunctionCall _ ->
                    fail cursor.Current "Aggregate ordering cannot be specified more than once"
                | _ ->
                    fail cursor.Current "WITHIN GROUP must modify a function call"
            | Keyword "FILTER" ->
                if not directFunctionSyntax then
                    fail cursor.Current "FILTER must directly modify a function call"
                if filterSeen || overSeen || castSeen then
                    fail cursor.Current "FILTER must appear at most once and before OVER or postfix CAST"
                match expression with
                | FunctionCall _ ->
                    cursor.Advance()
                    expectSymbol '(' cursor
                    expectKeyword "WHERE" cursor
                    let predicate = parseExpression cursor
                    expectSymbol ')' cursor
                    expression <- FilteredAggregate(expression, predicate)
                    filterSeen <- true
                | _ ->
                    fail cursor.Current "FILTER must modify a function call"
            | Keyword modifier
            | Identifier(modifier, false)
                when (modifier.Equals("IGNORE", StringComparison.OrdinalIgnoreCase)
                      || modifier.Equals("RESPECT", StringComparison.OrdinalIgnoreCase))
                     && (match (cursor.Peek 1).Kind with
                         | Keyword next
                         | Identifier(next, false) ->
                             next.Equals("NULLS", StringComparison.OrdinalIgnoreCase)
                             || next.Equals("OVER", StringComparison.OrdinalIgnoreCase)
                         | _ -> false) ->
                if not directFunctionSyntax || overSeen || castSeen
                   || nullTreatment <> WindowNullTreatment.DefaultNullTreatment then
                    fail cursor.Current "Window null treatment must occur once after a supported window function and before OVER."
                let token = cursor.Current
                let treatment =
                    match token.Kind with
                    | Keyword value
                    | Identifier(value, false) when value.Equals("IGNORE", StringComparison.OrdinalIgnoreCase) ->
                        WindowNullTreatment.IgnoreNulls
                    | _ -> WindowNullTreatment.RespectNulls
                match Expr.unspan expression with
                | FunctionCall call
                    when not call.IsDistinct
                         && not (FunctionName.requiresNativeIdentifierSemantics call.Name)
                         && (String.Equals(FunctionName.value call.Name, "LAG", StringComparison.OrdinalIgnoreCase)
                             || String.Equals(FunctionName.value call.Name, "LEAD", StringComparison.OrdinalIgnoreCase)
                             || String.Equals(FunctionName.value call.Name, "FIRST_VALUE", StringComparison.OrdinalIgnoreCase)
                             || String.Equals(FunctionName.value call.Name, "LAST_VALUE", StringComparison.OrdinalIgnoreCase)) ->
                    match cursor.Dialect with
                    | SourceDialect.SqlServer | SourceDialect.Oracle -> ()
                    | _ -> fail token "SQL capability 'window.null_treatment' is not valid for this source dialect."
                    cursor.Advance()
                    match cursor.Current.Kind with
                    | Keyword value
                    | Identifier(value, false) when value.Equals("NULLS", StringComparison.OrdinalIgnoreCase) ->
                        cursor.Advance()
                    | _ -> fail cursor.Current "IGNORE/RESPECT requires NULLS."
                    nullTreatment <- treatment
                | _ -> fail token "SQL capability 'window.null_treatment' requires LAG, LEAD, FIRST_VALUE or LAST_VALUE."
            | Keyword "OVER" ->
                if not directFunctionSyntax then
                    fail cursor.Current "OVER must directly modify a function call or its FILTER result"
                if overSeen || castSeen then
                    fail cursor.Current "OVER must appear at most once and before postfix CAST"
                match expression with
                | FunctionCall _
                | FilteredAggregate _ ->
                    cursor.Advance()
                    let window = parseWindow cursor
                    expression <- Windowed(expression, { window with NullTreatment = nullTreatment })
                    overSeen <- true
                | _ ->
                    fail cursor.Current "OVER must modify a function call or FILTER result"
            | _ ->
                scanning <- false
        if nullTreatment <> WindowNullTreatment.DefaultNullTreatment && not overSeen then
            fail cursor.Current "SQL capability 'window.null_treatment' requires OVER after IGNORE/RESPECT NULLS."
        expression

    and private parseWindow cursor =
        expectSymbol '(' cursor
        let partitions = ResizeArray<Expr>()
        if acceptKeyword "PARTITION" cursor then
            expectKeyword "BY" cursor
            partitions.Add(parseExpression cursor)
            while acceptSymbol ',' cursor do partitions.Add(parseExpression cursor)
        let orderBy = parseOrderBy false cursor
        // GROUPS is a soft keyword: do not make existing identifiers named
        // groups reserved across the six source dialects.
        let groupsToken =
            match cursor.Current.Kind with
            | Identifier(name, false) when name.Equals("GROUPS", StringComparison.OrdinalIgnoreCase) -> true
            | _ -> false
        let frame =
            if isKeyword "ROWS" cursor.Current || isKeyword "RANGE" cursor.Current || groupsToken then
                let frameToken = cursor.Current
                let unit =
                    if acceptKeyword "ROWS" cursor then WindowFrameUnit.Rows
                    elif acceptKeyword "RANGE" cursor then WindowFrameUnit.Range
                    else
                        let token = cursor.Current
                        match cursor.Dialect with
                        | SourceDialect.PostgreSql | SourceDialect.SQLite -> ()
                        | SourceDialect.Oracle -> requireSourceParseCapability token cursor.SourceOraclePeerFrameSyntax
                        | _ -> fail token "SQL capability 'window.groups' is not proven for this source dialect."
                        cursor.Advance()
                        WindowFrameUnit.Groups
                let extent =
                    if acceptKeyword "BETWEEN" cursor then
                        let first = parseFrameBound cursor
                        expectKeyword "AND" cursor
                        BetweenBounds(first, parseFrameBound cursor)
                    else SingleBound(parseFrameBound cursor)
                // EXCLUDE / TIES / NO OTHERS remain soft keywords: existing
                // identifiers in unrelated SQL must not become reserved.
                let acceptSoft text =
                    match cursor.Current.Kind with
                    | Identifier(value, false)
                    | Keyword value when value.Equals(text, StringComparison.OrdinalIgnoreCase) ->
                        cursor.Advance()
                        true
                    | _ -> false
                let exclusionToken = cursor.Current
                let exclusion =
                    if acceptSoft "EXCLUDE" then
                        match cursor.Dialect with
                        | SourceDialect.PostgreSql | SourceDialect.SQLite -> ()
                        | SourceDialect.Oracle -> requireSourceParseCapability exclusionToken cursor.SourceOraclePeerFrameSyntax
                        | _ -> fail exclusionToken "SQL capability 'window.exclude' is not proven for this source dialect."
                        if acceptKeyword "CURRENT" cursor then
                            expectKeyword "ROW" cursor
                            Some WindowFrameExclusion.ExcludeCurrentRow
                        elif acceptKeyword "GROUP" cursor then
                            Some WindowFrameExclusion.ExcludeGroup
                        elif acceptSoft "TIES" then
                            Some WindowFrameExclusion.ExcludeTies
                        elif acceptSoft "NO" then
                            if acceptSoft "OTHERS" then Some WindowFrameExclusion.ExcludeNoOthers
                            else fail cursor.Current "EXCLUDE NO requires OTHERS"
                        else fail cursor.Current "Expected CURRENT ROW, GROUP, TIES or NO OTHERS after EXCLUDE"
                    else None
                let frame = { Unit = unit; Extent = extent; Exclusion = exclusion }
                // SQL Server permits numeric frame offsets for ROWS only.
                // Reject at the SOURCE grammar, even if another target accepts RANGE offsets.
                if cursor.Dialect = SourceDialect.SqlServer
                   && frame.Unit = WindowFrameUnit.Range
                   && frame.HasNumericOffset then
                    fail frameToken "SQL capability 'window.range_offset' is not valid for SQL Server source RANGE frames."
                Some frame
            else None
        expectSymbol ')' cursor
        { PartitionBy = partitions |> Seq.toList
          OrderBy = orderBy
          Frame = frame
          NullTreatment = WindowNullTreatment.DefaultNullTreatment }

    and private parseFrameBound cursor =
        if acceptKeyword "UNBOUNDED" cursor then
            if acceptKeyword "PRECEDING" cursor then UnboundedPreceding
            elif acceptKeyword "FOLLOWING" cursor then UnboundedFollowing
            else fail cursor.Current "Expected PRECEDING or FOLLOWING after UNBOUNDED"
        elif acceptKeyword "CURRENT" cursor then
            expectKeyword "ROW" cursor
            CurrentRow
        else
            let token = cursor.Take()
            match token.Kind with
            | IntegerLiteral value when value >= 0L && value <= int64 Int32.MaxValue ->
                let offset = FrameOffset.create (int value)
                if acceptKeyword "PRECEDING" cursor then Preceding offset
                elif acceptKeyword "FOLLOWING" cursor then Following offset
                else fail cursor.Current "Expected PRECEDING or FOLLOWING after frame offset"
            | _ -> fail token "Expected window frame bound"

    and private parseCase cursor =
        expectKeyword "CASE" cursor
        if acceptKeyword "WHEN" cursor then
            let branches = ResizeArray<SearchedCaseBranch>()
            let parseBranchAfterWhen () =
                let condition = parseExpression cursor
                expectKeyword "THEN" cursor
                { Condition = condition; Result = parseExpression cursor }
            branches.Add(parseBranchAfterWhen())
            while acceptKeyword "WHEN" cursor do branches.Add(parseBranchAfterWhen())
            let fallback = if acceptKeyword "ELSE" cursor then Some(parseExpression cursor) else None
            expectKeyword "END" cursor
            SearchedCase(branches |> Seq.toList |> NonEmpty.ofList "CASE branches", fallback)
        else
            let input = parseExpression cursor
            if not (acceptKeyword "WHEN" cursor) then fail cursor.Current "CASE requires at least one WHEN branch"
            let branches = ResizeArray<SimpleCaseBranch>()
            let parseBranchAfterWhen () =
                let matched = parseExpression cursor
                expectKeyword "THEN" cursor
                { Match = matched; Result = parseExpression cursor }
            branches.Add(parseBranchAfterWhen())
            while acceptKeyword "WHEN" cursor do branches.Add(parseBranchAfterWhen())
            let fallback = if acceptKeyword "ELSE" cursor then Some(parseExpression cursor) else None
            expectKeyword "END" cursor
            SimpleCase(input, branches |> Seq.toList |> NonEmpty.ofList "CASE branches", fallback)

    and private parseCast cursor =
        expectKeyword "CAST" cursor
        expectSymbol '(' cursor
        let value = parseExpression cursor
        expectKeyword "AS" cursor
        let target = parseCastType cursor
        expectSymbol ')' cursor
        applyTypedCast cursor value target

    and private parseExtract cursor =
        expectKeyword "EXTRACT" cursor
        expectSymbol '(' cursor
        let fieldToken = cursor.Current
        let sourceField = keywordOrIdentifierText cursor |> fun value -> value.Trim().ToUpperInvariant()
        let fieldText =
            match cursor.Dialect, sourceField with
            | SourceDialect.Firebird, "WEEKDAY" -> "DOW"
            // Preserve distinct day-of-year numbering across source dialects.
            | SourceDialect.Firebird, "YEARDAY" -> "YEARDAY"
            | source, "ISODOW" when source <> SourceDialect.PostgreSql ->
                fail fieldToken "ISODOW is PostgreSQL-only source syntax."
            | source, "ISOYEAR" when source <> SourceDialect.PostgreSql ->
                fail fieldToken "ISOYEAR is PostgreSQL-only EXTRACT source syntax."
            // Firebird source WEEKDAY has already canonicalized to DOW above.
            // Other source dialects must not borrow PostgreSQL DOW grammar.
            | source, "DOW" when source <> SourceDialect.PostgreSql ->
                fail fieldToken "DOW is PostgreSQL-only EXTRACT source syntax; Firebird uses WEEKDAY."
            | source, "DOY" when source <> SourceDialect.PostgreSql ->
                fail fieldToken "DOY is PostgreSQL-only EXTRACT source syntax; Firebird uses YEARDAY."
            | _, "YEARDAY" ->
                fail fieldToken "YEARDAY is Firebird-only source syntax; use DOY in PostgreSQL."
            // Do not confuse PostgreSQL-specific source spellings (ISODOW,
            // ISOYEAR, DOY, EPOCH, ...) with Firebird-native EXTRACT syntax.
            // Only native fields represented by the existing Core model enter
            // this branch. MILLISECOND needs separate semantic proof.
            | SourceDialect.Firebird,
                ("YEAR" | "MONTH" | "QUARTER" | "WEEK" | "DAY" | "HOUR"
                | "MINUTE" | "SECOND" | "TIMEZONE_HOUR" | "TIMEZONE_MINUTE") ->
                sourceField
            | SourceDialect.Firebird, _ ->
                fail fieldToken ("EXTRACT date part '" + sourceField
                                 + "' is not supported by the Firebird Core source grammar.")
            // Native MySQL WEEK numbering depends on default_week_format.
            // Without source-session proof it cannot become canonical ISO WEEK.
            | SourceDialect.MySql, "WEEK" ->
                fail fieldToken "MySQL EXTRACT(WEEK ...) depends on default_week_format; canonical ISO WEEK is not proven for this source session."
            | SourceDialect.MySql,
                ("YEAR" | "MONTH" | "DAY" | "QUARTER" | "HOUR" | "MINUTE" | "SECOND") ->
                sourceField
            | SourceDialect.MySql, _ ->
                fail fieldToken ("EXTRACT date part '" + sourceField
                                 + "' is not supported by the MySQL Core source grammar.")
            // Oracle supports a bounded native EXTRACT field family.
            | SourceDialect.Oracle,
                ("YEAR" | "MONTH" | "DAY" | "HOUR" | "MINUTE" | "SECOND"
                | "TIMEZONE_HOUR" | "TIMEZONE_MINUTE") ->
                sourceField
            | SourceDialect.Oracle, _ ->
                fail fieldToken ("EXTRACT date part '" + sourceField
                                 + "' is not supported by the Oracle Core source grammar.")
            // SQL Server uses DATEPART; SQLite uses STRFTIME.
            | SourceDialect.SqlServer, _
            | SourceDialect.SQLite, _ ->
                fail fieldToken "EXTRACT(field FROM value) is not native SQL Server or SQLite source syntax."
            | SourceDialect.PostgreSql, _ -> sourceField
        if not (SqlDatePartCapabilityRules.IsRepresentedPart(fieldText)) then
            fail cursor.Current (
                "EXTRACT date part '" + fieldText
                + "' is not yet represented by the canonical date-part family")
        let field = ExtractField.create fieldText
        expectKeyword "FROM" cursor
        let value = parseExpression cursor
        expectSymbol ')' cursor
        Extract(field, value)

    and private parseFunctionExpression (name: Identifier) (cursor: Cursor) =
        let modeledName = functionName name
        if FunctionName.hasQuotedParts modeledName then
            requireSourceParseCapability cursor.Current cursor.SourceExpressions.QuotedFunction
        if FunctionName.isQualified modeledName then
            requireSourceParseCapability cursor.Current cursor.SourceExpressions.QualifiedFunction
        let simpleName =
            match Identifier.parts name with
            | [ part ] when not part.WasQuoted && not part.PreserveSpelling -> part.Value
            | _ -> String.Empty
        let named value = simpleName.Equals(value, StringComparison.OrdinalIgnoreCase)
        let opening = cursor.Current
        expectSymbol '(' cursor
        let oracleCall arguments =
            FunctionCall
                { Name = modeledName
                  Arguments = arguments
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        let modelCounts =
            if cursor.Dialect = SourceDialect.Oracle then InventoryCalls.modelCounts (simpleName.ToUpperInvariant())
            else []
        if cursor.Dialect = SourceDialect.Oracle && named "ORA_END_USER_CONTEXT" then
            // Retain the old zero-argument diagnostic only. Attribute access
            // has its own grammar and is never inferred from a scalar call.
            expectSymbol ')' cursor
            oracleCall []
        elif cursor.Dialect = SourceDialect.Oracle &&
             (named "COLLATE" || named "SUBMULTISET" || named "SYS_DBURIGEN" || named "SDO_GEOM_MBR") then
            let value = parseExpression cursor
            if named "COLLATE" || named "SUBMULTISET" then
                expectSymbol ',' cursor
                let second = parseExpression cursor
                expectSymbol ')' cursor
                oracleCall [value; second]
            else
                expectSymbol ')' cursor
                if acceptSymbol '.' cursor then
                    let methodName = if named "SYS_DBURIGEN" then "GETURL" else "GET_WKT"
                    expectOracleWord cursor methodName
                    expectSymbol '(' cursor
                    expectSymbol ')' cursor
                    oracleCall [value; Literal(ScalarValue.Text methodName)]
                else oracleCall [value]
        elif not modelCounts.IsEmpty then
            let attribute () =
                let value = parseIdentifierExpression cursor
                match Expr.unspan value with
                | Column _ -> value
                | _ -> fail opening "USING requires attribute columns"
            if acceptSymbol ')' cursor then oracleCall []
            else
                let model = parseExpression cursor
                let costModel = named "PREDICTION_COST" && acceptOracleWord cursor "COST"
                if costModel then expectOracleWord cursor "MODEL"
                if acceptOracleWord cursor "USING" then
                    match Expr.unspan model with
                    | Column _ -> ()
                    | _ -> fail opening "Expected a mining model identifier"
                    let pair () =
                        let first = attribute ()
                        expectSymbol ',' cursor
                        [first; attribute ()]
                    let first = pair ()
                    let second =
                        if named "FEATURE_COMPARE" then
                            expectKeyword "AND" cursor
                            expectOracleWord cursor "USING"
                            pair ()
                        else []
                    expectSymbol ')' cursor
                    if costModel then
                        oracleCall (model :: (first @ [Literal(ScalarValue.Text "COST MODEL")]))
                    elif named "PREDICTION_BOUNDS" && acceptSymbol '.' cursor then
                        let bound =
                            if acceptOracleWord cursor "LOWER" then "LOWER"
                            elif acceptOracleWord cursor "UPPER" then "UPPER"
                            else fail cursor.Current "Expected LOWER or UPPER"
                        oracleCall (model :: (first @ [Literal(ScalarValue.Text bound)]))
                    else oracleCall (model :: (first @ second))
                elif costModel then fail cursor.Current "COST MODEL requires USING"
                else
                    // Preserve the original zero-, one- and two-operand diagnostics.
                    let rest = if acceptSymbol ',' cursor then [parseExpression cursor] else []
                    expectSymbol ')' cursor
                    oracleCall (model :: rest)
        elif cursor.Dialect = SourceDialect.Oracle && named "JSON_TRANSFORM" then
            let doc = parseExpression cursor
            expectSymbol ',' cursor
            if acceptOracleWord cursor "SET" then
                let path =
                    match cursor.Take().Kind with
                    | StringLiteral text -> Literal(ScalarValue.Text text)
                    | _ -> fail opening "JSON_TRANSFORM SET requires a literal path"
                expectOperator "=" cursor
                let value = parseExpression cursor
                expectSymbol ')' cursor
                oracleCall [doc; path; value]
            else
                let second = parseExpression cursor
                expectSymbol ',' cursor
                let third = parseExpression cursor
                expectSymbol ',' cursor
                let fourth = parseExpression cursor
                expectSymbol ')' cursor
                oracleCall [doc; second; third; fourth]
        elif cursor.Dialect = SourceDialect.Oracle && named "APPROX_RANK" then
            if acceptOracleWord cursor "PARTITION" then
                expectOracleWord cursor "BY"
                let group = parseIdentifierExpression cursor
                expectOracleWord cursor "ORDER"
                expectOracleWord cursor "BY"
                let aggregate = parseIdentifierExpression cursor
                expectOracleWord cursor "DESC"
                expectSymbol ')' cursor
                oracleCall [group; aggregate]
            else
                let value = parseExpression cursor
                expectSymbol ')' cursor
                oracleCall [value]
        elif cursor.Dialect = SourceDialect.Oracle && named "APPROX_PERCENTILE" then
            let percentile = parseExpression cursor
            expectSymbol ')' cursor
            if acceptOracleWord cursor "WITHIN" then
                expectOracleWord cursor "GROUP"
                expectSymbol '(' cursor
                expectOracleWord cursor "ORDER"
                expectOracleWord cursor "BY"
                let value = parseExpression cursor
                expectSymbol ')' cursor
                oracleCall [percentile; value]
            else oracleCall [percentile]
        elif cursor.Dialect = SourceDialect.Oracle && (named "JSON_CHECK" || named "JSON_COMPARE") then
            let first = parseExpression cursor
            expectSymbol ',' cursor
            // Only CHECK admits an empty options slot. Preserve the older
            // expression-only signatures for the unversioned inventory.
            if named "JSON_CHECK" && acceptSymbol ')' cursor then oracleCall [first]
            else
                let second = parseExpression cursor
                if acceptSymbol ')' cursor then oracleCall [first; second]
                else
                    expectSymbol ',' cursor
                    if named "JSON_COMPARE" && acceptSymbol '(' cursor then
                        expectOracleWord cursor "STRICT"
                        expectSymbol ')' cursor
                        expectSymbol ')' cursor
                        oracleCall [first; second; Literal(ScalarValue.Text "STRICT")]
                    else
                        let third = parseExpression cursor
                        expectSymbol ',' cursor
                        let fourth = parseExpression cursor
                        expectSymbol ')' cursor
                        oracleCall [first; second; third; fourth]
        elif cursor.Dialect = SourceDialect.Oracle &&
             (named "SYS_OP_KEY_VECTOR_CREATE" || named "SYS_OP_KEY_VECTOR_USE" || named "SYS_OP_KEY_VECTOR_PAYLOAD") then
            let id = parseExpression cursor
            let key () =
                expectOracleWord cursor "KEYS"
                expectSymbol '(' cursor
                let expression = parseExpression cursor
                expectSymbol ')' cursor
                match Expr.unspan expression with
                | Column _ -> expression
                | _ -> fail opening "A key vector requires a single column per key clause"
            match Expr.unspan id with
            | Literal(ScalarValue.Integer 1L) ->
                expectSymbol ')' cursor
                if named "SYS_OP_KEY_VECTOR_USE" then expectOracleWord cursor "INNER"
                expectOracleWord cursor "JOIN"
                let joinKey = key ()
                if named "SYS_OP_KEY_VECTOR_CREATE" then
                    expectOracleWord cursor "GROUPING"
                    let groupKey = key ()
                    if acceptOracleWord cursor "LOAD" then oracleCall [id; joinKey; groupKey; key ()]
                    else oracleCall [id; joinKey; groupKey]
                elif named "SYS_OP_KEY_VECTOR_PAYLOAD" then
                    expectOracleWord cursor "LOAD"
                    expectSymbol '(' cursor
                    let slot = parseExpression cursor
                    match Expr.unspan slot with
                    | Literal(ScalarValue.Integer 0L) -> ()
                    | _ -> fail opening "Only key vector payload slot 0 is modeled"
                    expectOracleWord cursor "NUMBER"
                    expectSymbol ')' cursor
                    oracleCall [id; joinKey; slot]
                else oracleCall [id; joinKey]
            | Column _ ->
                let args = ResizeArray<Expr>()
                args.Add(id)
                while acceptSymbol ',' cursor do args.Add(parseExpression cursor)
                expectSymbol ')' cursor
                oracleCall (Seq.toList args)
            | _ -> fail opening "Expected a literal key vector ID of 1"
        elif cursor.Dialect = SourceDialect.Oracle && named "VALIDATE_CONVERSION" then
            let value = parseExpression cursor
            let arguments =
                if acceptKeyword "AS" cursor then
                    match cursor.Take().Kind with
                    | Identifier(raw, false) | Keyword raw when raw.Equals("NUMBER", StringComparison.OrdinalIgnoreCase) ->
                        [value; Literal(ScalarValue.Text "NUMBER")]
                    | _ -> fail opening "Only AS NUMBER is supported for VALIDATE_CONVERSION"
                else [value]
            expectSymbol ')' cursor
            FunctionCall
                { Name = modeledName
                  Arguments = arguments
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.Oracle && named "IS_JSON_STRICT" then
            fail opening "Use the Oracle IS JSON STRICT predicate"
        elif cursor.Dialect = SourceDialect.Oracle && named "XMLSERIALIZE" then
            expectOracleWord cursor "CONTENT"
            let value = parseExpression cursor
            expectKeyword "AS" cursor
            expectOracleWord cursor "VARCHAR2"
            expectSymbol '(' cursor
            let length =
                match cursor.Take().Kind with
                | IntegerLiteral n when n >= 1L && n <= 4000L -> Literal(ScalarValue.Integer n)
                | _ -> fail opening "XMLSERIALIZE requires a VARCHAR2 length from 1 through 4000"
            expectSymbol ')' cursor
            expectOracleWord cursor "NO"
            expectOracleWord cursor "INDENT"
            expectSymbol ')' cursor
            FunctionCall
                { Name = modeledName
                  Arguments = [value; length]
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.Oracle && named "XMLCAST" then
            let value = parseExpression cursor
            let target =
                // Keep the original two-expression diagnostic form available.
                if acceptSymbol ',' cursor then parseExpression cursor
                else
                    expectKeyword "AS" cursor
                    match cursor.Take().Kind with
                    | Identifier(raw, false) | Keyword raw when raw.Equals("NUMBER", StringComparison.OrdinalIgnoreCase) ->
                        Literal(ScalarValue.Text "NUMBER")
                    | Identifier(raw, false) | Keyword raw when raw.Equals("VARCHAR2", StringComparison.OrdinalIgnoreCase) ->
                        expectSymbol '(' cursor
                        let length =
                            match cursor.Take().Kind with
                            | IntegerLiteral n when n >= 1L && n <= 4000L -> n
                            | _ -> fail opening "XMLCAST VARCHAR2 length must be an integer from 1 through 4000"
                        expectSymbol ')' cursor
                        Literal(ScalarValue.Text ("VARCHAR2(" + length.ToString(CultureInfo.InvariantCulture) + ")"))
                    | _ -> fail opening "XMLCAST requires AS NUMBER or AS VARCHAR2(length)"
            expectSymbol ')' cursor
            FunctionCall
                { Name = modeledName
                  Arguments = [value; target]
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.Oracle && (named "XMLQUERY" || named "XMLQUERYVAL") then
            let query = parseExpression cursor
            let word = expectOracleWord cursor
            let arguments =
                if isSymbol ')' cursor.Current then [query]
                else
                    let passing =
                        match cursor.Current.Kind with
                        | Identifier(raw, false) | Keyword raw -> raw.Equals("PASSING", StringComparison.OrdinalIgnoreCase)
                        | _ -> false
                    let args =
                        if named "XMLQUERYVAL" || passing then
                            word "PASSING"
                            [query; parseExpression cursor]
                        else [query]
                    word "RETURNING"
                    word "CONTENT"
                    args
            expectSymbol ')' cursor
            FunctionCall
                { Name = modeledName
                  Arguments = arguments
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.PostgreSql && named "XMLEXISTS" then
            let path = parseExpression cursor
            if not (acceptSymbol ',' cursor) then
                match cursor.Take().Kind with
                | Identifier(raw, false) | Keyword raw when raw.Equals("PASSING", StringComparison.OrdinalIgnoreCase) -> ()
                | _ -> fail opening "Expected PASSING in XMLEXISTS"
            let value = parseExpression cursor
            expectSymbol ')' cursor
            FunctionCall
                { Name = modeledName
                  Arguments = [path; value]
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.Firebird &&
           (named "RSA_DECRYPT" || named "RSA_ENCRYPT" || named "RSA_SIGN_HASH" ||
            named "RSA_VERIFY_HASH" || named "DECRYPT" || named "ENCRYPT") then
            let word expected =
                match cursor.Take().Kind with
                | Identifier(raw, false) | Keyword raw when raw.Equals(expected, StringComparison.OrdinalIgnoreCase) -> ()
                | _ -> fail opening ("Expected Firebird " + expected)
            let values = ResizeArray<Expr>()
            if not (acceptSymbol ')' cursor) then
                values.Add(parseExpression cursor)
                if isSymbol ',' cursor.Current || isSymbol ')' cursor.Current then
                    while acceptSymbol ',' cursor do values.Add(parseExpression cursor)
                else
                    if named "RSA_VERIFY_HASH" then
                        word "SIGNATURE"
                        values.Add(parseExpression cursor)
                    let aes = named "ENCRYPT" || named "DECRYPT"
                    if aes then
                        word "USING"
                        word "AES"
                        word "MODE"
                        word "CBC"
                    word "KEY"
                    values.Add(parseExpression cursor)
                    if aes then
                        word "IV"
                        values.Add(parseExpression cursor)
                expectSymbol ')' cursor
            FunctionCall
                { Name = modeledName
                  Arguments = List.ofSeq values
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.Firebird && (named "FIRST_DAY" || named "LAST_DAY" || named "HASH" || named "CRYPT_HASH") then
            let word () =
                match cursor.Take().Kind with
                | Identifier(raw, false) | Keyword raw -> raw.ToUpperInvariant()
                | _ -> fail opening "Expected an unquoted Firebird keyword"
            let values =
                if named "FIRST_DAY" || named "LAST_DAY" then
                    if word () <> "OF" then fail opening "Expected OF before a Firebird date part"
                    let part = word ()
                    if not (NativeFunctionRules.firebirdDateParts.Contains part) then fail opening "Invalid Firebird date part"
                    expectKeyword "FROM" cursor
                    [Literal(ScalarValue.Text part); parseExpression cursor]
                else
                    let value = parseExpression cursor
                    if named "HASH" && isSymbol ')' cursor.Current then [value]
                    else
                        if word () <> "USING" then fail opening "Expected USING before a Firebird hash algorithm"
                        let algorithm = word ()
                        if not ((NativeFunctionRules.firebirdHashAlgorithms (simpleName.ToUpperInvariant())).Contains algorithm) then
                            fail opening "Invalid Firebird hash algorithm"
                        [value; Literal(ScalarValue.Text algorithm)]
            expectSymbol ')' cursor
            if values |> List.exists (fun arg -> match Expr.unspan arg with Wildcard _ -> true | _ -> false) then
                fail opening "Firebird functions require scalar operands"
            FunctionCall
                { Name = modeledName
                  Arguments = values
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif cursor.Dialect = SourceDialect.MySql && (named "DATE_ADD" || named "DATE_SUB") then
            let value = parseExpression cursor
            expectSymbol ',' cursor
            expectKeyword "INTERVAL" cursor
            let amount = parseExpression cursor
            let unit =
                match cursor.Current.Kind with
                | Identifier(raw, false) | Keyword raw when NativeFunctionRules.mysqlIntervalUnits.Contains(raw.ToUpperInvariant()) ->
                    cursor.Advance()
                    raw.ToUpperInvariant()
                | _ -> fail cursor.Current "Expected a MySQL interval unit"
            expectSymbol ')' cursor
            if [value; amount] |> List.exists (fun arg -> match Expr.unspan arg with Wildcard _ -> true | _ -> false) then
                fail opening "MySQL date arithmetic requires scalar operands"
            FunctionCall
                { Name = modeledName
                  Arguments = [value; amount; Literal(ScalarValue.Text unit)]
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        elif named "POSITION" || named "SUBSTRING" || named "SUBSTR" || named "OVERLAY" then
            parseStringFunction modeledName (simpleName.ToUpperInvariant()) opening cursor
        else
            parseOrdinaryFunction modeledName (named "REGEXP_LIKE" && cursor.Dialect <> SourceDialect.PostgreSql) cursor

    and private parseStringFunction modeledName (name: string) opening (cursor: Cursor) =
        let word expected =
            match cursor.Current.Kind with
            | Identifier(value, false) when value.Equals(expected, StringComparison.OrdinalIgnoreCase) ->
                cursor.Advance()
                true
            | _ -> false
        let expression () = parseExpression cursor
        let takeLength () = if word "FOR" then [expression ()] else []
        let unsupported () =
            rejectSourceParseCapability opening (
                "SQL capability 'function." + name.ToLowerInvariant()
                + "' syntax is unavailable for " + sourceDialectName cursor.Dialect + ".")
        let values =
            match name, cursor.Dialect with
            | "POSITION", (SourceDialect.PostgreSql | SourceDialect.MySql | SourceDialect.Firebird) ->
                let needle =
                    match resolveBoundary cursor (PositionNeedleBoundary cursor.Position) with
                    | ExpressionResult(value, _) -> value
                    | _ -> invalidOp "POSITION operand continuation produced a Query."
                if cursor.Dialect = SourceDialect.Firebird && acceptSymbol ',' cursor then
                    let haystack = expression ()
                    if acceptSymbol ',' cursor then [needle; haystack; expression ()]
                    else [needle; haystack]
                else
                    expectKeyword "IN" cursor
                    [needle; expression ()]
            | "OVERLAY", (SourceDialect.PostgreSql | SourceDialect.Firebird) ->
                let value = expression ()
                if not (word "PLACING") then fail cursor.Current "OVERLAY requires PLACING"
                let replacement = expression ()
                expectKeyword "FROM" cursor
                let start = expression ()
                value :: replacement :: start :: takeLength ()
            | "SUBSTRING", (SourceDialect.PostgreSql | SourceDialect.MySql | SourceDialect.Firebird | SourceDialect.SQLite | SourceDialect.SqlServer)
            | "SUBSTR", (SourceDialect.PostgreSql | SourceDialect.MySql | SourceDialect.SQLite | SourceDialect.Oracle) ->
                let value = expression ()
                if acceptKeyword "FROM" cursor then
                    if not (cursor.Dialect = SourceDialect.MySql
                            || (name = "SUBSTRING" && (cursor.Dialect = SourceDialect.PostgreSql
                                                      || cursor.Dialect = SourceDialect.Firebird))) then
                        unsupported ()
                    let start = expression ()
                    value :: start :: takeLength ()
                else
                    if cursor.Dialect = SourceDialect.Firebird then fail cursor.Current "SUBSTRING requires FROM"
                    expectSymbol ',' cursor
                    let start = expression ()
                    if acceptSymbol ',' cursor then [value; start; expression ()]
                    else [value; start]
            | _ ->
                unsupported ()
                []
        expectSymbol ')' cursor
        if values |> List.exists (fun arg -> match Expr.unspan arg with Wildcard _ -> true | _ -> false) then
            fail opening (name + " requires scalar arguments")
        FunctionCall
            { Name = modeledName
              Arguments = values
              IsDistinct = false
              AggregateOrderBy = []
              AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
              AggregateSeparator = None }

    and private parseOrdinaryFunction modeledName isRawRegex (cursor: Cursor) =
        let distinct = acceptKeyword "DISTINCT" cursor
        if not distinct then
            acceptKeyword "ALL" cursor |> ignore
        let arguments = ResizeArray<Expr>()
        let mutable aggregateOrderBy : OrderBy list = []
        let mutable aggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
        let mutable aggregateSeparator : string option = None

        if not (acceptSymbol ')' cursor) then
            if acceptOperator "*" cursor then
                arguments.Add(Wildcard None)
            elif cursor.Dialect = SourceDialect.SqlServer
                 && not (FunctionName.requiresNativeIdentifierSemantics modeledName)
                 && String.Equals(FunctionName.value modeledName, "DATEPART", StringComparison.OrdinalIgnoreCase) then
                // Unreserved date parts can be lexed as ordinary identifiers.
                match cursor.Current.Kind with
                | Identifier(raw, false) | Keyword raw ->
                    match raw.ToUpperInvariant() with
                    | ("HOUR" | "MINUTE" | "SECOND") as field ->
                        cursor.Advance()
                        arguments.Add(Literal(ScalarValue.Text field))
                    | _ -> arguments.Add(parseExpression cursor)
                | _ -> arguments.Add(parseExpression cursor)
            else
                arguments.Add(parseExpression cursor)

            let mutable readingArguments = true
            while readingArguments && acceptSymbol ',' cursor do
                arguments.Add(parseExpression cursor)
                readingArguments <- not (isKeyword "ORDER" cursor.Current || isKeyword "SEPARATOR" cursor.Current)

            if isKeyword "ORDER" cursor.Current then
                aggregateOrderBy <- parseOrderBy false cursor
                aggregateOrderSyntax <- AggregateOrderSyntax.InlineAggregateOrder

            if acceptKeyword "SEPARATOR" cursor then
                let token = cursor.Take()
                match token.Kind with
                | StringLiteral value -> aggregateSeparator <- Some value
                | _ -> fail token "SEPARATOR requires a string literal"

            expectSymbol ')' cursor

        let values = arguments |> Seq.toList
        if isRawRegex then
            if not aggregateOrderBy.IsEmpty || aggregateSeparator.IsSome then
                fail cursor.Current "REGEXP_LIKE cannot carry aggregate modifiers"
            RawRegexCall(values, distinct)
        else
            FunctionCall
                { Name = modeledName
                  Arguments = values
                  IsDistinct = distinct
                  AggregateOrderBy = aggregateOrderBy
                  AggregateOrderSyntax = aggregateOrderSyntax
                  AggregateSeparator = aggregateSeparator }

    and private parseKeywordFunctionExpression (cursor: Cursor) =
        let token = cursor.Take()
        let part =
            match token.Kind with
            | Keyword value ->
                { Value = value
                  WasQuoted = false
                  PreserveSpelling = false
                  Span = { Start = token.Start; Length = token.Length } }
            | _ -> fail token "Expected keyword function"
        parseFunctionExpression (Identifier.create [ part ]) cursor

    and private parseIdentifierExpression cursor =
        let parts = ResizeArray<IdentifierPart>()
        parts.Add(identifierPart cursor)
        let mutable wildcard = false
        let mutable scanning = true
        while scanning && acceptSymbol '.' cursor do
            if acceptOperator "*" cursor then wildcard <- true; scanning <- false
            else parts.Add(identifierPart cursor)
        let name = Identifier.create (parts |> Seq.toList)
        if wildcard then Wildcard(Some name)
        elif isSymbol '(' cursor.Current then parseFunctionExpression name cursor
        elif cursor.Dialect = SourceDialect.Oracle && parts.Count = 2
             && not parts.[0].WasQuoted && not parts.[1].WasQuoted
             && parts.[0].Value.Equals("ORA_END_USER_CONTEXT", StringComparison.OrdinalIgnoreCase)
             && parts.[1].Value.Equals("USERNAME", StringComparison.OrdinalIgnoreCase) then
            FunctionCall
                { Name = functionName (Identifier.create [parts.[0]])
                  Arguments = [Literal(ScalarValue.Text "USERNAME")]
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        else Column name

    and private parsePrimary cursor =
        let token = cursor.Current
        match token.Kind with
        | IntegerLiteral value -> cursor.Advance(); Literal(ScalarValue.Integer value)
        | DecimalLiteral value -> cursor.Advance(); Literal(ScalarValue.Decimal value)
        | ExactNumericLiteral text ->
            cursor.Advance()
            Literal(ScalarValue.ExactNumeric(ExactNumeric.create text))
        | StringLiteral value -> cursor.Advance(); Literal(ScalarValue.Text value)
        | Operator "*" -> cursor.Advance(); Wildcard None
        | Keyword "NULL" -> cursor.Advance(); Literal ScalarValue.Null
        | Keyword "TRUE" ->
            if cursor.Dialect = SourceDialect.SqlServer then fail token "TRUE is not valid in T-SQL (SQL Server source dialect); use an explicit predicate or 0 or 1 where a bit value is required"
            cursor.Advance(); Literal(ScalarValue.Boolean true)
        | Keyword "FALSE" ->
            if cursor.Dialect = SourceDialect.SqlServer then fail token "FALSE is not valid in T-SQL (SQL Server source dialect); use an explicit predicate or 0 or 1 where a bit value is required"
            cursor.Advance(); Literal(ScalarValue.Boolean false)
        | Keyword "DATE" when (match (cursor.Peek 1).Kind with | StringLiteral _ -> true | _ -> false) ->
            match cursor.Dialect with
            | SourceDialect.PostgreSql
            | SourceDialect.MySql
            | SourceDialect.Oracle
            | SourceDialect.Firebird ->
                cursor.Advance()
                Literal(parseDateLiteral cursor)
            | SourceDialect.SqlServer
            | SourceDialect.SQLite ->
                typedTemporalSourceError cursor "DATE"
        | Keyword "DATE" ->
            parseIdentifierExpression cursor
        | Keyword "TIME" when isSymbol '(' (cursor.Peek 1) ->
            parseIdentifierExpression cursor
        | Keyword "TIME"
            when (match (cursor.Peek 1).Kind with
                  | StringLiteral _ -> true
                  | Keyword "WITH"
                  | Keyword "WITHOUT" -> true
                  | _ -> false) ->
            match cursor.Dialect with
            | SourceDialect.PostgreSql
            | SourceDialect.MySql
            | SourceDialect.Firebird ->
                cursor.Advance()
                if acceptKeyword "WITH" cursor then
                    typedTemporalSourceError cursor "TIME WITH TIME ZONE"
                elif acceptKeyword "WITHOUT" cursor then
                    if not (acceptKeyword "TIME" cursor && acceptKeyword "ZONE" cursor) then
                        fail cursor.Current "Expected TIME ZONE after TIME WITHOUT"
                    if cursor.Dialect <> SourceDialect.PostgreSql then
                        typedTemporalSourceError cursor "TIME WITHOUT TIME ZONE"
                    Literal(parseTimeLiteral cursor)
                else
                    Literal(parseTimeLiteral cursor)
            | SourceDialect.SqlServer
            | SourceDialect.SQLite
            | SourceDialect.Oracle ->
                typedTemporalSourceError cursor "TIME"
        | Keyword "TIME" ->
            parseIdentifierExpression cursor
        | Keyword "TIMESTAMP" when isSymbol '(' (cursor.Peek 1) ->
            parseIdentifierExpression cursor
        | Keyword "TIMESTAMP"
            when (match (cursor.Peek 1).Kind with
                  | StringLiteral _
                  | Keyword "WITH"
                  | Keyword "WITHOUT" -> true
                  | _ -> false) ->
            cursor.Advance()
            if acceptKeyword "WITH" cursor then
                if not (acceptKeyword "TIME" cursor && acceptKeyword "ZONE" cursor) then
                    fail cursor.Current "Expected TIME ZONE after TIMESTAMP WITH"
                if cursor.Dialect <> SourceDialect.PostgreSql then
                    typedTemporalSourceError cursor "TIMESTAMP WITH TIME ZONE"
                Literal(parseOffsetTimestampLiteral cursor)
            elif acceptKeyword "WITHOUT" cursor then
                if not (acceptKeyword "TIME" cursor && acceptKeyword "ZONE" cursor) then
                    fail cursor.Current "Expected TIME ZONE after TIMESTAMP WITHOUT"
                if cursor.Dialect <> SourceDialect.PostgreSql then
                    typedTemporalSourceError cursor "TIMESTAMP WITHOUT TIME ZONE"
                Literal(parseLocalTimestampLiteral cursor)
            else
                match cursor.Dialect with
                | SourceDialect.PostgreSql
                | SourceDialect.MySql
                | SourceDialect.Oracle
                | SourceDialect.Firebird ->
                    Literal(parseTimestampLiteral cursor)
                | SourceDialect.SqlServer
                | SourceDialect.SQLite ->
                    typedTemporalSourceError cursor "TIMESTAMP"
        | Keyword "TIMESTAMP" ->
            parseIdentifierExpression cursor
        | Keyword "CURRENT_DATE" ->
            cursor.Advance()
            if acceptSymbol '(' cursor then expectSymbol ')' cursor
            FunctionCall
                { Name = FunctionName.create "CURRENT_DATE"
                  Arguments = []
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        | Keyword "CURRENT_TIME" ->
            cursor.Advance()
            if acceptSymbol '(' cursor then expectSymbol ')' cursor
            FunctionCall
                { Name = FunctionName.create "CURRENT_TIME"
                  Arguments = []
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        | Keyword "CURRENT_TIMESTAMP" ->
            cursor.Advance()
            if acceptSymbol '(' cursor then expectSymbol ')' cursor
            FunctionCall
                { Name = FunctionName.create "CURRENT_TIMESTAMP"
                  Arguments = []
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        | Keyword "INTERVAL" when isSymbol '(' (cursor.Peek 1) -> parseKeywordFunctionExpression cursor
        | Keyword "INTERVAL" ->
            requireSourceCapability cursor.Current cursor.SourceExpressions.IntervalLiteral
            cursor.Advance()
            match cursor.Take().Kind with
            | StringLiteral text -> Interval(IntervalLiteral.create text)
            | _ -> fail token "INTERVAL requires a string literal"
        | Keyword "CASE" -> parseCase cursor
        | Keyword "CAST" -> parseCast cursor
        | Keyword "EXTRACT" -> parseExtract cursor
        | Keyword ("FIRST" | "LAST" | "SET") when cursor.Dialect = SourceDialect.Oracle && isSymbol '(' (cursor.Peek 1) ->
            parseKeywordFunctionExpression cursor
        | Keyword "LIKE" when isSymbol '(' (cursor.Peek 1) -> parseKeywordFunctionExpression cursor
        | Keyword "LEFT" when isSymbol '(' (cursor.Peek 1) -> parseKeywordFunctionExpression cursor
        | Keyword "RIGHT" when isSymbol '(' (cursor.Peek 1) -> parseKeywordFunctionExpression cursor
        | Keyword "EXISTS" ->
            cursor.Advance(); expectSymbol '(' cursor
            let query = parseQuery cursor
            expectSymbol ')' cursor
            Exists(query, false)
        | Symbol '(' when isKeyword "SELECT" (cursor.Peek 1) || isKeyword "WITH" (cursor.Peek 1) ->
            cursor.Advance(); let query = parseQuery cursor in expectSymbol ')' cursor; ScalarSubquery query
        | Symbol '(' ->
            let groupingCount = cursor.RedundantGroupingPrefixLength()
            if groupingCount = 0 then
                // Preserve the original parser error and source span for
                // unmatched grouping parentheses.
                cursor.Advance()
                let expression = parseExpression cursor
                expectSymbol ')' cursor
                expression
            else
                // A chain of structurally redundant parentheses is not AST
                // depth. Consume the whole wrapper chain iteratively, then
                // parse the contained expression only once.
                for _ = 1 to groupingCount do cursor.Advance()
                let expression = parseExpression cursor
                for _ = 1 to groupingCount do expectSymbol ')' cursor
                expression
        | Identifier(value, false)
            when (cursor.Dialect = SourceDialect.PostgreSql &&
                  (match value.ToUpperInvariant() with "CURRENT_USER" | "SESSION_USER" | "SYSTEM_USER" -> true | _ -> false))
                 || (cursor.Dialect = SourceDialect.Oracle && value.Equals("SESSIONTIMEZONE", StringComparison.OrdinalIgnoreCase)) ->
            cursor.Advance()
            if isSymbol '(' cursor.Current then fail cursor.Current (value + " does not take parentheses")
            FunctionCall
                { Name = FunctionName.create (value.ToUpperInvariant())
                  Arguments = []
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        | Identifier(value, false) when cursor.Dialect = SourceDialect.Oracle && value.Equals("SYSDATE", StringComparison.OrdinalIgnoreCase) ->
            cursor.Advance()
            if isSymbol '(' cursor.Current then
                fail cursor.Current "Oracle SYSDATE is a bare datetime value and does not use function-call parentheses"
            FunctionCall
                { Name = FunctionName.create "SYSDATE"
                  Arguments = []
                  IsDistinct = false
                  AggregateOrderBy = []
                  AggregateOrderSyntax = AggregateOrderSyntax.NoAggregateOrder
                  AggregateSeparator = None }
        | Keyword value when isContextualIdentifierKeyword value -> parseIdentifierExpression cursor
        | Identifier _ -> parseIdentifierExpression cursor
        | _ -> fail token "Expected expression"

    and private parseSelectItem cursor =
        let expression = parseExpression cursor
        { Expression = expression; Alias = parseSelectAlias cursor }

    and private parseSelectAlias cursor =
        let alias =
            if acceptKeyword "AS" cursor then Some(aliasIdentifierPart cursor)
            elif isOracleMinusSet cursor then None
            else
                match cursor.Current.Kind with
                | Identifier _ -> Some(identifierPart cursor)
                | Keyword "FETCH" when not (isKeyword "FIRST" (cursor.Peek 1) || isKeyword "NEXT" (cursor.Peek 1)) ->
                    Some(identifierPart cursor)
                | Keyword value when value <> "FETCH" && isContextualIdentifierKeyword value ->
                    Some(identifierPart cursor)
                | _ -> None
        alias

    and private parseSqlServerOutput (operation: DmlOperation) (cursor: Cursor) =
        let outputToken = cursor.Current
        if not (acceptKeyword "OUTPUT" cursor) then []
        else
            if cursor.Dialect <> SourceDialect.SqlServer then
                fail outputToken "OUTPUT is valid only in the SQL Server source dialect"
            requireSourceParseCapability outputToken cursor.SourceDml.Returning

            let expectedImage =
                match operation with
                | DmlOperation.Insert
                | DmlOperation.Update -> "INSERTED"
                | DmlOperation.Delete -> "DELETED"
                | value -> invalidArg "operation" ("Unsupported DML operation '" + string value + "'.")

            let parseItem () =
                let imageToken = cursor.Current
                let image = identifierPart cursor
                let imageName = image.Value.Trim().ToUpperInvariant()
                if imageName <> expectedImage then
                    fail imageToken (
                        "SQL Server OUTPUT portable result rows require "
                        + expectedImage
                        + " for "
                        + string operation
                        + "; opposite-row-image semantics remain fail-closed")
                expectSymbol '.' cursor

                if acceptOperator "*" cursor then
                    ReturningWildcard None
                else
                    let column = singlePartIdentifier (identifierPart cursor)
                    let alias =
                        if acceptKeyword "AS" cursor then Some(aliasIdentifierPart cursor)
                        else None
                    if alias.IsNone then
                        match cursor.Current.Kind with
                        | Identifier _ -> fail cursor.Current "OUTPUT alias requires AS"
                        | _ -> ()
                    ReturningColumn(column, alias)

            let items = ResizeArray<ReturningItem>()
            items.Add(parseItem())
            while acceptSymbol ',' cursor do items.Add(parseItem())
            items |> Seq.toList

    and private parseReturning (cursor: Cursor) =
        let returningToken = cursor.Current
        if isKeyword "RETURNING" returningToken && cursor.Dialect = SourceDialect.SqlServer then
            fail returningToken "SQL Server source grammar uses OUTPUT rather than RETURNING"
        if not (acceptKeyword "RETURNING" cursor) then []
        else
            requireSourceParseCapability returningToken cursor.SourceDml.Returning

            let parseItem () =
                let expression = parseExpression cursor
                let alias =
                    if acceptKeyword "AS" cursor then Some(aliasIdentifierPart cursor)
                    else None

                if alias.IsNone then
                    match cursor.Current.Kind with
                    | Identifier _ ->
                        fail cursor.Current "RETURNING alias requires AS"
                    | Keyword value when isAliasKeyword value ->
                        fail cursor.Current "RETURNING alias requires AS"
                    | _ -> ()

                match Expr.unspan expression, alias with
                | Wildcard None, Some _ ->
                    fail cursor.Current "RETURNING wildcard cannot be aliased"
                | Wildcard None, None ->
                    ReturningWildcard None
                | Column identifier, None when Identifier.parts identifier |> List.length = 1 ->
                    ReturningColumn(identifier, None)
                | _, alias ->
                    requireSourceCapability cursor.Current cursor.SourceDml.ReturningExpression
                    ReturningExpression(expression, alias)

            let items = ResizeArray<ReturningItem>()
            items.Add(parseItem())
            while acceptSymbol ',' cursor do items.Add(parseItem())
            items |> Seq.toList

    and private parseTableSource (cursor: Cursor) =
        let lateralToken = cursor.Current
        let isLateral = acceptKeyword "LATERAL" cursor
        if isLateral then
            requireSourceParseCapability lateralToken cursor.SourceLateralDerivedTable

        if acceptSymbol '(' cursor then
            let query = parseQuery cursor
            expectSymbol ')' cursor
            TableModifiers.derived cursor query isLateral
        elif isLateral then
            fail cursor.Current "Core currently models LATERAL only for derived subqueries"
        else
            TableModifiers.named cursor

    and private parseJoin (cursor: Cursor) =
        let requireJoinProof proof =
            match proof with
            | ProvenCapability -> ()
            | RejectedCapability rejection ->
                raise (SqlCompilationException(sourceCapabilityMessage rejection))

        if acceptKeyword "NATURAL" cursor then
            if cursor.Dialect = SourceDialect.Firebird then
                requireSourceParseCapability cursor.Current cursor.SourceNaturalJoin
            else
                match SqlNaturalJoinCapabilityRules.SourceValidationError(sourceDialectToolType cursor.Dialect, null) with
                | null -> ()
                | message -> fail cursor.Current message

            let kind =
                if acceptKeyword "INNER" cursor then expectKeyword "JOIN" cursor; OnJoinKind.Inner
                elif acceptKeyword "LEFT" cursor then
                    acceptKeyword "OUTER" cursor |> ignore
                    expectKeyword "JOIN" cursor
                    OnJoinKind.Left
                elif acceptKeyword "RIGHT" cursor then
                    acceptKeyword "OUTER" cursor |> ignore
                    expectKeyword "JOIN" cursor
                    OnJoinKind.Right
                elif acceptKeyword "FULL" cursor then
                    acceptKeyword "OUTER" cursor |> ignore
                    expectKeyword "JOIN" cursor
                    OnJoinKind.Full
                elif acceptKeyword "JOIN" cursor then OnJoinKind.Inner
                else fail cursor.Current "Expected JOIN after NATURAL"

            match kind with
            | OnJoinKind.Right -> requireJoinProof cursor.SourceJoins.RightJoin
            | OnJoinKind.Full -> requireJoinProof cursor.SourceJoins.FullJoin
            | OnJoinKind.Inner | OnJoinKind.Left -> ()

            let source = parseTableSource cursor
            match kind, source with
            | (OnJoinKind.Right | OnJoinKind.Full), LateralDerivedTable _ ->
                fail cursor.Current "RIGHT/FULL JOIN LATERAL is not admitted because left-side correlation is not semantically valid for those join directions"
            | _ -> ()

            if isKeyword "ON" cursor.Current || isKeyword "USING" cursor.Current then
                fail cursor.Current "NATURAL JOIN must not carry ON or USING predicates"

            NaturalJoin(kind, source)
        elif acceptKeyword "CROSS" cursor then
            if acceptKeyword "APPLY" cursor then
                requireSourceParseCapability cursor.Current cursor.SourceApplyJoin
                let source = parseTableSource cursor
                match source with
                | DerivedTable _ when not (isKeyword "ON" cursor.Current || isKeyword "USING" cursor.Current) ->
                    ApplyJoin(ApplyKind.CrossApply, source)
                | _ -> fail cursor.Current "CROSS APPLY requires a derived query without LATERAL, ON or USING"
            else
                expectKeyword "JOIN" cursor
                let source = parseTableSource cursor
                if isKeyword "ON" cursor.Current || isKeyword "USING" cursor.Current then
                    fail cursor.Current "CROSS JOIN must not have ON/USING predicates"
                CrossJoin source
        elif acceptKeyword "OUTER" cursor then
            expectKeyword "APPLY" cursor
            requireSourceParseCapability cursor.Current cursor.SourceApplyJoin
            let source = parseTableSource cursor
            match source with
            | DerivedTable _ when not (isKeyword "ON" cursor.Current || isKeyword "USING" cursor.Current) ->
                ApplyJoin(ApplyKind.OuterApply, source)
            | _ -> fail cursor.Current "OUTER APPLY requires a derived query without LATERAL, ON or USING"
        else
            let kind =
                if acceptKeyword "INNER" cursor then expectKeyword "JOIN" cursor; OnJoinKind.Inner
                elif acceptKeyword "LEFT" cursor then
                    acceptKeyword "OUTER" cursor |> ignore
                    expectKeyword "JOIN" cursor
                    OnJoinKind.Left
                elif acceptKeyword "RIGHT" cursor then
                    acceptKeyword "OUTER" cursor |> ignore
                    expectKeyword "JOIN" cursor
                    OnJoinKind.Right
                elif acceptKeyword "FULL" cursor then
                    acceptKeyword "OUTER" cursor |> ignore
                    expectKeyword "JOIN" cursor
                    OnJoinKind.Full
                elif acceptKeyword "JOIN" cursor then OnJoinKind.Inner
                else fail cursor.Current "Expected JOIN"

            match kind with
            | OnJoinKind.Right -> requireJoinProof cursor.SourceJoins.RightJoin
            | OnJoinKind.Full -> requireJoinProof cursor.SourceJoins.FullJoin
            | OnJoinKind.Inner | OnJoinKind.Left -> ()

            let source = parseTableSource cursor
            match kind, source with
            | (OnJoinKind.Right | OnJoinKind.Full), LateralDerivedTable _ ->
                fail cursor.Current "RIGHT/FULL JOIN LATERAL is not admitted because left-side correlation is not semantically valid for those join directions"
            | _ -> ()
            if acceptKeyword "USING" cursor then
                match SqlUsingJoinCapabilityRules.SourceValidationError(sourceDialectToolType cursor.Dialect) with
                | null -> ()
                | message -> fail cursor.Current message
                expectSymbol '(' cursor
                let columns = ResizeArray<IdentifierPart>()
                let seen = Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
                let parseColumn () =
                    let part = identifierPart cursor
                    if not (seen.Add part.Value) then
                        fail cursor.Current ("JOIN USING column '" + part.Value + "' is declared more than once")
                    part
                columns.Add(parseColumn())
                while acceptSymbol ',' cursor do columns.Add(parseColumn())
                expectSymbol ')' cursor
                UsingJoin(kind, source, columns |> Seq.toList |> NonEmpty.ofList "JOIN USING columns")
            else
                expectKeyword "ON" cursor
                OnJoin(kind, source, parseExpression cursor)

    and private startsJoin (cursor: Cursor) =
        [ "JOIN"; "INNER"; "LEFT"; "RIGHT"; "FULL"; "CROSS"; "OUTER"; "NATURAL" ]
        |> List.exists (fun keyword -> isKeyword keyword cursor.Current)

    and private parseCtes
        (cursor: Cursor)
        (scheduleQuery: (Query -> unit) -> unit)
        (complete: Cte list -> unit) =
        let withToken = cursor.Current
        if not (acceptKeyword "WITH" cursor) then complete []
        else
            let recursiveScope =
                if isKeyword "RECURSIVE" cursor.Current then
                    let token = cursor.Current
                    cursor.Advance()
                    requireSourceParseCapability token cursor.SourceRecursiveCte
                    true
                else
                    false
            // Recursive CTE has its own version and diagnostic contract.
            if cursor.Dialect = SourceDialect.MySql && not recursiveScope then
                requireSourceParseCapability withToken cursor.SourceMySqlOrdinaryCte
            let ctes = ResizeArray<Cte>()
            let rec scheduleOne () =
                let start = cursor.Current.Start
                let name = identifierPart cursor
                let aliases = ResizeArray<IdentifierPart>()
                if acceptSymbol '(' cursor then
                    aliases.Add(identifierPart cursor)
                    while acceptSymbol ',' cursor do aliases.Add(identifierPart cursor)
                    expectSymbol ')' cursor
                expectKeyword "AS" cursor
                expectSymbol '(' cursor
                // Re-enter the SAME heap Query scheduler rather than
                // calling parseQuery on the CLR stack for every WITH body.
                // The callback owns the close-paren, span, and lexical
                // continuation to the next CTE definition.
                scheduleQuery (fun query ->
                    expectSymbol ')' cursor
                    ctes.Add
                        { Name = name
                          ColumnAliases = aliases |> Seq.toList
                          Query = query
                          RecursiveScope = recursiveScope
                          Span = parsedSpan start cursor }
                    if acceptSymbol ',' cursor then scheduleOne ()
                    else complete (ctes |> Seq.toList))
            scheduleOne ()

    // Keep SELECT prefix and suffix semantics shared with the normal
    // parser; the Query scheduler only changes how a derived FROM body
    // suspends and resumes these two otherwise identical steps.
    and private parseSelectPrefix (cursor: Cursor) =
            let start = cursor.Current.Start
            expectKeyword "SELECT" cursor
            let distinctMode =
                if acceptKeyword "DISTINCT" cursor then
                    if acceptKeyword "ON" cursor then
                        match SqlDistinctOnCapabilityRules.SourceValidationError(sourceDialectToolType cursor.Dialect) with
                        | null -> ()
                        | message -> fail cursor.Current message
                        expectSymbol '(' cursor
                        let expressions = ResizeArray<Expr>()
                        expressions.Add(parseExpression cursor)
                        while acceptSymbol ',' cursor do expressions.Add(parseExpression cursor)
                        expectSymbol ')' cursor
                        SelectDistinct.DistinctOn(
                            expressions
                            |> Seq.toList
                            |> NonEmpty.ofList "DISTINCT ON expressions")
                    else
                        SelectDistinct.DistinctRows
                else
                    acceptKeyword "ALL" cursor |> ignore
                    SelectDistinct.AllRows
            let mutable top = None
            if cursor.Dialect = SourceDialect.SqlServer && acceptKeyword "TOP" cursor then
                let value = if acceptSymbol '(' cursor then let v = parseNonNegativeRowCount "TOP" cursor in expectSymbol ')' cursor; v else parseNonNegativeRowCount "TOP" cursor
                top <- Some value
            let projection = ResizeArray<SelectItem>()
            projection.Add(parseSelectItem cursor)
            while acceptSymbol ',' cursor do projection.Add(parseSelectItem cursor)
            start, distinctMode, top, projection

    and private parseSelectAfterFrom (cursor: Cursor) (ctes: Cte list)
        start distinctMode top (projection: ResizeArray<SelectItem>) from =
            let joins = ResizeArray<Join>()
            while acceptSymbol ',' cursor do joins.Add(CrossJoin(parseTableSource cursor))
            while startsJoin cursor do joins.Add(parseJoin cursor)
            let where = if acceptKeyword "WHERE" cursor then Some(parseExpression cursor) else None
            parseSelectWithParsedSources cursor ctes start distinctMode top projection from
                (joins |> Seq.toList) where

    // The heap Query parser supplies already-completed JOIN sources and a
    // correlated WHERE EXISTS expression. Preserve GROUP/HAVING and Select
    // construction in one place for both parser entry routes.
    and private parseSelectWithParsedSources (cursor: Cursor) (ctes: Cte list)
        start distinctMode top (projection: ResizeArray<SelectItem>) from joins where =
            let groupBy = ResizeArray<Expr>()
            if acceptKeyword "GROUP" cursor then
                expectKeyword "BY" cursor
                groupBy.Add(parseExpression cursor)
                while acceptSymbol ',' cursor do groupBy.Add(parseExpression cursor)
            let having = if acceptKeyword "HAVING" cursor then Some(parseExpression cursor) else None
            let select =
                { Ctes = ctes
                  DistinctMode = distinctMode
                  ProjectionItems = projection |> Seq.toList |> NonEmpty.ofList "projection"
                  From = TableModifiers.withQueryClause cursor from
                  Joins = joins
                  Where = where
                  GroupBy = groupBy |> Seq.toList
                  Having = having
                  Span = parsedSpan start cursor }
            select, top

    and private parseSelectWithCtes (cursor: Cursor) (ctes: Cte list) =
        let start, distinctMode, top, projection = parseSelectPrefix cursor
        let from = if acceptKeyword "FROM" cursor then Some(parseTableSource cursor) else None
        parseSelectAfterFrom cursor ctes start distinctMode top projection from

    and private parseOrderItem allowOrdinal (cursor: Cursor) =
        let ordinalBoundary next =
            isSymbol ',' next
            || isKeyword "ASC" next
            || isKeyword "DESC" next
            || isKeyword "NULLS" next
            || isKeyword "LIMIT" next
            || isKeyword "OFFSET" next
            || isKeyword "FETCH" next
            || (cursor.Dialect = SourceDialect.Firebird && isKeyword "ROWS" next)
            || match next.Kind with End | Symbol ')' -> true | _ -> false

        let expression =
            match cursor.Current.Kind, cursor.Peek 1 with
            | IntegerLiteral 0L, next when allowOrdinal && ordinalBoundary next ->
                raise (SqlCompilationException("ORDER BY ordinal must be positive (greater than zero)."))
            | IntegerLiteral value, next when allowOrdinal && value > 0L && value <= int64 Int32.MaxValue && ordinalBoundary next ->
                cursor.Advance()
                OrderOrdinal(PositiveRowCount.create (int value))
            | _ -> parseExpression cursor
        let descending = if acceptKeyword "DESC" cursor then true else acceptKeyword "ASC" cursor |> ignore; false
        let nullOrdering =
            if acceptKeyword "NULLS" cursor then
                let modifierToken = cursor.Current
                if acceptKeyword "FIRST" cursor then
                    requireSourceCapability modifierToken cursor.SourceOrdering.NullsFirst
                    NullOrdering.NullsFirst
                elif acceptKeyword "LAST" cursor then
                    requireSourceCapability modifierToken cursor.SourceOrdering.NullsLast
                    NullOrdering.NullsLast
                else fail cursor.Current "Expected FIRST or LAST after NULLS"
            else NullOrdering.Default
        { Expression = expression; Descending = descending; NullOrdering = nullOrdering }

    and private parseOrderBy allowOrdinal cursor =
        if not (acceptKeyword "ORDER" cursor) then []
        else
            expectKeyword "BY" cursor
            let items = ResizeArray<OrderBy>()
            items.Add(parseOrderItem allowOrdinal cursor)
            while acceptSymbol ',' cursor do items.Add(parseOrderItem allowOrdinal cursor)
            items |> Seq.toList

    and private parseSetOperator (cursor: Cursor) =
        let operatorToken = cursor.Current
        let requireSetAll () =
            // PostgreSQL's established native syntax needs no version
            // gate. Oracle 21c+ must carry a Source capability proof.
            if cursor.Dialect <> SourceDialect.PostgreSql then
                requireSourceParseCapability operatorToken cursor.SourceSetAll
        if acceptKeyword "UNION" cursor then
            if acceptKeyword "ALL" cursor then Some SetOperator.UnionAll
            else
                acceptKeyword "DISTINCT" cursor |> ignore
                Some SetOperator.Union
        elif acceptKeyword "INTERSECT" cursor then
            if acceptKeyword "ALL" cursor then
                requireSetAll ()
                Some SetOperator.IntersectAll
            else
                acceptKeyword "DISTINCT" cursor |> ignore
                Some SetOperator.Intersect
        elif acceptKeyword "EXCEPT" cursor then
            if cursor.Dialect = SourceDialect.Oracle then
                requireSourceParseCapability operatorToken cursor.SourceOracleExceptSyntax
            if acceptKeyword "ALL" cursor then
                requireSetAll ()
                Some SetOperator.ExceptAll
            else
                acceptKeyword "DISTINCT" cursor |> ignore
                Some SetOperator.Except
        elif isOracleMinusSet cursor then
            cursor.Advance()
            if acceptKeyword "ALL" cursor then
                requireSetAll ()
                Some SetOperator.ExceptAll
            else Some SetOperator.Except
        else None

    and private parseQueryTail (cursor: Cursor) =
        let orderBy = parseOrderBy true cursor
        let mutable limit = None
        let mutable offset = None
        let mutable fetchPercent = None
        let mutable fetchWithTies = false
        let mutable usedCommaLimit = false
        let grammar = sourceRowLimitGrammar cursor

        let parseOffsetRowKeyword () =
            if grammar.UsesStandardOffsetFetch then
                if grammar.OffsetRowKeywordOptional then
                    if not (acceptKeyword "ROW" cursor) then
                        acceptKeyword "ROWS" cursor |> ignore
                elif not (acceptKeyword "ROW" cursor || acceptKeyword "ROWS" cursor) then
                    fail cursor.Current (
                        sourceDialectName cursor.Dialect
                        + " OFFSET requires ROW or ROWS after the offset count")

        let parseFetch () =
            if not grammar.SupportsFetch then
                fail cursor.Current (
                    "FETCH FIRST/NEXT is not valid for source dialect "
                    + sourceDialectName cursor.Dialect)
            if grammar.FetchRequiresPrecedingOffset && offset.IsNone then
                fail cursor.Current "SQL Server FETCH requires a preceding OFFSET"
            if not (acceptKeyword "FIRST" cursor || acceptKeyword "NEXT" cursor) then
                fail cursor.Current "Expected FIRST or NEXT after FETCH"

            let mutable parsedRowCount : int option = None
            if isKeyword "ROW" cursor.Current || isKeyword "ROWS" cursor.Current then
                if not grammar.FetchCountOptional then
                    fail cursor.Current "SQL Server FETCH requires an explicit positive integer row count"
                parsedRowCount <- Some 1
            else
                match cursor.Current.Kind, cursor.Peek(1).Kind, cursor.Peek(2).Kind with
                | Operator "-", IntegerLiteral _, Keyword "PERCENT"
                | Operator "-", DecimalLiteral _, Keyword "PERCENT" ->
                    let percentToken = cursor.Current
                    cursor.Advance()
                    parseNonNegativePercentage "FETCH percentage" cursor |> ignore
                    expectKeyword "PERCENT" cursor
                    requireSourceParseCapability percentToken cursor.SourceFetchPercent
                    // Oracle row_limiting_clause treats a negative percentage as zero.
                    fetchPercent <- Some(NonNegativePercentage.create 0M)
                | Keyword "NULL", Keyword "PERCENT", _ ->
                    let percentToken = cursor.Current
                    cursor.Advance()
                    expectKeyword "PERCENT" cursor
                    requireSourceParseCapability percentToken cursor.SourceFetchPercent
                    // Oracle row_limiting_clause treats NULL percentage as zero.
                    fetchPercent <- Some(NonNegativePercentage.create 0M)
                | DecimalLiteral _, Keyword "PERCENT", _
                | IntegerLiteral _, Keyword "PERCENT", _ ->
                    let percentToken = cursor.Current
                    let percent = parseNonNegativePercentage "FETCH percentage" cursor
                    expectKeyword "PERCENT" cursor
                    requireSourceParseCapability percentToken cursor.SourceFetchPercent
                    fetchPercent <- Some percent
                | _ ->
                    let count =
                        if grammar.FetchCountMustBePositive then
                            parsePositiveRowCount "FETCH row count" cursor |> PositiveRowCount.value
                        else
                            parseNonNegativeRowCount "FETCH row count" cursor |> NonNegativeRowCount.value
                    if acceptKeyword "PERCENT" cursor then
                        let percentToken = cursor.Current
                        requireSourceParseCapability percentToken cursor.SourceFetchPercent
                        fetchPercent <- Some(NonNegativePercentage.create (decimal count))
                    else
                        parsedRowCount <- Some count

            if not (acceptKeyword "ROW" cursor || acceptKeyword "ROWS" cursor) then
                fail cursor.Current "Expected ROW or ROWS after FETCH count or percentage"
            if acceptKeyword "WITH" cursor then
                let tiesToken = cursor.Current
                expectKeyword "TIES" cursor
                requireSourceParseCapability tiesToken cursor.SourceFetchWithTies
                if orderBy.IsEmpty then
                    fail tiesToken "FETCH ... WITH TIES requires ORDER BY so tie equality has a defined sort key"
                fetchWithTies <- true
            else
                expectKeyword "ONLY" cursor
            match parsedRowCount, fetchPercent with
            | Some count, None -> limit <- Some(NonNegativeRowCount.create count)
            | None, Some _ -> ()
            | _ -> fail cursor.Current "FETCH must declare exactly one row count or percentage"

        if acceptKeyword "LIMIT" cursor then
            if not grammar.SupportsLimitKeyword then
                fail cursor.Current (
                    "LIMIT is not valid in source dialect " + sourceDialectName cursor.Dialect
                    + "; use the dialect's native row-limiting syntax")

            if acceptKeyword "ALL" cursor then
                if not grammar.SupportsLimitAll then
                    fail cursor.Current (
                        "LIMIT ALL is valid only for PostgreSQL; source dialect "
                        + sourceDialectName cursor.Dialect + " remains fail-closed")
            else
                let first = parseNonNegativeRowCount "LIMIT" cursor
                if acceptSymbol ',' cursor then
                    if not grammar.SupportsCommaLimit then
                        fail cursor.Current "LIMIT offset,row_count is only valid in MySQL and SQLite"
                    usedCommaLimit <- true
                    offset <- Some first
                    limit <- Some(parseNonNegativeRowCount "LIMIT count" cursor)
                else
                    limit <- Some first

            if acceptKeyword "OFFSET" cursor then
                if usedCommaLimit then
                    fail cursor.Current "LIMIT offset,row_count cannot be combined with a separate OFFSET clause"
                if grammar.OffsetRequiresOrderBy && orderBy.IsEmpty then
                    fail cursor.Current (
                        sourceDialectName cursor.Dialect + " OFFSET/FETCH requires ORDER BY")
                offset <- Some(parseNonNegativeRowCount "OFFSET" cursor)
                parseOffsetRowKeyword ()

            if isKeyword "FETCH" cursor.Current then
                fail cursor.Current "LIMIT and FETCH cannot be combined"
        elif acceptKeyword "OFFSET" cursor then
            if grammar.OffsetRequiresLimit then
                fail cursor.Current (
                    "OFFSET requires a preceding LIMIT for source dialect "
                    + sourceDialectName cursor.Dialect)
            if grammar.OffsetRequiresOrderBy && orderBy.IsEmpty then
                fail cursor.Current (
                    sourceDialectName cursor.Dialect + " OFFSET/FETCH requires ORDER BY")
            offset <- Some(parseNonNegativeRowCount "OFFSET" cursor)
            parseOffsetRowKeyword ()
            if acceptKeyword "FETCH" cursor then parseFetch ()
        elif cursor.Dialect = SourceDialect.Firebird && acceptKeyword "ROWS" cursor then
            // Firebird ROWS m TO n uses one-based inclusive endpoints. Keep
            // TO contextual (it is not a globally reserved identifier).
            let first = parseNonNegativeRowCount "ROWS" cursor |> NonNegativeRowCount.value
            match cursor.Current.Kind with
            | Identifier(value, false) when value.Equals("TO", StringComparison.OrdinalIgnoreCase) ->
                cursor.Advance()
                let last = parseNonNegativeRowCount "ROWS TO" cursor |> NonNegativeRowCount.value
                if first = 0 || last < first - 1 then
                    fail cursor.Current "Firebird ROWS range requires a positive start and an inclusive end at least start - 1"
                if last = first - 1 then
                    // Firebird explicitly defines this adjacent inverted interval as empty.
                    limit <- Some(NonNegativeRowCount.create 0)
                else
                    limit <- Some(NonNegativeRowCount.create (last - first + 1))
                    if first > 1 then offset <- Some(NonNegativeRowCount.create (first - 1))
            | _ -> limit <- Some(NonNegativeRowCount.create first)
            if isKeyword "OFFSET" cursor.Current || isKeyword "FETCH" cursor.Current || isKeyword "LIMIT" cursor.Current then
                fail cursor.Current "Firebird ROWS cannot be combined with LIMIT or OFFSET/FETCH"
        elif acceptKeyword "FETCH" cursor then
            parseFetch ()

        orderBy, limit, offset, fetchPercent, fetchWithTies

    and private parseQuery cursor =
        match resolveBoundary cursor (QueryBoundary cursor.Position) with
        | QueryResult(value, _) -> value
        | _ -> invalidOp "Query continuation produced an expression."

    and private parseQueryCore cursor =
        // SET operands form a Query graph. Parenthesized branches are
        // scheduled onto heap continuations instead of recursively calling
        // parseQuery once per UNION/INTERSECT/EXCEPT nesting level.
        // Query->Expr/Source/CTE nesting is a separate traversal class.
        let pending = ResizeArray<unit -> unit>()
        let push action = pending.Add(action)
        let mutable parsed = Unchecked.defaultof<Query>

        let rec scheduleQuery (complete: Query -> unit) =
            push (fun () ->
                RewriteStackSafety.parse cursor.Current.Start
                let start = cursor.Current.Start
                parseCtes cursor scheduleQuery (fun ctes ->
                    scheduleSelectWithCtes ctes (fun (head, top) ->
                        let initial: Query =
                            { Head = head
                              SetOperations = []
                              OrderBy = []
                              Limit = top
                              Offset = None
                              FetchPercent = None
                              FetchWithTies = false
                              Span = head.Span }
                        let intersects = ResizeArray<SetBranch>()
                        let lowerBranches = ResizeArray<SetBranch>()

                        let rec scanInitialIntersects () =
                            if isKeyword "INTERSECT" cursor.Current then
                                match parseSetOperator cursor with
                                | Some operator ->
                                    scheduleOperand (fun branch ->
                                        intersects.Add { Operator = operator; Query = branch }
                                        push scanInitialIntersects)
                                | None -> push scanLowerBranches
                            else push scanLowerBranches

                        and scanLowerBranches () =
                            if isKeyword "UNION" cursor.Current
                               || isKeyword "EXCEPT" cursor.Current
                               || isOracleMinusSet cursor then
                                // Oracle's left-to-right grammar and Core's
                                // higher-INTERSECT-precedence grammar agree
                                // when the INTERSECT chain appears on the
                                // *left* of the lower-precedence operator.
                                // A following unparenthesized INTERSECT on
                                // the right must not be absorbed into an AST
                                // subtree with different source semantics.
                                match parseSetOperator cursor with
                                | Some operator ->
                                    scheduleOperandWithIntersects (fun branch ->
                                        lowerBranches.Add { Operator = operator; Query = branch }
                                        push scanLowerBranches)
                                | None -> push finish
                            else push finish

                        and finish () =
                            let orderBy, tailLimit, offset, fetchPercent, fetchWithTies =
                                parseQueryTail cursor
                            let limit =
                                match initial.Limit, tailLimit with
                                | Some value, None -> Some value
                                | None, value -> value
                                | Some _, Some _ ->
                                    fail cursor.Current "TOP cannot be combined with OFFSET/FETCH row limiting"
                            complete
                                { initial with
                                    SetOperations =
                                        (intersects |> Seq.toList) @ (lowerBranches |> Seq.toList)
                                    OrderBy = orderBy
                                    Limit = limit
                                    Offset = offset
                                    FetchPercent = fetchPercent
                                    FetchWithTies = fetchWithTies
                                    Span = parsedSpan start cursor }

                        push scanInitialIntersects)))

        // A derived FROM is an ordinary Query boundary. The inner query
        // completes through the same heap scheduler, then resumes SELECT
        // suffix parsing without re-entering parseQuery on the CLR stack.
        and scheduleSource (complete: TableSource -> unit) =
            let lateralToken = cursor.Current
            let isLateral = acceptKeyword "LATERAL" cursor
            if isLateral then
                requireSourceParseCapability lateralToken cursor.SourceLateralDerivedTable
            if acceptSymbol '(' cursor then
                scheduleQuery (fun query ->
                    expectSymbol ')' cursor
                    let source = TableModifiers.derived cursor query isLateral
                    push (fun () -> complete source))
            elif isLateral then
                fail cursor.Current "Core currently models LATERAL only for derived subqueries"
            else
                // Named tables have no nested Query boundary, and retain the
                // same alias/identifier parser as the existing source path.
                let source = TableModifiers.named cursor
                push (fun () -> complete source)

        and scheduleSelectWithCtes (ctes: Cte list) (complete: Select * NonNegativeRowCount option -> unit) =
            if cursor.StandaloneCaseScalarSelectProjection() then
                let start = cursor.Current.Start
                expectKeyword "SELECT" cursor
                let caseStart = cursor.Current.Start
                expectKeyword "CASE" cursor
                expectKeyword "WHEN" cursor
                let condition = parseExpression cursor
                expectKeyword "THEN" cursor
                let queryStart = cursor.Current.Start
                expectSymbol '(' cursor
                scheduleQuery (fun child ->
                    expectSymbol ')' cursor
                    let childExpression = markExpr queryStart cursor (ScalarSubquery child)
                    expectKeyword "ELSE" cursor
                    let fallback = parseExpression cursor
                    expectKeyword "END" cursor
                    let projected =
                        SearchedCase(
                            NonEmpty.ofList "CASE branches"
                                [ { Condition = condition; Result = childExpression } ],
                            Some fallback)
                    let projection = ResizeArray<SelectItem>()
                    projection.Add
                        { Expression = markExpr caseStart cursor projected
                          Alias = None }
                    scheduleSelectAfterPrefix ctes complete start SelectDistinct.AllRows None projection)
            elif cursor.StandaloneScalarSelectProjection() then
                let start = cursor.Current.Start
                expectKeyword "SELECT" cursor
                let expressionStart = cursor.Current.Start
                expectSymbol '(' cursor
                scheduleQuery (fun child ->
                    expectSymbol ')' cursor
                    let expression = markExpr expressionStart cursor (ScalarSubquery child)
                    let alias = parseSelectAlias cursor
                    let projection = ResizeArray<SelectItem>()
                    projection.Add
                        { Expression = expression
                          Alias = alias }
                    scheduleSelectAfterPrefix ctes complete start SelectDistinct.AllRows None projection)
            else
                let start, distinctMode, top, projection = parseSelectPrefix cursor
                scheduleSelectAfterPrefix ctes complete start distinctMode top projection

        and scheduleSelectAfterPrefix (ctes: Cte list)
            (complete: Select * NonNegativeRowCount option -> unit)
            start distinctMode top (projection: ResizeArray<SelectItem>) =
            let finish from =
                let joins = ResizeArray<Join>()
                let finishWhere where =
                    push (fun () ->
                        complete (parseSelectWithParsedSources cursor ctes start distinctMode top
                                    projection from (joins |> Seq.toList) where))
                let rec scanCommaSources () =
                    if acceptSymbol ',' cursor then
                        scheduleSource (fun source ->
                            joins.Add(CrossJoin source)
                            push scanCommaSources)
                    else push scanJoins

                and scanJoins () =
                    if startsJoin cursor then
                        // JOIN LATERAL creates a Query→Source→Query boundary.
                        // Do not enter the old parseJoin→parseTableSource
                        // recursive callback path for this proven syntax.
                        if (isKeyword "CROSS" cursor.Current || isKeyword "OUTER" cursor.Current)
                           && isKeyword "APPLY" (cursor.Peek 1) then
                            let kind =
                                if isKeyword "CROSS" cursor.Current then ApplyKind.CrossApply
                                else ApplyKind.OuterApply
                            let token = cursor.Current
                            cursor.Advance()
                            cursor.Advance()
                            requireSourceParseCapability token cursor.SourceApplyJoin
                            scheduleSource (fun source ->
                                match source with
                                | DerivedTable _ when not (isKeyword "ON" cursor.Current || isKeyword "USING" cursor.Current) ->
                                    joins.Add(ApplyJoin(kind, source))
                                    push scanJoins
                                | _ -> fail cursor.Current "APPLY requires a derived query without LATERAL, ON or USING")
                        elif isKeyword "JOIN" cursor.Current &&
                           isKeyword "LATERAL" (cursor.Peek 1) then
                            cursor.Advance()
                            scheduleSource (fun source ->
                                expectKeyword "ON" cursor
                                let predicate = parseExpression cursor
                                joins.Add(OnJoin(OnJoinKind.Inner, source, predicate))
                                push scanJoins)
                        else
                            joins.Add(parseJoin cursor)
                            push scanJoins
                    else push scanWhere

                and scanWhere () =
                    if acceptKeyword "WHERE" cursor then
                        if cursor.StandaloneWhereExists() then
                            // A sole EXISTS operand can re-enter this exact
                            // heap scheduler; complex expressions keep the
                            // original parser and precedence rules.
                            let expressionStart = cursor.Current.Start
                            cursor.Advance()
                            expectSymbol '(' cursor
                            scheduleQuery (fun query ->
                                expectSymbol ')' cursor
                                finishWhere (Some(markExpr expressionStart cursor (Exists(query, false)))))
                        elif cursor.StandaloneWhereInSubquery() then
                            let expressionStart = cursor.Current.Start
                            let value = markExpr expressionStart cursor (Column(identifier cursor))
                            expectKeyword "IN" cursor
                            expectSymbol '(' cursor
                            scheduleQuery (fun query ->
                                expectSymbol ')' cursor
                                finishWhere (Some(markExpr expressionStart cursor (InSubquery(value, query, false)))))
                        else finishWhere (Some(parseExpression cursor))
                    else finishWhere None

                push scanCommaSources
            if acceptKeyword "FROM" cursor then
                scheduleSource (fun source -> finish (Some source))
            else finish None

        and scheduleOperand (complete: Query -> unit) =
            if acceptSymbol '(' cursor then
                scheduleQuery (fun query ->
                    expectSymbol ')' cursor
                    complete query)
            else
                scheduleSelectWithCtes [] (fun (head, top) ->
                    complete
                        { Head = head
                          SetOperations = []
                          OrderBy = []
                          Limit = top
                          Offset = None
                          FetchPercent = None
                          FetchWithTies = false
                          Span = head.Span })

        and scheduleOperandWithIntersects (complete: Query -> unit) =
            scheduleOperand (fun baseQuery ->
                if cursor.Dialect = SourceDialect.Oracle then
                    // Oracle's native set operators associate from left to
                    // right. Only parentheses consumed *inside* scheduleOperand
                    // can create a nested right operand; do not absorb any
                    // unparenthesized trailing INTERSECT into the right arm.
                    // Leave that token for the outer parser to reject until
                    // explicit left-grouping can be represented canonically.
                    complete baseQuery
                else
                    let branches = ResizeArray<SetBranch>(baseQuery.SetOperations)
                    let rec scanIntersects () =
                        if isKeyword "INTERSECT" cursor.Current then
                            match parseSetOperator cursor with
                            | Some(SetOperator.Intersect as operator)
                            | Some(SetOperator.IntersectAll as operator) ->
                                if not baseQuery.OrderBy.IsEmpty || baseQuery.Offset.IsSome then
                                    fail cursor.Current
                                        "A parenthesized set operand with a local ORDER BY/OFFSET cannot be followed by INTERSECT without an explicit set-term wrapper"
                                scheduleOperand (fun branch ->
                                    branches.Add { Operator = operator; Query = branch }
                                    push scanIntersects)
                            | _ ->
                                complete { baseQuery with SetOperations = branches |> Seq.toList }
                        else
                            complete { baseQuery with SetOperations = branches |> Seq.toList }
                    push scanIntersects)

        scheduleQuery (fun query -> parsed <- query)
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let task = pending.[last]
            pending.RemoveAt(last)
            task ()
        parsed

    and private ensureUniqueInsertColumns (cursor: Cursor) (columns: IdentifierPart list) =
        let seen = Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
        for column in columns do
            if not (seen.Add column.Value) then fail cursor.Current ("Duplicate INSERT target column '" + column.Value + "'")

    and private parseConflict (cursor: Cursor) =
        if not (acceptKeyword "ON" cursor) then None
        else
            expectKeyword "CONFLICT" cursor
            let targets =
                if acceptSymbol '(' cursor then
                    let values = ResizeArray<Identifier>()
                    let seenTargets = Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    let parseTarget () =
                        let part = identifierPart cursor
                        if not (seenTargets.Add part.Value) then
                            fail cursor.Current ("ON CONFLICT target column '" + part.Value + "' is declared more than once")
                        singlePartIdentifier part
                    values.Add(parseTarget())
                    while acceptSymbol ',' cursor do values.Add(parseTarget())
                    expectSymbol ')' cursor
                    Some(values |> Seq.toList |> NonEmpty.ofList "conflict target")
                else
                    None
            expectKeyword "DO" cursor
            let action =
                if acceptKeyword "NOTHING" cursor then InsertConflictAction.DoNothing
                elif acceptKeyword "UPDATE" cursor then
                    if Option.isNone targets then
                        fail cursor.Current "ON CONFLICT DO UPDATE requires an explicit conflict target in the modeled Core grammar"
                    expectKeyword "SET" cursor
                    let assignments = ResizeArray<ConflictAssignment>()
                    let seenAssignments = Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    let parseAssignment () : ConflictAssignment =
                        let targetPart = identifierPart cursor
                        if not (seenAssignments.Add targetPart.Value) then
                            fail cursor.Current ("ON CONFLICT UPDATE assigns column '" + targetPart.Value + "' more than once")
                        let target = singlePartIdentifier targetPart
                        expectOperator "=" cursor
                        let parsedValue = parseExpression cursor
                        let value =
                            match ConflictValue.tryOfExpression parsedValue with
                            | Ok deterministic -> deterministic
                            | Error message -> fail cursor.Current message
                        { Target = target; Value = value }
                    assignments.Add(parseAssignment())
                    while acceptSymbol ',' cursor do assignments.Add(parseAssignment())
                    match cursor.Current.Kind with
                    | End
                    | Symbol ';'
                    | Keyword "RETURNING" -> ()
                    | _ ->
                        fail cursor.Current
                            "ON CONFLICT DO UPDATE conflict clause contains an unsupported trailing clause; conflict predicates and richer vendor grammar remain fail-closed"
                    UpdateProposedValues(assignments |> Seq.toList |> NonEmpty.ofList "conflict assignments")
                else fail cursor.Current "Expected NOTHING or UPDATE after ON CONFLICT DO"
            Some { TargetColumns = targets; Action = action }

    and private parseInsert (cursor: Cursor) =
        expectKeyword "INSERT" cursor
        expectKeyword "INTO" cursor
        let target = identifier cursor
        let columns = ResizeArray<IdentifierPart>()
        if acceptSymbol '(' cursor then
            columns.Add(identifierPart cursor)
            while acceptSymbol ',' cursor do columns.Add(identifierPart cursor)
            expectSymbol ')' cursor
        ensureUniqueInsertColumns cursor (columns |> Seq.toList)
        let output = parseSqlServerOutput DmlOperation.Insert cursor
        let input =
            if acceptKeyword "VALUES" cursor then
                let rows = ResizeArray<NonEmpty<Expr>>()
                let parseRow () =
                    expectSymbol '(' cursor
                    let values = ResizeArray<Expr>()
                    values.Add(parseExpression cursor)
                    while acceptSymbol ',' cursor do values.Add(parseExpression cursor)
                    expectSymbol ')' cursor
                    if columns.Count > 0 && values.Count <> columns.Count then
                        fail cursor.Current (
                            "INSERT row has " + string values.Count
                            + " values but " + string columns.Count
                            + " columns were declared")
                    values |> Seq.toList |> NonEmpty.ofList "values"
                rows.Add(parseRow())
                while acceptSymbol ',' cursor do rows.Add(parseRow())
                let parsedRows = rows |> Seq.toList
                if columns.Count = 0 then
                    let widths = parsedRows |> List.map NonEmpty.length |> List.distinct
                    if widths.Length <> 1 then
                        fail cursor.Current "INSERT VALUES without an explicit column list requires every VALUES row to have the same width"
                Values(parsedRows |> NonEmpty.ofList "rows")
            elif isKeyword "SELECT" cursor.Current || isKeyword "WITH" cursor.Current then QuerySource(parseQuery cursor)
            elif acceptKeyword "DEFAULT" cursor then expectKeyword "VALUES" cursor; DefaultValues
            else fail cursor.Current "Expected VALUES, SELECT, or DEFAULT VALUES"
        let conflict =
            if isKeyword "ON" cursor.Current
               && isKeyword "DUPLICATE" (cursor.Peek 1)
               && isKeyword "KEY" (cursor.Peek 2) then
                fail cursor.Current
                    "MySQL ON DUPLICATE KEY UPDATE has no explicit conflict target and is not represented by the deterministic portable conflict clause"
            elif isKeyword "ON" cursor.Current then
                if cursor.Dialect <> SourceDialect.PostgreSql && cursor.Dialect <> SourceDialect.SQLite then
                    fail cursor.Current "ON CONFLICT is not valid in this source dialect"
                requireSourceParseCapability cursor.Current cursor.SourceOnConflict
                parseConflict cursor
            else None
        { Target = target
          Columns = columns |> Seq.toList
          Input = input
          Conflict = conflict
          Returning = if output.IsEmpty then parseReturning cursor else output }

    and private parseFirebirdUpsert (cursor: Cursor) =
        expectKeyword "UPDATE" cursor
        expectKeyword "OR" cursor
        expectKeyword "INSERT" cursor
        expectKeyword "INTO" cursor
        let target = identifier cursor
        expectSymbol '(' cursor
        let columns = ResizeArray<IdentifierPart>()
        columns.Add(identifierPart cursor)
        while acceptSymbol ',' cursor do columns.Add(identifierPart cursor)
        expectSymbol ')' cursor
        ensureUniqueInsertColumns cursor (columns |> Seq.toList)
        expectKeyword "VALUES" cursor
        expectSymbol '(' cursor
        let values = ResizeArray<Expr>()
        values.Add(parseExpression cursor)
        while acceptSymbol ',' cursor do values.Add(parseExpression cursor)
        expectSymbol ')' cursor
        if not (acceptKeyword "MATCHING" cursor) then
            fail cursor.Current "Firebird UPDATE OR INSERT requires explicit MATCHING"
        expectSymbol '(' cursor
        let targets = ResizeArray<Identifier>()
        targets.Add(singlePartIdentifier (identifierPart cursor))
        while acceptSymbol ',' cursor do targets.Add(singlePartIdentifier (identifierPart cursor))
        expectSymbol ')' cursor
        let assignments =
            columns
            |> Seq.map (fun column ->
                let identifier = singlePartIdentifier column
                { Target = identifier
                  Value = ConflictProposedColumn identifier })
            |> Seq.toList
        let action =
            UpdateProposedValues(NonEmpty.ofList "conflict assignments" assignments)
        { Target = target
          Columns = columns |> Seq.toList
          Input = Values(NonEmpty.create (values |> Seq.toList |> NonEmpty.ofList "values") [])
          Conflict = Some { TargetColumns = Some(targets |> Seq.toList |> NonEmpty.ofList "conflict target"); Action = action }
          Returning = parseReturning cursor }

    and private parseDmlTargetAlias (cursor: Cursor) =
        let aliasToken = cursor.Current
        let alias =
            if acceptKeyword "AS" cursor then
                Some(aliasIdentifierPart cursor)
            elif cursor.Dialect = SourceDialect.SQLite then None
            else
                match cursor.Current.Kind with
                | Identifier _ -> Some(identifierPart cursor)
                | Keyword value when isContextualIdentifierKeyword value -> Some(identifierPart cursor)
                | _ -> None
        alias |> Option.iter (fun _ -> requireSourceParseCapability aliasToken cursor.SourceDml.TargetAlias)
        alias

    and private parseNamedDmlSources cursor =
        let values = ResizeArray<TableSource>()
        values.Add(parseTableSource cursor)
        while acceptSymbol ',' cursor do values.Add(parseTableSource cursor)
        values |> Seq.toList

    and private parseMerge (cursor: Cursor) =
        if cursor.Dialect <> SourceDialect.SqlServer then
            fail cursor.Current "MERGE is currently modeled only for the SQL Server source dialect"
        requireSourceParseCapability cursor.Current cursor.SourceDml.Merge
        expectKeyword "MERGE" cursor
        acceptKeyword "INTO" cursor |> ignore
        let target = identifier cursor

        let requiredAlias context =
            if acceptKeyword "AS" cursor then
                aliasIdentifierPart cursor
            else
                match cursor.Current.Kind with
                | Identifier _ -> aliasIdentifierPart cursor
                | Keyword value when isAliasKeyword value -> aliasIdentifierPart cursor
                | _ -> fail cursor.Current ("MERGE requires an explicit " + context + " alias")

        let targetAlias = requiredAlias "target"
        expectKeyword "USING" cursor
        expectSymbol '(' cursor
        expectKeyword "VALUES" cursor
        expectSymbol '(' cursor
        let sourceValues = ResizeArray<Expr>()
        sourceValues.Add(parseExpression cursor)
        while acceptSymbol ',' cursor do sourceValues.Add(parseExpression cursor)
        expectSymbol ')' cursor
        expectSymbol ')' cursor
        let sourceAlias = requiredAlias "source"
        expectSymbol '(' cursor
        let sourceColumns = ResizeArray<IdentifierPart>()
        sourceColumns.Add(identifierPart cursor)
        while acceptSymbol ',' cursor do sourceColumns.Add(identifierPart cursor)
        expectSymbol ')' cursor
        if sourceColumns.Count <> sourceValues.Count then
            fail cursor.Current "MERGE source column aliases must match the single VALUES row width exactly"
        ensureUniqueInsertColumns cursor (sourceColumns |> Seq.toList)

        expectKeyword "ON" cursor
        let matchPredicate = parseExpression cursor
        let mutable matchedAction : MergeMatchedAction option = None
        let mutable notMatchedAction : MergeInsertAction option = None

        while acceptKeyword "WHEN" cursor do
            if acceptKeyword "MATCHED" cursor then
                if matchedAction.IsSome then
                    fail cursor.Current "MERGE admits at most one WHEN MATCHED action in the canonical Core subset"
                expectKeyword "THEN" cursor
                if acceptKeyword "DELETE" cursor then
                    matchedAction <- Some MergeDelete
                elif acceptKeyword "UPDATE" cursor then
                    expectKeyword "SET" cursor
                    let assignments = ResizeArray<Assignment>()
                    let seen = Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    let parseAssignment () : Assignment =
                        let targetPart = identifierPart cursor
                        if not (seen.Add targetPart.Value) then
                            fail cursor.Current ("MERGE UPDATE assigns column '" + targetPart.Value + "' more than once")
                        expectOperator "=" cursor
                        { Target = singlePartIdentifier targetPart
                          Value = parseExpression cursor }
                    assignments.Add(parseAssignment())
                    while acceptSymbol ',' cursor do assignments.Add(parseAssignment())
                    matchedAction <-
                        Some(MergeUpdate(assignments |> Seq.toList |> NonEmpty.ofList "merge update assignments"))
                else
                    fail cursor.Current "WHEN MATCHED supports only UPDATE SET or DELETE in the canonical Core subset"
            elif acceptKeyword "NOT" cursor then
                expectKeyword "MATCHED" cursor
                if notMatchedAction.IsSome then
                    fail cursor.Current "MERGE admits at most one WHEN NOT MATCHED action in the canonical Core subset"
                expectKeyword "THEN" cursor
                expectKeyword "INSERT" cursor
                expectSymbol '(' cursor
                let columns = ResizeArray<Identifier>()
                columns.Add(singlePartIdentifier (identifierPart cursor))
                while acceptSymbol ',' cursor do columns.Add(singlePartIdentifier (identifierPart cursor))
                expectSymbol ')' cursor
                expectKeyword "VALUES" cursor
                expectSymbol '(' cursor
                let values = ResizeArray<Expr>()
                values.Add(parseExpression cursor)
                while acceptSymbol ',' cursor do values.Add(parseExpression cursor)
                expectSymbol ')' cursor
                if columns.Count <> values.Count then
                    fail cursor.Current "MERGE INSERT columns and values must have the same width"
                notMatchedAction <-
                    Some
                        { MergeInsertAction.InsertColumns =
                            columns |> Seq.toList |> NonEmpty.ofList "merge insert columns"
                          InsertValues =
                            values |> Seq.toList |> NonEmpty.ofList "merge insert values" }
            else
                fail cursor.Current "MERGE supports only WHEN MATCHED and WHEN NOT MATCHED actions in the canonical Core subset"

        if matchedAction.IsNone && notMatchedAction.IsNone then
            fail cursor.Current "MERGE requires at least one WHEN action"
        if not (isSymbol ';' cursor.Current) then
            fail cursor.Current "SQL Server MERGE requires a terminating semicolon in the canonical Core source grammar"

        { Target = target
          TargetAlias = targetAlias
          Source =
            { Alias = sourceAlias
              SourceColumns = sourceColumns |> Seq.toList |> NonEmpty.ofList "merge source columns"
              SourceValues = sourceValues |> Seq.toList |> NonEmpty.ofList "merge source values" }
          MatchPredicate = matchPredicate
          Matched = matchedAction
          NotMatched = notMatchedAction }

    and private parseUpdate cursor =
        expectKeyword "UPDATE" cursor
        let target = identifier cursor
        let targetAlias = parseDmlTargetAlias cursor
        expectKeyword "SET" cursor
        let assignments = ResizeArray<Assignment>()
        let seenAssignments = Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase)
        let parseAssignment () : Assignment =
            let targetColumn = identifier cursor
            let parts = Identifier.parts targetColumn
            // Oracle allows target-qualified SET assignments, and real 26ai
            // requires them when the FROM relation exposes the same column
            // name (otherwise ORA-00918). Do not accept a FROM alias as an
            // assignment destination, and do not change other dialects.
            if parts.Length <> 1 then
                let oracleIdentity (part: IdentifierPart) =
                    if part.WasQuoted then part.Value
                    else part.Value.ToUpperInvariant()
                let targetQualifier =
                    match targetAlias with
                    | Some alias -> alias
                    | None -> Identifier.parts target |> List.last
                match parts with
                | [ qualifier; _ ] when cursor.Dialect = SourceDialect.Oracle
                                          && oracleIdentity qualifier = oracleIdentity targetQualifier ->
                    ()
                | _ ->
                    fail cursor.Current "UPDATE assignment must name the unqualified target column or Oracle target qualifier"
            let columnName = parts |> List.last |> fun part -> part.Value
            if not (seenAssignments.Add columnName) then
                fail cursor.Current ("UPDATE assigns column '" + columnName + "' more than once")
            expectOperator "=" cursor
            { Target = targetColumn; Value = parseExpression cursor }
        assignments.Add(parseAssignment())
        while acceptSymbol ',' cursor do assignments.Add(parseAssignment())
        let output = parseSqlServerOutput DmlOperation.Update cursor
        let from =
            if acceptKeyword "FROM" cursor then
                requireSourceParseCapability cursor.Current cursor.SourceDml.UpdateFrom
                parseNamedDmlSources cursor
            else []
        { Ctes = []
          Target = target
          TargetAlias = targetAlias
          AssignmentItems = assignments |> Seq.toList |> NonEmpty.ofList "assignments"
          From = from
          Where = if acceptKeyword "WHERE" cursor then Some(parseExpression cursor) else None
          Returning = if output.IsEmpty then parseReturning cursor else output }

    and private parseDelete cursor =
        expectKeyword "DELETE" cursor
        expectKeyword "FROM" cursor
        let target = identifier cursor
        let targetAlias = parseDmlTargetAlias cursor
        let output = parseSqlServerOutput DmlOperation.Delete cursor
        let using =
            if isKeyword "USING" cursor.Current then
                let token = cursor.Current
                cursor.Advance()
                if cursor.Dialect <> SourceDialect.PostgreSql
                   && cursor.Dialect <> SourceDialect.Oracle then
                    fail token "DELETE ... USING is valid only for PostgreSQL and Oracle 26+ source grammar"
                requireSourceParseCapability token cursor.SourceDml.DeleteUsing
                parseNamedDmlSources cursor
            elif isKeyword "FROM" cursor.Current then
                let token = cursor.Current
                if cursor.Dialect <> SourceDialect.SqlServer
                   && cursor.Dialect <> SourceDialect.Oracle then
                    fail token "Joined DELETE ... FROM source grammar is valid only for SQL Server and Oracle 26+"
                cursor.Advance()
                requireSourceParseCapability token cursor.SourceDml.DeleteUsing
                parseNamedDmlSources cursor
            else []
        { Ctes = []
          Target = target
          TargetAlias = targetAlias
          Using = using
          Where = if acceptKeyword "WHERE" cursor then Some(parseExpression cursor) else None
          Returning = if output.IsEmpty then parseReturning cursor else output }

    /// Route a proven WITH INSERT statement only after all complete CTE headers.
    /// A CTE name or output alias may itself be a contextual INSERT keyword.
    /// This is a bounded lexical preflight; parseCtes remains the sole owner
    /// of actual grammar validation and Query construction.
    let private readOnlyWithMutationHead (cursor: Cursor) =
        let mutable offset = 1 // The first WITH has not been consumed.
        let mutable invalid = false
        let peek () = cursor.Peek(offset)
        let consume () =
            RewriteResourceBudget.checkpoint ()
            let token = peek ()
            offset <- offset + 1
            token

        let skipParenthesized () =
            if not (isSymbol '(' (peek ())) then
                invalid <- true
            else
                let mutable depth = 0
                let mutable completed = false
                while not invalid && not completed do
                    match (consume ()).Kind with
                    | Symbol '(' -> depth <- depth + 1
                    | Symbol ')' ->
                        depth <- depth - 1
                        if depth = 0 then completed <- true
                    | End -> invalid <- true
                    | _ -> ()

        if isKeyword "RECURSIVE" (peek ()) then
            consume () |> ignore

        let mutable foundHead = false
        while not invalid && not foundHead do
            // The full parser validates the name spelling, alias list and
            // AS clause. This scanner only locates the physical CTE body.
            match (consume ()).Kind with
            | End -> invalid <- true
            | _ -> ()
            if not invalid && isSymbol '(' (peek ()) then
                skipParenthesized ()
            if not invalid && isKeyword "AS" (peek ()) then
                consume () |> ignore
            else
                invalid <- true
            if not invalid then skipParenthesized ()
            if not invalid && isSymbol ',' (peek ()) then
                consume () |> ignore
            else
                foundHead <- true
        if invalid then None
        else
            match (peek ()).Kind with
            | Keyword "INSERT" -> Some "INSERT"
            | Keyword "UPDATE" -> Some "UPDATE"
            | Keyword "DELETE" -> Some "DELETE"
            | _ -> None

    /// Read-only statement CTEs feeding INSERT SELECT retain the typed
    /// QuerySource graph, proven for PostgreSQL, SQLite and SQL Server.
    /// All three renderers emit the CTEs *before* INSERT; Mutation policy
    /// remains unchanged and no opaque SQL text is spliced into the AST.
    let private parseReadOnlyStatementCtes (cursor: Cursor) =
        let pending = ResizeArray<unit -> unit>()
        let mutable ctes: Cte list = []
        let mutable completed = false
        parseCtes cursor
            (fun resume -> pending.Add(fun () -> resume (parseQuery cursor)))
            (fun values ->
                ctes <- values
                completed <- true)
        while pending.Count > 0 do
            RewriteResourceBudget.checkpoint ()
            let last = pending.Count - 1
            let action = pending.[last]
            pending.RemoveAt(last)
            action ()
        if not completed || ctes.IsEmpty then
            fail cursor.Current "WITH INSERT requires one or more read-only CTEs"
        if ctes |> List.exists (fun cte -> cte.RecursiveScope) then
            fail cursor.Current "Recursive statement-level WITH mutation CTE is not yet proven"
        ctes

    /// SQL Server permits UPDATE/DELETE of a directly updatable CTE name.
    /// That is *not* the physical table named by the unqualified target.
    /// Until underlying write-target lineage is attested, fail closed:
    /// otherwise a declared CTE alias could bypass the table allowlist.
    let private requirePhysicalSqlServerMutationTarget (cursor: Cursor) (ctes: Cte list) (target: Identifier) =
        match Identifier.parts target with
        | [ part ] when ctes |> List.exists (fun cte ->
            StringComparer.OrdinalIgnoreCase.Equals(part.Value, cte.Name.Value)) ->
            fail cursor.Current
                "SQL Server CTE name is not a verified physical mutation target; CTE-target writes require separate catalog lineage proof"
        | _ -> ()

    let private parseReadOnlyWithInsert (cursor: Cursor) =
        if cursor.Dialect = SourceDialect.SqlServer then
            requireSourceParseCapability cursor.Current cursor.SourceSqlServerWithMutationCte
        let ctes = parseReadOnlyStatementCtes cursor
        let insert = parseInsert cursor
        if cursor.Dialect = SourceDialect.SqlServer then
            requirePhysicalSqlServerMutationTarget cursor ctes insert.Target
        // SQLite's INSERT SELECT with a FROM and an UPSERT clause is
        // ambiguous without an explicit SELECT WHERE (even WHERE true).
        // Reject rather than inserting a predicate or assuming PostgreSQL
        // grammar/semantics are portable.
        let sqliteUpsertAmbiguous =
            match insert.Input with
            | QuerySource query ->
                cursor.Dialect = SourceDialect.SQLite
                && insert.Conflict.IsSome
                && query.Head.From.IsSome
                && query.Head.Where.IsNone
            | _ -> false
        if sqliteUpsertAmbiguous then
            fail cursor.Current
                "SQLite INSERT SELECT with a FROM and ON CONFLICT requires an explicit SELECT WHERE clause"
        match insert.Input with
        | QuerySource query
            when query.Head.Ctes.IsEmpty ->
            InsertStatement
                { insert with
                    Input =
                        QuerySource
                            { query with
                                Head = { query.Head with Ctes = ctes } } }
        | _ ->
            fail cursor.Current
                "Statement-level WITH INSERT supports only read-only CTEs feeding INSERT SELECT without a nested input WITH"

    /// Proven native PostgreSQL, SQLite and MySQL read-only statement CTEs
    /// remain typed UPDATE nodes, never textual SQL prefixes.
    let private parseReadOnlyWithUpdate (cursor: Cursor) =
        if cursor.Dialect <> SourceDialect.PostgreSql
           && cursor.Dialect <> SourceDialect.SQLite
           && cursor.Dialect <> SourceDialect.MySql
           && cursor.Dialect <> SourceDialect.SqlServer then
            fail cursor.Current "Statement-level WITH UPDATE has no source dialect proof"
        if cursor.Dialect = SourceDialect.SqlServer then
            requireSourceParseCapability cursor.Current cursor.SourceSqlServerWithMutationCte
        if cursor.Dialect = SourceDialect.SQLite then
            requireSourceParseCapability cursor.Current cursor.SourceSqliteWithUpdateCte
        if cursor.Dialect = SourceDialect.MySql then
            requireSourceParseCapability cursor.Current cursor.SourceMySqlWithUpdateCte
        let ctes = parseReadOnlyStatementCtes cursor
        let update = parseUpdate cursor
        if cursor.Dialect = SourceDialect.SqlServer then
            requirePhysicalSqlServerMutationTarget cursor ctes update.Target
        // Cardinality is proven from the *bound* CTE graph at compilation
        // time. Source parsing recognizes native SQL Server JOIN grammar
        // without declaring unverified multi-row matches safe.
        UpdateStatement { update with Ctes = ctes }

    /// Proven native PostgreSQL / SQLite / MySQL read-only statement CTEs
    /// precede a typed DELETE, never an opaque source SQL prefix.
    let private parseReadOnlyWithDelete (cursor: Cursor) =
        if cursor.Dialect <> SourceDialect.PostgreSql
           && cursor.Dialect <> SourceDialect.SQLite
           && cursor.Dialect <> SourceDialect.MySql
           && cursor.Dialect <> SourceDialect.SqlServer then
            fail cursor.Current "Statement-level WITH DELETE has no source dialect proof"
        if cursor.Dialect = SourceDialect.SqlServer then
            requireSourceParseCapability cursor.Current cursor.SourceSqlServerWithMutationCte
        if cursor.Dialect = SourceDialect.SQLite then
            requireSourceParseCapability cursor.Current cursor.SourceSqliteWithDeleteCte
        if cursor.Dialect = SourceDialect.MySql then
            requireSourceParseCapability cursor.Current cursor.SourceMySqlWithDeleteCte
        let ctes = parseReadOnlyStatementCtes cursor
        let delete = parseDelete cursor
        if cursor.Dialect = SourceDialect.SqlServer then
            requirePhysicalSqlServerMutationTarget cursor ctes delete.Target
        // The compiled SQL Server joined-delete renderer restates the
        // physical target in its native FROM list after typed proof.
        DeleteStatement { delete with Ctes = ctes }

    let parseForWith semantics dialect (sql: string) =
        if String.IsNullOrWhiteSpace(sql) then invalidArg "sql" "SQL text cannot be empty."
        let tokens = RewriteLexer.tokenizeWith semantics.Lexical sql
        let cursor = Cursor(tokens, dialect, semantics)
        let start = cursor.Current.Start
        let statement =
            match cursor.Current.Kind with
            | Keyword "WITH" when dialect = SourceDialect.PostgreSql
                                   || dialect = SourceDialect.SQLite
                                   || dialect = SourceDialect.MySql
                                   || dialect = SourceDialect.SqlServer ->
                match readOnlyWithMutationHead cursor with
                | Some "INSERT" when dialect = SourceDialect.PostgreSql
                                       || dialect = SourceDialect.SQLite
                                       || dialect = SourceDialect.SqlServer ->
                    parseReadOnlyWithInsert cursor
                | Some "UPDATE" when dialect = SourceDialect.PostgreSql
                                       || dialect = SourceDialect.SQLite
                                       || dialect = SourceDialect.MySql
                                       || dialect = SourceDialect.SqlServer ->
                    parseReadOnlyWithUpdate cursor
                | Some "DELETE" when dialect = SourceDialect.PostgreSql
                                       || dialect = SourceDialect.SQLite
                                       || dialect = SourceDialect.MySql
                                       || dialect = SourceDialect.SqlServer ->
                    parseReadOnlyWithDelete cursor
                | _ -> QueryStatement(parseQuery cursor)
            | Keyword "WITH" | Keyword "SELECT" -> QueryStatement(parseQuery cursor)
            | Keyword "INSERT" -> InsertStatement(parseInsert cursor)
            | Keyword "UPDATE" when isKeyword "OR" (cursor.Peek 1) && isKeyword "INSERT" (cursor.Peek 2) ->
                if dialect <> SourceDialect.Firebird then fail cursor.Current "UPDATE OR INSERT is only supported in the Firebird source dialect"
                InsertStatement(parseFirebirdUpsert cursor)
            | Keyword "UPDATE" -> UpdateStatement(parseUpdate cursor)
            | Keyword "DELETE" -> DeleteStatement(parseDelete cursor)
            | Keyword "MERGE" -> MergeStatement(parseMerge cursor)
            | _ -> fail cursor.Current "Expected SELECT, INSERT, UPDATE, DELETE, or MERGE"
        match cursor.TableModifierToken, statement with
        | ValueNone, _ | _, QueryStatement _ -> ()
        | ValueSome token, _ ->
            rejectSourceParseCapability token "Table sampling, PIVOT and UNPIVOT require a query statement."
        match statement with
        | UpdateStatement update when update.TargetAlias.IsSome
                                      && (not update.From.IsEmpty || not update.Returning.IsEmpty) ->
            requireSourceParseCapability cursor.Current cursor.SourceDml.TargetAliasComposition
        | DeleteStatement delete when delete.TargetAlias.IsSome
                                      && (not delete.Using.IsEmpty || not delete.Returning.IsEmpty) ->
            requireSourceParseCapability cursor.Current cursor.SourceDml.TargetAliasComposition
        | _ -> ()
        acceptSymbol ';' cursor |> ignore
        match cursor.Current.Kind with End -> () | _ -> fail cursor.Current "Unexpected trailing token"
        Parsed.create { Statement = statement; Span = { Start = start; Length = sql.Length - start } }

    let parseFor dialect sql = parseForWith SourceSemantics.defaultValue dialect sql

    let parse (sql: string) = parseFor SourceDialect.PostgreSql sql
