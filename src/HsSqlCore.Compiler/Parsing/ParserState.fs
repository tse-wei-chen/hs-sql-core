namespace HsSqlAgent.SqlCore.Rewrite

open System
open System.Globalization
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.SqlParsing
open HsSqlAgent.SqlCore.Rewrite.CoreModel
open HsSqlAgent.SqlCore.Rewrite.RewriteLexer
open HsSqlAgent.SqlCore.Rewrite.Typestate
open HsSqlAgent.SqlCore.Rewrite.SourceDialectConfig

module internal ParserState =

    [<Struct>]
    type ParseBoundary =
        | ExpressionBoundary of expressionPosition: int
        | QueryBoundary of queryPosition: int

    type BoundaryResult =
        | ExpressionResult of Expr * int
        | QueryResult of Query * int

    type BoundarySuspension(boundary: ParseBoundary) =
        inherit Exception()
        member _.Boundary = boundary

    type Cursor(tokens: Token list, dialect: SourceDialect, semantics: SourceSemantics) =
        let data = List.toArray tokens
        let mutable index = 0
        // Both syntax and source semantics are immutable for a cursor. A
        // completed boundary can therefore be resumed by its token position
        // without re-entering its Query/Expr subtree on the CLR stack.
        let completed = System.Collections.Generic.Dictionary<ParseBoundary, BoundaryResult>()


        // Pair delimiters once, in linear time and with an explicit heap stack.
        // Used only to elide redundant grouping parentheses, never to change
        // SELECT subquery, function-call or operator precedence semantics.
        // Most SQL never needs grouping-chain analysis. Build the delimiter
        // index lazily so ordinary SELECT/DML hot paths avoid the extra
        // O(token count) pass and matching-table allocations entirely.
        let matchingClose = lazy (
            let positions = Array.create data.Length -1
            let pending = System.Collections.Generic.Stack<int>()
            for position = 0 to data.Length - 1 do
                RewriteResourceBudget.checkpoint ()
                match data[position].Kind with
                | Symbol '(' -> pending.Push(position)
                | Symbol ')' when pending.Count > 0 ->
                    positions[pending.Pop()] <- position
                | _ -> ()
            positions)

        member val SchedulingBoundaries = false with get, set
        member val EvaluatingExpression = false with get, set
        member _.CompletedBoundaries = completed
        member _.Position with get () = index and set value = index <- value
        member _.Current = data[index]

        member _.RedundantGroupingPrefixLength() =
            let mutable count = 0
            let mutable previousClose = -1
            let mutable scanning = true
            while scanning && index + count < data.Length do
                RewriteResourceBudget.checkpoint ()
                let opening = index + count
                let next = min (data.Length - 1) (opening + 1)
                let subquery =
                    match data[next].Kind with
                    | Keyword "SELECT" | Keyword "WITH" -> true
                    | _ -> false
                let close = matchingClose.Value[opening]
                if data[opening].Kind <> Symbol '('
                   || subquery
                   || close < 0
                   || (count > 0 && close <> previousClose - 1) then
                    scanning <- false
                else
                    count <- count + 1
                    previousClose <- close
            count
// The heap Query scheduler may suspend only a complete WHERE EXISTS
        // operand. Any operator after the matching close belongs to the
        // ordinary Pratt/recursive-descent expression grammar.
        member _.StandaloneWhereExists() =
            if data[index].Kind <> Keyword "EXISTS" ||
               data[min (data.Length - 1) (index + 1)].Kind <> Symbol '(' then false
            else
                let close = matchingClose.Value[index + 1]
                if close < 0 then false
                else
                    let next = data[min (data.Length - 1) (close + 1)]
                    match next.Kind with
                    | End | Symbol ')' | Symbol ';' -> true
                    | Keyword "GROUP" | Keyword "HAVING" | Keyword "ORDER"
                    | Keyword "LIMIT" | Keyword "OFFSET" | Keyword "FETCH"
                    | Keyword "UNION" | Keyword "INTERSECT" | Keyword "EXCEPT" -> true
                    | _ -> false

