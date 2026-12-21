using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreFirebirdIsoYearCapabilityTests
{
    private const string Sql = "SELECT EXTRACT(ISOYEAR FROM order_date) FROM orders";

    [Fact]
    public void Firebird5ProfileLowersIsoYearWithoutRepeatingOperand()
    {
        var profile = Profile(5);
        var command = Compile(profile);
        Assert.Contains("EXTRACT(YEAR FROM DATEADD(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DATEDIFF(DAY", command.Sql, StringComparison.OrdinalIgnoreCase);
        // Firebird normalizes unquoted identifiers to uppercase.
        Assert.Equal(2, command.Sql.Split("ORDER_DATE", StringSplitOptions.None).Length);
        Assert.Equal(SqlCapabilityStatus.Supported, Status(profile));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(4)]
    public void MissingOrOldVersionRemainsFailClosed(int? major)
    {
        var profile = major.HasValue ? Profile(major.Value) : null;
        var error = Assert.Throws<SqlCompilationException>(() => Compile(profile));
        Assert.Contains("temporal.date_part.isoyear", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SqlCapabilityStatus.Rejected, Status(profile));
    }

    private static SqlProviderCapabilityProfile Profile(int major) =>
        new(SqlAgentToolType.Firebird, new Version(major, 0));

    private static SqlCapabilityStatus Status(SqlProviderCapabilityProfile? profile) =>
        Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Firebird, profile).Capabilities,
            item => item.Id == "temporal.date_part.iso_year").Status;

    private static CompiledSqlCommand Compile(SqlProviderCapabilityProfile? profile) =>
        SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(Sql, SqlAgentToolType.Postgres),
            SqlAgentToolType.Firebird, new SqlPlanValidationContext("firebird-iso-year"),
            new SqlExecutionPlanPolicy(), targetProfile: profile);
}
