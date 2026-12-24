using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;
using HsSqlCore.Compiler.Postgres.PgTrgm;
using HsSqlCore.Compiler.Postgres.Unaccent;
using HsSqlCore.Compiler.Postgres.Cube;
using HsSqlCore.Compiler.Postgres.Earthdistance;
using HsSqlCore.Compiler.Postgres.Ltree;
using HsSqlCore.Compiler.Postgres.Hstore;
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
        await VerifyExtensions(db, policy);
        Console.WriteLine($"vector {version} verified all five bindings: {compiled.Sql}");
    }

    private static async Task VerifyExtensions(NpgsqlConnection db, SqlExecutionPlanPolicy policy)
    {
        // earthdistance resolves its cube dependencies through the trusted extension schema.
        await using var path = new NpgsqlCommand("SET search_path = pg_catalog, addons, public", db);
        await path.ExecuteNonQueryAsync();
        await using var lookup = new NpgsqlCommand("""
            SELECT e.extname, n.nspname, e.extversion, p.proname, pg_catalog.oidvectortypes(p.proargtypes)
            FROM pg_catalog.pg_extension e
            JOIN pg_catalog.pg_namespace n ON n.oid = e.extnamespace
            JOIN pg_catalog.pg_depend d ON d.refobjid = e.oid AND d.deptype = 'e'
              AND d.refclassid = 'pg_extension'::regclass AND d.classid = 'pg_proc'::regclass
            JOIN pg_catalog.pg_proc p ON p.oid = d.objid AND p.pronamespace = n.oid
            WHERE e.extname IN ('pg_trgm', 'fuzzystrmatch', 'unaccent', 'cube', 'earthdistance', 'ltree', 'hstore')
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
            .UseUnaccent(accents.Schema, accents.Version)
            .UseCube(installed["cube"].Schema, installed["cube"].Version)
            .UseEarthdistance(installed["earthdistance"].Schema, installed["earthdistance"].Version)
            .UseLtree(installed["ltree"].Schema, installed["ltree"].Version)
            .UseHstore(installed["hstore"].Schema, installed["hstore"].Version);
        foreach (var binding in policy.ExtensionFunctions.Values)
        {
            if (binding.ExtensionName == "vector") continue;
            var args = binding.FunctionName switch
            {
                "cube_dim" or "cube_is_point" => "cube",
                "cube_distance" or "cube_union" or "cube_inter" => "cube, cube",
                "cube_ll_coord" or "cube_ur_coord" => "cube, integer",
                "earth" => "",
                "ll_to_earth" => "double precision, double precision",
                "earth_distance" => "earth, earth",
                "latitude" or "longitude" => "earth",
                "sec_to_gc" or "gc_to_sec" => "double precision",
                "nlevel" or "ltree2text" => "ltree",
                "subpath" => "ltree, integer, integer",
                "akeys" or "avals" or "hstore_to_jsonb" => "hstore",
                "exist" or "defined" => "hstore, text",
                "metaphone" => "text, integer",
                "levenshtein_less_equal" => "text, text, integer",
                _ => string.Join(", ", Enumerable.Repeat("text", binding.Arity))
            };
            if (!signatures.Contains((binding.ExtensionName, binding.FunctionName, args)))
                throw new InvalidDataException($"Missing {binding.ExtensionName} overload {binding.FunctionName}({args})");
        }
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        await VerifySearchPath(db);
        await VerifyShapes(db, policy);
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

    private static async Task VerifySearchPath(NpgsqlConnection db)
    {
        await using var path = new NpgsqlCommand("SET search_path = pg_catalog, addons, spelling, public", db);
        await path.ExecuteNonQueryAsync();
        var policy = new SqlExecutionPlanPolicy().UsePgvector().UsePgTrgm().UseFuzzystrmatch()
            .UseUnaccent().UseCube().UseEarthdistance().UseLtree().UseHstore();
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        var compiled = SqlCoreFacade.CompileQuery("""
            SELECT ext_vector_dims(lhs), ext_similarity(ext_unaccent(original), normalized),
                   ext_levenshtein(original, normalized), ext_cube_dim(ext_ll_to_earth(lat, lon)),
                   ext_nlevel(branch), ext_exist(attrs, label)
            FROM vectors CROSS JOIN words CROSS JOIN shapes
            """, pg, pg, new SqlPlanValidationContext("search-path"), policy);
        await using var command = new NpgsqlCommand(compiled.Sql, db);
        await using var r = await command.ExecuteReaderAsync();
        if (!await r.ReadAsync() || r.GetInt32(0) != 2 || r.GetFloat(1) != 1 || r.GetInt32(2) != 1 ||
            r.GetInt32(3) != 3 || r.GetInt32(4) != 3 || !r.GetBoolean(5))
            throw new InvalidDataException(compiled.Sql);
    }

    private static async Task VerifyShapes(NpgsqlConnection db, SqlExecutionPlanPolicy policy)
    {
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        var compiled = SqlCoreFacade.CompileQuery("""
            SELECT ext_cube_dim(a), ext_cube_distance(a,b), ext_cube_is_point(a),
                   ext_cube_ll_coord(ext_cube_union(a,b), first_dim),
                   ext_cube_ur_coord(ext_cube_inter(ext_cube_union(a,b),b), first_dim),
                   ext_earth(), ext_cube_dim(ext_ll_to_earth(lat,lon)),
                   ext_earth_distance(ext_ll_to_earth(lat,lon),ext_ll_to_earth(lat,lon)),
                   ext_latitude(ext_ll_to_earth(lat,lon)), ext_longitude(ext_ll_to_earth(lat,lon)),
                   ext_sec_to_gc(ext_gc_to_sec(lat)), ext_nlevel(branch),
                   ext_ltree2text(ext_subpath(branch,first_dim,first_dim)),
                   ext_nlevel(ext_text2ltree(label)), ext_akeys(attrs), ext_avals(attrs),
                   ext_exist(attrs,label), ext_defined(attrs,label), ext_hstore_to_jsonb(attrs)
            FROM shapes
            """, pg, pg, new SqlPlanValidationContext("shape-extensions"), policy);
        await using var command = new NpgsqlCommand(compiled.Sql, db);
        await using var r = await command.ExecuteReaderAsync();
        bool Near(int index, double expected) => Math.Abs(r.GetDouble(index) - expected) < 1e-7;
        if (!await r.ReadAsync() || r.GetInt32(0) != 2 || !Near(1,5) || !r.GetBoolean(2) ||
            !Near(3,0) || !Near(4,3) || !Near(5,6378168) || r.GetInt32(6) != 3 ||
            !Near(7,0) || !Near(8,25) || !Near(9,121) || !Near(10,25) ||
            r.GetInt32(11) != 3 || r.GetString(12) != "child" || r.GetInt32(13) != 1 ||
            r.GetFieldValue<string[]>(14).Single() != "color" || r.GetFieldValue<string[]>(15).Single() != "blue" ||
            !r.GetBoolean(16) || !r.GetBoolean(17) || r.GetString(18) != "{\"color\": \"blue\"}")
            throw new InvalidDataException(compiled.Sql);
        Console.WriteLine($"cube, earthdistance, ltree and hstore verified: {compiled.Sql}");
    }
}
