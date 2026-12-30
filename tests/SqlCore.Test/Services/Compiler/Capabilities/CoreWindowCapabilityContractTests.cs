using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreWindowCapabilityContractTests
{
    [Theory]
    [InlineData(SqlAgentToolType.Postgres)]
    [InlineData(SqlAgentToolType.MySQL)]
    [InlineData(SqlAgentToolType.Sqlite)]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.Oracle)]
    [InlineData(SqlAgentToolType.Firebird)]
    public void Matrix_WindowCapabilities_RemainTranslated(
        SqlAgentToolType provider)
    {
        var matrix = SqlCapabilityMatrix.ForProvider(provider);

        Assert.Equal(
            SqlCapabilityStatus.Translated,
            Assert.Single(
                matrix.Capabilities,
                item => item.Id == "window.basic").Status);
        Assert.Equal(
            SqlCapabilityStatus.Translated,
            Assert.Single(
                matrix.Capabilities,
                item => item.Id == "window.frame").Status);
    }

    [Fact]
    public void Compile_NthValueForSqlServer_RemainsFailClosed()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT NTH_VALUE(amount, 1) OVER (ORDER BY id) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains(
            "function.nth_value",
            error.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.Oracle)]
    public void Compile_FrameInsensitiveWindowFunction_RejectedTargets_RemainFailClosed(
        SqlAgentToolType targetProvider)
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT ROW_NUMBER() OVER (ORDER BY id ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) FROM orders",
            SqlAgentToolType.Postgres,
            targetProvider));

        Assert.Contains(
            "window.frame.row_number",
            error.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_SqlServerModeledWindowFunction_StillRequiresOrderBy()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT ROW_NUMBER() OVER () FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains(
            "window.order_by",
            error.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.Oracle)]
    public void Compile_FrameSensitiveWindowFunction_WithFrame_RemainsAccepted(
        SqlAgentToolType targetProvider)
    {
        var command = Compile(
            "SELECT FIRST_VALUE(amount) OVER (" +
            "ORDER BY id ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) FROM orders",
            SqlAgentToolType.Postgres,
            targetProvider);

        Assert.False(string.IsNullOrWhiteSpace(command.Sql));
    }

    [Fact]
    public void Compile_SqlServerRangeOffset_RemainsFailClosed()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT SUM(amount) OVER (ORDER BY id RANGE BETWEEN 1 PRECEDING AND CURRENT ROW) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains(
            "window.range_offset",
            error.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("LAG", SqlAgentToolType.MsSqlServer, "LEAD")]
    [InlineData("LEAD", SqlAgentToolType.MsSqlServer, "LAG")]
    [InlineData("LAG", SqlAgentToolType.MySQL, "LEAD")]
    [InlineData("LEAD", SqlAgentToolType.MySQL, "LAG")]
    public void Compile_PostgresNegativeNavigationOffset_ReversesDirection(
        string functionName, SqlAgentToolType targetProvider, string opposite)
    {
        var command = Compile(
            $"SELECT {functionName}(amount, -1) OVER (ORDER BY id) FROM orders",
            SqlAgentToolType.Postgres, targetProvider);
        Assert.Contains(opposite + "(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(functionName + "(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(command.Parameters, p => Convert.ToInt64(p.Value) == 1);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.MySQL)]
    public void Compile_NegativeNavigationOffset_OutsideBoundRemainsRejected(SqlAgentToolType targetProvider)
    {
        Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT LAG(amount, -2147483648) OVER (ORDER BY id) FROM orders",
            SqlAgentToolType.Postgres, targetProvider));
    }

    [Fact]
    public void Compile_SqlServerWindowedAggregate_WithoutOrderBy_RemainsAccepted()
    {
        var command = Compile(
            "SELECT SUM(amount) OVER () FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer);

        Assert.False(string.IsNullOrWhiteSpace(command.Sql));
    }

    private static CompiledSqlCommand Compile(
        string sql,
        SqlAgentToolType sourceDialect,
        SqlAgentToolType targetProvider) =>
        SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(sql, sourceDialect),
            targetProvider,
            new SqlPlanValidationContext("window-capability-contract-v1"),
            new SqlExecutionPlanPolicy());
}
