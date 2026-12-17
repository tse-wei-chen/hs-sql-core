using HsSqlAgent.SqlCore;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class CoreOracleWindowPeerFrameTests
{
    private static readonly SqlProviderCapabilityProfile Current =
        new(SqlAgentToolType.Oracle, new Version(21, 0));
    private static readonly SqlProviderCapabilityProfile Older =
        new(SqlAgentToolType.Oracle, new Version(19, 0));

    [Theory]
    [InlineData("GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW", "window.groups")]
    [InlineData("GROUPS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW EXCLUDE GROUP", "window.exclude")]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING EXCLUDE TIES", "window.exclude")]
    public void ProvenOracleVersionPreservesNativeFrame(string frame, string capability)
    {
        var command = Compile(Query(frame), Current, Current);
        Assert.Contains(frame, command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SqlCapabilityStatus.Supported, Assert.Single(
            SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Oracle, Current).Capabilities,
            c => c.Id == capability).Status);
    }

    [Theory]
    [InlineData("GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW", "window.groups")]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW EXCLUDE CURRENT ROW", "window.exclude")]
    public void MissingOrOldVersionOnEitherSideRemainsDenied(string frame, string capability)
    {
        foreach (var profile in new SqlProviderCapabilityProfile?[] { null, Older })
        {
            Assert.ThrowsAny<Exception>(() => Compile(Query(frame), profile, Current));
            Assert.Throws<SqlCompilationException>(() => Compile(Query(frame), Current, profile));
            var matrix = SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Oracle, profile);
            Assert.Equal(SqlCapabilityStatus.Rejected,
                Assert.Single(matrix.Capabilities, c => c.Id == capability).Status);
        }
    }

    [Fact]
    public void GroupsWithoutPeerOrderingRemainsDenied()
    {
        Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT SUM(amount) OVER (GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW) FROM events",
            Current, Current));
    }

    private static string Query(string frame) =>
        "SELECT id, SUM(amount) OVER (ORDER BY grp " + frame + ") AS total FROM events ORDER BY id";

    private static CompiledSqlCommand Compile(string sql, SqlProviderCapabilityProfile? source,
        SqlProviderCapabilityProfile? target) =>
        SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Oracle, SqlAgentToolType.Oracle,
            new SqlPlanValidationContext("oracle-peer-frame"),
            new SqlExecutionPlanPolicy(0), source, target);
}
