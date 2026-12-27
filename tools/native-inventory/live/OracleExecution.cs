using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

// Only execute reviewed projections. No DESCRIBE fallback, exception-as-result
// or pass on an empty result set. The comparator checks the pinned scalar.
internal static class OracleExecution
{
    private sealed record Projection(string sql, string value);

    public static async Task Run(DbConnection db)
    {
        var projections = JsonSerializer.Deserialize<Dictionary<string, Projection>>(
            File.ReadAllText("tools/native-inventory/oracle-execution.json"))!;
        var observations = new List<string>();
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
            // check-oracle-image.py executes this one fixed query in SQL*Plus
            // inside the disposable container. SYSTEM raises ORA-03001 for it.
            if (name == "sys_et_image_to_blob") continue;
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
            observations.Add(JsonSerializer.Serialize(new { name, version=db.ServerVersion, sql, partId, count, value, error }));
            Console.WriteLine($"NATIVE {name} {count} {value} {error}");
        }
        File.WriteAllLines("artifacts/native-live/Oracle.execution.jsonl", observations);
    }
}
