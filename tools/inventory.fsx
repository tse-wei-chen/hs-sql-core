#r "../src/HsSqlCore.Compiler/bin/Debug/net10.0/HsSqlCore.Compiler.Abstractions.dll"
#r "../src/HsSqlCore.Compiler/bin/Debug/net10.0/HsSqlCore.Compiler.dll"
open System
open System.IO
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models

let providers = Enum.GetValues<SqlAgentToolType>()
let matrices = providers |> Array.map (fun p ->
    (SqlCapabilityMatrix.ForProvider p).Capabilities |> Seq.map (fun c -> c.Id,c) |> dict)
let ids = matrices |> Seq.collect (fun m -> m.Keys) |> Seq.distinct |> Seq.sort |> Seq.toArray
let root = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, ".."))
let diagnostics =
    let pattern = System.Text.RegularExpressions.Regex("SQL capability '([a-z_]+[.][a-z_.0-9]+)'")
    seq {
        for file in Directory.EnumerateFiles(Path.Combine(root,"src/HsSqlCore.Compiler"), "*.fs", SearchOption.AllDirectories) do
            let path = Path.GetRelativePath(root,file).Replace('\\','/')
            if not (path.Contains("/obj/") || path.Contains("/bin/")) then
                for i,line in File.ReadLines(file) |> Seq.indexed do
                    for hit in pattern.Matches(line) do
                        let id = hit.Groups[1].Value
                        if not (Array.contains id ids) then yield id,path,i+1
    } |> Seq.sort |> Seq.groupBy (fun (id,_,_) -> id) |> Seq.toArray
let lines = seq {
    yield "# Compiler capabilities " + SqlCapabilityMatrix.Version
    yield ""
    yield "Default target profiles from SqlCapabilityMatrix.ForProvider. A dash means no declaration. See provider details below for restrictions. Regenerate with dotnet fsi tools/inventory.fsx --write after a Debug net10.0 build."
    yield ""
    yield "| ID | " + String.Join(" | ", providers) + " |"
    yield "|" + String.replicate (providers.Length+1) "---|"
    for id in ids do
        let cells = matrices |> Array.map (fun m -> if m.ContainsKey id then string m[id].Status else "-")
        yield "| " + id + " | " + String.concat " | " cells + " |"
    yield ""
    yield "## Diagnostic IDs outside the matrix"
    yield ""
    yield "Literal SQL capability messages in compiler source. These may describe alternate names, source syntax or statement constraints. Dynamically constructed IDs are outside this scan."
    yield ""
    for id,hits in diagnostics do
        let links = hits |> Seq.map (fun (_,path,n) -> sprintf "[%s L%d](../%s#L%d)" (Path.GetFileName path) n path n)
        yield sprintf "- `%s` %s" id (String.concat ", " links)
    for p,m in Array.zip providers matrices |> Array.sortBy (fst >> string) do
        yield ""
        yield "## " + string p
        yield ""
        for id in ids do
            if m.ContainsKey id then
                let c = m[id]
                yield sprintf "- `%s` (%O) %s" id c.Status c.Detail
}
let markdown = Path.Combine(__SOURCE_DIRECTORY__, "../docs/compiler-matrix.md")
printfn "%d IDs" ids.Length

open System.Text.Json
open HsSqlCore.Compiler
open HsSqlCore.Compiler.Core.Pipeline
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.SqlParsing
open System.Collections.Generic

let path = Path.Combine(__SOURCE_DIRECTORY__, "../docs/capabilities.jsonl")
let rows = File.ReadAllLines path
let indexed = rows |> Array.map (fun line ->
    let row = JsonSerializer.Deserialize<JsonElement>(line)
    (row.GetProperty("provider").GetString(),row.GetProperty("id").GetString()),row) |> dict
