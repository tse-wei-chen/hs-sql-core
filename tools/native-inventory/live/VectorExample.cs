using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;
using HsSqlCore.Compiler.Postgres.PgTrgm;
using HsSqlCore.Compiler.Postgres.Unaccent;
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
        await result.DisposeAsync();
        await VerifyTextExtensions(db, policy);
        Console.WriteLine($"vector {version} verified all five bindings: {compiled.Sql}");
    }

    private static async Task VerifyTextExtensions(NpgsqlConnection db, SqlExecutionPlanPolicy policy)
    {
        await using var lookup = new NpgsqlCommand("""
            SELECT e.extname, n.nspname, e.extversion, p.proname, pg_catalog.oidvectortypes(p.proargtypes)
            FROM pg_catalog.pg_extension e
            JOIN pg_catalog.pg_namespace n ON n.oid = e.extnamespace
            JOIN pg_catalog.pg_depend d ON d.refobjid = e.oid AND d.deptype = 'e'
              AND d.refclassid = 'pg_extension'::regclass AND d.classid = 'pg_proc'::regclass
            JOIN pg_catalog.pg_proc p ON p.oid = d.objid AND p.pronamespace = n.oid
            WHERE e.extname IN ('pg_trgm', 'fuzzystrmatch', 'unaccent')
            """, db);
        var installed = new Dictionary<string, (string Schema, string Version)>();
        var signatures = new HashSet<(string Extension, string Function, string Args)>();
        await using (var rows = await lookup.ExecuteReaderAsync())
        {
            while (await rows.ReadAsync())
            {
                var name = rows.GetString(0);
                installed[name] = (rows.GetString(1), rows.GetString(2));
                signatures.Add((name, rows.GetString(3), rows.GetString(4)));
            }
        }
        var trgm = installed["pg_trgm"];
        var fuzzy = installed["fuzzystrmatch"];
        var accents = installed["unaccent"];
        policy = policy.UsePgTrgm(trgm.Schema, trgm.Version)
            .UseFuzzystrmatch(fuzzy.Schema, fuzzy.Version)
            .UseUnaccent(accents.Schema, accents.Version);
        foreach (var binding in policy.ExtensionFunctions.Values)
        {
            if (binding.ExtensionName == "vector") continue;
            var args = binding.FunctionName switch
            {
                "metaphone" => "text, integer",
                "levenshtein_less_equal" => "text, text, integer",
                _ => string.Join(", ", Enumerable.Repeat("text", binding.Arity))
            };
            if (!signatures.Contains((binding.ExtensionName, binding.FunctionName, args)))
                throw new InvalidDataException($"Missing {binding.ExtensionName} overload {binding.FunctionName}({args})");
        }
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        var compiled = SqlCoreFacade.CompileQuery("""
            SELECT ext_similarity(ext_unaccent(original), normalized),
                   ext_word_similarity(normalized, normalized),
                   ext_strict_word_similarity(normalized, normalized), ext_show_trgm(normalized),
                   ext_levenshtein(original, normalized),
                   ext_levenshtein_less_equal(original, normalized, limit_value),
                   ext_soundex(surname), ext_difference(surname, surname),
                   ext_metaphone(surname, limit_value), ext_dmetaphone(surname),
                   ext_dmetaphone_alt(surname), ext_unaccent(original)
            FROM words
            """, pg, pg, new SqlPlanValidationContext("text-extensions"), policy);
        await using var command = new NpgsqlCommand(compiled.Sql, db);
        await using var result = await command.ExecuteReaderAsync();
        if (!await result.ReadAsync() || result.GetFloat(0) != 1 || result.GetFloat(1) != 1 ||
            result.GetFloat(2) != 1 || result.GetFieldValue<string[]>(3).Length != 5 ||
            result.GetInt32(4) != 1 || result.GetInt32(5) != 1 ||
            result.GetString(6) != "S530" || result.GetInt32(7) != 4 ||
            result.GetString(8).Length == 0 || result.GetString(9) != "SM0" ||
            result.GetString(10) != "XMT" || result.GetString(11) != "cafe")
            throw new InvalidDataException(compiled.Sql);
        Console.WriteLine($"pg_trgm {trgm.Version}, fuzzystrmatch {fuzzy.Version}, unaccent {accents.Version} verified: {compiled.Sql}");
    }
}
