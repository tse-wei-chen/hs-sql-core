using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using Oracle.ManagedDataAccess.Client;

internal static partial class Followup89
{
    private sealed record Replay(string name, string? input, string? problem, string? nativeProblem);
    private sealed record Candidate(string sql, string mode);
    private sealed record Example(string id, string name, string input, string expected);
    private sealed record PublicQuery(string input, string[] enable);
    private sealed record Result(int count, string? value, string? error, string? type);

    private static async Task<Result> Fetch(DbCommand cmd, bool readBinary = false)
    {
        cmd.CommandTimeout = 15;
        try
        {
            await using var reader = await cmd.ExecuteReaderAsync();
            if (reader.FieldCount != 1) throw new InvalidDataException(cmd.CommandText);
            var type = reader.GetDataTypeName(0);
            var count = 0;
            string? value = null;
            while (await reader.ReadAsync())
            {
                count++;
                if (count == 1 && !reader.IsDBNull(0))
                {
                    var scalar = reader.GetValue(0);
                    value = readBinary && scalar is byte[] bytes
                        ? Convert.ToHexString(bytes)
                        : Convert.ToString(scalar,CultureInfo.InvariantCulture);
                }
            }
            return new(count,value,null,type);
        }
        catch (DbException e) when (e is OracleException or Npgsql.PostgresException)
        {
            return new(0,null,e.Message.Split('\n')[0].TrimEnd(),null);
        }
    }

