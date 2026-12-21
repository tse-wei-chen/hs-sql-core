using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreSqlServerIsoYearCapabilityTests
{
    private const string Sql = "SELECT EXTRACT(ISOYEAR FROM order_date) FROM orders";

    [Fact]
    public void SqlServer2022ProfileLowersIsoYearWithoutRepeatingOperand()
    {
        var profile = Profile(16);
        var compiled = Compile(profile);
        Assert.Contains("DATETRUNC(ISO_WEEK", compiled.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(2, compiled.Sql.Split("order_date", StringSplitOptions.None).Length);
        Assert.Equal(SqlCapabilityStatus.Supported, Status(profile));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(15)]
    public void MissingOrOldVersionRemainsFailClosed(int? major)
    {
        var profile = major.HasValue ? Profile(major.Value) : null;
        var error = Assert.Throws<SqlCompilationException>(() => Compile(profile));
        Assert.Contains("temporal.date_part.isoyear", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SqlCapabilityStatus.Rejected, Status(profile));
    }

    private static SqlProviderCapabilityProfile Profile(int major) =>
        new(SqlAgentToolType.MsSqlServer, new Version(major, 0));

    private static SqlCapabilityStatus Status(SqlProviderCapabilityProfile? profile) =>
        Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.MsSqlServer, profile).Capabilities,
            item => item.Id == "temporal.date_part.iso_year").Status;

    private static CompiledSqlCommand Compile(SqlProviderCapabilityProfile? profile) =>
        SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(Sql, SqlAgentToolType.Postgres),
            SqlAgentToolType.MsSqlServer, new SqlPlanValidationContext("sqlserver-iso-year"),
            new SqlExecutionPlanPolicy(), targetProfile: profile);
}
