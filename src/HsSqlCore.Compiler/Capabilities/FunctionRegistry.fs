namespace HsSqlCore.Compiler.Models

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Globalization
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Core.Compilation

type internal SqlCanonicalFunctionKind =
    | Scalar = 0
    | Aggregate = 1
    | Window = 2

type internal SqlCanonicalTargetCapabilityFamily =
    | None = 0
    | WindowFunction = 1
    | TemporalFormat = 2
    | Json = 3
    | Regex = 4
    | DatePart = 5
    | DateMath = 6
    | CurrentTemporal = 7
    | DateOnly = 8
    | OracleSysdate = 9

type internal SqlCanonicalPlanShapeValidationKind =
    | DistinctWildcardForbidden = 0
    | LiteralStringRequired = 1

type internal SqlCanonicalLiteralArgumentValidationKind =
    | PositiveInteger = 0
    | WindowOffset = 1

[<Sealed>]
type internal SqlCanonicalPlanShapeRule(kind, argumentIndex, validationMessage: string | null, capabilityId: string | null) =
    member _.Kind: SqlCanonicalPlanShapeValidationKind = kind
    member _.ArgumentIndex = argumentIndex
    member _.ValidationMessage = validationMessage
    member _.CapabilityId = capabilityId

[<Sealed>]
type internal SqlCanonicalLiteralArgumentRule(argumentIndex, kind, validationMessage: string | null) =
    member _.ArgumentIndex = argumentIndex
    member _.Kind: SqlCanonicalLiteralArgumentValidationKind = kind
    member _.ValidationMessage = validationMessage

[<Sealed>]
type internal SqlCanonicalFunctionContract(
    name: string,
    minArguments: int,
    maxArguments: int,
    kind: SqlCanonicalFunctionKind,
    allowDistinct: bool,
    allowFilter: bool,
    allowWindow: bool,
    requireWindow: bool,
    isDirectPortable: bool) =
    member _.Name = name
    member _.MinArguments = minArguments
    member _.MaxArguments = maxArguments
    member _.Kind = kind
    member _.AllowDistinct = allowDistinct
    member _.AllowFilter = allowFilter
    member _.AllowWindow = allowWindow
    member _.RequireWindow = requireWindow
    member _.IsDirectPortable = isDirectPortable
    member val TargetCapabilityFamily = SqlCanonicalTargetCapabilityFamily.None with get, set
    member val LiteralArgumentRules = ImmutableArray<SqlCanonicalLiteralArgumentRule>.Empty with get, set
    member val PlanShapeRules = ImmutableArray<SqlCanonicalPlanShapeRule>.Empty with get, set
    member val IsWindowFrameInsensitive = false with get, set
    member val CurrentTemporalKind = Nullable<SqlCurrentTemporalKind>() with get, set
    member _.AcceptsArgumentCount(argumentCount: int) = argumentCount >= minArguments && argumentCount <= maxArguments