let versions = dict ["Firebird","5.0"; "MsSqlServer","16.0"; "MySQL","8.4"; "Oracle","26.0"; "Postgres","17.0"; "Sqlite","3.50.3"]
let output = ResizeArray<string>()
for p,m in Array.zip providers matrices |> Array.sortBy (fst >> string) do
    let version = versions[string p]
    let profile = SqlProviderCapabilityProfile(p,Version version)
    for c in (SqlCapabilityMatrix.ForProvider(p,profile)).Capabilities |> Seq.sortBy (fun c -> c.Id) do
        let row = System.Text.Json.Nodes.JsonObject()
        let baseline = m[c.Id]
        for field,value in [
            "matrix",SqlCapabilityMatrix.Version
            "provider",string p
            "id",c.Id
            "category",baseline.Category
            "status",string baseline.Status
            "detail",baseline.Detail
            "serverVersion",version
            "profiledStatus",string c.Status
            "profiledDetail",(if c.Detail = baseline.Detail then null else c.Detail)
        ] do

            row.Add(field, System.Text.Json.Nodes.JsonValue.Create(value))
        output.Add(row.ToJsonString())
    let cases = indexed.Keys |> Seq.filter (fun (name,id) -> name = string p && id.StartsWith("analysis.")) |> Seq.toArray
    if cases.Length <> 10 then failwith "Expected ten analysis cases per provider"
    for key in cases do
        let row = System.Text.Json.Nodes.JsonNode.Parse(indexed[key].GetRawText())
        let result = SqlCoreFacade.AnalyzeScript(row["sql"].GetValue<string>(),p,HsSqlCore.Compiler.Catalog.SqlCatalogState.KnownEmpty())
        if row["closed"].GetValue<bool>() <> result.FinalCatalog.IsClosedWorld ||
           row["transaction"].GetValue<string>() <> string result.FinalTransaction ||
           row["statements"].AsArray().Count <> result.Statements.Count then failwithf "Analysis drift %A" key
        for i,s in Seq.indexed result.Statements do
            let expected = row["statements"][i]
            for k,v in ["status",string s.Status; "effects",string s.Effects; "names",string s.NameBinding
                        "types",string s.TypeBinding; "match",string s.SourceMatchCardinality] do
                if expected[k].GetValue<string>() <> v then failwithf "%A %s %s" key k v
            if expected["diagnostics"].ToJsonString() <> JsonSerializer.Serialize(s.Diagnostics |> Seq.map (fun d -> d.Code) |> Seq.toArray) then failwithf "Diagnostics drift %A" key
        row["matrix"] <- System.Text.Json.Nodes.JsonValue.Create(SqlCapabilityMatrix.Version)
        output.Add(row.ToJsonString())
let context = SqlPlanValidationContext("inventory",HashSet<string>(["users"]))
let policy = SqlExecutionPlanPolicy(20)
// Use the dialect fixtures to exercise each spelling on all six providers.
let fixtures =
    [ for p in providers do
          let path = Path.Combine(root, "tools/native-inventory/cases", string p + ".json")
          use cases = JsonDocument.Parse(File.ReadAllText(path))
          for item in cases.RootElement.EnumerateObject() do
              let args = item.Value[0].GetString()
              yield item.Name, p, item.Name + "(" + args + ")" ]
let fixtureExpressions provider =
    fixtures
    |> List.sortByDescending (fun (_, p, _) -> p = provider)
    |> List.distinctBy (fun (name, _, _) -> name)
    |> List.map (fun (name, p, expression) -> if p = provider then expression else name + "(id)")
