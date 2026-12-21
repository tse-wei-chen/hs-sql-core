using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreFirebirdNaturalJoinTests
{
    private const string Sql = "SELECT ID, LVAL, RVAL FROM LEFT_ROWS NATURAL LEFT JOIN RIGHT_ROWS";
    private static readonly SqlProviderCapabilityProfile Current = Profile("3", "3");

    [Fact]
    public void ExplicitDialect3PreservesNativeJoinAndEvidence()
    {
        var parsed = SqlDocument.ParseQuery(Sql, SqlAgentToolType.Firebird, Current);
        var join = Assert.Single(Assert.IsType<S.Statement.QueryStatement>(parsed.Syntax).Item.Head.Joins);
        Assert.True(join.IsNaturalJoin);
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
        var parsed = SqlDocument.ParseQuery(Sql, SqlAgentToolType.Firebird, Current);
        foreach (var profile in new SqlProviderCapabilityProfile?[]
                 { null, Profile("1", "3"), Profile("3", "1"), Profile("3", null), Profile("3", "3", new Version(4, 0)) })
        {
            var sourceError = Assert.Throws<SqlParseException>(() => {
                if (profile is null) SqlDocument.ParseQuery(Sql, SqlAgentToolType.Firebird);
                else SqlDocument.ParseQuery(Sql, SqlAgentToolType.Firebird, profile);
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
        var firebird = SqlDocument.ParseQuery(Sql, SqlAgentToolType.Firebird, Current);
        var postgres = SqlDocument.ParseQuery(Sql, SqlAgentToolType.Postgres);
        Assert.Throws<SqlCompilationException>(() => Compile(postgres, Current));
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(firebird, SqlAgentToolType.Postgres, new SqlPlanValidationContext("natural-cross"), new SqlExecutionPlanPolicy(), TestContext.Current.CancellationToken));
    }

    private static SqlProviderCapabilityProfile Profile(string database, string? client, Version? version = null)
    {
        var settings = new Dictionary<string, string> { ["DATABASE_SQL_DIALECT"] = database, ["irrelevant"] = "excluded" };
        if (client is not null) settings["CLIENT_SQL_DIALECT"] = client;
        return new(SqlAgentToolType.Firebird, version ?? new Version(5, 0), new HashSet<string>(), settings);
    }

    private static CompiledSqlCommand Compile(SqlDocument parsed, SqlProviderCapabilityProfile? target) =>
        SqlCoreFacade.CompileQuery(parsed, SqlAgentToolType.Firebird,
            new SqlPlanValidationContext("firebird-natural-dialect3"), new SqlExecutionPlanPolicy(), target);

    private static SqlCapability Capability(SqlProviderCapabilityProfile? profile) =>
        Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Firebird, profile).Capabilities,
            item => item.Id == "join.natural");
}