module internal SqlCanonicalFunctionRegistry =
    let private scalar name minArgs maxArgs direct =
        SqlCanonicalFunctionContract(name,minArgs,maxArgs,SqlCanonicalFunctionKind.Scalar,false,false,false,false,direct)
    let private aggregate name args =
        SqlCanonicalFunctionContract(name,args,args,SqlCanonicalFunctionKind.Aggregate,true,true,true,false,true)
    let private window name minArgs maxArgs frameInsensitive =
        let c = SqlCanonicalFunctionContract(name,minArgs,maxArgs,SqlCanonicalFunctionKind.Window,false,false,true,true,true)
        c.IsWindowFrameInsensitive <- frameInsensitive
        c

    let private contracts =
        let d = Dictionary<string, SqlCanonicalFunctionContract>(StringComparer.OrdinalIgnoreCase)
        let add (c: SqlCanonicalFunctionContract) = d[c.Name] <- c
        [ scalar "ABS" 1 1 true
          scalar "ROUND" 1 2 true
          scalar "REPLACE" 2 3 false
          scalar "LOWER" 1 1 true
          scalar "UPPER" 1 1 true
          scalar "TRIM" 1 1 true
          scalar "LTRIM" 1 1 true
          scalar "RTRIM" 1 1 true
          scalar "NULLIF" 2 2 true
          aggregate "AVG" 1
          aggregate "COUNT" 1
          aggregate "MAX" 1
          aggregate "MIN" 1
          aggregate "SUM" 1
          window "ROW_NUMBER" 0 0 true
          window "RANK" 0 0 true
          window "DENSE_RANK" 0 0 true
          window "PERCENT_RANK" 0 0 true
          window "CUME_DIST" 0 0 true
          window "LAG" 1 3 true
          window "LEAD" 1 3 true
          window "FIRST_VALUE" 1 1 false
          window "LAST_VALUE" 1 1 false
          window "NTH_VALUE" 2 2 false
          window "NTILE" 1 1 true
          scalar "CORE_DATE_ADD" 3 3 false
          scalar "CORE_DATE_DIFF" 3 3 false
          scalar "CORE_DATE_PART" 2 2 false
          scalar "CORE_DATE_FORMAT" 2 2 false
          scalar "CORE_DATE_PARSE" 2 2 false
          scalar "CORE_DATE_ONLY" 1 1 false
          scalar "CORE_POSITION" 2 3 false
          scalar "CORE_JSON_EXTRACT" 2 2 false
          scalar "CORE_MYSQL_JSON_TEXT" 2 2 false
          scalar "CORE_JSON_SET" 3 3 false
          scalar "CORE_REGEX_MATCH" 2 2 false
          scalar "CORE_CURRENT_DATE" 0 0 false
          scalar "CORE_CURRENT_TIME" 0 0 false
          scalar "CORE_CURRENT_TIMESTAMP" 0 0 false
          scalar "CORE_ORACLE_SYSDATE" 0 0 false
          scalar "CORE_NATIVE_FORMAT" 1 127 false
          scalar "CORE_MYSQL_DATE_ADD" 3 3 false
          scalar "CORE_MYSQL_DATE_SUB" 3 3 false
          scalar "CORE_MYSQL_ANY_VALUE" 1 1 false
          scalar "CORE_MYSQL_SYSDATE" 0 0 false
          SqlCanonicalFunctionContract("CORE_STRING_AGG",2,2,SqlCanonicalFunctionKind.Aggregate,false,true,false,false,false) ]
        |> List.iter add
        for name in SqlMathCapabilityRules.unary do add (scalar name 1 1 true)

        for KeyValue(name, (lo, hi, _)) in NativeFunctionRules.contracts do
            if NativeFunctionRules.isAggregate name then
                add (SqlCanonicalFunctionContract(name,lo,hi,SqlCanonicalFunctionKind.Aggregate,false,false,false,false,false))
            else add (scalar name lo hi false)

        for KeyValue(name, (provider, original, counts)) in InventoryCalls.byCanonical do
            if provider = SqlAgentToolType.Oracle && original = "RATIO_TO_REPORT" then
                add (SqlCanonicalFunctionContract(name,1,1,SqlCanonicalFunctionKind.Window,false,false,true,true,false))
            else add (scalar name (List.min counts) (List.max counts) false)

        d["COUNT"].PlanShapeRules <-
            ImmutableArray.Create(
                SqlCanonicalPlanShapeRule(
                    SqlCanonicalPlanShapeValidationKind.DistinctWildcardForbidden,
                    0,
                    "COUNT(DISTINCT *) is not a valid Core aggregate shape.",
                    null))
        d["NTH_VALUE"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.WindowFunction
        d["NTH_VALUE"].LiteralArgumentRules <-
            ImmutableArray.Create(SqlCanonicalLiteralArgumentRule(1, SqlCanonicalLiteralArgumentValidationKind.PositiveInteger, "NTH_VALUE index must be a positive integer."))
        d["NTILE"].LiteralArgumentRules <-
            ImmutableArray.Create(SqlCanonicalLiteralArgumentRule(0, SqlCanonicalLiteralArgumentValidationKind.PositiveInteger, "NTILE bucket count must be a positive integer."))
        d["LAG"].LiteralArgumentRules <- ImmutableArray.Create(SqlCanonicalLiteralArgumentRule(1, SqlCanonicalLiteralArgumentValidationKind.WindowOffset, null))
        d["LEAD"].LiteralArgumentRules <- ImmutableArray.Create(SqlCanonicalLiteralArgumentRule(1, SqlCanonicalLiteralArgumentValidationKind.WindowOffset, null))
        d["CORE_DATE_ADD"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.DateMath
        d["CORE_DATE_DIFF"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.DateMath
        d["CORE_DATE_PART"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.DatePart
        d["CORE_DATE_FORMAT"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.TemporalFormat
        d["CORE_DATE_PARSE"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.TemporalFormat
        d["CORE_DATE_ONLY"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.DateOnly
        d["CORE_JSON_EXTRACT"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.Json
        d["CORE_MYSQL_JSON_TEXT"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.Json
        d["CORE_JSON_SET"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.Json
        d["CORE_REGEX_MATCH"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.Regex
        d["CORE_CURRENT_DATE"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.CurrentTemporal
        d["CORE_CURRENT_DATE"].CurrentTemporalKind <- Nullable(SqlCurrentTemporalKind.Date)
        d["CORE_CURRENT_TIME"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.CurrentTemporal
        d["CORE_CURRENT_TIME"].CurrentTemporalKind <- Nullable(SqlCurrentTemporalKind.Time)
        d["CORE_CURRENT_TIMESTAMP"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.CurrentTemporal
        d["CORE_CURRENT_TIMESTAMP"].CurrentTemporalKind <- Nullable(SqlCurrentTemporalKind.Timestamp)
        d["CORE_ORACLE_SYSDATE"].TargetCapabilityFamily <- SqlCanonicalTargetCapabilityFamily.OracleSysdate
        d["CORE_STRING_AGG"].PlanShapeRules <-
            ImmutableArray.Create(SqlCanonicalPlanShapeRule(SqlCanonicalPlanShapeValidationKind.LiteralStringRequired,1,null,"aggregate.string.dynamic_separator"))
        d

    let DirectContracts() =
        contracts.Values
        |> Seq.filter (fun c -> c.IsDirectPortable)
        |> Seq.sortBy (fun c -> c.Name)

    let Find(name: string) : SqlCanonicalFunctionContract | null =
        if String.IsNullOrWhiteSpace(name) then null
        else
            match contracts.TryGetValue(name.Trim()) with
            | true, value -> value
            | _ -> null
    let IsDirectPortable(name: string) =
        match Find(name) with
        | null -> false
        | contract -> contract.IsDirectPortable
    let IsAggregate(name: string) =
        match Find(name) with
        | null -> false
        | contract -> contract.Kind = SqlCanonicalFunctionKind.Aggregate
    let IsWindow(name: string) =
        match Find(name) with
        | null -> false
        | contract -> contract.Kind = SqlCanonicalFunctionKind.Window

type internal SqlSourceFunctionCanonicalizationKind =
    | DateAdd = 0
    | DateDiff = 1
    | DateFormat = 2
    | DateParse = 3
    | Position = 4
    | JsonExtract = 5
    | JsonSet = 6
    | RegexMatch = 7
    | CurrentTimestamp = 8
    | StringAggregate = 9
    | OracleSysdate = 10
    | DatePart = 11

[<Sealed>]
type internal SqlSourceFunctionDialectRule(dialect, minArguments, maxArguments: Nullable<int>, supportsSeparator: bool) =
    member _.Dialect: SqlAgentToolType = dialect
    member _.MinArguments = minArguments
    member _.MaxArguments = maxArguments
    member _.SupportsAggregateSeparatorClause = supportsSeparator
    member _.Accepts(value: SqlAgentToolType, argumentCount: int) =
        value = dialect && argumentCount >= minArguments && (not maxArguments.HasValue || argumentCount <= maxArguments.Value)

[<Sealed>]
type internal SqlSourceFunctionContract(name, kind, detail: string, rules: IReadOnlyList<SqlSourceFunctionDialectRule>) =
    member _.Name = name
    member _.CanonicalizationKind: SqlSourceFunctionCanonicalizationKind = kind
    member _.Detail = detail
    member _.DialectRules = rules
    member _.ValidationError(sourceDialect: SqlAgentToolType, argumentCount: int) : string | null =
        if rules |> Seq.exists (fun r -> r.Accepts(sourceDialect, argumentCount)) then null
        else "Function '" + name + "' is not valid for declared source dialect " + string sourceDialect + " in the Core source capability profile. " + detail
    member _.SupportsAggregateSeparatorClause(sourceDialect: SqlAgentToolType) =
        rules |> Seq.exists (fun r -> r.Dialect = sourceDialect && r.SupportsAggregateSeparatorClause)

module internal SqlSourceFunctionRegistry =
    let private exact dialect count = SqlSourceFunctionDialectRule(dialect,count,Nullable(count),false)
    let private range dialect lo hi = SqlSourceFunctionDialectRule(dialect,lo,Nullable(hi),false)
    let private any dialect = SqlSourceFunctionDialectRule(dialect,0,Nullable(),false)
    let private anySep dialect = SqlSourceFunctionDialectRule(dialect,0,Nullable(),true)
    let private contract name kind detail rules =
        SqlSourceFunctionContract(name,kind,detail,List<SqlSourceFunctionDialectRule>(rules :> seq<SqlSourceFunctionDialectRule>) :> IReadOnlyList<_>)
    let private data =
        [ contract "DATEADD" SqlSourceFunctionCanonicalizationKind.DateAdd "DATEADD is modeled as a three-argument SQL Server/Firebird source function." [exact SqlAgentToolType.MsSqlServer 3; exact SqlAgentToolType.Firebird 3]
          contract "TIMESTAMPADD" SqlSourceFunctionCanonicalizationKind.DateAdd "TIMESTAMPADD(unit, amount, datetime) is modeled as MySQL source syntax." [exact SqlAgentToolType.MySQL 3]
          contract "DATEDIFF" SqlSourceFunctionCanonicalizationKind.DateDiff "DATEDIFF is modeled as SQL Server/Firebird (3 arguments) or MySQL (2 arguments) source syntax." [exact SqlAgentToolType.MsSqlServer 3; exact SqlAgentToolType.Firebird 3; exact SqlAgentToolType.MySQL 2]
          contract "TIMESTAMPDIFF" SqlSourceFunctionCanonicalizationKind.DateDiff "TIMESTAMPDIFF(unit, start, end) is modeled as MySQL source syntax." [exact SqlAgentToolType.MySQL 3]
          contract "DATEPART" SqlSourceFunctionCanonicalizationKind.DatePart "DATEPART(part, datetime) is modeled as SQL Server source syntax." [exact SqlAgentToolType.MsSqlServer 2]
          contract "DATE_PART" SqlSourceFunctionCanonicalizationKind.DatePart "DATE_PART('part', datetime) is modeled as PostgreSQL source syntax." [exact SqlAgentToolType.Postgres 2]
          contract "DATE_FORMAT" SqlSourceFunctionCanonicalizationKind.DateFormat "DATE_FORMAT is modeled as MySQL source syntax." [any SqlAgentToolType.MySQL]
          contract "FORMAT" SqlSourceFunctionCanonicalizationKind.DateFormat "MySQL FORMAT has different semantics from SQL Server date formatting. PostgreSQL and SQLite preserve native format strings." [any SqlAgentToolType.MsSqlServer; range SqlAgentToolType.Postgres 1 100; range SqlAgentToolType.Sqlite 1 127]
          contract "TO_DATE" SqlSourceFunctionCanonicalizationKind.DateParse "TO_DATE is modeled only for PostgreSQL and Oracle source syntax." [any SqlAgentToolType.Postgres; any SqlAgentToolType.Oracle]
          contract "POSITION" SqlSourceFunctionCanonicalizationKind.Position "POSITION accepts needle IN haystack. Firebird also accepts comma-separated operands with an optional start position." [exact SqlAgentToolType.Postgres 2; exact SqlAgentToolType.MySQL 2; range SqlAgentToolType.Firebird 2 3]
          contract "CHARINDEX" SqlSourceFunctionCanonicalizationKind.Position "CHARINDEX is modeled as MsSqlServer source syntax." [any SqlAgentToolType.MsSqlServer]
          contract "LOCATE" SqlSourceFunctionCanonicalizationKind.Position "LOCATE is modeled as MySQL source syntax." [any SqlAgentToolType.MySQL]
          contract "STRPOS" SqlSourceFunctionCanonicalizationKind.Position "STRPOS is modeled as Postgres source syntax." [any SqlAgentToolType.Postgres]
          contract "INSTR" SqlSourceFunctionCanonicalizationKind.Position "INSTR is modeled for MySQL, SQLite, and Oracle source syntax." [any SqlAgentToolType.MySQL; any SqlAgentToolType.Sqlite; any SqlAgentToolType.Oracle]
          contract "JSON_EXTRACT" SqlSourceFunctionCanonicalizationKind.JsonExtract "JSON_EXTRACT is modeled for MySQL and SQLite source syntax." [any SqlAgentToolType.MySQL; any SqlAgentToolType.Sqlite]
          contract "JSON_SET" SqlSourceFunctionCanonicalizationKind.JsonSet "JSON_SET is modeled for MySQL and SQLite source syntax." [any SqlAgentToolType.MySQL; any SqlAgentToolType.Sqlite]
          contract "REGEXP_LIKE" SqlSourceFunctionCanonicalizationKind.RegexMatch "REGEXP_LIKE is modeled for MySQL, Oracle, and SQL Server 2025+ source syntax." [any SqlAgentToolType.MySQL; any SqlAgentToolType.Oracle; any SqlAgentToolType.MsSqlServer]
          contract "GETDATE" SqlSourceFunctionCanonicalizationKind.CurrentTimestamp "GETDATE is modeled as MsSqlServer source syntax." [any SqlAgentToolType.MsSqlServer]
          contract "NOW" SqlSourceFunctionCanonicalizationKind.CurrentTimestamp "NOW is modeled for PostgreSQL and MySQL source syntax." [any SqlAgentToolType.Postgres; any SqlAgentToolType.MySQL]
          contract "SYSDATE" SqlSourceFunctionCanonicalizationKind.OracleSysdate "Oracle bare SYSDATE and MySQL SYSDATE() use their respective native clocks." [exact SqlAgentToolType.Oracle 0; exact SqlAgentToolType.MySQL 0]
          contract "STRING_AGG" SqlSourceFunctionCanonicalizationKind.StringAggregate "STRING_AGG is modeled as a two-argument PostgreSQL, SQL Server or SQLite 3.44+ source function." [exact SqlAgentToolType.Postgres 2; exact SqlAgentToolType.MsSqlServer 2; exact SqlAgentToolType.Sqlite 2]
          contract "GROUP_CONCAT" SqlSourceFunctionCanonicalizationKind.StringAggregate "GROUP_CONCAT is modeled for MySQL source syntax and SQLite with one or two arguments; the SEPARATOR clause is MySQL-only." [anySep SqlAgentToolType.MySQL; range SqlAgentToolType.Sqlite 1 2]
          contract "LISTAGG" SqlSourceFunctionCanonicalizationKind.StringAggregate "LISTAGG is modeled for Oracle source syntax with one or two arguments." [range SqlAgentToolType.Oracle 1 2]
          contract "LIST" SqlSourceFunctionCanonicalizationKind.StringAggregate "LIST is modeled for Firebird source syntax with one or two arguments." [range SqlAgentToolType.Firebird 1 2] ]
    let Find(name: string) : SqlSourceFunctionContract | null =
        if String.IsNullOrWhiteSpace(name) then null
        else data |> List.tryFind (fun c -> String.Equals(c.Name,name.Trim(),StringComparison.OrdinalIgnoreCase)) |> Option.toObj
