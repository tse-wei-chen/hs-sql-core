using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreOracleIsoYearCapabilityTests
{
    [Fact]
    public void OracleTargetDerivesYearFromIsoThursdayWithOneOperand()
    {
        var command = CoreSqlCompiler.CreateDefault().Compile(
            CoreSqlTextParser.ParseQuery("SELECT EXTRACT(ISOYEAR FROM order_date) FROM orders", SqlAgentToolType.Postgres),
            SqlAgentToolType.Oracle, new SqlPlanValidationContext("oracle-iso-year"),
            new SqlExecutionPlanPolicy());
        Assert.Contains("TRUNC(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("'IW'", command.Sql, StringComparison.Ordinal);
        Assert.Equal(2, command.Sql.Split("ORDER_DATE", StringSplitOptions.None).Length);
        Assert.Equal(SqlCapabilityStatus.Supported, Assert.Single(
            SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Oracle).Capabilities,
            item => item.Id == "temporal.date_part.iso_year").Status);
    }
}
