using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Abstractions;
using HsSqlCore.Compiler.Postgres.Pgvector;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;
using HsSqlCore.Compiler.Postgres.PgTrgm;
using HsSqlCore.Compiler.Postgres.Unaccent;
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
    public void PackageAssembliesDoNotReferenceCompilerOrFSharpCore()
    {
        Assert.DoesNotContain(typeof(SqlExecutionPlanPolicy).Assembly.GetReferencedAssemblies(),
            reference => reference.Name == typeof(PgvectorExtension).Assembly.GetName().Name);
        foreach (var assembly in new[] { typeof(ISqlExtension).Assembly, typeof(PgvectorExtension).Assembly,
                     typeof(PgTrgmExtension).Assembly, typeof(UnaccentExtension).Assembly, typeof(FuzzystrmatchExtension).Assembly })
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
