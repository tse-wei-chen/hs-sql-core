using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;
using HsSqlCore.Compiler.Postgres.PgTrgm;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;
using HsSqlCore.Compiler.Postgres.Unaccent;
using HsSqlCore.Compiler.Postgres.Cube;
using HsSqlCore.Compiler.Postgres.Earthdistance;
using HsSqlCore.Compiler.Postgres.Ltree;
using HsSqlCore.Compiler.Postgres.Hstore;

var policy = new SqlExecutionPlanPolicy()
    .UsePgvector("addons", "0.8.1")
    .UsePgTrgm("addons", "1.6")
    .UseFuzzystrmatch("addons", "1.2")
    .UseUnaccent("addons", "1.1")
    .UseCube("addons", "1.5")
    .UseEarthdistance("addons", "1.1")
    .UseLtree("addons", "1.3")
    .UseHstore("addons", "1.8");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_l2_distance(lhs, rhs) FROM vectors", SqlAgentToolType.Postgres,
    SqlAgentToolType.Postgres, new SqlPlanValidationContext("extension-smoke"), policy);
if (!command.Sql.Contains("addons.l2_distance(", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("The packaged pgvector binding did not produce the expected SQL.");
Console.WriteLine(command.Sql);

foreach (var (expression, expected) in new[]
{
    ("ext_similarity(a, b)", "similarity"),
    ("ext_levenshtein(a, b)", "levenshtein"),
    ("ext_unaccent(a)", "unaccent"),
    ("ext_cube_dim(a)", "cube_dim"),
    ("ext_earth()", "earth"),
    ("ext_nlevel(a)", "nlevel"),
    ("ext_akeys(a)", "akeys")
})
{
    var result = SqlCoreFacade.CompileQuery("SELECT " + expression + " FROM vectors", SqlAgentToolType.Postgres,
        SqlAgentToolType.Postgres, new SqlPlanValidationContext("extension-smoke"), policy);
    if (!result.Sql.Contains("addons." + expected + "(", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("The packaged " + expected + " binding did not produce the expected SQL.");
}