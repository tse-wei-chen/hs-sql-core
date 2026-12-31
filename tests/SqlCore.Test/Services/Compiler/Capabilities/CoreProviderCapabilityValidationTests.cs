using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public class CoreProviderCapabilityValidationTests
{
    [Fact]
    public void Compile_NthValueForSqlServer_FailsBeforeLowering()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT NTH_VALUE(amount, 1) OVER (ORDER BY id) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains("function.nth_value", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_SqlServerWindowFunctionWithoutOrderBy_FailsAtCapabilityBoundary()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT ROW_NUMBER() OVER () FROM orders",
            SqlAgentToolType.MsSqlServer,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains("window.order_by", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_DistinctWindowAggregate_FailsClosed()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT SUM(DISTINCT amount) OVER (ORDER BY id) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres));

        Assert.Contains("DISTINCT window aggregate", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_SqlServerRankingFunctionWithExplicitFrame_FailsClosed()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT ROW_NUMBER() OVER (ORDER BY id ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains("window.frame.row_number", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_SqlServerRangeOffsetFrame_FailsAtCapabilityBoundary()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT SUM(amount) OVER (ORDER BY id RANGE BETWEEN 1 PRECEDING AND CURRENT ROW) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains("window.range_offset", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_JsonExtractForOracle_FailsBeforeLowering()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT JSON_EXTRACT(payload, '$.id') FROM events",
            SqlAgentToolType.MySQL,
            SqlAgentToolType.Oracle));

        Assert.Contains("function.json_extract", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_RegexForSqlServer_FailsBeforeLowering()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT REGEXP_LIKE(name, '^A') FROM users",
            SqlAgentToolType.Oracle,
            SqlAgentToolType.MsSqlServer));

        Assert.Contains("function.regex_match", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Oracle)]
    [InlineData(SqlAgentToolType.Sqlite)]
    public void Compile_CalendarDateAddWithoutRolloverProof_FailsBeforeLowering(
        SqlAgentToolType targetProvider)
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT DATEADD(month, 1, created_at) FROM events",
            SqlAgentToolType.MsSqlServer,
            targetProvider));

        Assert.Contains("core_date_add.unit.month", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_NonDayDateAddForPostgres_UsesTypedIntervalLowering()
    {
        var command = Compile(
            "SELECT DATEADD(month, 1, created_at) FROM events",
            SqlAgentToolType.MsSqlServer,
            SqlAgentToolType.Postgres);

        Assert.Contains("INTERVAL '1 month'", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_QuarterDateAddForFirebird_LowersToThreeMonths()
    {
        var command = Compile(
            "SELECT DATEADD(quarter, 1, created_at) FROM events",
            SqlAgentToolType.MsSqlServer,
            SqlAgentToolType.Firebird);

        Assert.Contains("DATEADD(MONTH", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("* 3", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Firebird, "DATEADD(")]
    [InlineData(SqlAgentToolType.MsSqlServer, "DATEADD(")]
    [InlineData(SqlAgentToolType.MySQL, "TIMESTAMPADD(")]
    [InlineData(SqlAgentToolType.Oracle, "NUMTODSINTERVAL(")]
    [InlineData(SqlAgentToolType.Sqlite, "DATETIME(")]
    public void Compile_PostgresFixedIntervalArithmetic_UsesTargetDateMath(SqlAgentToolType target, string expected)
    {
        foreach (var expression in new[] {
            "TIMESTAMP '2024-02-28 12:34:56' + INTERVAL '1 day'",
            "TIMESTAMP '1970-01-01 00:15:00' - INTERVAL '1 hour'",
            "TIMESTAMP '2024-01-31 12:34:56' + INTERVAL '1 month'",
            "TIMESTAMP '2024-02-29 12:34:56' - INTERVAL '1 year'",
            "INTERVAL '-1 month' + TIMESTAMP '2024-03-31 12:34:56'",
            "TIMESTAMP '2024-03-10 01:45:00' + INTERVAL '0.5 hours'",
            "TIMESTAMP '2024-03-01 00:00:00' - INTERVAL '0.05 minutes'",
            "INTERVAL '2 seconds' + TIMESTAMP '2024-02-29 23:59:59'" })
        {
            var command = Compile($"SELECT {expression} FROM events", SqlAgentToolType.Postgres, target);
            Assert.Contains(expected, command.Sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("CORE_DATE_ADD", command.Sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("TIMESTAMP '9999-12-01 12:34:56' + INTERVAL '1 month'")]
    [InlineData("TIMESTAMP '1753-01-01 00:00:00' - INTERVAL '1 year'")]
    [InlineData("TIMESTAMP '2024-02-29 23:59:59.999' + INTERVAL '1 second'")]
    [InlineData("TIMESTAMP WITH TIME ZONE '2024-02-29 23:59:59+00:00' + INTERVAL '1 day'")]
    [InlineData("TIMESTAMP '9999-12-31 23:59:59' + INTERVAL '1 day'")]
    [InlineData("TIMESTAMP '2024-03-01 00:00:00' + INTERVAL '0.001 minutes'")]
    [InlineData("TIMESTAMP '2024-01-31 00:00:00' + INTERVAL '1.5 months'")]
    [InlineData("TIMESTAMP '2024-01-31 00:00:00' + INTERVAL '0.999999 seconds'")]
    [InlineData("INTERVAL '1 second'")]
    public void Compile_PostgresIntervalOutsideFixedLocalContract_RemainsRejected(string expression)
    {
        Assert.Throws<SqlCompilationException>(() =>
            Compile($"SELECT {expression} FROM events", SqlAgentToolType.Postgres, SqlAgentToolType.Sqlite));
    }

    [Fact]
    public void Compile_TimeLiteralForOracle_FailsAtCapabilityBoundary()
    {
        var ex = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT TIME '12:34:56'",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Oracle));

        Assert.Contains("literal.time", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static CompiledSqlCommand Compile(
        string sql,
        SqlAgentToolType sourceDialect,
        SqlAgentToolType targetProvider) =>
        SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(sql, sourceDialect),
            targetProvider,
            new SqlPlanValidationContext("policy-v1"),
            new SqlExecutionPlanPolicy());
}
