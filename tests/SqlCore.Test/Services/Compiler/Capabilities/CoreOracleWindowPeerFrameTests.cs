using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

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
            Assert.Throws<SqlParseException>(() => Compile(Query(frame), profile, Current));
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

    [Fact]
    public void OraclePeerFrameCannotCrossProvidersEvenWithVersionProof()
    {
        var parsed = CoreSqlTextParser.ParseQuery(
            Query("GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW"), SqlAgentToolType.Postgres);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(
            parsed, SqlAgentToolType.Oracle, new SqlPlanValidationContext("oracle-peer-cross"),
            new SqlExecutionPlanPolicy(0), Current));
    }

    private static CompiledSqlCommand Compile(string sql, SqlProviderCapabilityProfile? source,
        SqlProviderCapabilityProfile? target)
    {
        var parsed = source is null
            ? CoreSqlTextParser.ParseQuery(sql, SqlAgentToolType.Oracle)
            : CoreSqlTextParser.ParseQuery(sql, SqlAgentToolType.Oracle, source);
        return SqlCoreFacade.CompileQuery(parsed, SqlAgentToolType.Oracle,
            new SqlPlanValidationContext("oracle-peer-frame"), new SqlExecutionPlanPolicy(0), target);
    }
}