// Only a complete, unmodified WHERE identifier IN (SELECT ...)
        // qualifies for the Query heap scheduler. Any trailing expression
        // operator stays on the original expression grammar.
        member _.StandaloneWhereInSubquery() =
            let at position = data[min (data.Length - 1) position].Kind
            let mutable cursorIndex = index
            let mutable eligible =
                match at cursorIndex with
                | Identifier _ -> true
                | _ -> false
            if eligible then
                cursorIndex <- cursorIndex + 1
                while eligible && at cursorIndex = Symbol '.' do
                    match at (cursorIndex + 1) with
                    | Identifier _ -> cursorIndex <- cursorIndex + 2
                    | _ -> eligible <- false
            if not eligible || at cursorIndex <> Keyword "IN"
               || at (cursorIndex + 1) <> Symbol '(' then false
            else
                let body = at (cursorIndex + 2)
                let subquery = body = Keyword "SELECT" || body = Keyword "WITH"
                let close = matchingClose.Value[cursorIndex + 1]
                if not subquery || close < 0 then false
                else
                    match at (close + 1) with
                    | End | Symbol ')' | Symbol ';'
                    | Keyword "GROUP" | Keyword "HAVING" | Keyword "ORDER"
                    | Keyword "LIMIT" | Keyword "OFFSET" | Keyword "FETCH"
                    | Keyword "UNION" | Keyword "INTERSECT" | Keyword "EXCEPT" -> true
                    | _ -> false

        // Only a complete scalar SELECT-item subquery with no trailing
        // operator is scheduled on the heap. A simple identifier alias is
        // also preflighted; nontrivial projections
        // retain the normal expression grammar and error positions.
        member _.StandaloneScalarSelectProjection() =
            let at position = data[min (data.Length - 1) position].Kind
            if at index <> Keyword "SELECT"
               || at (index + 1) <> Symbol '(' then false
            else
                let isQuery =
                    match at (index + 2) with
                    | Keyword "SELECT" | Keyword "WITH" -> true
                    | _ -> false
                let close = matchingClose.Value[index + 1]
                if not isQuery || close < 0 then false
                else
                    let tail =
                        match at (close + 1), at (close + 2) with
                        | Keyword "AS", Identifier _ -> close + 3
                        | Identifier _, _ -> close + 2
                        | _ -> close + 1
                    match at tail with
                    | End | Symbol ')' | Symbol ';'
                    | Keyword "FROM" | Keyword "WHERE" | Keyword "GROUP"
                    | Keyword "HAVING" | Keyword "ORDER" | Keyword "LIMIT"
                    | Keyword "OFFSET" | Keyword "FETCH"
                    | Keyword "UNION" | Keyword "INTERSECT" | Keyword "EXCEPT" -> true
                    | _ -> false

        // A full single-branch searched CASE with a scalar Query in THEN.
        // Preflight every surrounding token before changing parser control
        // flow; more complex expressions retain the existing grammar.
        member _.StandaloneCaseScalarSelectProjection() =
            let at position = data[min (data.Length - 1) position].Kind
            if at index <> Keyword "SELECT"
               || at (index + 1) <> Keyword "CASE"
               || at (index + 2) <> Keyword "WHEN" then false
            else
                let mutable offset = index + 3
                let mutable thenIndex = -1
                let mutable scanning = true
                while scanning && offset < data.Length do
                    RewriteResourceBudget.checkpoint ()
                    match at offset with
                    | Keyword "THEN" ->
                        thenIndex <- offset
                        scanning <- false
                    | End | Keyword "ELSE" | Keyword "END" | Keyword "WHEN" ->
                        scanning <- false
                    | Symbol '(' ->
                        let closing = matchingClose.Value[offset]
                        if closing < 0 then scanning <- false
                        else offset <- closing + 1
                    | _ -> offset <- offset + 1
                if thenIndex < 0 || at (thenIndex + 1) <> Symbol '(' then false
                else
                    let openQuery = thenIndex + 1
                    let queryHead = at (openQuery + 1)
                    let close = matchingClose.Value[openQuery]
                    if (queryHead <> Keyword "SELECT" && queryHead <> Keyword "WITH")
                       || close < 0 || at (close + 1) <> Keyword "ELSE" then false
                    else
                        let literal =
                            match at (close + 2) with
                            | IntegerLiteral _ | DecimalLiteral _ | ExactNumericLiteral _ | StringLiteral _
                            | Keyword "NULL" | Keyword "TRUE" | Keyword "FALSE" -> true
                            | _ -> false
                        literal && at (close + 3) = Keyword "END"
                        && (match at (close + 4) with
                            | End | Symbol ')' | Symbol ';'
                            | Keyword "FROM" | Keyword "WHERE" | Keyword "GROUP"
                            | Keyword "HAVING" | Keyword "ORDER" | Keyword "LIMIT"
                            | Keyword "OFFSET" | Keyword "FETCH"
                            | Keyword "UNION" | Keyword "INTERSECT" | Keyword "EXCEPT" -> true
                            | _ -> false)

        member _.Peek(offset: int) = data[min (data.Length - 1) (index + offset)]
        member _.Advance() =
            RewriteResourceBudget.checkpoint ()
            if index < data.Length - 1 then index <- index + 1
        member _.Take() =
            RewriteResourceBudget.checkpoint ()
            let token = data[index]
            if index < data.Length - 1 then index <- index + 1
            token
        member _.Dialect = dialect
        member _.MySqlPipesAsConcat = semantics.MySqlPipes = PipesAsConcat
        member _.MySqlNoBackslashEscapes = semantics.MySqlNoBackslashEscapes
        member _.SourceMySqlNullSafeEqualitySyntax = semantics.MySqlNullSafeEqualitySyntax
        member _.SourceMySqlJsonArrowSyntax = semantics.MySqlJsonArrowSyntax
        member _.SourceMySqlJsonTextArrowSyntax = semantics.MySqlJsonTextArrowSyntax
        member _.SourcePostgresJsonArrowSyntax = semantics.PostgresJsonArrowSyntax
        member _.SourceOraclePeerFrameSyntax = semantics.OraclePeerFrameSyntax
        member _.SourceDistinctFromSyntax = semantics.DistinctFromSyntax
        member _.SourceJoins = semantics.Joins
        member _.SourceExpressions = semantics.Expressions
        member _.SourceDml = semantics.Dml
        member _.SourceSqlServerWithMutationCte = semantics.SqlServerWithMutationCte
        member _.SourceMySqlOrdinaryCte = semantics.MySqlOrdinaryCte
        member _.SourceMySqlWithUpdateCte = semantics.MySqlWithUpdateCte
        member _.SourceSqliteWithUpdateCte = semantics.SqliteWithUpdateCte
        member _.SourceMySqlWithDeleteCte = semantics.MySqlWithDeleteCte
        member _.SourceSqliteWithDeleteCte = semantics.SqliteWithDeleteCte
        member _.SourceOnConflict = semantics.OnConflict
        member _.SourceOrdering = semantics.Ordering
        member _.SourceFetchPercent = semantics.FetchPercent
        member _.SourceFetchWithTies = semantics.FetchWithTies
        member _.SourceApplyJoin = semantics.ApplyJoin
        member _.SourceNaturalJoin = semantics.NaturalJoin
        member _.SourceLateralDerivedTable = semantics.LateralDerivedTable
        member _.SourceRecursiveCte = semantics.RecursiveCte
        member _.SourceSetAll = semantics.SetAll
        member _.SourceOracleExceptSyntax = semantics.OracleExceptSyntax
