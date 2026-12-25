namespace HsSqlCore.Compiler.Rewrite

open System
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.RewriteLexer
open HsSqlCore.Compiler.Rewrite.SourceDialectConfig
open HsSqlCore.Compiler.Rewrite.ParserState
open HsSqlCore.Compiler.Rewrite.ParserPrimitives

/// These words are contextual. Quoting a name always keeps its identifier meaning.
module internal TableModifiers =
    let private word expected (token: Token) =
        match token.Kind with
        | Keyword value | Identifier(value, false) -> value.Equals(expected, StringComparison.OrdinalIgnoreCase)
        | _ -> false

    let private accept expected (cursor: Cursor) =
        if word expected cursor.Current then cursor.Advance(); true else false

    let private expect expected (cursor: Cursor) =
        if not (accept expected cursor) then fail cursor.Current ("Expected " + expected)

    let private rotation (cursor: Cursor) =
        (word "PIVOT" cursor.Current && isSymbol '(' (cursor.Peek 1))
        || (word "UNPIVOT" cursor.Current
            && (isSymbol '(' (cursor.Peek 1) || word "INCLUDE" (cursor.Peek 1) || word "EXCLUDE" (cursor.Peek 1)))

    let private sampling (cursor: Cursor) =
        (word "TABLESAMPLE" cursor.Current
         && (isSymbol '(' (cursor.Peek 1) || word "SYSTEM" (cursor.Peek 1) || word "BERNOULLI" (cursor.Peek 1)
             || word "pg_catalog" (cursor.Peek 1)))
        || (word "SAMPLE" cursor.Current && (isSymbol '(' (cursor.Peek 1) || word "BLOCK" (cursor.Peek 1)))

    let private alias (cursor: Cursor) =
        if acceptKeyword "AS" cursor then Some(identifierPart cursor)
        elif cursor.Dialect = SourceDialect.Oracle && word "MINUS" cursor.Current then None
        elif sampling cursor || rotation cursor then None
        else
            match cursor.Current.Kind with
            | Identifier _ -> Some(identifierPart cursor)
            | Keyword "FETCH" when not (isKeyword "FIRST" (cursor.Peek 1) || isKeyword "NEXT" (cursor.Peek 1)) ->
                Some(identifierPart cursor)
            | Keyword value when value <> "FETCH" && isContextualIdentifierKeyword value ->
                Some(identifierPart cursor)
            | _ -> None

    let private modified (cursor: Cursor) token input clause outputAlias =
        cursor.TableModifierToken <- ValueSome token
        ModifiedTable(input, { Provider = sourceDialectToolType cursor.Dialect; Clause = clause; Alias = outputAlias })

    let private sample (cursor: Cursor) input =
        let token = cursor.Current
        requireSourceParseCapability token cursor.SourceTableSample
        let oracle = cursor.Dialect = SourceDialect.Oracle
        let sqlServer = cursor.Dialect = SourceDialect.SqlServer
        let method =
            if oracle then
                expect "SAMPLE" cursor
                if accept "BLOCK" cursor then SampleMethod.Block else SampleMethod.Row
            else
                expect "TABLESAMPLE" cursor
                if cursor.Dialect = SourceDialect.PostgreSql && accept "pg_catalog" cursor then
                    expectSymbol '.' cursor
                if accept "SYSTEM" cursor || sqlServer then SampleMethod.System
                elif accept "BERNOULLI" cursor then SampleMethod.Bernoulli
                else fail cursor.Current "Expected SYSTEM or BERNOULLI"
        expectSymbol '(' cursor
        let amountToken = cursor.Current
        let amount = parseNonNegativePercentage "Table sample" cursor |> NonNegativePercentage.value
        let method =
            if sqlServer && accept "ROWS" cursor then
                match amountToken.Kind with
                | IntegerLiteral _ -> SampleMethod.SystemRows
                | _ -> fail amountToken "TABLESAMPLE ROWS requires an integer"
            else
                if sqlServer then accept "PERCENT" cursor |> ignore
                if amount > 100M || (oracle && (amount < 0.000001M || amount >= 100M)) then
                    fail amountToken "Sample percentage is outside the provider range"
                method
        expectSymbol ')' cursor
        let seed =
            if cursor.Dialect <> SourceDialect.MySql && accept (if oracle then "SEED" else "REPEATABLE") cursor then
                expectSymbol '(' cursor
                let seedToken = cursor.Take()
                match seedToken.Kind with
                | IntegerLiteral value when value >= 0L && value <= int64 UInt32.MaxValue ->
                    expectSymbol ')' cursor
                    Some(uint32 value)
                | _ -> fail seedToken "Expected an unsigned 32-bit sampling seed"
            else None
        let output = if oracle then alias cursor else None
        modified cursor token input (TableSample(method, amount, seed)) output

    let private nonEmptyList (cursor: Cursor) parseItem =
        let head = parseItem ()
        let tail = ResizeArray<_>()
        while acceptSymbol ',' cursor do tail.Add(parseItem ())
        NonEmpty.create head (List.ofSeq tail)

    let private pivot (cursor: Cursor) =
        let aggregate =
            if accept "SUM" cursor then PivotAggregate.Sum
            elif accept "AVG" cursor then PivotAggregate.Avg
            elif accept "MIN" cursor then PivotAggregate.Min
            elif accept "MAX" cursor then PivotAggregate.Max
            elif accept "COUNT" cursor then PivotAggregate.Count
            else fail cursor.Current "PIVOT requires SUM, AVG, MIN, MAX or COUNT"
        expectSymbol '(' cursor
        let measure = identifierPart cursor
        expectSymbol ')' cursor
        expect "FOR" cursor
        let key = identifierPart cursor
        expectKeyword "IN" cursor
        expectSymbol '(' cursor
        let item () =
            if cursor.Dialect = SourceDialect.SqlServer then PivotColumn(identifierPart cursor)
            else
                let token = cursor.Take()
                let asName () = if acceptKeyword "AS" cursor then Some(identifierPart cursor) else None
                match token.Kind with
                | IntegerLiteral n -> PivotNumber(n, asName ())
                | StringLiteral text when text.Length > 0 -> PivotText(text, asName ())
                | _ -> fail token "Oracle PIVOT requires integer or string constants"
        let items = nonEmptyList cursor item
        expectSymbol ')' cursor
        Pivot(aggregate, measure, key, items)

    let private unpivot (cursor: Cursor) includeNulls =
        let value = identifierPart cursor
        expect "FOR" cursor
        let key = identifierPart cursor
        expectKeyword "IN" cursor
        expectSymbol '(' cursor
        let columns = nonEmptyList cursor (fun () -> identifierPart cursor)
        expectSymbol ')' cursor
        Unpivot(value, key, columns, includeNulls)

    let private rotate (cursor: Cursor) input =
        let token = cursor.Current
        requireSourceParseCapability token cursor.SourceTableRotation
        let isPivot = accept "PIVOT" cursor
        if not isPivot then expect "UNPIVOT" cursor
        let includeNulls =
            if not isPivot && cursor.Dialect = SourceDialect.Oracle then
                let includeRows = accept "INCLUDE" cursor
                if includeRows || accept "EXCLUDE" cursor then expect "NULLS" cursor
                includeRows
            else false
        expectSymbol '(' cursor
        let clause = if isPivot then pivot cursor else unpivot cursor includeNulls
        expectSymbol ')' cursor
        let output = alias cursor
        if cursor.Dialect = SourceDialect.SqlServer && output.IsNone then
            fail cursor.Current "SQL Server PIVOT and UNPIVOT require an output alias"
        modified cursor token input clause output

    let named (cursor: Cursor) =
        let name = identifier cursor
        let inputAlias = alias cursor
        let input = NamedTable(name, inputAlias)
        if sampling cursor then
            if cursor.Dialect = SourceDialect.Oracle && inputAlias.IsSome then
                fail cursor.Current "Oracle SAMPLE precedes the table alias"
            sample cursor input
        elif rotation cursor then
            if cursor.Dialect = SourceDialect.Oracle && inputAlias.IsSome then
                fail cursor.Current "Oracle PIVOT and UNPIVOT precede the table alias"
            rotate cursor input
        else input

    let derived (cursor: Cursor) query isLateral =
        let name =
            match alias cursor with
            | Some name -> name
            | None -> fail cursor.Current "Derived table requires an alias"
        if isLateral then LateralDerivedTable(query, name)
        elif cursor.Dialect = SourceDialect.SqlServer && rotation cursor then
            rotate cursor (DerivedTable(query, name))
        else DerivedTable(query, name)
