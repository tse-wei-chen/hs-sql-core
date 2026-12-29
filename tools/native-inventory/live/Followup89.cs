using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using Oracle.ManagedDataAccess.Client;

internal static partial class Followup89
{
    private sealed record Example(string id, string name, string input, string expected);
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
            if (observation.count!=1 || observation.error!=null || observation.value!=expected)
                throw new InvalidDataException("Array compatibility regression "+id);
            rows.Add(JsonSerializer.Serialize(new {id,name,input,sql,version=db.ServerVersion,observation}));
            Console.WriteLine($"ARRAY-COMPAT {id} expected {expected} {observation}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.arrays.jsonl",rows);
    }
}
