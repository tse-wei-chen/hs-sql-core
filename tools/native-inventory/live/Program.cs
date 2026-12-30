using System.Data.Common;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySql.Data.MySqlClient;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

var provider = args.Single();
if (provider.StartsWith("--cross-dialect:", StringComparison.Ordinal))
{
    await CrossDialectReplay.Run(provider["--cross-dialect:".Length..]);
    return;
}
if (provider == "--sqlite-build-values")
{
    await ValueReplay.SqliteBuild(bundled:false);
    return;
}
if (provider == "--oracle-upgrade-values")
{
    await ValueReplay.UpgradeWindow();
    return;
}
if (provider == "--check-values")
{
    ValueReplay.CheckCompilation();
    return;
}
if (provider == "--assess")
{
    CompilerAssessment.Run();
    return;
}
var connectionString = Environment.GetEnvironmentVariable("INVENTORY_CONNECTION");
if (provider == "oracle-public-release")
{
    using var oracle = new OracleConnection(connectionString);
    await oracle.OpenAsync();
    Directory.CreateDirectory("artifacts/native-live");
    if (!oracle.ServerVersion.StartsWith("23.26.4.",StringComparison.Ordinal))
        throw new InvalidDataException(oracle.ServerVersion);
    await Followup89.CheckPublicOracle(oracle);
    return;
}
if (provider is "pgvector" or "postgres-extensions")
{
    await VectorExample.Run(connectionString);
    return;
}
Func<DbConnection> create = provider switch
{
    "Postgres" => () => new NpgsqlConnection(connectionString),
    "MySQL" => () => new MySqlConnection(connectionString),
    "MsSqlServer" => () => new SqlConnection(connectionString),
    "Firebird" => () => new FbConnection(connectionString),
    "Oracle" => () => new OracleConnection(connectionString),
    "Sqlite" => () => new SqliteConnection("Data Source=:memory:"),
    _ => throw new ArgumentException(provider)
};

Dictionary<string,string> queries = provider switch
{
    "Postgres" => new()
    {
        ["routine"] = """
            with operator_roles as (
              select oprcode as fn, string_agg(oid::text, ',' order by oid) as oids
              from pg_operator group by oprcode
            ), type_refs as (
              select t.oid, r.fn from pg_type t
              cross join lateral (values (t.typinput), (t.typoutput), (t.typreceive),
                                         (t.typsend), (t.typmodin), (t.typmodout)) r(fn)
              where r.fn <> 0
            ), type_roles as (
              select fn, string_agg(oid::text, ',' order by oid) as oids
              from (select distinct fn, oid from type_refs) refs group by fn
            ), aggregate_refs as (
              select a.aggfnoid::oid as oid, r.fn from pg_aggregate a
              cross join lateral (values (a.aggtransfn), (a.aggfinalfn), (a.aggcombinefn),
                (a.aggserialfn), (a.aggdeserialfn), (a.aggmtransfn), (a.aggminvtransfn),
                (a.aggmfinalfn)) r(fn) where r.fn <> 0
            ), aggregate_roles as (
              select fn, string_agg(oid::text, ',' order by oid) as oids
              from (select distinct fn, oid from aggregate_refs) refs group by fn
            ), amproc_roles as (
              select amproc as fn, string_agg(oid::text, ',' order by oid) as oids
              from pg_amproc group by amproc
            )
            select p.proname, p.prokind, pg_get_function_identity_arguments(p.oid) as args,
              pg_get_function_result(p.oid) as result, p.oid,
              coalesce((select string_agg(t.typname, ' ' order by a.n)
                from unnest(p.proargtypes) with ordinality a(type_oid, n)
                join pg_type t on t.oid = a.type_oid), '') as argtypes,
              rt.typname as rettype, coalesce(o.oids, '') as operator_oids,
              coalesce(t.oids, '') as type_oids, coalesce(g.oids, '') as aggregate_oids,
              coalesce(m.oids, '') as amproc_oids
            from pg_proc p join pg_type rt on rt.oid = p.prorettype
            left join operator_roles o on o.fn = p.oid
            left join type_roles t on t.fn = p.oid
            left join aggregate_roles g on g.fn = p.oid
            left join amproc_roles m on m.fn = p.oid
            where p.pronamespace = 'pg_catalog'::regnamespace
            """,
        ["operator"] = "select oprname, oprleft::regtype::text as lhs, oprright::regtype::text as rhs, oprresult::regtype::text as result from pg_operator",
        ["cast"] = "select castsource::regtype::text as source_type, casttarget::regtype::text as target_type, castcontext from pg_cast",
        ["type"] = "select typname, typtype from pg_type where typnamespace='pg_catalog'::regnamespace",
        ["keyword"] = "select * from pg_get_keywords()"
    },
    "MySQL" => new()
    {
        ["keyword"] = "select * from information_schema.keywords",
        ["collation"] = "select * from information_schema.collations",
        ["engine"] = "select engine, support, transactions, savepoints from information_schema.engines"
    },
    "MsSqlServer" => new()
    {
        ["type"] = "select name, max_length, precision, scale from sys.types where is_user_defined=0",
        ["system_object"] = "select schema_name(schema_id) as owner_name,name,type_desc from sys.system_objects",
        ["collation"] = "select name from sys.fn_helpcollations()"
    },
    "Firebird" => new()
    {
        ["keyword"] = "select * from rdb$keywords",
        ["type_code"] = "select rdb$field_name, rdb$type, rdb$type_name from rdb$types",
        ["collation"] = "select rdb$collation_name, rdb$character_set_id from rdb$collations"
    },
    "Oracle" => new()
    {
        ["function"] = "select * from v$sqlfn_metadata",
        ["argument"] = "select * from v$sqlfn_arg_metadata",
        ["keyword"] = "select * from v$reserved_words"
    },
    _ => new()
    {
        ["function"] = "pragma function_list",
        ["module"] = "pragma module_list",
        ["collation"] = "pragma collation_list",
        ["compile_option"] = "pragma compile_options",
        ["pragma"] = "pragma pragma_list"
    }
};

