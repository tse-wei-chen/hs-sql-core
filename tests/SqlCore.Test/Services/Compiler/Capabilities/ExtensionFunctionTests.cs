using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class ExtensionFunctionTests
{
    private const SqlAgentToolType Pg = SqlAgentToolType.Postgres;
    private const string Query = "SELECT ext_distance(lhs, rhs) FROM vectors";
    private static readonly SqlPlanValidationContext Context = new("extensions");

    private static SqlExtensionFunction Binding(string version = "0.8.1", string schema = "addons") =>
        new(Pg, "vector", version, "ext_distance", schema, "l2_distance", 2);

    private static CompiledSqlCommand Run(SqlExecutionPlanPolicy policy, string sql = Query) =>
        SqlCoreFacade.CompileQuery(sql, Pg, Pg, Context, policy);

    [Fact]
    public void BindingsAreOptInAndIsolatedAcrossPoliciesAndEntryPoints()
    {
        var original = new SqlExecutionPlanPolicy();
        var input = new[] { Binding() };
        var policy = original.WithExtensionFunctions(input);
        input[0] = Binding(schema:"tenant_b");
        var command = Run(policy);
        Assert.Contains("ADDONS.L2_DISTANCE(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("TENANT_B.L2_DISTANCE(", Run(original.WithExtensionFunctions(input)).Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Run(original));
        Assert.Empty(original.ExtensionFunctions);
        Assert.Equal(command.PlanFingerprint, SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(Query, Pg), Pg, Context, policy, TestContext.Current.CancellationToken).PlanFingerprint);
        Assert.Equal(command.PlanFingerprint, SqlCoreFacade.CompileQueryWithFacts(Query, Pg, Pg, Context, policy).Command.PlanFingerprint);
        Assert.NotEqual(command.PlanFingerprint, Run(original.WithExtensionFunctions([Binding("0.8.2")])).PlanFingerprint);
        var nested = Run(policy, "SELECT id FROM vectors WHERE ext_distance(lhs, rhs) < 4 ORDER BY ext_distance(lhs, rhs)");
        Assert.Single(nested.Parameters);
        Assert.DoesNotContain("ext_distance", nested.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NativePoliciesAndDialectBoundariesRemainInForce()
    {
        var policy = new SqlExecutionPlanPolicy().WithExtensionFunctions([Binding()]);
        Assert.Throws<UnauthorizedAccessException>(() => SqlCoreFacade.CompileQuery(Query, Pg, Pg,
            new SqlPlanValidationContext("restricted", new HashSet<string> { "vectors" }), policy, TestContext.Current.CancellationToken));
        Assert.Throws<UnauthorizedAccessException>(() => Run(new SqlExecutionPlanPolicy(5,
            SqlQueryNativeFunctionPolicy.RejectOpaqueQualifiedOrQuoted).WithExtensionFunctions([Binding()])));
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(Query, Pg, SqlAgentToolType.Oracle, Context, policy, TestContext.Current.CancellationToken));
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(Query, SqlAgentToolType.MySQL, SqlAgentToolType.MySQL, Context, policy, TestContext.Current.CancellationToken));
        Assert.Throws<SqlCompilationException>(() => Run(policy, "SELECT ext_distance(lhs) FROM vectors"));
        Assert.Throws<SqlCompilationException>(() => Run(policy, "SELECT ext_distance(lhs,rhs) OVER () FROM vectors"));
        Assert.Throws<ArgumentException>(() => policy.WithExtensionFunctions([Binding(),Binding()]));
    }

    [Theory]
    [InlineData("lower", "addons", "distance")]
    [InlineData("ext_fn", "custom.bad", "distance")]
    [InlineData("ext_fn", "custom", "distance); SELECT 1")]
    public void BindingPartsAreIdentifiers(string alias, string schema, string name) =>
        Assert.Throws<ArgumentException>(() => new SqlExtensionFunction(Pg, "vector", "1.0", alias, schema, name, 2));

    [Theory]
    [InlineData("ACOS")]
    [InlineData("ASIN")]
    [InlineData("ATAN")]
    [InlineData("COS")]
    [InlineData("EXP")]
    [InlineData("SIN")]
    [InlineData("SQRT")]
    [InlineData("TAN")]
    public void UnaryMathRejectsWrongArityAndUnprovenSqlite(string name)
    {
        var policy = new SqlExecutionPlanPolicy();
        Assert.Throws<SqlCompilationException>(() => Run(policy, $"SELECT {name}(1, 2)"));
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(
            $"SELECT {name}(0.5)", Pg, SqlAgentToolType.Sqlite, Context, policy, TestContext.Current.CancellationToken));
    }
}
