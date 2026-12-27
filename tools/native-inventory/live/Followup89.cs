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

internal static class Followup89
{
    private sealed record Candidate(string sql, string mode);
    private sealed record Example(string id, string name, string input, string expected);
    private sealed record Result(int count, string? value, string? error, string? type);

    private static async Task<Result> Fetch(DbCommand cmd)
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
                    value = Convert.ToString(reader.GetValue(0),CultureInfo.InvariantCulture);
            }
            return new(count,value,null,type);
        }
        catch (DbException e) when (e is OracleException or Npgsql.PostgresException)
        {
            return new(0,null,e.Message.Split('\n')[0].TrimEnd(),null);
        }
    }

    // Collect candidate signatures separately. Only a reviewed, pinned
    // projection in OracleExecution can promote a candidate to Executed.
    public static async Task Native(DbConnection db, string provider, string version)
    {
        var cases = JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,Candidate[]>>>(
            File.ReadAllText("tools/native-inventory/followup-89.json"))![provider];
        var rows = new List<string>();
        foreach (var (name, candidates) in cases)
        foreach (var (sql, mode) in candidates)
        {
            if (!sql.StartsWith("SELECT ",StringComparison.Ordinal) ||
                !Regex.IsMatch(sql,@"(?<![\w$])"+Regex.Escape(name.ToUpperInvariant())+@"\(") ||
                sql.Contains(';') || sql.Contains("--") || sql.Contains("/*"))
                throw new InvalidDataException(name);
            Result observation;
            if (provider == "Oracle" && mode == "describe")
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

    public static async Task Arrays(DbConnection db)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var cases = JsonSerializer.Deserialize<Example[]>(File.ReadAllText("tools/native-inventory/oracle-array-compat.json"))!;
        var rows = new List<string>();
        foreach (var (id,name,input,expected) in cases)
        {
            var settings = new Dictionary<string,string> {
                ["NATIVE_"+name.ToUpperInvariant()]="1", ["ORACLE_JSON_ARRAY_COMPAT"]="1"
            };
            var profile = new SqlProviderCapabilityProfile(provider,Version.Parse(db.ServerVersion),null,null,settings);
            var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input, provider),provider,
                new SqlPlanValidationContext("array-compat"),new SqlExecutionPlanPolicy(),profile);
            var sql = compiled.Sql;
            if (!sql.StartsWith("SELECT ",StringComparison.Ordinal) || sql.Contains(';') ||
                sql.Contains(name+"(",StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(id);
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
            var observation = await Fetch(cmd);
            rows.Add(JsonSerializer.Serialize(new {id,name,input,sql,version=db.ServerVersion,observation}));
            Console.WriteLine($"ARRAY-COMPAT {id} expected {expected} {observation}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.arrays.jsonl",rows);
    }
}