async Task<DbConnection> Connect()
{
    for (int attempt=1;;attempt++)
    {
        var db = create();
        try
        {
            await db.OpenAsync();
            return db;
        }
        catch (DbException) when (attempt < 50)
        {
            await db.DisposeAsync();
            await Task.Delay(5000);
        }
    }
}

await using var connection = await Connect();
var version = connection.ServerVersion;
Console.WriteLine($"{provider} {version}");
var lines = new List<string>();
bool sqliteMath = false;
var sqliteSettings = new Dictionary<string,string>();
foreach (var (kind,sql) in queries)
{
    await using var command = connection.CreateCommand();
    command.CommandText = sql;
    await using var reader = await command.ExecuteReaderAsync();
    int count = 0;
    while (await reader.ReadAsync())
    {
        var fields = new Dictionary<string,string?>();
        for (int i=0;i<reader.FieldCount;i++)
            fields.Add(reader.GetName(i), reader.IsDBNull(i) ? null : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture)?.TrimEnd());
        if (kind == "compile_option" && fields["compile_options"] is string option &&
            option is "ENABLE_MATH_FUNCTIONS" or "ENABLE_GEOPOLY" or "ENABLE_FTS5")
        {
            sqliteSettings["SQLITE_" + option] = "1";
            if (option == "ENABLE_MATH_FUNCTIONS") sqliteMath = true;
        }
        lines.Add(JsonSerializer.Serialize(new { provider, version, kind, fields }));
        count++;
    }
    if (count == 0) throw new InvalidDataException(kind);
    Console.WriteLine($"{kind} {count}");
}
Directory.CreateDirectory("artifacts/native-live");
// Only constant, self-contained examples. Never execute names or SQL from external inventories.
var probes = new Dictionary<string,string>
{
    ["function.coalesce"] = "COALESCE(NULL, 7)",
    ["function.round.one_argument"] = "ROUND(1.75)",
    ["function.round"] = "ROUND(1.75, 0)",
    ["function.replace"] = "REPLACE('abc', 'b', 'x')",
    ["function.floor"] = "FLOOR(1.75)",
    ["function.ltrim"] = "LTRIM(' a')",
    ["function.rtrim"] = "RTRIM('a ')",
    ["function.nth_value"] = "NTH_VALUE(v, 1) OVER (ORDER BY v)"
};
var suffix = provider switch { "Oracle" => " FROM dual", "Firebird" => " FROM RDB$DATABASE", _ => "" };
foreach (var (id,expression) in probes)
{
    await using var command = connection.CreateCommand();
    var from = id == "function.nth_value" ? $" FROM (SELECT 1 AS v{suffix}) x" : suffix;
    var sql = command.CommandText = "SELECT " + expression + from;
    try
    {
        var value = Convert.ToString(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
        if (id == "function.coalesce" && value != "7") throw new InvalidDataException(sql);
        lines.Add(JsonSerializer.Serialize(new { provider, version, kind="probe", id, sql, value }));
    }
    catch (DbException error) when (id != "function.coalesce")
    {
        lines.Add(JsonSerializer.Serialize(new { provider, version, kind="probe", id, sql, error=error.Message }));
    }
}
if (provider == "Firebird")
{
    foreach (var (id,expression) in new[] { ("function.ltrim","TRIM(LEADING FROM ' a')"), ("function.rtrim","TRIM(TRAILING FROM 'a ')") })
    {
        await using var command = connection.CreateCommand();
        var sql = command.CommandText = "SELECT " + expression + suffix;
        var value = Convert.ToString(await command.ExecuteScalarAsync());
        if (value != "a") throw new InvalidDataException(sql);
        lines.Add(JsonSerializer.Serialize(new { provider, version, kind="translation", id, sql, value }));
    }
}
// Compile fixed inputs and execute their actual parameterized output on the same connection.
var dialect = Enum.Parse<SqlAgentToolType>(provider);
SqlProviderCapabilityProfile? profile = provider == "Sqlite"
    ? new(dialect, Version.Parse(version), null, null, sqliteSettings)
    : provider == "Firebird" ? new(dialect, Version.Parse(version.Split(' ')[0].Split("-V").Last()))
    : provider == "Oracle" ? new(dialect, Version.Parse(string.Join(".", version.Split('.').Take(2))), null, null, null)
    : provider == "MySQL" ? new(dialect, Version.Parse(version.Split('-')[0]))
    : provider is "MsSqlServer" or "Postgres" ? new(dialect, Version.Parse(version.Split(' ')[0]), null, null, null) : null;
if (Environment.GetEnvironmentVariable("GITHUB_WORKFLOW") == "Native SQL inventory" &&
    provider is ("Postgres" or "Oracle" or "Sqlite" or "Firebird"))
    await NativeReplay.Run(connection, dialect, version);

var math = new Dictionary<string,double> {
    ["acos"]=Math.Acos(0.5), ["asin"]=Math.Asin(0.5), ["atan"]=Math.Atan(0.5), ["cos"]=Math.Cos(0.5),
    ["exp"]=Math.Exp(0.5), ["sin"]=Math.Sin(0.5), ["sqrt"]=Math.Sqrt(0.5), ["tan"]=Math.Tan(0.5)
};
var extra = new List<(string Name, string Args, object Expected)>();
void Add(string name, string args, object expected)
{
    // Firebird resolves parameter types at prepare time. PostgreSQL padding
    // takes int4, whereas a numeric binding may be wider.
    if (provider == "Firebird" && args.Length > 0)
        args = string.Join(", ", args.Split(", ").Select(a => a.StartsWith("'")
            ? $"CAST({a} AS VARCHAR(10))" : $"CAST({a} AS INTEGER)"));
    else if (provider == "Postgres" && name is "lpad" or "rpad")
        args = "'a', CAST(3 AS INTEGER), 'x'";
    extra.Add((name, args, expected));
}
Add("sign", "-2", -1.0); Add("power", "2, 3", 8.0);
if (provider != "MsSqlServer") { Add("atan2", "1, 1", Math.PI / 4); Add("ln", "1", 0.0); Add("mod", "7, 3", 1.0); }
if (provider != "Oracle") { Add("pi", "", Math.PI); Add("log10", "100", 2.0); }
if (provider is not ("Oracle" or "Firebird")) { Add("degrees", "0", 0.0); Add("radians", "0", 0.0); }
if (provider is "Postgres" or "Firebird" or "Sqlite" or "Oracle") { Add("cosh", "0", 1.0); Add("sinh", "0", 0.0); Add("tanh", "0", 0.0); }
if (provider is "Postgres" or "Firebird" or "Sqlite") { Add("acosh", "1", 0.0); Add("asinh", "0", 0.0); Add("atanh", "0", 0.0); }
if (provider is "Postgres" or "Firebird" or "MySQL" or "Oracle") { Add("lpad", "'a', 3, 'x'", "xxa"); Add("rpad", "'a', 3, 'x'", "axx"); }
if (provider is "Postgres" or "Firebird" or "MySQL" or "MsSqlServer") Add("reverse", "'abc'", "cba");
if (provider is not ("Sqlite" or "Oracle")) Add("cot", "1", 1 / Math.Tan(1));
Add("log", provider == "MsSqlServer" ? "8, 2" : "2, 8", 3.0);
if (provider is "Postgres" or "Oracle" or "Firebird" or "Sqlite") Add("trunc", "1", 1.0);
if (provider is "Postgres" or "MySQL" or "Sqlite") Add("pow", "2, 3", 8.0);
if (provider is "MySQL" or "Sqlite") Add("log2", "8", 3.0);
if (provider is "Postgres" or "MySQL" or "Oracle" or "MsSqlServer") Add("ascii", "'A'", 65.0);
if (provider is "Postgres" or "Oracle") { Add("chr", provider == "Postgres" ? "CAST(65 AS INTEGER)" : "65", "A"); Add("initcap", "'abc'", "Abc"); }
if (provider is "Postgres" or "Oracle" or "MsSqlServer") Add("translate", "'abc', 'a', 'x'", "xbc");
if (provider is "Postgres" or "Firebird" or "MySQL") Add("bit_length", "'abc'", 24.0);
if (provider is "Postgres" or "Firebird" or "MySQL" or "Sqlite") Add("octet_length", "'abc'", 3.0);
if (provider is "Postgres" or "MySQL") Add("md5", "'abc'", "900150983cd24fb0d6963f7d28e17f72");
if (provider is "MySQL" or "Sqlite") Add("hex", "'abc'", "616263");
if (provider is "Sqlite" or "MsSqlServer") Add("unicode", "'A'", 65.0);
if (provider is "Oracle" or "MySQL" or "MsSqlServer") Add("soundex", "'Robert'", "R163");
if (provider is "MySQL" or "MsSqlServer") Add("space", "3", "   ");
if (provider == "MsSqlServer") Add("datalength", "CAST('abc' AS VARCHAR(10))", 3.0);
// Fixture arguments already include any provider-specific casts.
using var translated = JsonDocument.Parse(File.ReadAllText("tools/native-inventory/translated.json"));
var forms = new Dictionary<string, (string Sql, object Expected)>();
if (translated.RootElement.TryGetProperty(provider, out var examples))
{
    foreach (var item in examples.EnumerateObject())
    {
        var value = item.Value[1];
        forms.Add("function." + item.Name, (item.Value[0].GetString()!,
            value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetDouble()));
    }
}
var wrappers = new Dictionary<string, string>();
using var cases = JsonDocument.Parse(File.ReadAllText($"tools/native-inventory/cases/{provider}.json"));
foreach (var item in cases.RootElement.EnumerateObject())
{
    if (item.Value.GetArrayLength() == 3)
        wrappers.Add(item.Name.ToLowerInvariant(), item.Value[2].GetString()!);
    var expected = item.Value[1];
    extra.Add((item.Name.ToLowerInvariant(), item.Value[0].GetString()!,
        expected.ValueKind == JsonValueKind.String ? expected.GetString()! : expected.GetDouble()));
}
var aggregates = new List<(string Name, double Expected)>();
if (provider is "Postgres" or "MySQL" or "Oracle" or "Firebird")
    aggregates.AddRange(new[] { ("stddev_pop", 1.0), ("stddev_samp", Math.Sqrt(2)), ("var_pop", 1.0), ("var_samp", 2.0) });
if (provider is "Postgres" or "MySQL" or "Oracle")
    aggregates.AddRange(new[] { ("stddev", provider == "MySQL" ? 1.0 : Math.Sqrt(2)), ("variance", provider == "MySQL" ? 1.0 : 2.0) });
if (provider == "MsSqlServer") aggregates.AddRange(new[] { ("stdev", Math.Sqrt(2)), ("stdevp", 1.0), ("var", 2.0), ("varp", 1.0) });
if (provider is "Postgres" or "MySQL")
    aggregates.AddRange(new[] { ("bit_and", 1.0), ("bit_or", 3.0), ("bit_xor", 2.0) });
if (provider == "Oracle") aggregates.AddRange(new[] { ("median", 2.0), ("bit_and_agg", 1.0), ("bit_or_agg", 3.0), ("bit_xor_agg", 2.0) });
if (provider == "MySQL") aggregates.Add(("std", 1.0));
if (provider == "Sqlite") aggregates.Add(("total", 4.0));
var specialAggregates = new List<(string Name, string Argument, string Expected)>();
if (provider == "Postgres")
    specialAggregates.AddRange(new[] { ("bool_and", "x > 0", "True"), ("bool_or", "x > 0", "True"), ("every", "x > 0", "True"), ("array_agg", "CAST(1 AS INTEGER)", "1|1") });
var pairAggregates = new List<(string Name, double Expected)>();
if (provider is "Postgres" or "Oracle" or "Firebird")
    pairAggregates.AddRange(new[] { ("corr", 1.0), ("covar_pop", 2.0), ("covar_samp", 4.0),
        ("regr_avgx", 2.0), ("regr_avgy", 5.0), ("regr_count", 2.0), ("regr_intercept", 1.0),
        ("regr_r2", 1.0), ("regr_slope", 2.0), ("regr_sxx", 2.0), ("regr_sxy", 4.0), ("regr_syy", 8.0) });
var expectedExtra = extra.ToDictionary(x => "function." + x.Name, x => x.Expected);
foreach (var (id, form) in forms) expectedExtra.Add(id, form.Expected);
foreach (var (name, expected) in aggregates) expectedExtra.Add("function." + name, expected);
foreach (var (name, _, expected) in specialAggregates) expectedExtra.Add("function." + name, expected);
foreach (var (name, expected) in pairAggregates) expectedExtra.Add("function." + name, expected);
var aggregateType = provider == "MySQL" ? "DECIMAL(16,8)" : "INTEGER";
var aggregateSource = provider == "Oracle" ? " FROM DUAL" : provider == "Firebird" ? " FROM RDB$DATABASE" : "";
var argument = provider == "Firebird" ? "CAST(0.5 AS DECIMAL(8,2))" : "0.5";
var failures = new List<Exception>();
foreach (var (id,input) in new[] {
    ("function.floor", provider == "Firebird" ? "SELECT FLOOR(CAST(-1.75 AS DECIMAL(8,2)))" : "SELECT FLOOR(-1.75)"),
    ("function.replace", provider == "Firebird"
        ? "SELECT REPLACE(CAST('abc' AS VARCHAR(10)), CAST('b' AS VARCHAR(1)), CAST('x' AS VARCHAR(1)))"
        : "SELECT REPLACE('abc', 'b', 'x')")
}.Concat(math.Keys.Select(name => ("function."+name, $"SELECT {name}({argument})")))
 .Concat(forms.Select(pair => (pair.Key, pair.Value.Sql)))
 .Concat(extra.Select(x => {
    var expression = $"{x.Name}({x.Args})";
    if (wrappers.TryGetValue(x.Name, out var wrapper)) expression = $"{wrapper}({expression})";
    return ("function." + x.Name, "SELECT " + expression);
 }))
 .Concat(aggregates.Select(x => ("function." + x.Name, $"SELECT {x.Name}(x) FROM (SELECT CAST(1 AS {aggregateType}) AS x{aggregateSource} UNION ALL SELECT CAST(3 AS {aggregateType}) AS x{aggregateSource}) t")))
 .Concat(specialAggregates.Select(x => ("function." + x.Name, $"SELECT {x.Name}({x.Argument}) FROM (SELECT CAST(1 AS {aggregateType}) AS x{aggregateSource} UNION ALL SELECT CAST(3 AS {aggregateType}) AS x{aggregateSource}) t")))
 .Concat(pairAggregates.Select(x => ("function." + x.Name, $"SELECT {x.Name}(y, x) FROM (SELECT CAST(1 AS INTEGER) AS x, CAST(3 AS INTEGER) AS y{aggregateSource} UNION ALL SELECT CAST(3 AS INTEGER) AS x, CAST(7 AS INTEGER) AS y{aggregateSource}) t"))))
{
    try { await VerifyCompiledAsync(id, input); }
    catch (Exception ex) { failures.Add(new InvalidDataException($"{provider} {id}: {input}", ex)); }
}
if (failures.Count > 0) throw new AggregateException(failures);

async Task VerifyCompiledAsync(string id, string input)
{
    var source = id == "function.replace" || expectedExtra.ContainsKey(id) ? dialect : SqlAgentToolType.Postgres;
    var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,source,forms.ContainsKey(id) ? profile : null), dialect,
        new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), profile);
    await using var command = connection.CreateCommand();
    command.CommandText = compiled.Sql;
    foreach (var binding in compiled.Parameters)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = binding.Name;
        parameter.Value = binding.Value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }
    object? result;
    if (command is OracleCommand oracle &&
        id is not ("function.to_binary_double" or "function.to_binary_float" or "function.l1_distance" or
            "function.l2_distance" or "function.cosine_distance" or "function.inner_product" or
            "function.vector_norm" or "function.vector_distance") &&
        (math.ContainsKey(id["function.".Length..]) || (expectedExtra.TryGetValue(id, out var oracleExpected) && oracleExpected is double)))
    {
        // Oracle NUMBER can exceed System.Decimal precision in ExecuteScalar's
        // default conversion. Read the native value before comparing doubles.
        await using var reader = await oracle.ExecuteReaderAsync();
        if (!await reader.ReadAsync() || reader.IsDBNull(0)) throw new InvalidDataException(compiled.Sql);
        // Year-to-month intervals are stored as a total number of months.
        result = id is "function.to_yminterval" or "function.numtoyminterval"
            ? reader.GetOracleIntervalYM(0).Value
            : reader.GetOracleDecimal(0).ToDouble();
    }
    else
        result = await command.ExecuteScalarAsync();
    if (result is FirebirdSql.Data.Types.FbDecFloat decFloat)
        result = (double)decFloat.Coefficient * Math.Pow(10, decFloat.Exponent);
    if (result is DateOnly day) result = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    if (result is DateTime date) result = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    if (result is DateTimeOffset offset && id is ("function.timetz_larger" or "function.timetz_smaller"))
        result = offset.ToString("HH:mm:ss zzz", System.Globalization.CultureInfo.InvariantCulture);
    if (result is TimeOnly clock) result = clock.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
    if (result is TimeSpan time) result = time.ToString("c", System.Globalization.CultureInfo.InvariantCulture);
    if (result is byte[] bytes) result = Convert.ToHexString(bytes);
    if (result is string[] texts) result = string.Join("|", texts);
    if (result is int[] integers) result = string.Join("|", integers);
    if (result is null or DBNull) throw new InvalidDataException(compiled.Sql + " returned NULL");
    // MySQL's text protocol can return PI() rounded to six decimal places.
    var tolerance = provider == "MySQL" && id == "function.pi" ? 0.5e-6 : 1e-9;
    var correct = id switch
    {
        "function.floor" => Convert.ToDecimal(result) == -2,
        "function.replace" => Convert.ToString(result) == "axc",
        _ when expectedExtra.TryGetValue(id, out var expected) => expected is string text
            ? Convert.ToString(result) == text
            : Math.Abs(Convert.ToDouble(result) - (double)expected) < tolerance,
        _ => Math.Abs(Convert.ToDouble(result) - math[id["function.".Length..]]) < 1e-9
    };
    if (!correct)
        throw new InvalidDataException($"{provider} {compiled.Sql} returned {result}");
    var value = Convert.ToString(result,System.Globalization.CultureInfo.InvariantCulture);
    lines.Add(JsonSerializer.Serialize(new { provider, version, kind="compiled", id, input, sql=compiled.Sql, value, sqliteMath }));
}
lines.Sort(StringComparer.Ordinal);
File.WriteAllLines($"artifacts/native-live/{provider}.jsonl",lines);

if (Environment.GetEnvironmentVariable("GITHUB_WORKFLOW") == "Native SQL inventory" &&
    provider != "Sqlite")
{
    await using var grammarConnection = await Connect();
    await GrammarReplay.Run(grammarConnection,dialect);
}
