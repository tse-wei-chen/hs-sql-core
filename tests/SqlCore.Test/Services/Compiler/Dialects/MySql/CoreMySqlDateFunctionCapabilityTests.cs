using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Dialects.MySql;

public sealed class CoreMySqlDateFunctionCapabilityTests
{
    [Fact]
    public void Compile_MySqlDateFunction_RemainsNativeForMySqlTarget()
    {
        var command = Compile(
            "SELECT DATE(created_at) FROM events",
            SqlAgentToolType.MySQL,
            SqlAgentToolType.MySQL);

        Assert.Contains("DATE(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CORE_DATE_ONLY", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_MySqlDateFunctionToPostgres_FailsClosedWithoutTypedOperandProof()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT DATE(created_at) FROM events",
            SqlAgentToolType.MySQL,
            SqlAgentToolType.Postgres));

        Assert.Contains("temporal.date_only", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("temporal value", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Firebird, "CAST(")]
    [InlineData(SqlAgentToolType.MsSqlServer, "CAST(")]
    [InlineData(SqlAgentToolType.Oracle, "TRUNC(CAST(")]
    [InlineData(SqlAgentToolType.Postgres, "CAST(")]
    [InlineData(SqlAgentToolType.Sqlite, "DATE(")]
    public void Compile_TypedDateOnly_UsesTargetCalendarDate(SqlAgentToolType target, string expected)
    {
        foreach (var operand in new[] { "DATE '2024-02-29'", "TIMESTAMP '2024-02-29 23:59:59'", "NULL" })
        {
            var command = Compile($"SELECT DATE({operand}) FROM events", SqlAgentToolType.MySQL, target);
            Assert.Contains(expected, command.Sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("'2024-02-29'")]
    [InlineData("DATE '1600-02-29'")]
    [InlineData("TIMESTAMP '2024-02-29 23:59:59.999999'")]
    [InlineData("TIME '23:59:59'")]
    public void Compile_UnprovenTemporalOperand_RemainsRejected(string operand)
    {
        foreach (var target in new[] { SqlAgentToolType.Firebird, SqlAgentToolType.MsSqlServer,
                     SqlAgentToolType.Oracle, SqlAgentToolType.Postgres, SqlAgentToolType.Sqlite })
        {
            var error = Assert.Throws<SqlCompilationException>(() =>
                Compile($"SELECT DATE({operand}) FROM events", SqlAgentToolType.MySQL, target));
            Assert.Contains("temporal.date_only", error.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("SELECT DATE() FROM events")]
    [InlineData("SELECT DATE(created_at, updated_at) FROM events")]
    public void Compile_MySqlDateFunctionWrongArity_FailsAtSourceCapability(string sql)
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            sql,
            SqlAgentToolType.MySQL,
            SqlAgentToolType.MySQL));

        Assert.Contains("DATE(expr)", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("exactly 1 argument", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, SqlCapabilityStatus.Supported)]
    [InlineData(SqlAgentToolType.Postgres, SqlCapabilityStatus.Rejected)]
    [InlineData(SqlAgentToolType.Sqlite, SqlCapabilityStatus.Rejected)]
    [InlineData(SqlAgentToolType.MsSqlServer, SqlCapabilityStatus.Rejected)]
    [InlineData(SqlAgentToolType.Oracle, SqlCapabilityStatus.Rejected)]
    [InlineData(SqlAgentToolType.Firebird, SqlCapabilityStatus.Rejected)]
    public void Matrix_DateOnlyCapability_TracksProvenTargetSemantics(
        SqlAgentToolType provider,
        SqlCapabilityStatus expectedStatus)
    {
        var capability = Assert.Single(
            SqlCapabilityMatrix.ForProvider(provider).Capabilities,
            item => item.Id == "temporal.date_only");

        Assert.Equal(expectedStatus, capability.Status);
    }

    private static CompiledSqlCommand Compile(
        string sql,
        SqlAgentToolType source,
        SqlAgentToolType target) =>
        SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(sql, source),
            target,
            new SqlPlanValidationContext("mysql-date-function-v1"),
            new SqlExecutionPlanPolicy());
}
