using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class CoreMutationInspectionTests
{
    [Theory]
    [InlineData("INSERT INTO users (id) VALUES (1)", SqlInsertSourceKind.Values, false)]
    [InlineData("INSERT INTO users (id) SELECT id FROM source_users", SqlInsertSourceKind.Query, false)]
    [InlineData("INSERT INTO users (id) VALUES (1) ON CONFLICT (id) DO NOTHING", SqlInsertSourceKind.Values, true)]
    public void GetMutationFacts_InsertInputAndConflictAreIndependent(string sql, SqlInsertSourceKind input, bool conflict)
    {
        var facts = SqlCoreInspection.GetMutationFacts(sql, SqlAgentToolType.Postgres, null);
        var parsed = CoreSqlTextParser.ParseDml(sql, SqlAgentToolType.Postgres);
        var legacy = SqlCoreInspection.GetMutationFacts(parsed);

        Assert.Equal(SqlStatementKind.Insert, facts.Kind);
        Assert.Equal(input, facts.InsertSource);
        Assert.Equal(conflict, facts.HasConflict);
        Assert.Equal(facts.Kind, legacy.Kind);
        Assert.Equal(facts.InsertSource, legacy.InsertSource);
        Assert.Equal(facts.HasConflict, legacy.HasConflict);
    }

    [Fact]
    public void GetMutationFacts_DefaultValuesUsesNativeInspectionWithoutExtendingLegacyAst()
    {
        const string sql = "INSERT INTO users DEFAULT VALUES";
        var facts = SqlCoreInspection.GetMutationFacts(sql, SqlAgentToolType.Postgres, null);

        Assert.Equal(SqlStatementKind.Insert, facts.Kind);
        Assert.Equal(SqlInsertSourceKind.DefaultValues, facts.InsertSource);
        Assert.False(facts.HasConflict);
        Assert.Throws<HsSqlAgent.SqlCore.SqlParsing.SqlParseException>(() =>
            CoreSqlTextParser.ParseDml(sql, SqlAgentToolType.Postgres));
    }

    [Theory]
    [InlineData("UPDATE users SET id = 1 WHERE id = 2", SqlStatementKind.Update)]
    [InlineData("DELETE FROM users WHERE id = 1", SqlStatementKind.Delete)]
    public void GetMutationFacts_NonInsertDoesNotInventInsertFacts(string sql, SqlStatementKind kind)
    {
        var facts = SqlCoreInspection.GetMutationFacts(sql, SqlAgentToolType.Postgres, null);
        Assert.Equal(kind, facts.Kind);
        Assert.Equal(SqlInsertSourceKind.NotInsert, facts.InsertSource);
        Assert.False(facts.HasConflict);
    }

    [Fact]
    public void GetMutationFacts_QueryIsNotAMutation()
    {
        Assert.Throws<ArgumentException>(() =>
            SqlCoreInspection.GetMutationFacts("SELECT 1", SqlAgentToolType.Postgres, null));
    }
}
