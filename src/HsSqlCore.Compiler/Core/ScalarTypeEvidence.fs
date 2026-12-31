namespace HsSqlCore.Compiler.Rewrite

open System
open HsSqlCore.Compiler.Core.Pipeline
open HsSqlCore.Compiler.Script
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlSyntax

/// Internal type-evidence boundary shared by schema-family validation and
/// PostgreSQL Function exact primitive inference. None of these variants
/// constitutes an executable plan, a server type/overload lookup, or rights.
type internal StaticScalarTypeEvidence =
    /// NULL and unsupported/unmodeled scalar types must never become known.
    | Unproven
    /// Schema-snapshot validation knows only a family, not a concrete SQL type.
    | FamilyOnly of SqlSchemaValueKind
    /// A closed literal supports a specific modeled primitive SQL type shape.
    | ExactPrimitive of SqlFunctionReturnType

module internal RewriteScalarTypeEvidence =

    let integerType (number: int64) =
        if number >= int64 Int32.MinValue && number <= int64 Int32.MaxValue then
            SqlFunctionReturnType.Integer
        else SqlFunctionReturnType.BigInteger

    /// Pure, lossless-in-certainty projection from exact primitive to family.
    /// No reverse FamilyOnly -> ExactPrimitive operation exists.
    let private primitiveFamily = function
        | SqlFunctionReturnType.Integer | SqlFunctionReturnType.BigInteger ->
            Some SqlSchemaValueKind.Numeric
        | SqlFunctionReturnType.Boolean -> Some SqlSchemaValueKind.Boolean
        | SqlFunctionReturnType.Text -> Some SqlSchemaValueKind.Text
        | _ -> None

    let ofLiteral = function
        | ScalarValue.Null -> Unproven
        | ScalarValue.Integer number -> ExactPrimitive (integerType number)
        | ScalarValue.Boolean _ -> ExactPrimitive SqlFunctionReturnType.Boolean
        | ScalarValue.Text _ -> ExactPrimitive SqlFunctionReturnType.Text
        | ScalarValue.Decimal _ | ScalarValue.ExactNumeric _ | ScalarValue.Floating _ ->
            FamilyOnly SqlSchemaValueKind.Numeric
        | ScalarValue.Date _ | ScalarValue.Time _ | ScalarValue.LocalDateTime _
        | ScalarValue.OffsetDateTime _ | ScalarValue.Duration _ ->
            FamilyOnly SqlSchemaValueKind.Temporal
        | ScalarValue.Bytes _ -> FamilyOnly SqlSchemaValueKind.Binary

    let family = function
        | Unproven -> None
        | FamilyOnly SqlSchemaValueKind.Unknown -> None
        | FamilyOnly known -> Some known
        | ExactPrimitive exact -> primitiveFamily exact

    /// Only a first-party, modeled primitive closed syntax can produce exact
    /// evidence. Family-only decimal/float/temporal/binary values cannot.
    let exact = function
        | ExactPrimitive primitive when primitive <> SqlFunctionReturnType.Void ->
            Some primitive
        | Unproven | FamilyOnly _ | ExactPrimitive _ -> None

    let literalFamily literal = literal |> ofLiteral |> family
    let literalPrimitive literal = literal |> ofLiteral |> exact

    let hasFamily expected primitive =
        (ExactPrimitive primitive |> family) = Some expected

    /// Narrower than the coarse Temporal family. No string parsing, session
    /// timezone, unknown date range, or sub-second rounding is assumed.
    let isIsoParseTarget provider =
        provider = HsSqlCore.Compiler.Enums.SqlAgentToolType.Firebird
        || provider = HsSqlCore.Compiler.Enums.SqlAgentToolType.MsSqlServer
        || provider = HsSqlCore.Compiler.Enums.SqlAgentToolType.Sqlite

    // Validate only the lexical domain. Conversion still runs in the target.
    let exactIsoDate expr =
        match Expr.unspan expr with
        | Literal(ScalarValue.Text text) ->
            match DateOnly.TryParseExact(text, "yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture, Globalization.DateTimeStyles.None) with
            | true, date -> date.Year >= 1753 && date.ToString("yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture) = text
            | _ -> false
        | _ -> false

    let isoParse provider args =
        match args with
        | [value; Literal(ScalarValue.Text "YYYY-MM-DD")] -> isIsoParseTarget provider && exactIsoDate value
        | _ -> false

    let isoFormat provider args =
        match args with
        | [value; Literal(ScalarValue.Text "YYYY-MM-DD")] when provider = HsSqlCore.Compiler.Enums.SqlAgentToolType.Firebird ->
            match Expr.unspan value with
            | Literal(ScalarValue.Date d) -> d.Year >= 1753
            | Literal(ScalarValue.LocalDateTime t) -> t.Year >= 1753 && t.Ticks % TimeSpan.TicksPerSecond = 0L
            | _ -> false
        | _ -> false

    // SQLite returns an SQL integer or SQL NULL for this closed JSON
    // domain. Reject duplicate keys, escaped names and non-integer tokens.
    // The target evaluates the path itself, including missing positions.
    let private literalIntegerPath args =
        let simple pattern text =
            System.Text.RegularExpressions.Regex.IsMatch((text:string), pattern, System.Text.RegularExpressions.RegexOptions.CultureInvariant)
        match args |> List.map Expr.unspan with
        | [Literal(ScalarValue.Text json); Literal(ScalarValue.Text path)]
            when json.Length <= 2000 && path.Length <= 64 && not (json.Contains('\\')) ->
            try
                use parsed = System.Text.Json.JsonDocument.Parse(json)
                let root = parsed.RootElement
                let valid (v: System.Text.Json.JsonElement) =
                    v.ValueKind = System.Text.Json.JsonValueKind.Null
                    || (v.ValueKind = System.Text.Json.JsonValueKind.Number && fst (v.TryGetInt32()))
                let keys = System.Collections.Generic.HashSet<string>(StringComparer.Ordinal)
                let objectPath = simple @"\A\$\.[A-Za-z][A-Za-z0-9_]*\z" path
                let arrayPath = simple @"\A\$\.[A-Za-z][A-Za-z0-9_]*\[(0|[1-9][0-9]{0,3})\]\z" path
                if (objectPath || arrayPath) && root.ValueKind = System.Text.Json.JsonValueKind.Object
                   && (root.EnumerateObject() |> Seq.forall (fun entry ->
                        keys.Add(entry.Name) && simple @"\A[A-Za-z][A-Za-z0-9_]*\z" entry.Name
                        && (if objectPath then valid entry.Value
                            else entry.Value.ValueKind = System.Text.Json.JsonValueKind.Array
                                 && (entry.Value.EnumerateArray() |> Seq.forall valid)))) then Some path
                else None
            with :? System.Text.Json.JsonException -> None
        | _ -> None

    let integerJsonPath provider args =
        if provider = HsSqlCore.Compiler.Enums.SqlAgentToolType.Oracle
           || provider = HsSqlCore.Compiler.Enums.SqlAgentToolType.MsSqlServer then literalIntegerPath args
        else None

    let private lookupIntegerJson (json: string) (path: string) =
        use parsed = System.Text.Json.JsonDocument.Parse(json)
        let parts = path.Substring(2).Split([| '[' |])
        let value =
            match parsed.RootElement.TryGetProperty(parts[0]) with
            | false, _ -> None
            | true, item when parts.Length = 1 -> Some item
            | true, array ->
                let index = Int32.Parse(parts[1].TrimEnd([| ']' |]), Globalization.CultureInfo.InvariantCulture)
                if index < array.GetArrayLength() then Some(array[index]) else None
        value |> Option.map (fun item -> item.Clone())

    // Fold only closed SQLite expressions. Keep dynamic paths and documents
    // on the normal capability validation path.
    let tryFoldJson extract args =
        match args |> List.map Expr.unspan with
        | [Literal(ScalarValue.Text json); Literal(ScalarValue.Text path)]
            when extract && (literalIntegerPath args).IsSome ->
            let value = lookupIntegerJson json path
            match value with
            | Some item when item.ValueKind = System.Text.Json.JsonValueKind.Number ->
                Some(Literal(ScalarValue.Integer(item.GetInt64())))
            | _ -> Some(Literal ScalarValue.Null)
        | [Literal(ScalarValue.Text json) as document; Literal(ScalarValue.Text path) as key; Literal(ScalarValue.Integer n)]
            when not extract && not (path.Contains('[')) && (literalIntegerPath [document; key]).IsSome ->
            use parsed = System.Text.Json.JsonDocument.Parse(json)
            let name = path.Substring(2)
            let replacement = n.ToString(Globalization.CultureInfo.InvariantCulture)
            let fields = ResizeArray<string>()
            let mutable found = false
            for field in parsed.RootElement.EnumerateObject() do
                let matches = field.Name = name
                found <- found || matches
                let raw = if matches then replacement else field.Value.GetRawText()
                fields.Add("\"" + field.Name + "\":" + raw)
            if not found then fields.Add("\"" + name + "\":" + replacement)
            let result = "{" + String.Join(",", fields) + "}"
            if result.Length <= 2000 then Some(Literal(ScalarValue.Text result)) else None
        | _ -> None

    // An exact, zone-free literal is independent of session date order.
    let tryCivilStamp (format: string) (value: string) =
        let culture = Globalization.CultureInfo.InvariantCulture
        match DateTime.TryParseExact(value, format, culture, Globalization.DateTimeStyles.None) with
        | true, stamp when stamp.Year >= 1753 && stamp.ToString(format, culture) = value -> Some stamp
        | _ -> None

    // JSON-valued MySQL extraction serializes JSON null as the text "null".
    // PostgreSQL's _text form maps both missing members and JSON null to SQL NULL.
    let tryJsonText mysql args =
        match args |> List.map Expr.unspan with
        | [Literal(ScalarValue.Text json); Literal(ScalarValue.Text path)] when (literalIntegerPath args).IsSome ->
            let value = lookupIntegerJson json path
            match value with
            | Some item when item.ValueKind = System.Text.Json.JsonValueKind.Number ->
                let text = if mysql then item.GetInt64().ToString(Globalization.CultureInfo.InvariantCulture) else item.GetRawText()
                Some(Literal(ScalarValue.Text text))
            | Some _ when mysql -> Some(Literal(ScalarValue.Text "null"))
            | _ -> Some(Literal ScalarValue.Null)
        | _ -> None

    // PostgreSQL jsonb and MySQL normalize whitespace. SQL Server preserves
    // the input layout. A compact singleton avoids key ordering differences.
    let trySingletonUpdate compact args =
        match args |> List.map Expr.unspan with
        | [Literal(ScalarValue.Text json) as doc; Literal(ScalarValue.Text path) as key; Literal(ScalarValue.Integer number)]
            when not (path.Contains('[')) && (literalIntegerPath [doc; key]).IsSome ->
            let name = path.Substring(2)
            let prefix = "{\"" + name + "\":"
            use parsed = System.Text.Json.JsonDocument.Parse(json)
            let eligible =
                match parsed.RootElement.TryGetProperty(name) with
                | true, item -> json = prefix + item.GetRawText() + "}"
                | _ -> json = "{}"
            if eligible then
                let separator = if compact then "" else " "
                Some(Literal(ScalarValue.Text(prefix + separator + number.ToString(Globalization.CultureInfo.InvariantCulture) + "}")))
            else None
        | _ -> None

    let provesDateOnly (arguments: Expr list) =
        match arguments with
        | [operand] ->
            match Expr.unspan operand with
            | Literal(ScalarValue.Date date) -> date.Year >= 1753
            | Literal(ScalarValue.LocalDateTime stamp) ->
                stamp.Year >= 1753 && stamp.Ticks % TimeSpan.TicksPerSecond = 0L
            | Literal ScalarValue.Null -> true
            | _ -> false
        | _ -> false

    // Only a known local timestamp allows a calendar interval to be
    // expressed as days without assuming a target's month-end policy.
    // The target still applies the displacement to the original timestamp.
    let tryFixedIntervalArithmetic op left right =
        let tryOperands value interval (sign: int64) =
            match Expr.unspan value, Expr.unspan interval with
            | Literal(ScalarValue.LocalDateTime stamp), Interval raw
                when stamp.Year >= 1753 && stamp.Ticks % TimeSpan.TicksPerSecond = 0L ->
                let matched = System.Text.RegularExpressions.Regex.Match(
                    IntervalLiteral.value raw,
                    @"^\s*([+-]?[0-9]+(?:\.[0-9]{1,6})?)\s+(year|month|day|hour|minute|second)s?\s*$",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    ||| System.Text.RegularExpressions.RegexOptions.CultureInvariant)
                if not matched.Success then None
                elif matched.Groups[1].Value.Contains(".") then
                    // Retain exact whole seconds only. Fractional calendar units
                    // require PostgreSQL-specific month decomposition.
                    let factor =
                        match matched.Groups[2].Value.ToLowerInvariant() with
                        | "day" -> 86400M
                        | "hour" -> 3600M
                        | "minute" -> 60M
                        | "second" -> 1M
                        | _ -> 0M
                    let styles = Globalization.NumberStyles.AllowDecimalPoint ||| Globalization.NumberStyles.AllowLeadingSign
                    match Decimal.TryParse(matched.Groups[1].Value, styles, Globalization.CultureInfo.InvariantCulture) with
                    | true, count when factor > 0M && abs count <= 2147483648M ->
                        let seconds = count * factor * decimal sign
                        if seconds <> Decimal.Truncate(seconds)
                           || seconds < decimal Int32.MinValue || seconds > decimal Int32.MaxValue then None
                        else
                            try
                                if stamp.AddSeconds(float seconds).Year < 1753 then None
                                else Some(DateAdd(SqlDateMathUnit.Second, Literal(ScalarValue.Integer(int64 seconds)), value))
                            with :? ArgumentOutOfRangeException -> None
                    | _ -> None
                else
                    match Int32.TryParse(matched.Groups[1].Value, Globalization.NumberStyles.AllowLeadingSign, Globalization.CultureInfo.InvariantCulture) with
                    | true, count when matched.Groups[2].Value.Equals("month", StringComparison.OrdinalIgnoreCase)
                                       || matched.Groups[2].Value.Equals("year", StringComparison.OrdinalIgnoreCase) ->
                        let scale = if matched.Groups[2].Value.Equals("year", StringComparison.OrdinalIgnoreCase) then 12L else 1L
                        let months = int64 count * sign * scale
                        if months < -120000L || months > 120000L then None
                        else
                            try
                                let finish = stamp.AddMonths(int months)
                                if finish.Year < 1753 then None
                                else
                                    let days = int64 ((finish - stamp).Days)
                                    Some(DateAdd(SqlDateMathUnit.Day, Literal(ScalarValue.Integer days), value))
                            with :? ArgumentOutOfRangeException -> None
                    | true, count ->
                        let amount = int64 count * sign
                        let unit, seconds =
                            match matched.Groups[2].Value.ToLowerInvariant() with
                            | "day" -> SqlDateMathUnit.Day, 86400L
                            | "hour" -> SqlDateMathUnit.Hour, 3600L
                            | "minute" -> SqlDateMathUnit.Minute, 60L
                            | _ -> SqlDateMathUnit.Second, 1L
                        if amount < int64 Int32.MinValue || amount > int64 Int32.MaxValue then None
                        else
                            try
                                let result = stamp.AddSeconds(float (amount * seconds))
                                if result.Year < 1753 then None
                                else Some(DateAdd(unit, Literal(ScalarValue.Integer amount), value))
                            with :? ArgumentOutOfRangeException -> None
                    | _ -> None
            | _ -> None
        match op with
        | BinaryOperator.Add ->
            match tryOperands left right 1L with
            | Some result -> Some result
            | None -> tryOperands right left 1L
        | BinaryOperator.Subtract -> tryOperands left right -1L
        | _ -> None
