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

module internal ParserState =

    [<Struct>]
    type ParseBoundary =
        | ExpressionBoundary of expressionPosition: int
        | PositionNeedleBoundary of needlePosition: int
        | QueryBoundary of queryPosition: int

    type BoundaryResult =
        | ExpressionResult of Expr * int
        | QueryResult of Query * int

    type BoundarySuspension(boundary: ParseBoundary) =
        inherit Exception()
        member _.Boundary = boundary

    // Lookahead checks the payload directly, without constructing a token
    // kind and invoking structural equality for every probe.
    let inline private keywordIs expected kind =
        match kind with
        | Keyword actual -> String.Equals(actual, expected, StringComparison.Ordinal)
        | _ -> false

    let inline private symbolIs expected kind =
        match kind with
        | Symbol actual -> actual = expected
        | _ -> false

    let inline private isQueryHead kind =
        match kind with
        | Keyword "SELECT" | Keyword "WITH" -> true
        | _ -> false

    type Cursor(data: Token[], dialect: SourceDialect, semantics: SourceSemantics) =
        let mutable index = 0
        // Both syntax and source semantics are immutable for a cursor. A
        // completed boundary can therefore be resumed by its token position
        // without re-entering its Query/Expr subtree on the CLR stack.
        let completed = System.Collections.Generic.Dictionary<ParseBoundary, BoundaryResult>()

        let at position = data[min (data.Length - 1) position].Kind

        // Build once on demand. The strict lexer has already proven balance.
        // Each unmatched '(' temporarily links to the previous opening. Its
        // closing position replaces that link on pop, so no second stack grows.
        let mutable matchingClose = Array.empty<int>
        let matchingCloseAt opening =
            if matchingClose.Length = 0 then
                let positions = Array.create data.Length -1
                let mutable top = -1
                for position = 0 to data.Length - 1 do
                    RewriteResourceBudget.checkpoint ()
                    match data[position].Kind with
                    | Symbol '(' ->
                        positions[position] <- top
                        top <- position
                    | Symbol ')' ->
                        let previous = positions[top]
                        positions[top] <- position
                        top <- previous
                    | _ -> ()
                matchingClose <- positions
            matchingClose[opening]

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
                let close = matchingCloseAt opening
                if not (symbolIs '(' data[opening].Kind)
                   || isQueryHead (at (opening + 1))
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
            if not (keywordIs "EXISTS" (at index) && symbolIs '(' (at (index + 1))) then false
            else
                let close = matchingCloseAt (index + 1)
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
            let mutable cursorIndex = index
            let mutable eligible =
                match at cursorIndex with
                | Identifier _ -> true
                | _ -> false
            if eligible then
                cursorIndex <- cursorIndex + 1
                while eligible && symbolIs '.' (at cursorIndex) do
                    match at (cursorIndex + 1) with
                    | Identifier _ -> cursorIndex <- cursorIndex + 2
                    | _ -> eligible <- false
            if not (eligible && keywordIs "IN" (at cursorIndex)
                    && symbolIs '(' (at (cursorIndex + 1))) then false
            else
                let subquery = isQueryHead (at (cursorIndex + 2))
                let close = matchingCloseAt (cursorIndex + 1)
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
            if not (keywordIs "SELECT" (at index) && symbolIs '(' (at (index + 1))) then false
            else
                let isQuery = isQueryHead (at (index + 2))
                let close = matchingCloseAt (index + 1)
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
            if not (keywordIs "SELECT" (at index) && keywordIs "CASE" (at (index + 1))
                    && keywordIs "WHEN" (at (index + 2))) then false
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
                        let closing = matchingCloseAt offset
                        if closing < 0 then scanning <- false
                        else offset <- closing + 1
                    | _ -> offset <- offset + 1
                if thenIndex < 0 || not (symbolIs '(' (at (thenIndex + 1))) then false
                else
                    let openQuery = thenIndex + 1
                    let queryHead = at (openQuery + 1)
                    let close = matchingCloseAt openQuery
                    if not (isQueryHead queryHead) || close < 0
                       || not (keywordIs "ELSE" (at (close + 1))) then false
                    else
                        let literal =
                            match at (close + 2) with
                            | IntegerLiteral _ | DecimalLiteral _ | ExactNumericLiteral _ | StringLiteral _
                            | Keyword "NULL" | Keyword "TRUE" | Keyword "FALSE" -> true
                            | _ -> false
                        literal && keywordIs "END" (at (close + 3))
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
        member _.SourceTableSample = semantics.TableSample
        member _.SourceTableRotation = semantics.TableRotation
        member val TableModifierToken: Token voption = ValueNone with get, set
        member _.SourceNaturalJoin = semantics.NaturalJoin
        member _.SourceLateralDerivedTable = semantics.LateralDerivedTable
        member _.SourceRecursiveCte = semantics.RecursiveCte
        member _.SourceSetAll = semantics.SetAll
        member _.SourceOracleExceptSyntax = semantics.OracleExceptSyntax
