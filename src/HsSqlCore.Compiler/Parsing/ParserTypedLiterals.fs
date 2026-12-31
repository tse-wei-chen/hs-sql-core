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

/// CAST grammar and typed temporal literal parsing. No query recursion.
module internal ParserTypedLiterals =

    let private castTypeQualifiers =
        set [ "PRECISION"; "VARYING"; "WITH"; "WITHOUT"; "TIME"; "ZONE"; "SIGNED"; "UNSIGNED" ]

    let private tryCastTypeWord (cursor: Cursor) =
        match cursor.Current.Kind with
        | Identifier(value, _)
        | Keyword value ->
            cursor.Advance()
            Some value
        | _ -> None

    let private expectCastTypeWord context (cursor: Cursor) =
        match tryCastTypeWord cursor with
        | Some value -> value
        | None -> fail cursor.Current context

    let private appendCastQualifiers (parts: ResizeArray<string>) (cursor: Cursor) =
        let mutable scanning = true
        while scanning do
            match cursor.Current.Kind with
            | Identifier(value, _)
            | Keyword value when Set.contains value castTypeQualifiers ->
                parts.Add(value)
                cursor.Advance()
            | _ -> scanning <- false

    let private parseCastTypeName (cursor: Cursor) =
        let typeToken = cursor.Current
        let parts = ResizeArray<string>()
        let mutable baseName = expectCastTypeWord "Expected cast type" cursor

        while acceptSymbol '.' cursor do
            let typeComponent = expectCastTypeWord "Expected cast type component after '.'" cursor
            baseName <- baseName + "." + typeComponent

        parts.Add(baseName)
        appendCastQualifiers parts cursor

        if acceptSymbol '(' cursor then
            let mutable isMax = false
            let first =
                match cursor.Current.Kind with
                | IntegerLiteral value when value >= 0L ->
                    cursor.Advance()
                    string value
                | Identifier(value, _)
                | Keyword value when value.Equals("MAX", StringComparison.OrdinalIgnoreCase) ->
                    cursor.Advance()
                    isMax <- true
                    "MAX"
                | _ ->
                    fail cursor.Current "Cast type precision must be an integer or MAX"

            let mutable suffix = "(" + first
            if acceptSymbol ',' cursor then
                if isMax then
                    fail cursor.Current "Cast type MAX does not accept a scale"
                match cursor.Current.Kind with
                | IntegerLiteral value when value >= 0L ->
                    cursor.Advance()
                    suffix <- suffix + "," + string value
                | _ ->
                    fail cursor.Current "Cast type scale must be an integer"
            expectSymbol ')' cursor
            suffix <- suffix + ")"
            parts[parts.Count - 1] <- parts[parts.Count - 1] + suffix

        appendCastQualifiers parts cursor

        let sourceType =
            parts
            |> Seq.toList
            |> String.concat " "

        let parsedType =
            try
                RewriteCastTypes.parseSource (sourceDialectToolType cursor.Dialect) sourceType
            with
            | :? SqlCompilationException as ex ->
                let message =
                    ex.Message
                    + " Source dialect: "
                    + sourceDialectName cursor.Dialect
                    + "."
                raise (
                    SqlParseException(
                        message,
                        tokenDiagnostic
                            "SQL_SOURCE_TYPE_REJECTED"
                            SqlDiagnosticStage.SourceValidation
                            SqlDiagnosticCategory.DialectSyntax
                            typeToken
                            message))

        match cursor.Dialect, CastType.semantic parsedType with
        | SourceDialect.Firebird, Some(SqlDecimal(Some precision, _)) when precision > 18 ->
            // Firebird 3 and earlier have no 19..38 precision SQL type.
            // The declared source profile must prove the 4.0+ capability.
            requireSourceParseCapability typeToken cursor.SourceExpressions.FirebirdExtendedDecimal
        | SourceDialect.Firebird, Some(SqlTime(_, true))
        | SourceDialect.Firebird, Some(SqlTimestamp(_, true)) ->
            requireSourceCapability typeToken cursor.SourceExpressions.FirebirdTimeZoneType
        | _ -> ()

        parsedType

    let parseCastType (cursor: Cursor) =
        parseCastTypeName cursor

    let parsePostfixCastType (cursor: Cursor) =
        parseCastTypeName cursor

    let parseDateLiteral (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | StringLiteral text ->
            match DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None) with
            | true, value -> ScalarValue.Date value
            | _ -> fail token "Invalid DATE literal"
        | _ -> fail token "DATE requires a string literal"

    let parseTimeLiteral (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | StringLiteral text ->
            match TimeOnly.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces) with
            | true, value -> ScalarValue.Time value
            | _ -> fail token "Invalid TIME literal"
        | _ -> fail token "TIME requires a string literal"

    let private localTimestampFormats =
        [| "yyyy-MM-dd HH:mm"
           "yyyy-MM-dd HH:mm:ss"
           "yyyy-MM-dd HH:mm:ss.FFFFFFF"
           "yyyy-MM-dd'T'HH:mm"
           "yyyy-MM-dd'T'HH:mm:ss"
           "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF" |]

    let private offsetTimestampFormats =
        [| "yyyy-MM-dd HH:mmzzz"
           "yyyy-MM-dd HH:mm:sszzz"
           "yyyy-MM-dd HH:mm:ss.FFFFFFFzzz"
           "yyyy-MM-dd'T'HH:mmzzz"
           "yyyy-MM-dd'T'HH:mm:sszzz"
           "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz" |]

    let private hasExplicitTimestampOffset (text: string) =
        if text.EndsWith("Z", StringComparison.OrdinalIgnoreCase) then true
        else
            let timeSeparator = max (text.LastIndexOf('T')) (text.LastIndexOf(' '))
            if timeSeparator < 0 then false
            else text.LastIndexOf('+') > timeSeparator || text.LastIndexOf('-') > timeSeparator

    let private timestampLocalPart (text: string) =
        if text.EndsWith("Z", StringComparison.OrdinalIgnoreCase) then
            text.Substring(0, text.Length - 1)
        elif hasExplicitTimestampOffset text && text.Length >= 6 then
            text.Substring(0, text.Length - 6)
        else text

    let private tryParseLocalTimestamp (text: string) =
        let mutable value = DateTime.MinValue
        if DateTime.TryParseExact(
            text,
            localTimestampFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            &value) then
            Some(DateTime.SpecifyKind(value, DateTimeKind.Unspecified))
        else None

    let private tryParseOffsetTimestamp (text: string) =
        let mutable value = DateTimeOffset.MinValue
        if DateTimeOffset.TryParseExact(
            text,
            offsetTimestampFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            &value) then
            Some value
        else None

    let private tryParseZuluTimestamp (text: string) =
        if not (text.EndsWith("Z", StringComparison.OrdinalIgnoreCase)) then None
        else
            match tryParseLocalTimestamp (text.Substring(0, text.Length - 1)) with
            | Some local ->
                Some(DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), TimeSpan.Zero))
            | None -> None

    let parseTimestampLiteral (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | StringLiteral text ->
            // PostgreSQL TIMESTAMP means TIMESTAMP WITHOUT TIME ZONE. Any timezone
            // decoration in the input is ignored by source semantics, so canonicalize
            // the local wall-clock fields rather than preserving an offset.
            match tryParseLocalTimestamp (timestampLocalPart text) with
            | Some local -> ScalarValue.LocalDateTime local
            | None -> fail token "Invalid TIMESTAMP literal"
        | _ -> fail token "TIMESTAMP requires a string literal"

    let parseOffsetTimestampLiteral (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | StringLiteral text ->
            match tryParseZuluTimestamp text with
            | Some value -> ScalarValue.OffsetDateTime value
            | None when hasExplicitTimestampOffset text ->
                match tryParseOffsetTimestamp text with
                | Some value -> ScalarValue.OffsetDateTime value
                | None -> fail token "Invalid TIMESTAMP WITH TIME ZONE literal"
            | None ->
                fail token "TIMESTAMP WITH TIME ZONE requires an explicit UTC offset or Z suffix"
        | _ -> fail token "TIMESTAMP WITH TIME ZONE requires a string literal"

    let parseLocalTimestampLiteral (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | StringLiteral text when not (hasExplicitTimestampOffset text) ->
            match tryParseLocalTimestamp text with
            | Some value -> ScalarValue.LocalDateTime value
            | None -> fail token "Invalid TIMESTAMP WITHOUT TIME ZONE literal"
        | StringLiteral _ -> fail token "TIMESTAMP WITHOUT TIME ZONE cannot contain a UTC offset or Z suffix"
        | _ -> fail token "TIMESTAMP WITHOUT TIME ZONE requires a string literal"

    let applyTypedCast (cursor: Cursor) expression target =
        match Expr.unspan expression, CastType.literalCoercion target with
        | Literal(ScalarValue.Text text), DateLiteralCoercion ->
            let format = if cursor.Dialect = SourceDialect.SqlServer && text.Length = 8 then "yyyyMMdd" else "yyyy-MM-dd"
            match DateOnly.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None) with
            | true, value -> Literal(ScalarValue.Date value)
            | _ -> fail cursor.Current "Invalid DATE literal in CAST"
        | Literal(ScalarValue.Text text), LocalDateTimeLiteralCoercion ->
            match DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces) with
            | true, value -> Literal(ScalarValue.LocalDateTime(DateTime.SpecifyKind(value, DateTimeKind.Unspecified)))
            | _ -> fail cursor.Current "Invalid local DATETIME literal in CAST"
        | _ -> Cast(expression, target)
