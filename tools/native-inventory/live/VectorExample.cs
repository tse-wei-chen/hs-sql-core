using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using Npgsql;

internal static class VectorExample
{
    public static async Task Run(string? connectionString)
    {
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        await using var db = new NpgsqlConnection(connectionString);
        await db.OpenAsync();
        // The host discovers the extension and verifies ownership of the expected overload.
        await using var lookup = new NpgsqlCommand("""
            SELECT n.nspname, e.extversion
            FROM pg_catalog.pg_extension e
            JOIN pg_catalog.pg_namespace n ON n.oid = e.extnamespace
            JOIN pg_catalog.pg_depend d ON d.refobjid = e.oid AND d.deptype = 'e'
              AND d.refclassid = 'pg_extension'::regclass AND d.classid = 'pg_proc'::regclass
            JOIN pg_catalog.pg_proc p ON p.oid = d.objid AND p.pronamespace = n.oid
            JOIN pg_catalog.pg_type t ON t.oid = p.proargtypes[0] AND t.typnamespace = n.oid
            WHERE e.extname = 'vector' AND p.proname = 'l2_distance' AND p.pronargs = 2
              AND t.typname = 'vector' AND p.proargtypes[1] = t.oid
            """, db);
        SqlExtensionFunction binding;
        await using (var rows = await lookup.ExecuteReaderAsync())
        {
            if (!await rows.ReadAsync()) throw new InvalidDataException("Missing vector distance function");
            binding = new(pg, "vector", rows.GetString(1), "ext_distance", rows.GetString(0), "l2_distance", 2);
        }
        var policy = new SqlExecutionPlanPolicy().WithExtensionFunctions([binding]);
        var compiled = SqlCoreFacade.CompileQuery("SELECT ext_distance(lhs, rhs) FROM vectors",
            pg, pg, new SqlPlanValidationContext("vector-example"), policy);
        await using var command = new NpgsqlCommand(compiled.Sql, db);
        if (await command.ExecuteScalarAsync() is not double distance || distance != 5)
            throw new InvalidDataException(compiled.Sql);
        Console.WriteLine($"{binding.ExtensionName} {binding.Version} {compiled.Sql} => {distance}");
    }
}
