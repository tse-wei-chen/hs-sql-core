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

// The historical negative controls stay in NativeReplay. This pass tests the
// reviewed replacement inputs and keeps alternatives distinct from native calls.
internal static class RecoveryReplay
{
    internal sealed record Plan(string Kind, string? Sql = null, string? Expected = null,
        string? Wrapper = null, bool Guard = false, string? Reason = null);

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
        string version, Dictionary<string, Plan> plans)
    {
        var results = new List<string>();
        async Task Test(string name, Plan plan, string? unavailable = null)
        {
            string? sql = null, executed = null, actual = null, error = unavailable;
            OraclePairReplay.Comparison? pair = null;
            OraclePairReplay.Observation? description = null;
            int rows = 0;
            if (error == null && plan.Sql is string input)
            {
                if (!input.StartsWith("SELECT ", StringComparison.Ordinal) || input.Contains(';'))
                    throw new InvalidDataException(name);
                await using var command = db.CreateCommand();
                command.CommandTimeout = 15;
                if (plan.Kind is "Compiled" or "CompiledAlternative" or "Dst" or "Compare" or "Describe")
                {
                    var settings = new Dictionary<string,string>();
                    if (plan.Kind != "CompiledAlternative") settings["NATIVE_"+name.ToUpperInvariant()] = "1";
                    if (plan.Kind == "Dst") settings["ORACLE_DST_PREPARE"] = "1";
                    var profile = new SqlProviderCapabilityProfile(provider, release, null, null, settings);
                    var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,provider),provider,
                        new SqlPlanValidationContext("native-recovery"),new SqlExecutionPlanPolicy(),profile);
                    sql = compiled.Sql;
                    if (plan.Kind != "CompiledAlternative" && !sql.Contains(name+"(", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Lost native call " + name);
                    foreach (var binding in compiled.Parameters)
                    {
                        var parameter = command.CreateParameter();
                        parameter.ParameterName = binding.Name;
                        parameter.Value = binding.Value ?? DBNull.Value;
                        command.Parameters.Add(parameter);
                    }
                }
                executed = Wrap(name, sql ?? input, plan.Wrapper);
                if (plan.Kind is "Compare" or "Describe")
                {
                    if (provider != SqlAgentToolType.Oracle || command.Parameters.Count != 0 || sql != executed)
                        throw new InvalidDataException(input);
                    pair = await OraclePairReplay.Run(db, name, plan.Kind, input, executed);
                    if (pair.Direct != pair.Compiled) throw new InvalidDataException("Unequal typed projections " + name);
                    rows = pair.Compiled.Rows;
                    error = pair.Compiled.Error;
                }
                else if (plan.Kind == "LiteralDescribe")
                {
                    description = await OraclePairReplay.DescribePath(db, name, executed);
                    error = description.Error;
                }
                else
                {
                    if (plan.Expected == null) throw new InvalidDataException("Missing expected value " + name);
                    command.CommandText = executed;
                    try
                    {
                        await using var reader = await command.ExecuteReaderAsync();
                        if (reader.FieldCount != 1) throw new InvalidDataException(name);
                        while (await reader.ReadAsync())
                        {
                            rows++;
                            actual = reader.IsDBNull(0) ? null : Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
                        }
                    }
                    catch (DbException e) { error = e.Message.Split('\n')[0].TrimEnd(); }
                }
            }
            if (db.State != System.Data.ConnectionState.Open) throw new InvalidOperationException(name);
            Console.WriteLine($"RECOVERY {provider} {name} {plan.Kind} {rows} {actual} {error}");
            results.Add(JsonSerializer.Serialize(new {provider=provider.ToString(),version,name,plan,sql,executed,
                actual,error,rows,pair,description}));
        }
        foreach (var (name,plan) in plans.Where(p => p.Value.Kind != "Dst")) await Test(name,plan);
        if (provider == SqlAgentToolType.Oracle)
        {
            // Only opt in on the disposable workflow database. No upgrade is run.
            string? problem = null;
            bool opened = false;
            await using var command = db.CreateCommand();
            command.CommandTimeout = 30;
            try
            {
                if (Environment.GetEnvironmentVariable("INVENTORY_DISPOSABLE_DST") != "1")
                    problem = "No disposable DST prepare window";
                else
                {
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
                          DBMS_DST.BEGIN_PREPARE(CASE WHEN latest_ver > current_ver THEN latest_ver ELSE current_ver - 1 END);
                        END;
                        """;
                    try { await command.ExecuteNonQueryAsync(); opened = true; }
                    catch (OracleException ex) { problem = ex.Message.Split('\n')[0].TrimEnd(); }
                }
                foreach (var (name,plan) in plans.Where(p => p.Value.Kind == "Dst"))
                    await Test(name,plan,problem);
            }
            finally
            {
                if (opened)
                {
                    command.CommandText = "BEGIN DBMS_DST.END_PREPARE; END;";
                    await command.ExecuteNonQueryAsync();
                }
            }
        }
        File.WriteAllLines($"artifacts/native-live/{provider}.recovery.jsonl", results);
    }
}
