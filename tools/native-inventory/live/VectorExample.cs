using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;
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
            SELECT n.nspname, e.extversion, p.proname, p.pronargs
            FROM pg_catalog.pg_extension e
            JOIN pg_catalog.pg_namespace n ON n.oid = e.extnamespace
            JOIN pg_catalog.pg_depend d ON d.refobjid = e.oid AND d.deptype = 'e'
              AND d.refclassid = 'pg_extension'::regclass AND d.classid = 'pg_proc'::regclass
            JOIN pg_catalog.pg_proc p ON p.oid = d.objid AND p.pronamespace = n.oid
            JOIN pg_catalog.pg_type t ON t.oid = p.proargtypes[0] AND t.typnamespace = n.oid
            WHERE e.extname = 'vector' AND t.typname = 'vector'
              AND (p.pronargs = 1 OR (p.pronargs = 2 AND p.proargtypes[1] = t.oid))
            """, db);
        var installed = new HashSet<(string, int)>();
        string schema, version;
        await using (var rows = await lookup.ExecuteReaderAsync())
        {
            if (!await rows.ReadAsync()) throw new InvalidDataException("Missing vector extension");
            schema = rows.GetString(0);
            version = rows.GetString(1);
            do installed.Add((rows.GetString(2), rows.GetInt16(3)));
            while (await rows.ReadAsync());
        }
        var policy = new SqlExecutionPlanPolicy().UsePgvector(schema, version);
        foreach (var binding in policy.ExtensionFunctions.Values)
            if (!installed.Contains((binding.FunctionName, binding.Arity)))
                throw new InvalidDataException($"Missing vector overload for {binding.FunctionName}");
        var compiled = SqlCoreFacade.CompileQuery("""
            SELECT ext_l2_distance(lhs, rhs), ext_cosine_distance(lhs, rhs),
                   ext_inner_product(lhs, rhs), ext_vector_dims(lhs), ext_vector_norm(lhs)
            FROM vectors
            """,
            pg, pg, new SqlPlanValidationContext("vector-example"), policy);
        await using var command = new NpgsqlCommand(compiled.Sql, db);
        await using var result = await command.ExecuteReaderAsync();
        if (!await result.ReadAsync() || result.GetDouble(0) != 5 ||
            !(Math.Abs(result.GetDouble(1) - (1 - 1 / Math.Sqrt(2))) < 1e-8) ||
            result.GetDouble(2) != 4 || result.GetInt32(3) != 2 || result.GetDouble(4) != 1)
            throw new InvalidDataException(compiled.Sql);
        Console.WriteLine($"vector {version} verified all five bindings: {compiled.Sql}");
    }
}
