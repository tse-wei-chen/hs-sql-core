namespace HsSqlCore.Compiler.Rewrite

open System
open System.Buffers
open System.Globalization
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.SqlParsing

module internal RewriteLexer =

    type TokenKind =
        | Identifier of string * bool
        | StringLiteral of string
        | IntegerLiteral of int64
        | DecimalLiteral of decimal
        | ExactNumericLiteral of string
        | Keyword of string
        | Symbol of char
        | Operator of string
        | End

    [<Struct; NoEquality; NoComparison>]
    type Token =
        { Kind: TokenKind
          Start: int
          Length: int }

    type TokenEnding = IncludeEnd | OmitEnd

    // Only the scratch array is pooled. Cursors and script analyzers own their
    // exact-sized result, so a nested or concurrent parse cannot overwrite it.
    type private TokenBuffer(sourceLength: int) =
        let pool = ArrayPool<Token>.Shared
        let mutable buffer = pool.Rent(min 256 (1 + sourceLength / 4))
        let mutable count = 0

        member _.Count = count

        member _.Add(token: Token) =
            if count = buffer.Length then
                let larger = pool.Rent(count * 2)
                buffer.AsSpan().CopyTo(larger.AsSpan())
                pool.Return(buffer, clearArray = true)
                buffer <- larger
            buffer[count] <- token
            count <- count + 1

        member _.Finish(ending) =
            let size = if ending = IncludeEnd then count + 1 else count
            let result = Array.zeroCreate<Token> size
            buffer.AsSpan(0, count).CopyTo(result.AsSpan())
            if ending = IncludeEnd then
                result[count] <- { Kind = End; Start = sourceLength; Length = 0 }
            result

        interface IDisposable with
            member _.Dispose() =
                // Token kinds can retain identifiers and literal values.
                pool.Return(buffer, clearArray = true)
                buffer <- Array.empty

    type DoubleQuoteSemantics =
        | AllowDoubleQuotedIdentifier
        | RejectMySqlDoubleQuoteAmbiguity

    type IdentifierDelimiterSemantics =
        | AllowIdentifierDelimiter
        | RejectIdentifierDelimiter

    type BackslashSemantics =
        | BackslashIsLiteral
        | RejectMySqlBackslashAmbiguity

    type LexicalSemantics =
        { DoubleQuote: DoubleQuoteSemantics
          Backtick: IdentifierDelimiterSemantics
          Bracket: IdentifierDelimiterSemantics
          Backslash: BackslashSemantics
          HashLineComment: bool
          DashDashCommentRequiresSeparator: bool
          PostgresEscapeString: bool
          PostgresDollarQuotedString: bool
          OracleQuotedString: bool
          HashPrefixedIdentifier: bool
          ScriptMySqlAccountSeparator: bool
          ScriptDeferUnclosedGrouping: bool
          PostgresExactNumeric: bool }

    module LexicalSemantics =
        let standard =
            { DoubleQuote = AllowDoubleQuotedIdentifier
              Backtick = RejectIdentifierDelimiter
              Bracket = RejectIdentifierDelimiter
              Backslash = BackslashIsLiteral
              HashLineComment = false
              DashDashCommentRequiresSeparator = false
              PostgresEscapeString = false
              PostgresDollarQuotedString = false
              OracleQuotedString = false
              HashPrefixedIdentifier = false
              ScriptMySqlAccountSeparator = false
              ScriptDeferUnclosedGrouping = false
              PostgresExactNumeric = false }

        let mysql ansiQuotes noBackslashEscapes =
            { standard with
                DoubleQuote =
                    if ansiQuotes then AllowDoubleQuotedIdentifier
                    else RejectMySqlDoubleQuoteAmbiguity
                Backtick = AllowIdentifierDelimiter
                Backslash =
                    if noBackslashEscapes then BackslashIsLiteral
                    else RejectMySqlBackslashAmbiguity
                HashLineComment = true
                DashDashCommentRequiresSeparator = true }

        let sqlServer =
            { standard with
                Bracket = AllowIdentifierDelimiter
                HashPrefixedIdentifier = true }

        let sqlite =
            { standard with
                Backtick = AllowIdentifierDelimiter
                Bracket = AllowIdentifierDelimiter }

    // The grammar's keywords are ASCII. Bucket by length and initial so that
    // the lexer can compare source spans and reuse immutable Keyword cases.
    let private keywordBuckets =
        let names =
            [| "SELECT"; "DISTINCT"; "FROM"; "WHERE"; "AS"; "AND"; "OR"; "NOT"; "NULL"; "TRUE"; "FALSE"
               "GROUP"; "BY"; "HAVING"; "ORDER"; "ASC"; "DESC"; "LIMIT"; "OFFSET"; "INNER"; "LEFT"; "RIGHT"
               "FULL"; "OUTER"; "CROSS"; "NATURAL"; "JOIN"; "LATERAL"; "APPLY"; "ON"; "LIKE"; "ILIKE"; "ESCAPE"; "IS"; "IN"; "BETWEEN"; "EXISTS"; "INSERT"; "INTO"
               "VALUES"; "UPDATE"; "SET"; "DELETE"; "MERGE"; "MATCHED"; "RETURNING"; "OUTPUT"; "DEFAULT"; "UNION"; "ALL"; "INTERSECT"
               "EXCEPT"; "NULLS"; "FIRST"; "LAST"; "ROWS"; "ROW"; "FETCH"; "NEXT"; "ONLY"; "TOP"; "WITH"
               "RECURSIVE"; "CASE"; "WHEN"; "THEN"; "ELSE"; "END"; "CAST"; "EXTRACT"; "DATE"; "TIME"; "TIMESTAMP"; "WITHOUT"
               "INTERVAL"; "USING"; "CONFLICT"; "DO"; "NOTHING"; "EXCLUDED"; "MATCHING"; "DUPLICATE"; "KEY"
               "FILTER"; "OVER"; "PARTITION"; "RANGE"; "UNBOUNDED"; "PRECEDING"; "FOLLOWING"; "CURRENT"
               "SEPARATOR"; "WITHIN"; "TIES"; "PERCENT"; "ZONE"; "CURRENT_DATE"; "CURRENT_TIME"; "CURRENT_TIMESTAMP" |]

        let longest = names |> Array.map String.length |> Array.max
        let buckets = Array.create ((longest + 1) * 26) Array.empty
        for name in names do
            let index = name.Length * 26 + int name[0] - int 'A'
            buckets[index] <- Array.append buckets[index] [| struct (name, Keyword name) |]
        buckets

    let private tryKeyword (word: ReadOnlySpan<char>) =
        let initial = int (Char.ToUpperInvariant(word[0])) - int 'A'
        let index = word.Length * 26 + initial
        if initial < 0 || initial >= 26 || index >= keywordBuckets.Length then ValueNone
        else
            let candidates = keywordBuckets[index]
            let mutable found = ValueNone
            let mutable i = 0
            while i < candidates.Length && found.IsNone do
                let struct (name, kind) = candidates[i]
                if Text.Ascii.EqualsIgnoreCase(word, name.AsSpan()) then found <- ValueSome kind
                i <- i + 1
            found

    let private wordKind (word: ReadOnlySpan<char>) =
        if Text.Ascii.IsValid(word) then
            match tryKeyword word with
            | ValueSome kind -> kind
            | ValueNone -> Identifier(word.ToString(), false)
        else
            // Keep the original invariant casing semantics for Unicode names.
            let text = word.ToString()
            match tryKeyword (text.ToUpperInvariant().AsSpan()) with
            | ValueSome kind -> kind
            | ValueNone -> Identifier(text, false)

    let private isIdentifierStart c = Char.IsLetter(c) || c = '_'
    let private isIdentifierPart c = Char.IsLetterOrDigit(c) || c = '_' || c = '$'

    let private validIdentifier (name: ReadOnlySpan<char>) =
        let mutable valid = name.Length > 0 && isIdentifierStart name[0]
        let mutable index = 1
        while valid && index < name.Length do
            valid <- isIdentifierPart name[index]
            index <- index + 1
        valid

    // Conservative hard input budgets: guard memory/lexical work before parsing,
    // regardless of dialect or optional schema validation. Deep AST recursion
    // remains a separate resource gate.
    [<Literal>]
    let MaxSqlSourceLength = 4194304 // UTF-16 code units (4 Mi characters)

    [<Literal>]
    let MaxTokens = 131072 // non-End lexical tokens

    // A generous structural safety ceiling, deliberately 4x the 2,048-deep
    // six-provider CI corpus. This is NOT an arbitrary per-expression AST
    // limit: unary/Boolean iteration is independent of parenthesis depth.
    // It bounds pathological recursive Query/Source grammar shapes that
    // still need heap/CPU work after their syntax has become stack-safe.
    [<Literal>]
    let MaxGroupingNesting = 8192

    let scanWith ending semantics (sql: string) =
        if Object.ReferenceEquals(sql, null) then nullArg "sql"
        let length = sql.Length
        let mutable i = 0
        let mutable groupingDepth = 0
        let mutable outermostOpen = -1
        let mutable overNestingAt = -1
        let mutable chargedCharPosition = 0

        // Comments and literals have scanning work even without emitted
        // tokens. Amortize resource deadline checks every 4096 UTF-16 units.
        let chargeSourceProgress () =
            let delta = i - chargedCharPosition
            if delta >= 4096 then
                RewriteResourceBudget.charge (int64 delta)
                chargedCharPosition <- i

        let lexicalError code message start spanLength : 'T =
            let spanLength = max 1 spanLength
            let detail = message + " Position " + string start + "."
            raise (
                SqlParseException(
                    detail,
                    SqlDiagnostic(
                        code,
                        SqlDiagnosticStage.Lexical,
                        SqlDiagnosticCategory.Syntax,
                        detail,
                        SqlDiagnosticSpan(start, spanLength))))

        if length > MaxSqlSourceLength then
            lexicalError
                "SQL_LEXICAL_INPUT_LIMIT"
                ("SQL text exceeds the maximum " + string MaxSqlSourceLength
                 + " UTF-16 code units.")
                MaxSqlSourceLength 1

        // Distinguish resource exhaustion from malformed syntax. A
        // balanced but oversized query reports Resource with the first
        // over-limit opening delimiter's source span.
        let nestingResourceError offset : 'T =
            let detail =
                "SQL grouping nesting exceeds the maximum "
                + string MaxGroupingNesting
                + " parenthesis levels. Position " + string offset + "."
            raise (
                SqlParseException(
                    detail,
                    SqlDiagnostic(
                        "SQL_LEXICAL_NESTING_LIMIT",
                        SqlDiagnosticStage.Lexical,
                        SqlDiagnosticCategory.Resource,
                        detail,
                        SqlDiagnosticSpan(offset, 1))))

        use tokens = new TokenBuffer(length)

        let add kind start finish =
            RewriteResourceBudget.checkpoint ()
            if tokens.Count >= MaxTokens then
                lexicalError
                    "SQL_LEXICAL_TOKEN_LIMIT"
                    ("SQL text exceeds the maximum " + string MaxTokens + " lexical tokens.")
                    start (finish - start)

            // Preserve the original unmatched-parentheses diagnostic
            // precedence. Depth is checked after complete lexical balance,
            // while overNestingAt records the first excessive open token.
            match kind with
            | Symbol '(' ->
                if groupingDepth = 0 then outermostOpen <- start
                groupingDepth <- groupingDepth + 1
                if groupingDepth > MaxGroupingNesting && overNestingAt < 0 then
                    overNestingAt <- start
            | Symbol ')' ->
                if groupingDepth = 0 then
                    // Script dispatch defers this error to the strictly lexed
                    // statement, so a later physical SQL Server GO batch is
                    // not hidden by the malformed earlier batch.
                    if not semantics.ScriptDeferUnclosedGrouping then
                        lexicalError
                            "SQL_LEXICAL_UNBALANCED_PARENTHESIS"
                            "Unexpected closing parenthesis without a matching opening parenthesis."
                            start (finish - start)
                else
                    groupingDepth <- groupingDepth - 1
            | _ -> ()

            tokens.Add({ Kind = kind; Start = start; Length = finish - start })

        let parseError message start spanLength : 'T =
            let actualLength = max spanLength 1
            let finish = start + actualLength
            let detail =
                message
                + " Position "
                + string start
                + ", span ["
                + string start
                + ".."
                + string finish
                + ")."
            raise (
                SqlParseException(
                    detail,
                    SqlDiagnostic(
                        "SQL_LEXICAL_ERROR",
                        SqlDiagnosticStage.Lexical,
                        SqlDiagnosticCategory.Syntax,
                        detail,
                        SqlDiagnosticSpan(start, actualLength))))

        // A successful CLR Decimal.TryParse is NOT proof that the SQL number
        // survived unchanged: it can round significant digits or turn a
        // nonzero 1e-29 (or 1e-1000) into zero. Compare normalized exact
        // decimal values, not their textual spelling. Mantissa trailing zeros
        // and exponent spellings are mathematically equivalent.
        //
        // This scan is linear in the already bounded SQL token length; very
        // long exponents saturate at +/-1e9 (far outside Decimal's finite
        // representable scale) instead of overflowing a CLR integer.
        let normalizedNumeric (literal: string) =
            // Charge the entire canonical pass before allocating its digit
            // buffer; this work is separate from lexical source scanning.
            RewriteResourceBudget.charge (int64 literal.Length)
            let exponentAt = literal.IndexOfAny([| 'e'; 'E' |])
            let coefficientEnd =
                if exponentAt < 0 then literal.Length else exponentAt
            let digits = Text.StringBuilder(coefficientEnd)
            let mutable inFraction = false
            let mutable fractionalDigits = 0L
            for position = 0 to coefficientEnd - 1 do
                if (position &&& 4095) = 0 then RewriteResourceBudget.checkpoint ()
                let c = literal.[position]
                if c = '.' then
                    inFraction <- true
                elif c >= '0' && c <= '9' then
                    digits.Append(c) |> ignore
                    if inFraction then fractionalDigits <- fractionalDigits + 1L

            let mutable first = 0
            while first < digits.Length && digits.[first] = '0' do
                if (first &&& 4095) = 0 then RewriteResourceBudget.checkpoint ()
                first <- first + 1
            if first = digits.Length then
                "0", 0L
            else
                let mutable last = digits.Length
                while last > first && digits.[last - 1] = '0' do
                    if (last &&& 4095) = 0 then RewriteResourceBudget.checkpoint ()
                    last <- last - 1

                let mutable power = 0L
                if exponentAt >= 0 then
                    let mutable position = exponentAt + 1
                    let negative =
                        if position < literal.Length && literal.[position] = '-' then
                            position <- position + 1
                            true
                        else
                            if position < literal.Length && literal.[position] = '+' then
                                position <- position + 1
                            false
                    while position < literal.Length do
                        if (position &&& 4095) = 0 then RewriteResourceBudget.checkpoint ()
                        power <-
                            min 1000000000L
                                (power * 10L + int64 (int literal.[position] - int '0'))
                        position <- position + 1
                    if negative then power <- -power

                digits.ToString(first, last - first),
                power - fractionalDigits + int64 (digits.Length - last)

        // First provider-specific exact numeric proof: PostgreSQL NUMERIC.
        // The tuple is a normalized coefficient and power-of-ten, so neither
        // a long source exponent nor leading/trailing zeros can escape the
        // deliberately conservative 1000-digit/scale acceptance envelope.
        // Other source dialects retain their existing fail-closed semantics.
        let tryExactNumeric (text: string) start finish =
            if not semantics.PostgresExactNumeric || text.Length > 4096 then false
            else
                let coefficient, exponent = normalizedNumeric text
                let significant = int64 coefficient.Length
                let integerDigits = max 0L (significant + exponent)
                let fractionDigits = max 0L (-exponent)
                let totalDigits = integerDigits + fractionDigits
                if totalDigits > 1000L then false
                else
                    add (ExactNumericLiteral text) start finish
                    true

        // SQL numeric magnitudes are bounded by the canonical DecimalLiteral
        // model. Never leak CLR overflow or silently round/underflow
        // representable SQL syntax into a DIFFERENT numeric value.
        let decimalLiteral (text: string) start finish =
            // Account for the CLR parse pass separately from exact decimal
            // normalization, before entering an expensive long-token parse.
            RewriteResourceBudget.charge (int64 text.Length)
            match Decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture) with
            | true, value ->
                // G29 round-trips the CLR Decimal value. If the actual SQL
                // numeric differs, never accept the rounded/underflowed value.
                // PostgreSQL alone may instead create an opaque exact token.
                let rendered = value.ToString("G29", CultureInfo.InvariantCulture)
                if normalizedNumeric text <> normalizedNumeric rendered then
                    if not (tryExactNumeric text start finish) then
                        lexicalError
                            "SQL_LEXICAL_NUMERIC_PRECISION_LOSS"
                            "Numeric literal cannot be represented exactly by the supported Decimal model."
                            start (finish - start)
                else
                    add (DecimalLiteral value) start finish
            | false, _ ->
                if not (tryExactNumeric text start finish) then
                    lexicalError
                        "SQL_LEXICAL_NUMERIC_OUT_OF_RANGE"
                        "Numeric literal is outside the supported Decimal range."
                        start (finish - start)

        let isConfiguredIdentifierStart c =
            isIdentifierStart c || (c = '#' && semantics.HashPrefixedIdentifier)

        let isConfiguredIdentifierPart c =
            isIdentifierPart c || (c = '#' && semantics.HashPrefixedIdentifier)

        let isDashDashCommentStart () =
            if not semantics.DashDashCommentRequiresSeparator then true
            elif i + 2 >= length then true
            else Char.IsWhiteSpace(sql[i + 2]) || Char.IsControl(sql[i + 2])

        // Search bounded spans so a long literal still observes the source
        // budget. Only doubled delimiters need a decoding buffer.
        let readQuoted start quoteStart closing description =
            let isString = closing = '\''
            let checkSlash = closing <> ']' && semantics.Backslash = RejectMySqlBackslashAmbiguity
            i <- quoteStart + 1
            let mutable segment = i
            let mutable decoded: Text.StringBuilder | null = null
            let mutable closed = false
            while i < length && not closed do
                if (i &&& 4095) = 0 then chargeSourceProgress ()
                let chunk = sql.AsSpan(i, min (length - i) (4096 - (i &&& 4095)))
                let offset =
                    if checkSlash then chunk.IndexOfAny(closing, '\\')
                    else chunk.IndexOf(closing)
                if offset < 0 then i <- i + chunk.Length
                else
                    i <- i + offset
                    if sql[i] = '\\' then
                        let message =
                            if isString then
                                "MySQL backslash escape semantics depend on NO_BACKSLASH_ESCAPES sql_mode; Core rejects single-quoted strings containing backslashes unless the source profile explicitly declares NO_BACKSLASH_ESCAPES."
                            else
                                "MySQL backslash escape semantics inside quoted identifiers depend on NO_BACKSLASH_ESCAPES sql_mode; Core rejects this identifier unless the source profile explicitly declares NO_BACKSLASH_ESCAPES."
                        parseError message start (i - start + 1)
                    elif i + 1 < length && sql[i + 1] = closing then
                        let buffer =
                            match decoded with
                            | null ->
                                let buffer = Text.StringBuilder()
                                decoded <- buffer
                                buffer
                            | buffer -> buffer
                        buffer.Append(sql, segment, i - segment + 1) |> ignore
                        i <- i + 2
                        segment <- i
                    else closed <- true
            if not closed then parseError ("Unterminated " + description + ".") start (length - start)
            let value =
                match decoded with
                | null -> sql.Substring(segment, i - segment)
                | buffer -> buffer.Append(sql, segment, i - segment).ToString()
            i <- i + 1
            add (if isString then StringLiteral value else Identifier(value, true)) start i

        while i < length do
            chargeSourceProgress ()
            let c = sql[i]
            if Char.IsWhiteSpace(c) then
                i <- i + 1
            elif c = '-' && i + 1 < length && sql[i + 1] = '-' && isDashDashCommentStart () then
                i <- i + 2
                while i < length && sql[i] <> '\r' && sql[i] <> '\n' do
                    if (i &&& 4095) = 0 then chargeSourceProgress ()
                    i <- i + 1
            elif c = '/' && i + 1 < length && sql[i + 1] = '*' then
                let start = i
                i <- i + 2
                let mutable closed = false
                while i + 1 < length && not closed do
                    if (i &&& 4095) = 0 then chargeSourceProgress ()
                    if sql[i] = '*' && sql[i + 1] = '/' then
                        i <- i + 2
                        closed <- true
                    else i <- i + 1
                if not closed then parseError "Unterminated block comment." start (length - start)
            elif c = '#' && semantics.HashLineComment then
                i <- i + 1
                while i < length && sql[i] <> '\r' && sql[i] <> '\n' do
                    if (i &&& 4095) = 0 then chargeSourceProgress ()
                    i <- i + 1
            elif (c = 'q' || c = 'Q') && i + 2 < length && sql[i + 1] = '\'' then
                let start = i
                if not semantics.OracleQuotedString then
                    parseError "Oracle q-quoted string is not valid for the configured provider." start 2
                let opening = sql[i + 2]
                let closing =
                    match opening with
                    | '[' -> ']'
                    | '{' -> '}'
                    | '(' -> ')'
                    | '<' -> '>'
                    | value -> value
                i <- i + 3
                let buffer = Text.StringBuilder()
                let mutable closed = false
                while i + 1 < length && not closed do
                    if sql[i] = closing && sql[i + 1] = '\'' then
                        i <- i + 2
                        closed <- true
                    else
                        buffer.Append(sql[i]) |> ignore
                        i <- i + 1
                if not closed then parseError "Unterminated Oracle q-quoted string." start (length - start)
                add (StringLiteral(buffer.ToString())) start i
            elif (c = 'N' || c = 'n') && i + 1 < length && sql[i + 1] = '\'' then
                let start = i
                readQuoted start (i + 1) '\'' "national string literal"
            elif (c = 'E' || c = 'e') && i + 1 < length && sql[i + 1] = '\'' then
                let start = i
                if not semantics.PostgresEscapeString then
                    parseError "PostgreSQL E-string is not valid for the configured provider." start 2
                i <- i + 2
                let buffer = Text.StringBuilder()
                let mutable closed = false
                while i < length && not closed do
                    if sql[i] = '\'' then
                        if i + 1 < length && sql[i + 1] = '\'' then
                            buffer.Append('\'') |> ignore
                            i <- i + 2
                        else
                            i <- i + 1
                            closed <- true
                    elif sql[i] = '\\' then
                        let escapeStart = i
                        i <- i + 1
                        if i >= length then
                            parseError "Unterminated PostgreSQL E-string." start (length - start)
                        let decoded =
                            match sql[i] with
                            | '\\' -> '\\'
                            | '\'' -> '\''
                            | 'n' -> '\n'
                            | 'r' -> '\r'
                            | 't' -> '\t'
                            | 'b' -> '\b'
                            | 'f' -> '\f'
                            | unsupported ->
                                parseError
                                    ("Unsupported PostgreSQL E-string escape '\\" + string unsupported + "'.")
                                    escapeStart
                                    2
                        buffer.Append(decoded) |> ignore
                        i <- i + 1
                    else
                        buffer.Append(sql[i]) |> ignore
                        i <- i + 1
                if not closed then parseError "Unterminated PostgreSQL E-string." start (length - start)
                add (StringLiteral(buffer.ToString())) start i
            elif (c = 'X' || c = 'x' || c = 'B' || c = 'b') && i + 1 < length && sql[i + 1] = '\'' then
                parseError "Typed hex/bit literals are not yet represented by the AST." i 2
            elif c = '$' then
                let start = i
                let tagEnd = sql.IndexOf('$', start + 1)
                if tagEnd = start + 1
                   || (tagEnd > start + 1 && validIdentifier (sql.AsSpan(start + 1, tagEnd - start - 1))) then
                    if not semantics.PostgresDollarQuotedString then
                        parseError "PostgreSQL dollar-quoted string is not valid for the configured provider." start 1
                    let contentStart = tagEnd + 1
                    let delimiter = sql.AsSpan(start, contentStart - start)
                    let size = sql.AsSpan(contentStart).IndexOf(delimiter, StringComparison.Ordinal)
                    if size < 0 then
                        parseError "Unterminated PostgreSQL dollar-quoted string." start (length - start)
                    i <- contentStart + size + delimiter.Length
                    add (StringLiteral(sql.Substring(contentStart, size))) start i
                else
                    i <- i + 1
                    if i >= length || not (Char.IsDigit(sql[i])) then
                        parseError "Invalid positional parameter. Expected dollar sign followed by digits." start 1
                    while i < length && Char.IsDigit(sql[i]) do i <- i + 1
                    let parameterText = sql.Substring(start, i - start)
                    parseError ("Unbound SQL parameter '" + parameterText + "'.") start (max 1 (i - start))
            elif c = '\'' then
                let start = i
                readQuoted start i '\'' "string literal"
            elif c = '"' then
                let start = i
                match semantics.DoubleQuote with
                | AllowDoubleQuotedIdentifier -> ()
                | RejectMySqlDoubleQuoteAmbiguity ->
                    parseError
                        "MySQL double-quote semantics depend on ANSI_QUOTES sql_mode; Core rejects this delimiter unless the source profile explicitly declares ANSI_QUOTES or ANSI."
                        start
                        1
                readQuoted start i '"' "quoted identifier"
            elif c = '`' then
                let start = i
                match semantics.Backtick with
                | AllowIdentifierDelimiter -> ()
                | RejectIdentifierDelimiter ->
                    parseError "Backtick-quoted identifiers are not valid for the configured provider." start 1
                readQuoted start i '`' "quoted identifier"
            elif semantics.OracleQuotedString &&
                 (c = '[' || c = ']' || c = '}' || (c = '{' && (i+1 >= length || sql[i+1] <> '{'))) then
                add (Symbol c) i (i + 1)
                i <- i + 1
            elif c = '[' then
                let start = i
                match semantics.Bracket with
                | AllowIdentifierDelimiter -> ()
                | RejectIdentifierDelimiter ->
                    parseError "Bracket-quoted identifiers are not valid for the configured provider." start 1
                readQuoted start i ']' "quoted identifier"
            elif i + 1 < length && c = '{' && sql[i + 1] = '{' then
                let start = i
                let close = sql.IndexOf("}}", i + 2, StringComparison.Ordinal)
                if close < 0 then
                    parseError "Unterminated template parameter." start (length - start)
                let name = sql.AsSpan(i + 2, close - i - 2).Trim()
                if not (validIdentifier name) then
                    parseError "Invalid template parameter name." start (close + 2 - start)
                i <- close + 2
                let parameterText = sql.Substring(start, i - start)
                parseError ("Unbound SQL parameter '" + parameterText + "'.") start (max 1 (i - start))
            elif c = '?' then
                let start = i
                i <- i + 1
                parseError "Unbound SQL parameter '?'." start 1
            elif c = ':' && not (i + 1 < length && sql[i + 1] = ':') then
                let start = i
                i <- i + 1
                if i >= length || not (isIdentifierStart sql[i]) then
                    parseError "Invalid parameter beginning with ':'." start 1
                while i < length && isIdentifierPart sql[i] do i <- i + 1
                let parameterText = sql.Substring(start, i - start)
                parseError ("Unbound SQL parameter '" + parameterText + "'.") start (max 1 (i - start))
            elif c = '@' && semantics.ScriptMySqlAccountSeparator then
                // Script-only MySQL DCL account delimiter. The executable SQL
                // parser uses a stricter lexer and continues to reject @params.
                add (Symbol '@') i (i + 1)
                i <- i + 1
            elif c = '@' then
                let start = i
                i <- i + 1
                if i >= length || not (isIdentifierStart sql[i]) then
                    parseError "Invalid parameter beginning with '@'." start 1
                while i < length && isIdentifierPart sql[i] do i <- i + 1
                let parameterText = sql.Substring(start, i - start)
                parseError ("Unbound SQL parameter '" + parameterText + "'.") start (max 1 (i - start))
            elif Char.IsDigit(c) || (c = '.' && i + 1 < length && Char.IsDigit(sql[i + 1])) then
                let start = i
                let mutable hasDigits = false
                let mutable hasDot = false
                let mutable hasExponent = false

                while i < length && Char.IsDigit(sql[i]) do
                    if (i &&& 4095) = 0 then chargeSourceProgress ()
                    hasDigits <- true
                    i <- i + 1

                if i < length && sql[i] = '.' then
                    hasDot <- true
                    i <- i + 1
                    while i < length && Char.IsDigit(sql[i]) do
                        if (i &&& 4095) = 0 then chargeSourceProgress ()
                        hasDigits <- true
                        i <- i + 1

                if not hasDigits then
                    parseError "Invalid numeric literal." start (max 1 (i - start))

                if i < length && (sql[i] = 'e' || sql[i] = 'E') then
                    hasExponent <- true
                    i <- i + 1
                    if i < length && (sql[i] = '+' || sql[i] = '-') then
                        i <- i + 1
                    let exponentStart = i
                    while i < length && Char.IsDigit(sql[i]) do
                        if (i &&& 4095) = 0 then chargeSourceProgress ()
                        i <- i + 1
                    if i = exponentStart then
                        parseError "Invalid numeric exponent." start (max 1 (i - start))

                if i < length && (sql[i] = '.' || isConfiguredIdentifierStart sql[i]) then
                    let invalidStart = i
                    while i < length && (sql[i] = '.' || isConfiguredIdentifierPart sql[i]) do
                        if (i &&& 4095) = 0 then chargeSourceProgress ()
                        i <- i + 1
                    parseError "Invalid numeric literal." start (max 1 (i - start))

                // Ensure single-token digit loops observe cancellation and
                // charge source progress before allocating their substring.
                chargeSourceProgress ()
                let text = sql.AsSpan(start, i - start)
                if not hasDot && not hasExponent then
                    // Huge leading-zero integer lexemes may fit Int64 despite
                    // being millions of digits long. The CLR integer parse is
                    // a separate pass that must not bypass the lexical quota.
                    RewriteResourceBudget.charge (int64 text.Length)
                    let mutable value = 0L
                    if Int64.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, &value) then
                        add (IntegerLiteral value) start i
                    else decimalLiteral (text.ToString()) start i
                else
                    decimalLiteral (text.ToString()) start i
            elif isConfiguredIdentifierStart c then
                let start = i
                i <- i + 1
                while i < length && isConfiguredIdentifierPart sql[i] do i <- i + 1
                add (wordKind (sql.AsSpan(start, i - start))) start i
            else
                // Match the longest operator directly on source characters.
                // Do not allocate speculative two/three-character substrings
                // for punctuation, single-character operators or invalid input.
                let operatorText: string | null =
                    if i + 2 < length && c = '<' && sql[i + 1] = '=' && sql[i + 2] = '>' then "<=>"
                    elif i + 2 < length && c = '-' && sql[i + 1] = '>' && sql[i + 2] = '>' then "->>"
                    elif i + 1 < length then
                        match c, sql[i + 1] with
                        | '<', '>' -> "<>"
                        | '!', '=' -> "!="
                        | '>', '=' -> ">="
                        | '<', '=' -> "<="
                        | '|', '|' -> "||"
                        | ':', ':' -> "::"
                        | '!', '~' -> "!~"
                        | '-', '>' -> "->"
                        | _ -> null
                    else null
                match operatorText with
                | null ->
                    match c with
                    | '+' | '-' | '*' | '/' | '%' | '=' | '>' | '<' | '~' -> add (Operator(string c)) i (i + 1)
                    | '(' | ')' | ',' | '.' | ';' -> add (Symbol c) i (i + 1)
                    | _ -> parseError ("Unexpected character '" + string c + "'.") i 1
                    i <- i + 1
                | value ->
                    add (Operator value) i (i + value.Length)
                    i <- i + value.Length

        chargeSourceProgress ()

        // Script-only SQL Server dispatch can defer unmatched opening
        // grouping to each statement's strict lexer, allowing a subsequent
        // physical GO batch to be analyzed independently. The executable
        // compiler always uses the original strict grouping validation.
        if groupingDepth <> 0 && not semantics.ScriptDeferUnclosedGrouping then
            lexicalError
                "SQL_LEXICAL_UNBALANCED_PARENTHESIS"
                "SQL text ends with an opening parenthesis that has no matching closing parenthesis."
                outermostOpen 1

        // Malformed grouping remains a Syntax error, even if the malformed
        // text also exceeded the resource ceiling (e.g. 25,000 unmatched
        // opens). Only balanced, excessively nested SQL is Resource.
        if overNestingAt >= 0 then nestingResourceError overNestingAt

        tokens.Finish(ending)

    let tokenizeWith semantics sql = scanWith IncludeEnd semantics sql
    let tokenize (sql: string) = tokenizeWith LexicalSemantics.standard sql
