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

        // Count the real keys materialized by JSON_MKMVI, including a row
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
              JSON_MKMVI(JSON_TABLE(parts, '$' COLUMNS (
                NESTED PATH '$.a[*]' COLUMNS (
                  k0 ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
                )
              )))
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
            new Dictionary<string,string> { ["NATIVE_JSON_MKMVI"]="1" });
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
            CREATE MULTIVALUE INDEX "REPLAY_COMPILED_MVI" ON "REPLAY_COMPILED_JSON" (JSON_MKMVI(JSON_TABLE("PARTS", '$' COLUMNS (NESTED PATH '$.a[*]' COLUMNS ("K0" ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH)))))
            """;
        if (sql != expected) throw new InvalidDataException("Changed SQL for compiled JSON_MKMVI");
        var counts = await Exercise(ddl, false);
        var compiled = new {input, sql, counts = await Exercise(sql, true)};
        var result = new { name="json_mkmvi", version=db.ServerVersion, sql=ddl, counts, error=(string?)null, compiled };
        File.WriteAllText("artifacts/native-live/Oracle.mvi.json", JsonSerializer.Serialize(result));
        Console.WriteLine($"JSON_MKMVI direct {string.Join(",",counts)} compiled {string.Join(",",compiled.counts)}");

        // SYS_XMLI_LOC_ISTEXT requires the matched LOCATOR and PATHID, never
        // a fabricated RAW. Both the root and its child have the string
        // value "needle". Keep both paths for the text/non-text assertion.
        await Execute("CREATE TABLE replay_xml_docs OF XMLTYPE TABLESPACE users XMLTYPE STORE AS BINARY XML");
        await Execute("INSERT INTO replay_xml_docs VALUES (XMLTYPE('<r><a>needle</a></r>'))");
        await Execute("""
            CREATE INDEX replay_xml_idx ON replay_xml_docs(OBJECT_VALUE)
            INDEXTYPE IS XDB.XMLINDEX PARAMETERS ('PATH TABLE replay_path')
            """);
        await Execute("""
            CREATE VIEW replay_locators AS
            SELECT p.locator locval, p.pathid pathval FROM replay_path p WHERE p.value='needle'
            """);
        // Use the system-assigned object and column numbers belonging to
        // the single XMLType row above. Never synthesize a locator or ROWID.
        await Execute("""
            CREATE VIEW replay_xml_keys AS
            SELECT t.object_id table_id, c.internal_column_id column_id, i.object_id index_id,
                   d.rowid doc_rid, p.pathval, p.locval, d.object_value doc
            FROM replay_locators p CROSS JOIN replay_xml_docs d
            JOIN user_objects t ON t.object_type='TABLE' AND t.object_name='REPLAY_XML_DOCS'
            JOIN user_tab_cols c ON c.table_name=t.object_name AND c.column_name='SYS_NC_ROWINFO$'
            JOIN user_objects i ON i.object_type='INDEX' AND i.object_name='REPLAY_XML_IDX'
            WHERE SYS_PATHID_LASTNAME(p.pathval)='a'
            """);
    }
}
