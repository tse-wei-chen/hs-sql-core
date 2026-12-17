using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Enums;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class CoreFirebirdNaturalJoinTests
{
    private const string Sql = "SELECT ID, LVAL, RVAL FROM LEFT_ROWS NATURAL LEFT JOIN RIGHT_ROWS";
    private static readonly SqlProviderCapabilityProfile Current = Profile("3", "3");

    [Fact]
    public void ExplicitDialect3PreservesNativeJoinAndEvidence()
    {
        var parsed = CoreSqlTextParser.ParseQuery(Sql, SqlAgentToolType.Firebird, Current);
        var join = Assert.Single(Assert.IsType<SelectStatement>(parsed.Statement).Joins);
        Assert.True(join.IsNatural);
        var command = Compile(parsed, Current);
        Assert.Contains("NATURAL LEFT JOIN", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(SqlCapabilityStatus.Supported, Capability(Current).Status);
        var evidence = Assert.IsType<SqlCompileEvidence>(command.CompileEvidence);
        foreach (var side in new[] { evidence.SourceProfile, evidence.TargetProfile })
        {
            Assert.Contains(side.SessionSettings, setting => setting.Name == "DATABASE_SQL_DIALECT" && setting.Value == "3");
            Assert.Contains(side.SessionSettings, setting => setting.Name == "CLIENT_SQL_DIALECT" && setting.Value == "3");
            Assert.Equal(2, side.SessionSettings.Length);
        }
    }

    [Fact]
    public void MissingOrLegacyDialectFactsFailClosedOnEitherSide()
    {
        var parsed = CoreSqlTextParser.ParseQuery(Sql, SqlAgentToolType.Firebird, Current);
        foreach (var profile in new SqlProviderCapabilityProfile?[]
                 { null, Profile("1", "3"), Profile("3", "1"), Profile("3", null), Profile("3", "3", new Version(4, 0)) })
        {
            var sourceError = Assert.Throws<SqlParseException>(() => {
                if (profile is null) CoreSqlTextParser.ParseQuery(Sql, SqlAgentToolType.Firebird);
                else CoreSqlTextParser.ParseQuery(Sql, SqlAgentToolType.Firebird, profile);
            });
            Assert.Contains("join.natural", sourceError.Message);
            var targetError = Assert.Throws<SqlCompilationException>(() => Compile(parsed, profile));
            Assert.Contains("join.natural", targetError.Message);
            Assert.Equal(SqlCapabilityStatus.Rejected, Capability(profile).Status);
        }
    }

    [Fact]
    public void CrossProviderNativeNaturalJoinRemainsDenied()
    {
        var firebird = CoreSqlTextParser.ParseQuery(Sql, SqlAgentToolType.Firebird, Current);
        var postgres = CoreSqlTextParser.ParseQuery(Sql, SqlAgentToolType.Postgres);
        Assert.Throws<SqlCompilationException>(() => Compile(postgres, Current));
        Assert.Throws<SqlCompilationException>(() => CoreSqlCompiler.CreateDefault().Compile(
            firebird, SqlAgentToolType.Postgres, new SqlPlanValidationContext("natural-cross"),
            new SqlExecutionPlanPolicy()));
    }

    private static SqlProviderCapabilityProfile Profile(string database, string? client, Version? version = null)
    {
        var settings = new Dictionary<string, string> { ["DATABASE_SQL_DIALECT"] = database, ["irrelevant"] = "excluded" };
        if (client is not null) settings["CLIENT_SQL_DIALECT"] = client;
        return new(SqlAgentToolType.Firebird, version ?? new Version(5, 0), new HashSet<string>(), settings);
    }

    private static CompiledSqlCommand Compile(ParsedStatement parsed, SqlProviderCapabilityProfile? target) =>
        CoreSqlCompiler.CreateDefault().Compile(parsed, SqlAgentToolType.Firebird,
            new SqlPlanValidationContext("firebird-natural-dialect3"), new SqlExecutionPlanPolicy(), target);

    private static SqlCapability Capability(SqlProviderCapabilityProfile? profile) =>
        Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Firebird, profile).Capabilities,
            item => item.Id == "join.natural");
}
