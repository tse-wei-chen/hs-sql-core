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

// Only execute reviewed projections. No DESCRIBE fallback, exception-as-result
// or pass on an empty result set. The comparator checks the pinned scalar.
internal static class OracleExecution
{
    private sealed record Projection(string sql, string value, string? call = null);

    // For calls supported by Core, retain the independent direct statement
    // and execute the rendered expression in its original scalar assertion.
    private static async Task<object> VerifyCompiled(DbConnection db, string name, Projection projection, string call)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var settings = new Dictionary<string,string> { ["NATIVE_"+name.ToUpperInvariant()] = "1" };
        var profile = new SqlProviderCapabilityProfile(provider,Version.Parse(
            string.Join(".",db.ServerVersion.Split('.').Take(2))),null,null,settings);
        var relation = Regex.Match(projection.sql, @" FROM (replay_[a-z_]+)$");
        if (!relation.Success || !call.StartsWith(name.ToUpperInvariant()+"(", StringComparison.Ordinal))
            throw new InvalidDataException(name);
        var source = relation.Groups[1].Value;
        var input = $"SELECT {call} FROM {source}";
        var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input, provider), provider,
            new SqlPlanValidationContext("native-projection"),new SqlExecutionPlanPolicy(),profile);
        var sql = compiled.Sql;
        int end = sql.IndexOf(" FROM ", StringComparison.Ordinal);
        if (!sql.StartsWith("SELECT ",StringComparison.Ordinal) || end<=7 || compiled.Parameters.Length!=0 ||
            !projection.sql.Contains(call,StringComparison.Ordinal))
            throw new InvalidDataException(name);
        var fragment = sql[7..end];
        if (!fragment.Replace("\"", "").Replace(", ", ",").Equals(call,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Changed expression " + sql);
        await using var command = db.CreateCommand();
        command.CommandTimeout = 20;
        command.CommandText = projection.sql.Replace(call,fragment);
        await using var reader = await command.ExecuteReaderAsync();
        if (reader.FieldCount != 1 || !await reader.ReadAsync()) throw new InvalidDataException(name);
        var result = Convert.ToString(reader.GetValue(0),CultureInfo.InvariantCulture);
        if (await reader.ReadAsync() || result != projection.value)
            throw new InvalidDataException($"Unexpected compiled result for {name}: {result}");
        return new {input, sql, executed = command.CommandText, result};
    }

    public static async Task Run(DbConnection db)
    {
        var projections = JsonSerializer.Deserialize<Dictionary<string, Projection>>(
            File.ReadAllText("tools/native-inventory/oracle-execution.json"))!;
        var observations = new List<string>();
        // A freshly populated partition has no optimizer statistics. The
        // resulting join plan can consume the key vector before it is built
        // (ORA-62034). Gather only this one-row fixture, including P1.
        await using (var stats = db.CreateCommand())
        {
            stats.CommandTimeout = 60;
            stats.CommandText = """
                BEGIN
                  DBMS_STATS.GATHER_TABLE_STATS(USER, 'REPLAY_PARTITION',
                    estimate_percent=>100, granularity=>'ALL', no_invalidate=>FALSE);
                END;
                """;
            await stats.ExecuteNonQueryAsync();
        }
        // DATAOBJ_TO_* requires a bound identifier or a literal. Object IDs
        // vary with the PDB, so read the actual fixture partition just once.
        await using var lookup = db.CreateCommand();
        lookup.CommandText = """
            SELECT data_object_id FROM user_objects
            WHERE object_name='REPLAY_PARTITION' AND object_type='TABLE PARTITION'
              AND subobject_name='P1'
            """;
        var partitionId = Convert.ToInt64(await lookup.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
        if (partitionId <= 0) throw new InvalidDataException("Missing REPLAY_PARTITION.P1");
        foreach (var (name, projection) in projections)
        {
            if (!NativeReplay.InScope("Oracle",name)) continue;
            var sql = projection.sql;
            // Allow only this exact statement-local function before SELECT.
            const string local = "WITH FUNCTION replay_double(i NUMBER) RETURN NUMBER IS BEGIN RETURN i*2; END;\n";
            var select = sql.StartsWith(local, StringComparison.Ordinal) ? sql[local.Length..] : sql;
            if (!select.StartsWith("SELECT ", StringComparison.Ordinal) || select.Contains(';') ||
                !Regex.IsMatch(select, @"(?<![\w$])" + Regex.Escape(name.ToUpperInvariant()) + @"\("))
                throw new InvalidDataException(name);

            await using var cmd = db.CreateCommand();
            cmd.CommandTimeout = 20;
            cmd.CommandText = sql;
            long? partId = null;
            if (name is "dataobj_to_partition" or "dataobj_to_mat_partition")
            {
                var parameter = cmd.CreateParameter();
                parameter.ParameterName = "part_id";
                parameter.DbType = System.Data.DbType.Decimal;
                parameter.Value = (decimal)partitionId;
                cmd.Parameters.Add(parameter);
                partId = partitionId;
            }
            string? value = null, error = null;
            int count = 0;
            try
            {
                await using var reader = await cmd.ExecuteReaderAsync();
                if (reader.FieldCount != 1) throw new InvalidDataException(name);
                while (await reader.ReadAsync())
                {
                    count++;
                    value = reader.IsDBNull(0) ? null : Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
                }
            }
            catch (DbException e) { error = e.Message.Split('\n')[0]; }
            // Keep the remaining cases observable after a SQL rejection. The
            // comparator fails the run for any error or missing compiler proof.
            object? compiled = null;
            if (projection.call != null && error == null)
            {
                try { compiled = await VerifyCompiled(db, name, projection, projection.call); }
                catch (DbException e) { error = "Compiled query: " + e.Message.Split('\n')[0]; }
            }
            if (error!=null || count!=1 || value!=projection.value)
                throw new InvalidDataException("Unexpected Oracle result "+name+" "+error);
            observations.Add(JsonSerializer.Serialize(new { name, version=db.ServerVersion, sql, partId, count, value, error, compiled }));
            Console.WriteLine($"NATIVE {name} {count} {value} {error}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.execution.jsonl", observations);
    }
}
