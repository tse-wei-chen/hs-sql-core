using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using Oracle.ManagedDataAccess.Client;

// Only documented, compiled statements in the required server context.
internal static class RecoveryReplay
{
    internal sealed record Plan(string Kind, string? Sql = null, string? Expected = null,
        string? Wrapper = null, bool Guard = false, string? Reason = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? VerifiedArity = null);

    public static Dictionary<string, Plan> Cases(string provider) =>
        JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, Plan>>>(
            File.ReadAllText("tools/native-inventory/recovery.json"))![provider];

    private static string Wrap(string name, string sql, string? wrapper)
    {
        if (wrapper == null) return sql;
        if (wrapper.Contains("{sql}")) return wrapper.Replace("{sql}", sql);
        int start = sql.IndexOf(name + "(", StringComparison.OrdinalIgnoreCase);
        if (start < 0 || !wrapper.Contains("{call}")) throw new InvalidDataException(sql);
        // These fixtures have simple identifier or grammar-token operands only.
        int end = sql.IndexOf(')', start);
        if (end <= start || sql[(start + name.Length + 1)..end].Contains('('))
            throw new InvalidDataException(sql);
        return wrapper.Replace("{call}", sql[start..(end+1)]);
    }

    public static async Task Run(DbConnection db, SqlAgentToolType provider, Version release,
        Dictionary<string, Plan> plans)
    {
        var results = new List<string>();
        async Task Test(DbConnection target, string name, Plan plan)
        {
            if (plan.Kind is not ("Compiled" or "Dst") || !NativeReplay.InScope(provider.ToString(),name) ||
                plan.Sql is not string input || plan.Expected == null ||
                !input.StartsWith("SELECT ", StringComparison.Ordinal) || input.Contains(';'))
                throw new InvalidDataException(name);
            await using var command = target.CreateCommand();
            command.CommandTimeout = 15;
            var settings = new Dictionary<string,string> { ["NATIVE_"+name.ToUpperInvariant()] = "1" };
            if (plan.Kind == "Dst") settings["ORACLE_DST_PREPARE"] = "1";
            var profile = new SqlProviderCapabilityProfile(provider, release, null, null, settings);
            var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,provider),provider,
                new SqlPlanValidationContext("native-recovery"),new SqlExecutionPlanPolicy(),profile);
            var sql = compiled.Sql;
            if (!sql.Contains(name+"(", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Lost native call " + name);
            foreach (var binding in compiled.Parameters)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = binding.Name;
                parameter.Value = binding.Value ?? DBNull.Value;
                command.Parameters.Add(parameter);
            }
            var executed = Wrap(name, sql, plan.Wrapper);
            command.CommandText = executed;
            await using var reader = await command.ExecuteReaderAsync();
            if (reader.FieldCount != 1 || !await reader.ReadAsync() || reader.IsDBNull(0))
                throw new InvalidDataException(name);
            var actual = Convert.ToString(reader.GetValue(0),CultureInfo.InvariantCulture);
            if (await reader.ReadAsync() || actual != plan.Expected)
                throw new InvalidDataException($"Unexpected {name} result {actual}");
            Console.WriteLine($"RECOVERY {provider} {name} {plan.Kind} {actual}");
            results.Add(JsonSerializer.Serialize(new {provider=provider.ToString(),version=target.ServerVersion,name,plan,sql,executed,
                actual,rows=1}));
        }
        foreach (var (name,plan) in plans.Where(p => p.Value.Kind != "Dst")) await Test(db,name,plan);
        if (provider == SqlAgentToolType.Oracle)
        {
            // The catalog image already uses its newest zone file. Use a second
            // disposable PDB on the same release line with an older primary file.
            if (Environment.GetEnvironmentVariable("INVENTORY_DISPOSABLE_DST") != "1")
                throw new InvalidOperationException("Expected disposable DST database");
            await using var dst = new OracleConnection(Environment.GetEnvironmentVariable("INVENTORY_DST_CONNECTION"));
            await dst.OpenAsync();
            if (!dst.ServerVersion.StartsWith("23.26.", StringComparison.Ordinal))
                throw new InvalidDataException(dst.ServerVersion);
            await using var command = dst.CreateCommand();
            command.CommandTimeout = 30;
            command.CommandText = """
                DECLARE
                  current_ver PLS_INTEGER;
                  latest_ver PLS_INTEGER;
                BEGIN
                  IF SYS_CONTEXT('USERENV','CON_NAME') <> 'FREEPDB1' THEN
                    RAISE_APPLICATION_ERROR(-20003,'Expected disposable FREEPDB1');
                  END IF;
                  SELECT version INTO current_ver FROM v$timezone_file;
                  latest_ver := DBMS_DST.GET_LATEST_TIMEZONE_VERSION;
                  IF latest_ver <= current_ver THEN
                    RAISE_APPLICATION_ERROR(-20004,'A newer time zone file is required');
                  END IF;
                  DBMS_DST.BEGIN_PREPARE(latest_ver);
                END;
                """;
            await command.ExecuteNonQueryAsync();
            try
            {
                command.CommandText = """
                    CREATE VIEW replay_typed AS SELECT
                      TO_TIMESTAMP_TZ('2024-01-03 12:34:56 UTC','YYYY-MM-DD HH24:MI:SS TZR') stampval FROM dual
                    """;
                await command.ExecuteNonQueryAsync();
                await ValueReplay.Run(dst,provider,dst.ServerVersion,release,dst:true);
                foreach (var (name,plan) in plans.Where(p => p.Value.Kind == "Dst"))
                    await Test(dst,name,plan);
            }
            finally
            {
                command.CommandText = "BEGIN DBMS_DST.END_PREPARE; END;";
                await command.ExecuteNonQueryAsync();
            }
        }
        File.WriteAllLines($"artifacts/native-live/{provider}.recovery.jsonl", results);
    }
}