let expressions =
    [ for name in "MEDIAN BIT_AND_AGG BIT_OR_AGG BIT_XOR_AGG STD TOTAL BOOL_AND BOOL_OR EVERY ARRAY_AGG BIT_AND BIT_OR BIT_XOR TRUNC LOG2 CHR SPACE STDDEV_POP STDDEV_SAMP VAR_POP VAR_SAMP STDDEV VARIANCE STDEV STDEVP VAR VARP SIGN LN LOG10 DEGREES RADIANS COSH SINH TANH ACOSH ASINH ATANH COT ABS ACOS ASIN ATAN COS EXP FLOOR SIN SQRT TAN ROUND AVG COUNT MAX MIN SUM".Split() -> name+"(id)"
      for name in "CORR COVAR_POP COVAR_SAMP REGR_AVGX REGR_AVGY REGR_COUNT REGR_INTERCEPT REGR_R2 REGR_SLOPE REGR_SXX REGR_SXY REGR_SYY".Split() -> name+"(id, id)"
      yield "PI()"
      yield "POSITION('a' IN name)"
      for name in "LOG POW POWER MOD ATAN2".Split() -> name+"(id, 2)"
      for name in "LPAD RPAD".Split() -> name+"(name, 5, 'x')"
      for name in "ASCII INITCAP BIT_LENGTH OCTET_LENGTH MD5 HEX UNICODE SOUNDEX DATALENGTH".Split() -> name+"(name)"
      yield "TRANSLATE(name, 'a', 'b')"
      yield "REVERSE(name)"
      yield "REPLACE(name, 'a', 'b')"
      for name in "LOWER UPPER TRIM LTRIM RTRIM".Split() -> name+"(name)"
      yield "NULLIF(id, 0)"
      for expr in "ROW_NUMBER() RANK() DENSE_RANK() PERCENT_RANK() CUME_DIST() LAG(id) LEAD(id) FIRST_VALUE(id) LAST_VALUE(id) NTH_VALUE(id,2) NTILE(2) LAG(id,-1) LEAD(id,-1)".Split() ->
          expr+" OVER (ORDER BY id)" ]
let checks =
    [ "function.coalesce", "SELECT COALESCE(id, 0) FROM users"
      "function.round.one_argument", "SELECT ROUND(id) FROM users"
      "operator.ilike", "SELECT id FROM users WHERE name ILIKE 'a%'"
      "window.range_offset", "SELECT SUM(id) OVER (ORDER BY id RANGE BETWEEN 1 PRECEDING AND CURRENT ROW) FROM users" ]
for p in providers do
    for id,sql in checks do
        let accepted =
            try
                SqlCoreFacade.CompileQuery(sql,SqlAgentToolType.Postgres,p,context,policy) |> ignore
                true
            with :? SqlCompilationException as ex when ex.Message.Contains(id) -> false
        if accepted <> (matrices[int p].[id].Status <> SqlCapabilityStatus.Rejected) then failwithf "%O %s" p sql
    for expr in fixtureExpressions p @ expressions do
        let sql = "SELECT "+expr+" FROM users"

        let name = expr.Split('(') |> Array.head
        let id = "function." + name.ToLowerInvariant() + (if expr.Contains(",-1") then ".negative_offset" else "")
        let accepted =
            try
                SqlCoreFacade.CompileQuery(sql,p,p,context,policy) |> ignore
                true
            with
            | :? SqlCompilationException as ex when ex.Message.Contains(id) -> false
            | :? SqlParseException as ex when ex.Message.Contains(id) -> false
        if accepted <> (matrices[int p].[id].Status <> SqlCapabilityStatus.Rejected) then failwithf "%O %s" p sql
printfn "%d probes, %d rows, %d diagnostic IDs outside the matrix" (providers.Length * (expressions.Length + (fixtureExpressions providers[0]).Length + checks.Length)) output.Count diagnostics.Length
if fsi.CommandLineArgs |> Array.contains "--write" then
    File.WriteAllLines(markdown, lines)
    File.WriteAllLines(path,output)
elif File.ReadAllLines(markdown) <> Seq.toArray lines || rows <> output.ToArray() then
    let report label (actual: string[]) (expected: string[]) =
        for a,e in Seq.zip actual expected |> Seq.filter (fun (a,e) -> a <> e) |> Seq.truncate 3 do
            printfn "%s existing: %s\nexpected: %s" label a e
    report "markdown" (File.ReadAllLines markdown) (Seq.toArray lines)
    report "json" rows (output.ToArray())
    failwith "Inventory drift. Review changes before regenerating with --write."
