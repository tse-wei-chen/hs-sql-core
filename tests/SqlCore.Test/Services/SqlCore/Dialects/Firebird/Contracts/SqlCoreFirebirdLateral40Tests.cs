using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Enums;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreFirebirdLateral40Tests
{
    private static readonly SqlProviderCapabilityProfile Current = new(SqlAgentToolType.Firebird, new Version(4, 0));
    private static readonly SqlProviderCapabilityProfile Older = new(SqlAgentToolType.Firebird, new Version(3, 0));
    private const string Cross = "SELECT u.ID, q.ID FROM USERS u CROSS JOIN LATERAL (SELECT v.ID FROM EVENTS v WHERE v.USER_ID = u.ID) q";

    [Theory]
    [InlineData("CROSS JOIN LATERAL", "")]
    [InlineData("INNER JOIN LATERAL", " ON TRUE")]
    [InlineData("LEFT JOIN LATERAL", " ON TRUE")]
    public void Firebird40PreservesCorrelatedDerivedSource(string join, string tail)
    {
        var sql = "SELECT u.ID, q.ID FROM USERS u " + join +
            " (SELECT v.ID FROM EVENTS v WHERE v.USER_ID = u.ID) q" + tail;
        var parsed = CoreSqlTextParser.ParseQuery(sql, SqlAgentToolType.Firebird, Current);
        var select = Assert.IsType<SelectStatement>(parsed.Statement);
        Assert.True(Assert.IsType<DerivedTableSource>(Assert.Single(select.Joins).Source).IsLateral);
        Assert.Contains(join, Compile(parsed, Current).Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SqlCapabilityStatus.Supported, Capability(Current).Status);
    }

    [Fact]
    public void MissingOrOldSourceAndTargetRemainDenied()
    {
        var parsed = CoreSqlTextParser.ParseQuery(Cross, SqlAgentToolType.Firebird, Current);
        foreach (var profile in new SqlProviderCapabilityProfile?[] { null, Older })
        {
            var sourceError = Assert.Throws<SqlParseException>(() => {
                if (profile is null) CoreSqlTextParser.ParseQuery(Cross, SqlAgentToolType.Firebird);
                else CoreSqlTextParser.ParseQuery(Cross, SqlAgentToolType.Firebird, profile);
            });
            Assert.Contains("select.lateral_derived", sourceError.Message);
            var targetError = Assert.Throws<SqlCompilationException>(() => Compile(parsed, profile));
            Assert.Contains("select.lateral_derived", targetError.Message);
            Assert.Equal(SqlCapabilityStatus.Rejected, Capability(profile).Status);
        }
    }

    [Fact]
    public void CrossProviderLateralRemainsDenied()
    {
        var parsed = CoreSqlTextParser.ParseQuery(Cross, SqlAgentToolType.Firebird, Current);
        var error = Assert.Throws<SqlCompilationException>(() => CoreSqlCompiler.CreateDefault().Compile(
            parsed, SqlAgentToolType.Postgres, new SqlPlanValidationContext("firebird-lateral-cross"),
            new SqlExecutionPlanPolicy(), new SqlProviderCapabilityProfile(SqlAgentToolType.Postgres, new Version(16, 0))));
        Assert.Contains("lateral", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OrdinaryDerivedSourceCannotCapturePrecedingAlias()
    {
        var parsed = CoreSqlTextParser.ParseQuery(Cross.Replace(" LATERAL", ""), SqlAgentToolType.Firebird, Current);
        var error = Assert.Throws<InvalidOperationException>(() => Compile(parsed, Current));
        Assert.Contains("unknown table/alias qualifier", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static CompiledSqlCommand Compile(ParsedStatement parsed, SqlProviderCapabilityProfile? target) =>
        CoreSqlCompiler.CreateDefault().Compile(parsed, SqlAgentToolType.Firebird,
            new SqlPlanValidationContext("firebird-lateral-40"), new SqlExecutionPlanPolicy(), target);

    private static SqlCapability Capability(SqlProviderCapabilityProfile? profile) =>
        Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Firebird, profile).Capabilities,
            item => item.Id == "select.lateral_derived");
}