    // Only the original function can occupy the top-level projection.
    // Store returned values independently of all expected values and of
    // the compatibility queries. Comparison owns the verdict.
    internal static async Task NativeValues(DbConnection db)
    {
        using var plan = JsonDocument.Parse(File.ReadAllText("tools/native-inventory/oracle-values.json"));
        var rows = new List<string>();
        foreach (var entry in plan.RootElement.EnumerateArray())
        {
            var name = entry.GetProperty("name").GetString()!;
            var sql = entry.GetProperty("sql").GetString()!;
            if (!Regex.IsMatch(name, @"\A[a-z][a-z0-9_]+\z") ||
                !sql.StartsWith("SELECT " + name.ToUpperInvariant() + "(", StringComparison.Ordinal) ||
                !sql.Contains(") FROM replay_", StringComparison.Ordinal) ||
                sql.Contains(';') || sql.Contains("--") || sql.Contains("/*") ||
                Regex.IsMatch(sql, @"(?i)\b(?:INSERT|UPDATE|DELETE|MERGE|EXECUTE|UNION|NEXTVAL|INTO)\b"))
                throw new InvalidDataException("Invalid Oracle value query " + name);
            // An XMLIndex's object number is not the owning table's object
            // number. This specific call raised ORA-00600 [16608] on 23.26.3.
            // Fail before dispatch if the unsafe fixture is reintroduced.
            if (Regex.IsMatch(sql, @"(?i)\bSYS_XMLLOCATOR_GETSVAL\s*\(\s*index_id\s*,\s*column_id\s*,\s*doc_rid\s*,\s*locval\s*\)"))
                throw new InvalidDataException("Unsafe XMLIndex locator query (run 52223572754)");
            await using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            var observation = await Fetch(cmd);
            if (db.State != System.Data.ConnectionState.Open)
                throw new InvalidDataException("Session lost at " + name);
            rows.Add(JsonSerializer.Serialize(new {provider = "Oracle", version = db.ServerVersion,
                name, sql, mode = "fetch", observation}));
            Console.WriteLine($"NATIVE VALUE {name} {observation}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.values.jsonl", rows);
    }

    // Collect candidate signatures separately. Only a reviewed, pinned
    // projection in OracleExecution can promote a candidate to Executed.
    public static async Task Native(DbConnection db, string provider, string version, List<string> replay)
    {
        var cases = JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,Candidate[]>>>(
            File.ReadAllText("tools/native-inventory/followup-89.json"))![provider];
        var rows = new List<string>();
        var controls = replay.Select(row => JsonSerializer.Deserialize<Replay>(row)!).ToDictionary(row => row.name);
        foreach (var (name, candidates) in cases)
        foreach (var (sql, mode) in candidates)
        {
            if (!sql.StartsWith("SELECT ",StringComparison.Ordinal) ||
                !Regex.IsMatch(sql,@"(?<![\w$])"+Regex.Escape(name.ToUpperInvariant())+@"\(") ||
                sql.Contains(';') || sql.Contains("--") || sql.Contains("/*"))
                throw new InvalidDataException(name);
            Result observation;
            if (provider == "Oracle" && mode == "control")
            {
                // Use the fresh scalar rejection for internal operators. Do
                // not try to invoke their callbacks with an OVER/PIVOT clause.
                var control = controls[name];
                if (control.input != sql || control.problem == null || control.nativeProblem != control.problem)
                    throw new InvalidDataException("Missing paired control for "+name);
                observation = new(0,null,control.problem,null);
            }
            else if (provider == "Oracle" && mode == "describe")
            {
                var column = await OraclePairReplay.DescribeFollowup(db,sql);
                observation = new(0,null,column.Error,column.Type);
            }
            else
            {
                if (mode != "fetch") throw new InvalidDataException(name);
                await using var cmd = db.CreateCommand();
                cmd.CommandText = sql;
                observation = await Fetch(cmd);
            }
            if (db.State != System.Data.ConnectionState.Open) throw new InvalidDataException("Session lost at "+name);
            rows.Add(JsonSerializer.Serialize(new {provider,version,name,sql,mode,observation}));
            Console.WriteLine($"FOLLOWUP {name} {mode} {observation}");
        }
        File.WriteAllLines($"artifacts/native-live/{provider}.followup.jsonl",rows);
    }

    private static async Task<(string Sql, Result Observation)> ExecuteCompiled(DbConnection db,
        Version release, string id, string name, string input, Dictionary<string,string> settings,
        bool native = false, bool readBinary = false)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider,release,null,null,settings);
        var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input, provider, profile),provider,
            new SqlPlanValidationContext("oracle-followup"),new SqlExecutionPlanPolicy(),profile);
        var sql = compiled.Sql;
        if (!sql.StartsWith("SELECT ",StringComparison.Ordinal) || sql.Contains(';') ||
            sql.Contains(name+"(",StringComparison.OrdinalIgnoreCase) != native) throw new InvalidDataException(id);
        await using var cmd = (OracleCommand)db.CreateCommand();
        cmd.BindByName = true;
        cmd.CommandText = sql;
        foreach (var binding in compiled.Parameters)
        {
            var parameter = cmd.CreateParameter();
            parameter.ParameterName = binding.Name;
            parameter.Value = binding.Value ?? DBNull.Value;
            cmd.Parameters.Add(parameter);
        }
        var observation = await Fetch(cmd,readBinary);
        return (sql, observation);
    }

    // For contextual native operations, compile the entire statement so
    // that grouping, index predicates and literal operands are also exercised.
    public static async Task NativeQueries(DbConnection db, Version release)
    {
        using var cases = JsonDocument.Parse(File.ReadAllText("tools/native-inventory/oracle-execution.json"));
        var rows = new List<string>();
        foreach (var item in cases.RootElement.EnumerateObject())
        {
            if (!item.Value.TryGetProperty("verifyQuery",out var enable)) continue;
            var name = item.Name;
            var input = item.Value.GetProperty("sql").GetString()!;
            var settings = enable.EnumerateArray().ToDictionary(fn => "NATIVE_"+fn.GetString(), _ => "1");
            string sql;
            Result observation;
            try
            {
                (sql,observation) = await ExecuteCompiled(db,release,name,name,input,settings,native:true);
            }
            catch (Exception ex) when (ex is SqlCompilationException or SqlParseException)
            {
                sql = "";
                observation = new(0,null,ex.Message,null);
            }
            rows.Add(JsonSerializer.Serialize(new {name,input,sql,version=db.ServerVersion,observation}));
            Console.WriteLine($"NATIVE QUERY {name} {observation}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.queries.jsonl",rows);
    }

    // Public SQL expressions exercise the supported compiler path separately
    // from the originally rejected implementation names.
    public static async Task PublicQueries(DbConnection db, Version release)
    {
        var cases = JsonSerializer.Deserialize<Dictionary<string,PublicQuery>>(
            File.ReadAllText("tools/native-inventory/oracle-public.json"))!;
        var rows = new List<string>();
        foreach (var (name, (input,enable)) in cases)
        {
            var settings = enable.ToDictionary(fn => "NATIVE_"+fn, _ => "1");
            string sql;
            Result observation;
            try
            {
                (sql,observation) = await ExecuteCompiled(db,release,name,name,input,settings);
            }
            catch (Exception ex) when (ex is SqlCompilationException or SqlParseException)
            {
                // Retain all other observations. Comparison rejects every
                // missing command and reports the errors together.
                sql = "";
                observation = new(0,null,ex.Message,null);
            }
            rows.Add(JsonSerializer.Serialize(new {name,input,sql,version=db.ServerVersion,observation}));
            Console.WriteLine($"PUBLIC {name} {observation}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.public.jsonl",rows);
    }

    public static async Task ArrayFixture(DbConnection db)
    {
        await using var cmd = db.CreateCommand();
        cmd.CommandText = """
                CREATE VIEW replay_arrays AS SELECT
                  JSON('[3,1,2]') numbers, JSON('[2,4]') otherarr, JSON('[1,2]') pairval,
                  JSON('[1,3]') gapval, JSON('[1,2,1]') dups, JSON('[3,null,1]') withnull,
                  JSON('[[3,1],[2]]') nestedarr, JSON('[["b",2]]') keypairs, JSON('[]') emptyarr
                FROM dual
                """;
        await cmd.ExecuteNonQueryAsync();
    }

    // Check the same native SQL against a second patch release. Keep it
    // entirely separate from the opt-in SQL/JSON translations below.
    public static async Task NativeArrayRelease(DbConnection db)
    {
        if (!db.ServerVersion.StartsWith("23.26.4.",StringComparison.Ordinal))
            throw new InvalidDataException("Unexpected Oracle release " + db.ServerVersion);
        await using var setup = db.CreateCommand();
        setup.CommandText = """
            CREATE VIEW replay_objects AS SELECT JSON('1') oneval, JSON('2') twoval,
                JSON('{}') opts FROM dual
            """;
        await setup.ExecuteNonQueryAsync();
        await ArrayFixture(db);
        var group = JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,Candidate[]>>>(
            File.ReadAllText("tools/native-inventory/followup-89.json"))!["Oracle"];
        var rows = new List<string>();
        foreach (var (name,candidates) in group)
        {
            if (!name.StartsWith("array_",StringComparison.Ordinal)) continue;
            foreach (var (sql,mode) in candidates)
            {
                if (mode!="fetch" || !sql.StartsWith("SELECT "+name.ToUpperInvariant()+"(",StringComparison.Ordinal)
                    || sql.Contains(';') || sql.Contains("--") || sql.Contains("/*"))
                    throw new InvalidDataException(name);
                await using var cmd = db.CreateCommand();
                cmd.CommandText = sql;
                var observation = await Fetch(cmd);
                rows.Add(JsonSerializer.Serialize(new {name,version=db.ServerVersion,sql,observation}));
                Console.WriteLine($"NATIVE ARRAY {name} {db.ServerVersion} {observation}");
            }
        }
        File.WriteAllLines("artifacts/native-live/Oracle.native-arrays.jsonl",rows);
        await NativeForms(db, secondRelease:true);
    }

    public static async Task Arrays(DbConnection db, Version release)
    {
        var cases = JsonSerializer.Deserialize<Example[]>(File.ReadAllText("tools/native-inventory/oracle-array-compat.json"))!;
        var rows = new List<string>();
        foreach (var (id,name,input,expected) in cases)
        {
            var settings = new Dictionary<string,string> {
                ["NATIVE_"+name.ToUpperInvariant()]="1", ["ORACLE_JSON_ARRAY_COMPAT"]="1"
            };
            var (sql,observation) = await ExecuteCompiled(db,release,id,name,input,settings);
            rows.Add(JsonSerializer.Serialize(new {id,name,input,sql,version=db.ServerVersion,observation}));
            Console.WriteLine($"ARRAY-COMPAT {id} expected {expected} {observation}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.arrays.jsonl",rows);
    }
}
