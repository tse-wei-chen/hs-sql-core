using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.SqlParsing;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreMySqlSetAllCapabilityTests
{
    private static SqlProviderCapabilityProfile Profile(int patch) =>
        new(SqlAgentToolType.MySQL, new Version(8, 0, patch));

    private static CompiledSqlCommand Compile(string op, SqlAgentToolType source,
        SqlProviderCapabilityProfile? sourceProfile, SqlProviderCapabilityProfile? targetProfile) =>
        CoreSqlCompiler.CreateDefault().Compile(
            CoreSqlTextParser.ParseQuery("SELECT id FROM alpha " + op + " SELECT id FROM beta", source, sourceProfile),
            SqlAgentToolType.MySQL, new SqlPlanValidationContext("mysql-set-all"),
            new SqlExecutionPlanPolicy(0), targetProfile);

    [Theory]
    [InlineData("INTERSECT ALL", "set.intersect_all")]
    [InlineData("EXCEPT ALL", "set.except_all")]
    public void MySql8031AdmitsNativeSetAllAndPublishesCapability(string op, string id)
    {
        var p = Profile(31);
        var result = Compile(op, SqlAgentToolType.MySQL, p, p);
        Assert.Contains(op, result.Sql, StringComparison.OrdinalIgnoreCase);
        var capability = Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.MySQL, p).Capabilities,
            c => c.Id == id);
        Assert.Equal(SqlCapabilityStatus.Supported, capability.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(30)]
    public void MySqlSourceAndTargetRequireIndependentVersionProof(int? patch)
    {
        var p = patch is null ? null : Profile(patch.Value);
        var current = Profile(31);
        foreach (var op in new[] { "INTERSECT ALL", "EXCEPT ALL" })
        {
            Assert.Throws<SqlParseException>(() => Compile(op, SqlAgentToolType.MySQL, p, current));
            var error = Assert.Throws<SqlCompilationException>(() => Compile(op, SqlAgentToolType.Postgres, null, p));
            Assert.Contains("8.0.31", error.Message, StringComparison.Ordinal);
            var id = op == "INTERSECT ALL" ? "set.intersect_all" : "set.except_all";
            Assert.Equal(SqlCapabilityStatus.Rejected,
                Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.MySQL, p).Capabilities, c => c.Id == id).Status);
        }
    }

    [Fact]
    public void MySqlSetAllRetainsIntersectPrecedence()
    {
        var p = Profile(31);
        var result = SqlCoreFacade.CompileQuery(
            "SELECT 1 UNION ALL (SELECT 2 INTERSECT ALL SELECT 2)",
            SqlAgentToolType.MySQL, SqlAgentToolType.MySQL,
            new SqlPlanValidationContext("mysql-set-all-precedence"),
            new SqlExecutionPlanPolicy(0), p, p);
        Assert.Contains("UNION ALL", result.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("INTERSECT ALL", result.Sql, StringComparison.OrdinalIgnoreCase);
    }
}
