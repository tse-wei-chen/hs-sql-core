using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Abstractions;
using HsSqlCore.Compiler.Postgres.Pgvector;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;
using HsSqlCore.Compiler.Postgres.PgTrgm;
using HsSqlCore.Compiler.Postgres.Unaccent;
using HsSqlCore.Compiler.Postgres.Cube;
using HsSqlCore.Compiler.Postgres.Earthdistance;
using HsSqlCore.Compiler.Postgres.Ltree;
using HsSqlCore.Compiler.Postgres.Hstore;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class ExtensionPackageTests
{
    private static readonly SqlPlanValidationContext Context = new("extension-packages");

    private sealed class ExampleExtension(string alias) : ISqlExtension
    {
        public string Name => "example";
        public string Version => "1.0";
        public string Provider => "Postgres";
        public void Register(ISqlExtensionBuilder builder) =>
            builder.AddFunction(new SqlScalarFunction(alias, "addons", "example_fn", 1));
    }

    private static CompiledSqlCommand Run(SqlExecutionPlanPolicy policy, string sql) =>
        SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Postgres, SqlAgentToolType.Postgres, Context, policy);

    [Theory]
    [InlineData("0.7.4")]
    [InlineData("invalid")]
    public void PgvectorRejectsUnprovenVersions(string version) =>
        Assert.Throws<ArgumentException>(() => new SqlExecutionPlanPolicy().UsePgvector("addons", version));

    [Fact]
    public void SearchPathIsOptionalAndDoesNotBypassRestrictions()
    {
        const string sql = "SELECT ext_vector_dims(v) FROM vectors";
        var defaults = new SqlExecutionPlanPolicy().UsePgvector();
        var plan = Run(defaults, sql);
        Assert.Contains("\"vector_dims\"(", plan.Sql);
        Assert.Null(defaults.ExtensionFunctions["ext_vector_dims"].Schema);
        Assert.Equal(ISqlExtension.UnknownVersion, defaults.ExtensionFunctions["ext_vector_dims"].Version);
        var versionOnly = Run(new SqlExecutionPlanPolicy().UsePgvector(version: "0.8.1"), sql);
        Assert.Equal(plan.Sql, versionOnly.Sql);
        Assert.NotEqual(plan.PlanFingerprint, versionOnly.PlanFingerprint);
        var qualified = Run(new SqlExecutionPlanPolicy().UsePgvector(schema: "public"), sql);
        Assert.Contains("PUBLIC.VECTOR_DIMS(", qualified.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.NotEqual(plan.PlanFingerprint, qualified.PlanFingerprint);
        Assert.Throws<ArgumentException>(() => new SqlExecutionPlanPolicy().UsePgvector(schema: ""));
        Assert.Throws<ArgumentException>(() => new SqlExecutionPlanPolicy().UsePgvector(version: "0.7.0"));
        Assert.Throws<UnauthorizedAccessException>(() => Run(new SqlExecutionPlanPolicy(5,
            SqlQueryNativeFunctionPolicy.RejectOpaqueQualifiedOrQuoted).UsePgvector(), sql));
        Assert.Throws<SqlCompilationException>(() => Run(defaults, "SELECT ext_vector_dims(a,b) FROM vectors"));
    }

    [Fact]
    public void PackagesComposeWithoutMutatingOriginalPolicy()
    {
        var original = new SqlExecutionPlanPolicy();
        var first = original.WithExtension(new ExampleExtension("ext_example"));
        var combined = first.UsePgvector("addons", "0.8.1");
        Assert.Empty(original.ExtensionFunctions);
        Assert.Single(first.ExtensionFunctions);
        Assert.Equal(6, combined.ExtensionFunctions.Count);
        var reversed = original.UsePgvector("addons", "0.8.1").WithExtension(new ExampleExtension("ext_example"));
        const string mixed = "SELECT ext_example(ext_vector_dims(lhs)) FROM vectors";
        Assert.Equal(Run(combined, mixed).PlanFingerprint, Run(reversed, mixed).PlanFingerprint);
        Assert.Contains("ADDONS.EXAMPLE_FN(", Run(combined, "SELECT ext_example(v) FROM vectors").Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ADDONS.L2_DISTANCE(", Run(combined, "SELECT ext_l2_distance(lhs, rhs) FROM vectors").Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Run(original, "SELECT ext_example(v) FROM vectors"));
        Assert.Throws<ArgumentException>(() => first.WithExtension(new ExampleExtension("ext_example")));
    }

    [Theory]
    [InlineData("ext_l2_distance(lhs, rhs)", "l2_distance")]
    [InlineData("ext_cosine_distance(lhs, rhs)", "cosine_distance")]
    [InlineData("ext_inner_product(lhs, rhs)", "inner_product")]
    [InlineData("ext_vector_norm(lhs)", "vector_norm")]
    [InlineData("ext_vector_dims(lhs)", "vector_dims")]
    public void PgvectorFunctionsCompileDeterministically(string expression, string function)
    {
        var policy = new SqlExecutionPlanPolicy().UsePgvector("addons", "0.8.1");
        var sql = $"SELECT {expression} FROM vectors";
        var first = Run(policy, sql);
        Assert.Contains($"ADDONS.{function}(", first.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(first.PlanFingerprint, Run(policy, sql).PlanFingerprint);
        Assert.NotEqual(first.PlanFingerprint, Run(new SqlExecutionPlanPolicy().UsePgvector("addons", "0.8.2"), sql).PlanFingerprint);
    }

    [Fact]
    public void TextPackagesComposeWithVectorAndPreserveIsolation()
    {
        const string sql = "SELECT ext_similarity(ext_unaccent(a), b), ext_levenshtein(a,b), ext_vector_dims(v) FROM items";
        var original = new SqlExecutionPlanPolicy().UsePgvector("vectors", "0.8.1");
        var policy = original.UsePgTrgm("trigrams", "1.6")
            .UseFuzzystrmatch("spelling", "1.2").UseUnaccent("accents", "1.1");
        Assert.Equal(17, policy.ExtensionFunctions.Count);
        Assert.Equal(new[] { "fuzzystrmatch", "pg_trgm", "unaccent", "vector" },
            policy.ExtensionFunctions.Values.Select(binding => binding.ExtensionName).Distinct().Order(StringComparer.Ordinal));
        var plan = Run(policy, sql);
        Assert.Contains("trigrams.similarity(accents.unaccent(", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("spelling.levenshtein(", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("vectors.vector_dims(", plan.Sql, StringComparison.OrdinalIgnoreCase);
        var reversed = original.UseUnaccent("accents", "1.1")
            .UseFuzzystrmatch("spelling", "1.2").UsePgTrgm("trigrams", "1.6");
        Assert.Equal(plan.PlanFingerprint, Run(reversed, sql).PlanFingerprint);
        Assert.Throws<SqlCompilationException>(() => Run(original, sql));
        Assert.Throws<SqlCompilationException>(() => Run(policy, "SELECT ext_levenshtein(a,b,c,d,e) FROM items"));
        Assert.Throws<SqlCompilationException>(() => Run(policy, "SELECT ext_unaccent(a,b) FROM items"));
        Assert.Throws<ArgumentException>(() => policy.UsePgTrgm("other", "1.6"));
        Assert.Throws<ArgumentException>(() => original.UseUnaccent("accents", "1.0"));
        Assert.Throws<ArgumentException>(() => original.UseFuzzystrmatch("spelling", "1.1"));
        Assert.Throws<ArgumentException>(() => original.UsePgTrgm("trigrams", "1.5"));
    }

    [Fact]
    public void StructuredTypesComposeWithZeroArgumentAndNestedCalls()
    {
        var original = new SqlExecutionPlanPolicy().UseCube("geometry", "1.5");
        var combined = original.UseEarthdistance("geometry", "1.1")
            .UseHstore("attributes", "1.8").UseLtree("tree", "1.3");
        Assert.Equal(23, combined.ExtensionFunctions.Count);
        Assert.Equal(7, original.ExtensionFunctions.Count);
        const string sql = "SELECT ext_earth(), ext_cube_dim(ext_ll_to_earth(lat, lon)), ext_nlevel(branch), ext_akeys(attrs) FROM items";
        var plan = Run(combined, sql);
        Assert.Contains("geometry.earth()", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("geometry.cube_dim(geometry.ll_to_earth(", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("tree.nlevel(", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("attributes.akeys(", plan.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Run(original, sql));
        Assert.Throws<SqlCompilationException>(() => Run(combined, "SELECT ext_earth(a) FROM items"));
        Assert.Throws<SqlCompilationException>(() => Run(combined, "SELECT ext_subpath(branch, a) FROM items"));
        Assert.Throws<ArgumentException>(() => original.UseHstore("attrs", "1.7"));
        Assert.Throws<ArgumentException>(() => original.UseLtree("tree", "1.2"));
        Assert.Throws<ArgumentException>(() => original.UseEarthdistance("geo", "1.0"));
        Assert.Throws<ArgumentException>(() => new SqlExecutionPlanPolicy().UseCube("geo", "1.4"));
    }

    [Fact]
    public void PackageAssembliesDoNotReferenceCompilerOrFSharpCore()
    {
        Assert.DoesNotContain(typeof(SqlExecutionPlanPolicy).Assembly.GetReferencedAssemblies(),
            reference => reference.Name == typeof(PgvectorExtension).Assembly.GetName().Name);
        foreach (var assembly in new[] { typeof(ISqlExtension).Assembly, typeof(PgvectorExtension).Assembly,
                     typeof(PgTrgmExtension).Assembly, typeof(UnaccentExtension).Assembly, typeof(FuzzystrmatchExtension).Assembly,
                     typeof(CubeExtension).Assembly, typeof(EarthdistanceExtension).Assembly,
                     typeof(LtreeExtension).Assembly, typeof(HstoreExtension).Assembly })
        {
            Assert.DoesNotContain(typeof(SqlExecutionPlanPolicy).Assembly.GetReferencedAssemblies(),
                reference => assembly != typeof(ISqlExtension).Assembly && reference.Name == assembly.GetName().Name);
            var names = assembly.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
            Assert.DoesNotContain("HsSqlCore.Compiler", names);
            Assert.DoesNotContain("HsSqlAgent.SqlCore", names);
            Assert.DoesNotContain("FSharp.Core", names);
        }
    }
}
