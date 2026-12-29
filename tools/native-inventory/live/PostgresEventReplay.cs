using Npgsql;

internal static class PostgresEventReplay
{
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
