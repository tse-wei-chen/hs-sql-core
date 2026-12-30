using Npgsql;

internal static class PostgresEventReplay
{
    // Execute both SELECTs unchanged inside their owning event. The DDL
    // and the result table disappear on rollback.
    internal static async Task<(List<string?> Direct,List<string?> Compiled)> Values(
        string name,string direct,string compiled)
    {
        if (!direct.Equals($"SELECT {name}()",StringComparison.OrdinalIgnoreCase) ||
            !compiled.Equals(direct,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(name);
        const string create="CREATE TABLE replay_event_target (v integer)";
        const string rewrite="ALTER TABLE replay_event_target ALTER COLUMN v TYPE bigint";
        var (evt,statement,field)=name switch
        {
            "pg_event_trigger_table_rewrite_oid" => ("table_rewrite",rewrite,"::text"),
            "pg_event_trigger_table_rewrite_reason" => ("table_rewrite",rewrite,"::text"),
            "pg_event_trigger_ddl_commands" => ("ddl_command_end",create,".object_identity"),
            "pg_event_trigger_dropped_objects" => ("sql_drop","DROP TABLE replay_event_target",".object_identity"),
            _ => throw new InvalidDataException(name)
        };
        await using var db=new NpgsqlConnection(Environment.GetEnvironmentVariable("INVENTORY_CONNECTION"));
        await db.OpenAsync();
        await using var tx=await db.BeginTransactionAsync();
        async Task Exec(string text)
        {
            await using var cmd=new NpgsqlCommand(text,db,tx);
            await cmd.ExecuteNonQueryAsync();
        }
        await Exec("CREATE TEMP TABLE replay_value (path integer, value text)");
        if (statement!=create) await Exec(create);
        var capture=field==".object_identity" ? $"payload := item.{name};" : "";
        var output=field==".object_identity" ? "payload.object_identity" : $"item.{name}::text";
        await Exec($"""
            CREATE FUNCTION replay_event_value() RETURNS event_trigger LANGUAGE plpgsql AS $body$
            DECLARE item record; payload record;
            BEGIN
                FOR item IN EXECUTE '{direct}' LOOP
                    {capture}
                    INSERT INTO replay_value VALUES (1,{output});
                END LOOP;
                FOR item IN EXECUTE '{compiled}' LOOP
                    {capture}
                    INSERT INTO replay_value VALUES (2,{output});
                END LOOP;
            END $body$;
            CREATE EVENT TRIGGER replay_values ON {evt} EXECUTE FUNCTION replay_event_value();
            """);
        await Exec(statement);
        var results=new[] {new List<string?>(),new List<string?>()};
        await using (var cmd=new NpgsqlCommand("SELECT path,value FROM replay_value ORDER BY path,value",db,tx))
        await using (var reader=await cmd.ExecuteReaderAsync())
            while (await reader.ReadAsync()) results[reader.GetInt32(0)-1].Add(reader.GetString(1));
        if (name=="pg_event_trigger_table_rewrite_oid")
        {
            await using var expected=new NpgsqlCommand("SELECT 'replay_event_target'::regclass::oid::text",db,tx);
            if (results[1].Single()!=(string?)await expected.ExecuteScalarAsync()) throw new InvalidDataException(name);
        }
        await tx.RollbackAsync();
        return (results[0],results[1]);
    }

    public static async Task<string> Run(string name, string compiled)
    {
        const string create = "CREATE TABLE replay_target (v integer)";
        const string rewrite = "ALTER TABLE replay_target ALTER COLUMN v TYPE bigint";
        var (eventName, statement, check) = name switch
        {
            "pg_event_trigger_ddl_commands" => ("ddl_command_end", create, "count(*) = 1"),
            "pg_event_trigger_dropped_objects" => ("sql_drop", "DROP TABLE replay_target", "count(*) >= 1"),
            "pg_event_trigger_table_rewrite_oid" => ("table_rewrite", rewrite, "v = 'replay_target'::regclass::oid"),
            "pg_event_trigger_table_rewrite_reason" => ("table_rewrite", rewrite, "(v & 4) = 4"),
            _ => throw new InvalidDataException(name)
        };
        if (!compiled.Equals($"SELECT {name}()", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(compiled);

        await using var db = new NpgsqlConnection(Environment.GetEnvironmentVariable("INVENTORY_CONNECTION"));
        await db.OpenAsync();
        await using var tx = await db.BeginTransactionAsync();
        async Task Execute(string sql)
        {
            await using var command = new NpgsqlCommand(sql, db, tx);
            await command.ExecuteNonQueryAsync();
        }
        await Execute("CREATE TEMP TABLE replay_observed (ok boolean NOT NULL)");
        if (statement != create) await Execute(create);
        await Execute($"""
            CREATE FUNCTION replay_capture() RETURNS event_trigger LANGUAGE plpgsql AS $body$
            BEGIN
                INSERT INTO replay_observed SELECT {check} FROM ({compiled}) AS result(v);
            END
            $body$;
            CREATE EVENT TRIGGER replay_capture ON {eventName} EXECUTE FUNCTION replay_capture();
            """);
        await Execute(statement);
        await using var result = new NpgsqlCommand("SELECT count(*) = 1 AND bool_and(ok) FROM replay_observed", db, tx);
        var matched = await result.ExecuteScalarAsync();
        await tx.RollbackAsync();
        return matched is true ? "True" : "False";
    }
}
