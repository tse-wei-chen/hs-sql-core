using System.Data.Common;
using System.Text.Json;
using Oracle.ManagedDataAccess.Client;

// The named Oracle operations consume data that only an index can produce.
// All statements target fixtures in the disposable inventory database.
internal static class OracleIndexReplay
{
    internal static async Task Run(DbConnection db)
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
        async Task<int> Entries()
        {
            await Execute("ANALYZE INDEX replay_direct_mvi COMPUTE STATISTICS");
            await using var query = db.CreateCommand();
            query.CommandText = """
                SELECT num_rows FROM user_indexes
                WHERE index_name='REPLAY_DIRECT_MVI' AND table_name='REPLAY_DIRECT_JSON'
                  AND status='VALID'
                """;
            var value = await query.ExecuteScalarAsync();
            if (value is null or DBNull) throw new InvalidDataException("Missing multivalue index statistics");
            return Convert.ToInt32(value);
        }

        await Execute("CREATE TABLE replay_direct_json (id NUMBER, parts JSON) TABLESPACE users");
        await Execute("""INSERT INTO replay_direct_json VALUES (1, JSON('{"a":[11,12]}'))""");
        const string ddl = """
            CREATE MULTIVALUE INDEX replay_direct_mvi ON replay_direct_json (
              JSON_MKMVI(JSON_TABLE(parts, '$' COLUMNS (
                NESTED PATH '$.a[*]' COLUMNS (
                  k0 ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
                )
              )))
            )
            """;
        var counts = new List<int>();
        string? error = null;
        try
        {
            await Execute(ddl);
            counts.Add(await Entries());
            await Execute("""INSERT INTO replay_direct_json VALUES (2, JSON('{"a":[21,22,23]}'))""");
            counts.Add(await Entries());
            await Execute("""UPDATE replay_direct_json SET parts=JSON('{"a":[24]}') WHERE id=2""");
            counts.Add(await Entries());
        }
        catch (OracleException ex) { error = ex.Message.Split('\n')[0]; }
        var result = new { name="json_mkmvi", version=db.ServerVersion, sql=ddl, counts, error };
        File.WriteAllText("artifacts/native-live/Oracle.mvi.json", JsonSerializer.Serialize(result));
        Console.WriteLine($"JSON_MKMVI entry counts {string.Join(",",counts)} {error}");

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
    }
}
