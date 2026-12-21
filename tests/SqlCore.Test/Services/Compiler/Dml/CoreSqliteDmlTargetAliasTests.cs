using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Dml;

public sealed class CoreSqliteDmlTargetAliasTests
{
    private static SqlProviderCapabilityProfile Profile() =>
        new(SqlAgentToolType.Sqlite, new Version(3, 35));

    [Theory]
    [InlineData(SqlAgentToolType.Sqlite, "UPDATE users AS u SET name = 'Alice' WHERE u.id = 1", SqlStatementKind.Update)]
    [InlineData(SqlAgentToolType.Sqlite, "DELETE FROM users AS u WHERE u.id = 1", SqlStatementKind.Delete)]
    [InlineData(SqlAgentToolType.Postgres, "UPDATE users AS u SET name = 'Alice' WHERE u.id = 1", SqlStatementKind.Update)]
    [InlineData(SqlAgentToolType.Firebird, "DELETE FROM users AS u WHERE u.id = 1", SqlStatementKind.Delete)]
    public void AliasIsBoundAndRenderedWithoutChangingMutationScope(
        SqlAgentToolType source, string sql, SqlStatementKind kind)
    {
        var profile = Profile();
        var parsed = SqlDocument.ParseDml(sql, source,
            source == SqlAgentToolType.Sqlite ? profile : null);
        var command = SqlCoreFacade.CompileDml(parsed, SqlAgentToolType.Sqlite,
            new SqlPlanValidationContext("sqlite-target-alias"), targetProfile: profile, policy: null, conflictTargetAssurance: null);
        Assert.Equal(kind, command.Kind);
        Assert.Contains(" AS ", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Alice", command.Sql, StringComparison.Ordinal);
        Assert.NotEmpty(command.Parameters);
    }

    [Theory]
    [InlineData("UPDATE users AS u SET name = 'Alice' WHERE users.id = 1")]
    [InlineData("DELETE FROM users AS u WHERE missing.id = 1")]
    public void InvalidQualifierCannotBypassTargetAliasBinding(string sql)
    {
        var error = Assert.ThrowsAny<Exception>(() =>
        {
            var parsed = SqlDocument.ParseDml(sql, SqlAgentToolType.Sqlite, Profile());
            SqlCoreFacade.CompileDml(parsed, SqlAgentToolType.Sqlite,
                new SqlPlanValidationContext("sqlite-target-alias-negative"), targetProfile: Profile(), policy: null, conflictTargetAssurance: null);
        });
        Assert.DoesNotContain("dml.target_alias", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UPDATE users u SET name = 'Alice' WHERE u.id = 1")]
    [InlineData("DELETE FROM users u WHERE u.id = 1")]
    public void SQLiteRequiresExplicitAs(string sql) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseDml(sql, SqlAgentToolType.Sqlite, Profile()));

    [Fact]
    public void VersionEvidenceIsRequiredOnEachSide()
    {
        const string sql = "DELETE FROM users AS u WHERE u.id = 1";
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseDml(sql, SqlAgentToolType.Sqlite));
        var parsed = SqlDocument.ParseDml(sql, SqlAgentToolType.Postgres);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileDml(parsed, SqlAgentToolType.Sqlite, new SqlPlanValidationContext("sqlite-alias-no-version"), TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("UPDATE users AS u SET name = 'Alice' WHERE u.id = 1 RETURNING id")]
    [InlineData("UPDATE users AS u SET name = p.name FROM profiles p WHERE u.id = p.id")]
    [InlineData("DELETE FROM users AS u WHERE u.id = 1 RETURNING id")]
    public void SourceAliasCompositionWithoutProofRemainsRejected(string sql)
    {
        var error = Assert.Throws<SqlParseException>(() =>
            SqlDocument.ParseDml(sql, SqlAgentToolType.Sqlite, Profile()));
        Assert.Contains("dml.target_alias", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UPDATE users AS u SET name = 'Alice' WHERE u.id = 1 RETURNING u.id", "dml.returning.expression")]
    [InlineData("UPDATE users AS u SET name = p.name FROM profiles p WHERE u.id = p.id", "dml.update.from")]
    public void CrossProviderAliasCompositionRetainsEarlierNativeOnlyFence(string sql, string capability)
    {
        var parsed = SqlDocument.ParseDml(sql, SqlAgentToolType.Postgres);
        var error = Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileDml(
            parsed, SqlAgentToolType.Sqlite, new SqlPlanValidationContext("sqlite-alias-composition"),
            targetProfile: Profile(), policy: null, conflictTargetAssurance: null));
        Assert.Contains(capability, error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("native-only", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProvenSqliteTargetPublishesAliasCapability()
    {
        var capability = Assert.Single(SqlCapabilityMatrix.ForProvider(SqlAgentToolType.Sqlite, Profile()).Capabilities,
            c => c.Id == "dml.target_alias");
        Assert.NotEqual(SqlCapabilityStatus.Rejected, capability.Status);
    }
}
