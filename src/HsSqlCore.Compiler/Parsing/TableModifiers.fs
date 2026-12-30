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

    let private startsClause (cursor: Cursor) =
        cursor.Dialect = SourceDialect.Oracle &&
        ((word "QUALIFY" cursor.Current && word "ROW_NUMBER" (cursor.Peek 1))
         || (word "START" cursor.Current && word "WITH" (cursor.Peek 1))
         || (word "MODEL" cursor.Current && word "DIMENSION" (cursor.Peek 1)))

    let private alias (cursor: Cursor) =
        if acceptKeyword "AS" cursor then Some(identifierPart cursor)
        elif cursor.Dialect = SourceDialect.Oracle && word "MINUS" cursor.Current then None
        elif sampling cursor || rotation cursor || startsClause cursor then None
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

    // ANALYTIC VIEW is a table source. Keep the function, hierarchy and
    // output name separate so a bare HIER_*(column) can never reach this path.
    let private analytic (cursor: Cursor) =
        let token = cursor.Current
        let words items = for item in items do expect item cursor
        let left () = expectSymbol '(' cursor
        let right () = expectSymbol ')' cursor
        words ["ANALYTIC"; "VIEW"]
        left ()
        expect "USING" cursor
        let input = NamedTable(identifier cursor, None)
        expect "HIERARCHIES" cursor
        left ()
        let hierarchy = identifierPart cursor
        right ()
        words ["ADD"; "MEASURES"]
        left ()
        let output = identifierPart cursor
        expect "AS" cursor
        left ()
        let sameHierarchy () =
            expect "HIERARCHY" cursor
            let part = identifierPart cursor
            let key (p: IdentifierPart) = if p.WasQuoted then p.Value else p.Value.ToUpperInvariant()
            if key hierarchy <> key part then fail token "Unknown analytic view hierarchy"
        // HIER_HAS_CHILDREN is a condition. It cannot be selected as a
        // standalone analytic measure, even on a SQL BOOLEAN release.
        let conditional = accept "CASE" cursor
        if conditional then expect "WHEN" cursor
        let functionToken = cursor.Take()
        let name =
            match functionToken.Kind with
            | Identifier(raw, false) | Keyword raw -> raw.ToUpperInvariant()
            | _ -> fail functionToken "Expected a native analytic measure"
        if conditional <> (name = "HIER_HAS_CHILDREN") then fail functionToken "Expected a hierarchy condition in CASE WHEN"
        left ()
        let calculation =
            match name with
            | "HIER_HAS_CHILDREN" ->
                words ["CURRENT"; "MEMBER"; "WITHIN"]
                sameHierarchy ()
                right ()
                expect "THEN" cursor
                let measure = identifierPart cursor
                expect "ELSE" cursor
                let leaf =
                    match cursor.Take().Kind with
                    | IntegerLiteral n -> n
                    | _ -> fail functionToken "Expected a numeric leaf value"
                expect "END" cursor
                ParentMeasure(measure, leaf)
            | "AVERAGE_RANK" ->
                right ()
                expect "OVER" cursor
                left ()
                sameHierarchy ()
                words ["ORDER"; "BY"]
                let measure = identifierPart cursor
                expect "DESC" cursor
                AverageRankDescending measure
            | "SHARE_OF" ->
                let measure = identifierPart cursor
                sameHierarchy ()
                expect "PARENT" cursor
                ShareOfParent measure
            | "LAG_DIFF" | "LEAD_DIFF" | "LAG_DIFF_PERCENT" | "LEAD_DIFF_PERCENT" ->
                let measure = identifierPart cursor
                right ()
                expect "OVER" cursor
                left ()
                sameHierarchy ()
                expect "OFFSET" cursor
                match cursor.Take().Kind with
                | IntegerLiteral n when n > 0L && n <= int64 Int32.MaxValue ->
                    Difference(measure, name.StartsWith("LEAD", StringComparison.Ordinal),
                               name.EndsWith("_PERCENT", StringComparison.Ordinal), n)
                | _ -> fail functionToken "Expected a positive analytic offset"
            | _ ->
                let metric =
                    match name with
                    | "HIER_CAPTION" -> MemberMetric.HIER_CAPTION
                    | "HIER_CHILD_COUNT" -> MemberMetric.HIER_CHILD_COUNT
                    | "HIER_COUNT" -> MemberMetric.HIER_COUNT
                    | "HIER_DEPTH" -> MemberMetric.HIER_DEPTH
                    | "HIER_DESCRIPTION" -> MemberMetric.HIER_DESCRIPTION
                    | "HIER_LEVEL" -> MemberMetric.HIER_LEVEL
                    | "HIER_MEMBER_NAME" -> MemberMetric.HIER_MEMBER_NAME
                    | "HIER_MEMBER_UNIQUE_NAME" -> MemberMetric.HIER_MEMBER_UNIQUE_NAME
                    | "HIER_ORDER" -> MemberMetric.HIER_ORDER
                    | "HIER_POSITION" -> MemberMetric.HIER_POSITION
                    | _ -> fail functionToken "Unsupported analytic view measure"
                if metric <> MemberMetric.HIER_COUNT then words ["CURRENT"; "MEMBER"]
                if metric = MemberMetric.HIER_POSITION then expect "IN" cursor
                if metric = MemberMetric.HIER_POSITION || metric = MemberMetric.HIER_COUNT then
                    expect "HIER_MEMBER_SET" cursor
                    left ()
                    words ["CURRENT"; "MEMBER"]
                    right ()
                expect "WITHIN" cursor
                sameHierarchy ()
                CurrentMember metric
        if not conditional then right ()
        for _ in 1..3 do right ()
        // The hierarchy is the visible qualifier for its level attributes.
        modified cursor token input (AnalyticView(calculation, output)) (Some hierarchy)

    // ALL ROWS PER MATCH, with a repeated variable and one numeric predicate.
    let private rowPattern (cursor: Cursor) input =
        let token = cursor.Take()
        let words items = for item in items do expect item cursor
        let left () = expectSymbol '(' cursor
        let right () = expectSymbol ')' cursor
        left ()
        words ["ORDER"; "BY"]
        let order = identifierPart cursor
        expect "MEASURES" cursor
        let call = cursor.Take()
        left ()
        let measure =
            if word "MATCH_NUMBER" call then PatternMeasure.MATCH_NUMBER
            elif word "CLASSIFIER" call then PatternMeasure.CLASSIFIER
            elif word "FIRST" call then PatternMeasure.FIRST(identifierPart cursor)
            elif word "LAST" call then PatternMeasure.LAST(identifierPart cursor)
            elif word "NEXT" call then PatternMeasure.NEXT(identifierPart cursor)
            elif word "PREV" call then PatternMeasure.PREV(identifierPart cursor)
            else fail call "Expected a row pattern measure"
        right ()
        expect "AS" cursor
        let output = identifierPart cursor
        words ["ALL"; "ROWS"; "PER"; "MATCH"; "PATTERN"]
        left ()
        let variable = identifierPart cursor
        let key (p: IdentifierPart) = if p.WasQuoted then p.Value else p.Value.ToUpperInvariant()
        let repeat () =
            if key (identifierPart cursor) <> key variable then fail token "Expected the same pattern variable"
        let mutable count = 1
        while not (acceptSymbol ')' cursor) do
            repeat ()
            count <- count + 1
        expect "DEFINE" cursor
        repeat ()
        expect "AS" cursor
        let column = identifierPart cursor
        expectOperator ">" cursor
        let threshold =
            match cursor.Take().Kind with
            | IntegerLiteral n -> n
            | _ -> fail token "Expected a numeric threshold"
        right ()
        let pattern =
            { Order = order; Measure = measure; Output = output; Variable = variable
              Repetitions = count; Column = column; Threshold = threshold }
        modified cursor token input (MatchRecognize pattern) (alias cursor)

    let private ordinary (cursor: Cursor) =
        let name = identifier cursor
        let facts = cursor.Dialect = SourceDialect.Oracle && word "FACT" cursor.Current && word "ROWS" (cursor.Peek 1)
        let pattern = cursor.Dialect = SourceDialect.Oracle && word "MATCH_RECOGNIZE" cursor.Current && isSymbol '(' (cursor.Peek 1)
        let inputAlias = if facts || pattern then None else alias cursor
        let input = NamedTable(name, inputAlias)
        if pattern then rowPattern cursor input
        elif facts then
            let token = cursor.Take()
            expect "ROWS" cursor
            modified cursor token input FactRows None
        elif sampling cursor then
            if cursor.Dialect = SourceDialect.Oracle && inputAlias.IsSome then
                fail cursor.Current "Oracle SAMPLE precedes the table alias"
            sample cursor input
        elif rotation cursor then
            if cursor.Dialect = SourceDialect.Oracle && inputAlias.IsSome then
                fail cursor.Current "Oracle PIVOT and UNPIVOT precede the table alias"
            rotate cursor input
        else input

    // PostgreSQL needs the output record shape at parse time. Only accept
    // explicit JSON/JSONB literal casts and a closed set of field types.
    let private records (cursor: Cursor) =
        let token = cursor.Current
        cursor.TableModifierToken <- ValueSome token
        let binary = word "JSONB_TO_RECORD" token || word "JSONB_TO_RECORDSET" token
        let many = word "JSON_TO_RECORDSET" token || word "JSONB_TO_RECORDSET" token
        cursor.Advance()
        expectSymbol '(' cursor
        expect "CAST" cursor
        expectSymbol '(' cursor
        let json =
            match cursor.Take().Kind with
            | StringLiteral text -> text
            | _ -> fail token "Expected a JSON string literal"
        expect "AS" cursor
        expect (if binary then "JSONB" else "JSON") cursor
        expectSymbol ')' cursor
        expectSymbol ')' cursor
        expect "AS" cursor
        let name = identifierPart cursor
        expectSymbol '(' cursor
        let names = Collections.Generic.HashSet<string>(StringComparer.Ordinal)
        let field () =
            let column = identifierPart cursor
            let key = if column.WasQuoted then column.Value else column.Value.ToLowerInvariant()
            if not (names.Add(key)) then fail token "Duplicate JSON record field"
            let kind =
                if accept "INTEGER" cursor then JsonRecordType.Integer
                elif accept "TEXT" cursor then JsonRecordType.Text
                elif accept "BOOLEAN" cursor then JsonRecordType.Boolean
                else fail cursor.Current "Expected INTEGER, TEXT or BOOLEAN"
            column, kind
        let fields = nonEmptyList cursor field
        expectSymbol ')' cursor
        JsonRecords { BinaryJson = binary; RecordSet = many; Json = json; Alias = name; Fields = fields }

    let private unsigned (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | IntegerLiteral n when n >= 0L -> n
        | _ -> fail token "Expected a nonnegative integer literal"

    let private positive cursor limit =
        let n = unsigned cursor
        if n = 0L || n > limit then fail cursor.Current "Integer outside the supported range"
        n

    let private samePart (expected: IdentifierPart) cursor =
        let key (p: IdentifierPart) = if p.WasQuoted then p.Value else p.Value.ToUpperInvariant()
        if key (identifierPart cursor) <> key expected then fail cursor.Current "Unexpected column or variable"

    let private oracleRows (cursor: Cursor) =
        let token = cursor.Take()
        cursor.TableModifierToken <- ValueSome token
        let symbol ch = expectSymbol ch cursor
        let keyword name = expect name cursor
        let part () = identifierPart cursor
        let identifierValue () = identifier cursor
        let text () =
            match cursor.Take().Kind with
            | StringLiteral value -> value
            | _ -> fail token "Expected a literal string"
        symbol '('
        let source =
            if word "JSON_TABLE" token then
                let json = text ()
                symbol ','
                if text () <> "$[*]" then fail token "Expected an array row path"
                keyword "COLUMNS"
                symbol '('
                let output = part ()
                keyword "NUMBER"
                keyword "PATH"
                if text () <> "$" then fail token "Expected the current element path"
                symbol ')'
                JsonNumberRows(json, output)
            elif word "GRAPH_TABLE" token then
                let graph = identifierValue ()
                keyword "MATCH"
                symbol '('
                let start = part ()
                symbol ')'
                symbol '('
                expectOperator "-" cursor
                symbol '['
                let edge = part ()
                symbol ']'
                expectOperator "->" cursor
                symbol '('
                let endpoint = part ()
                symbol ')'
                symbol ')'
                symbol '{'
                if unsigned cursor <> 1L then fail token "Expected lower bound 1"
                symbol ','
                let upper = positive cursor 100L
                symbol '}'
                keyword "COLUMNS"
                symbol '('
                keyword "BINDING_COUNT"
                symbol '('
                samePart endpoint cursor
                symbol ')'
                keyword "AS"
                let output = part ()
                symbol ')'
                GraphBindings(graph, start, edge, endpoint, upper, output)
            else
                let fn = cursor.Take()
                symbol '('
                let input = identifierValue ()
                let rows =
                    if word "POWERMULTISET" fn then PowerRows(input, None)
                    elif word "POWERMULTISET_BY_CARDINALITY" fn then
                        symbol ','
                        PowerRows(input, Some(positive cursor 32L))
                    else
                        let kind =
                            if word "CLUSTER_SET" fn then MiningSet.CLUSTER_SET
                            elif word "FEATURE_SET" fn then MiningSet.FEATURE_SET
                            elif word "PREDICTION_SET" fn then MiningSet.PREDICTION_SET
                            else fail fn "Unsupported Oracle TABLE expression"
                        keyword "USING"
                        let x = identifierValue ()
                        symbol ','
                        MiningRows(kind, input, x, identifierValue ())
                symbol ')'
                rows
        symbol ')'
        OracleRows(source, part ())

    // Parse query clauses only after the rest of the SELECT block. MODEL
    // references must resolve to the declared dimension, measure and cell.
    let private queryClause (cursor: Cursor) =
        if not (startsClause cursor) then None
        else
            cursor.TableModifierToken <- ValueSome cursor.Current
            let symbol ch = expectSymbol ch cursor
            let keyword name = expect name cursor
            let words names = List.iter keyword names
            let part () = identifierPart cursor
            let number () = unsigned cursor
            if accept "QUALIFY" cursor then
                keyword "ROW_NUMBER"
                symbol '('
                symbol ')'
                keyword "OVER"
                symbol '('
                words ["ORDER"; "BY"]
                let order = identifier cursor
                symbol ')'
                expectOperator "=" cursor
                Some(QualifyRowNumber(order, positive cursor (int64 Int32.MaxValue)))
            elif accept "START" cursor then
                keyword "WITH"
                let root = part ()
                expectOperator "=" cursor
                let value = number ()
                words ["CONNECT"; "BY"; "PRIOR"]
                let prior = part ()
                expectOperator "=" cursor
                Some(HierarchyPath(root, value, prior, part ()))
            else
                words ["MODEL"; "DIMENSION"; "BY"]
                let declared () =
                    symbol '('
                    let name = part ()
                    symbol ')'
                    name
                let dimension = declared ()
                keyword "MEASURES"
                let measure = declared ()
                keyword "RULES"
                let cell () =
                    samePart measure cursor
                    symbol '['
                    let n = number ()
                    symbol ']'
                    n
                let sameCell index =
                    if cell () <> index then fail cursor.Current "Expected the same MODEL cell"
                let index, rule =
                    if accept "ITERATE" cursor then
                        symbol '('
                        let count = positive cursor 1000L
                        symbol ')'
                        keyword "UNTIL"
                        symbol '('
                        keyword "PREVIOUS"
                        symbol '('
                        let index = cell ()
                        symbol ')'
                        expectOperator "=" cursor
                        let stop = number ()
                        symbol ')'
                        symbol '('
                        sameCell index
                        expectOperator "=" cursor
                        sameCell index
                        expectOperator "+" cursor
                        index, PreviousUntil(count, stop, number ())
                    else
                        symbol '('
                        let index = cell ()
                        expectOperator "=" cursor
                        let rule =
                            if accept "CV" cursor then
                                symbol '('
                                samePart dimension cursor
                                DimensionValue
                            else
                                let nonNull = accept "PRESENTNNV" cursor
                                if not nonNull then keyword "PRESENTV"
                                symbol '('
                                sameCell index
                                symbol ','
                                let yes = number ()
                                symbol ','
                                Presence(nonNull, yes, number ())
                        symbol ')'
                        index, rule
                symbol ')'
                Some(CellModel(dimension, measure, index, rule))

    let withQueryClause (cursor: Cursor) source =
        let token = cursor.Current
        match queryClause cursor, source with
        | None, _ -> source
        | Some clause, Some input -> Some(modified cursor token input (OracleQueryTail clause) None)
        | Some _, None -> fail token "Oracle query clauses require a FROM source"

    let named (cursor: Cursor) =
        if cursor.Dialect = SourceDialect.PostgreSql && isSymbol '(' (cursor.Peek 1)
           && (word "JSON_TO_RECORD" cursor.Current || word "JSON_TO_RECORDSET" cursor.Current
               || word "JSONB_TO_RECORD" cursor.Current || word "JSONB_TO_RECORDSET" cursor.Current) then records cursor
        elif cursor.Dialect = SourceDialect.Oracle && word "ANALYTIC" cursor.Current
           && word "VIEW" (cursor.Peek 1) && isSymbol '(' (cursor.Peek 2) then analytic cursor
        elif cursor.Dialect = SourceDialect.Oracle && isSymbol '(' (cursor.Peek 1)
             && (word "TABLE" cursor.Current || word "JSON_TABLE" cursor.Current || word "GRAPH_TABLE" cursor.Current) then
            oracleRows cursor
        else ordinary cursor

    let derived (cursor: Cursor) query isLateral =
        let name =
            match alias cursor with
            | Some name -> name
            | None -> fail cursor.Current "Derived table requires an alias"
        if isLateral then LateralDerivedTable(query, name)
        elif cursor.Dialect = SourceDialect.SqlServer && rotation cursor then
            rotate cursor (DerivedTable(query, name))
        else DerivedTable(query, name)
