using System.Data.Common;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Ddl;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;

// The named Oracle operations consume data that only an index can produce.
// All statements target fixtures in the disposable inventory database.
internal static class OracleIndexReplay
{
    internal static async Task Run(DbConnection db, Version release)
    {
        async Task Execute(string sql)
        {
            await using var command = db.CreateCommand();
            command.CommandTimeout = 60;
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        // Count the real keys materialized by the multivalue index, including a row
        // inserted after index creation and an update shrinking its array.
        async Task<int> Entries(bool rendered)
        {
            await Execute(rendered ? "ANALYZE INDEX replay_compiled_mvi COMPUTE STATISTICS"
                                   : "ANALYZE INDEX replay_direct_mvi COMPUTE STATISTICS");
            await using var query = db.CreateCommand();
            query.CommandText = """
                SELECT num_rows FROM user_indexes
                WHERE index_name=:idx AND table_name=:tbl AND status='VALID'
                """;
            foreach (var (key, val) in new[] {
                ("idx", rendered ? "REPLAY_COMPILED_MVI" : "REPLAY_DIRECT_MVI"),
                ("tbl", rendered ? "REPLAY_COMPILED_JSON" : "REPLAY_DIRECT_JSON") })
            {
                var param = query.CreateParameter();
                param.ParameterName = key;
                param.Value = val;
                query.Parameters.Add(param);
            }
            var value = await query.ExecuteScalarAsync();
            if (value is null or DBNull) throw new InvalidDataException("Missing multivalue index statistics");
            return Convert.ToInt32(value);
        }

        const string ddl = """
            CREATE MULTIVALUE INDEX replay_direct_mvi ON replay_direct_json (
              JSON_TABLE(parts, '$.a[*]' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
                COLUMNS (k0 NUMBER PATH '$'))
            )
            """;
        async Task<int[]> Exercise(string statement, bool rendered)
        {
            // Keep the two sets of keys independent. The only object names
            // interpolated here are constants belonging to this fixture.
            string table = rendered ? "replay_compiled_json" : "replay_direct_json";
            await Execute($"CREATE TABLE {table} (id NUMBER, parts JSON) TABLESPACE users");
            await Execute($$"""INSERT INTO {{table}} VALUES (1, JSON('{"a":[11,12]}'))""");
            await Execute(statement);
            int built = await Entries(rendered);
            await Execute($$"""INSERT INTO {{table}} VALUES (2, JSON('{"a":[21,22,23]}'))""");
            int inserted = await Entries(rendered);
            await Execute($$"""UPDATE {{table}} SET parts=JSON('{"a":[24]}') WHERE id=2""");
            return [built, inserted, await Entries(rendered)];
        }

        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(oracle, release, null, null,
            new Dictionary<string,string> { ["ORACLE_MULTIVALUE_INDEX"]="1" });
        var input = ddl.Replace("replay_direct_", "replay_compiled_");
        var plan = SqlCoreFacade.CompileDdl(input,new DdlCompilationOptions(oracle,oracle,profile,profile));
        if (plan.Command.Parameters.Count != 0 || plan.Changes.Count != 1 ||
            plan.Changes[0].IndexName != "REPLAY_COMPILED_MVI" ||
            plan.Changes[0].ObjectIdentity?.Parts.Single() != "REPLAY_COMPILED_JSON" ||
            plan.Changes[0].Columns.Single() != "PARTS" ||
            !plan.RequiresLiveValidation || plan.AuthorizesExecution)
            throw new InvalidDataException("Unexpected multivalue index plan");
        var sql = plan.Command.Sql;
        const string expected = """
            CREATE MULTIVALUE INDEX "REPLAY_COMPILED_MVI" ON "REPLAY_COMPILED_JSON" (JSON_TABLE("PARTS", '$.a[*]' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH COLUMNS ("K0" NUMBER PATH '$')))
            """;
        if (sql != expected) throw new InvalidDataException("Changed SQL for compiled multivalue index");
        var counts = await Exercise(ddl, false);
        var compiled = new {input, sql, counts = await Exercise(sql, true)};
        if (!counts.SequenceEqual(new[] { 2, 5, 3 }) || !compiled.counts.SequenceEqual(counts))
            throw new InvalidDataException("Unexpected multivalue index entry counts");
        var result = new { name="multivalue_index", version=db.ServerVersion, sql=ddl, counts, error=(string?)null, compiled };
        File.WriteAllText("artifacts/native-live/Oracle.mvi.json", JsonSerializer.Serialize(result));
        Console.WriteLine( $"Multivalue index direct {string.Join(",",counts)} compiled {string.Join(",",compiled.counts)}");
    }
}
