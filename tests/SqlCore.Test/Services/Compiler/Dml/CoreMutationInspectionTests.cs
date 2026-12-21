using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Dml;

public sealed class CoreMutationInspectionTests
{
    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "UPDATE inventory AS t SET qty = 1 FROM staging AS s WHERE t.id = s.id AND s.site = t.site")]
    [InlineData(SqlAgentToolType.Postgres, "DELETE FROM inventory AS t USING staging AS s WHERE t.id = s.id AND s.site = t.site")]
    [InlineData(SqlAgentToolType.MsSqlServer, "MERGE INTO dbo.inventory AS t USING (VALUES (7,2)) AS s (id,site) ON t.id = s.id AND s.site = t.site WHEN MATCHED THEN DELETE;")]
    public void CompositeMatchRetainsQualifiedPairsInOrder(SqlAgentToolType dialect, string sql)
    {
        var facts = SqlCoreInspection.GetMutationFacts(sql, dialect, null);
        Assert.Equal(1, facts.MatchSourceCount);
        var legacy = SqlCoreInspection.GetMutationFacts(SqlDocument.ParseDml(sql, dialect));
        Assert.Equivalent(facts.MatchEqualities, legacy.MatchEqualities, strict: true);
        Assert.Equal(new[] { "t.id=s.id", "s.site=t.site" }, facts.MatchEqualities.Select(p =>
            $"{p.LeftQualifier}.{p.LeftColumn}={p.RightQualifier}.{p.RightColumn}"));
    }

    [Fact]
    public void DisjunctionDoesNotEstablishMandatoryMatch()
    {
        var facts = SqlCoreInspection.GetMutationFacts(
            "DELETE FROM inventory AS t USING staging AS s WHERE t.id = s.id OR t.site = s.site",
            SqlAgentToolType.Postgres, null);
        Assert.Empty(facts.MatchEqualities);
    }

    [Theory]
    [InlineData("INSERT INTO users (id) VALUES (1)", SqlInsertSourceKind.Values, false)]
    [InlineData("INSERT INTO users (id) SELECT id FROM source_users", SqlInsertSourceKind.Query, false)]
    [InlineData("INSERT INTO users (id) VALUES (1) ON CONFLICT (id) DO NOTHING", SqlInsertSourceKind.Values, true)]
    public void GetMutationFacts_InsertInputAndConflictAreIndependent(string sql, SqlInsertSourceKind input, bool conflict)
    {
        var facts = SqlCoreInspection.GetMutationFacts(sql, SqlAgentToolType.Postgres, null);
        var parsed = SqlDocument.ParseDml(sql, SqlAgentToolType.Postgres);
        var legacy = SqlCoreInspection.GetMutationFacts(parsed);

        Assert.Equal(SqlStatementKind.Insert, facts.Kind);
        Assert.Equal(input, facts.InsertSource);
        Assert.Equal(conflict, facts.HasConflict);
        Assert.Equal(facts.Kind, legacy.Kind);
        Assert.Equal(facts.InsertSource, legacy.InsertSource);
        Assert.Equal(facts.HasConflict, legacy.HasConflict);
    }

    [Fact]
    public void GetMutationFacts_DefaultValuesMatchesDocumentInspection()
    {
        const string sql = "INSERT INTO users DEFAULT VALUES";
        var facts = SqlCoreInspection.GetMutationFacts(sql, SqlAgentToolType.Postgres, null);

        Assert.Equal(SqlStatementKind.Insert, facts.Kind);
        Assert.Equal(SqlInsertSourceKind.DefaultValues, facts.InsertSource);
        Assert.False(facts.HasConflict);
        var parsed = SqlDocument.ParseDml(sql, SqlAgentToolType.Postgres);
        Assert.True(Assert.IsType<S.Statement.InsertStatement>(parsed.Syntax).Item.Input.IsDefaultValues);
        Assert.Equal(facts.InsertSource, SqlCoreInspection.GetMutationFacts(parsed).InsertSource);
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
    public void GetMutationFacts_MergeRetainsItsOwnStatementKind()
    {
        const string sql = "MERGE INTO dbo.inventory AS t USING (VALUES (7)) AS s (id) "
            + "ON t.id = s.id WHEN MATCHED THEN DELETE;";
        var facts = SqlCoreInspection.GetMutationFacts(sql, SqlAgentToolType.MsSqlServer, null);
        var legacy = SqlCoreInspection.GetMutationFacts(SqlDocument.ParseDml(sql, SqlAgentToolType.MsSqlServer));

        Assert.Equal(SqlStatementKind.Merge, facts.Kind);
        Assert.Equal(SqlInsertSourceKind.NotInsert, facts.InsertSource);
        Assert.False(facts.HasConflict);
        Assert.Equal(facts.Kind, legacy.Kind);
        Assert.Equal(facts.InsertSource, legacy.InsertSource);
        Assert.Equal(facts.HasConflict, legacy.HasConflict);
    }

    [Fact]
    public void GetMutationFacts_RetargetedDocumentRetainsInsertKind()
    {
        var parsed = SqlDocument.ParseDml("INSERT INTO users (id) VALUES (1)", SqlAgentToolType.Postgres);
        var updated = parsed.WithMutationTarget("accounts");
        Assert.Null(updated.SourceText);
        Assert.Contains("INSERT", parsed.SourceText!);

        var facts = SqlCoreInspection.GetMutationFacts(updated);

        Assert.Equal(SqlStatementKind.Insert, facts.Kind);
        Assert.Equal(SqlInsertSourceKind.Values, facts.InsertSource);
        Assert.False(facts.HasConflict);
    }

    [Fact]
    public void GetMutationFacts_QueryIsNotAMutation()
    {
        Assert.Throws<ArgumentException>(() =>
            SqlCoreInspection.GetMutationFacts("SELECT 1", SqlAgentToolType.Postgres, null));
    }

    [Fact]
    public void JoinedPreview_PreservesPredicateAndDistinctCompositeIdentity()
    {
        const string sql = "DELETE FROM inventory AS t USING staging AS s WHERE t.id = s.id AND t.site = s.site";
        var source = SqlDocument.ParseDml(sql, SqlAgentToolType.Postgres);
        var resolved = source.WithMutationTarget("warehouse", "inventory");
        var deletion = Assert.IsType<S.Statement.DeleteStatement>(resolved.Syntax).Item;
        Assert.Equal(sql, source.SourceText);
        Assert.Single(Assert.IsType<S.Statement.DeleteStatement>(source.Syntax).Item.Target.Parts);
        Assert.Null(resolved.SourceText);
        Assert.Throws<ArgumentException>(() => resolved.SelectMutationRows([], 11));

        var preview = resolved.SelectMutationRows(["id", "site"], 11);
        var query = Assert.IsType<S.Statement.QueryStatement>(preview.Syntax).Item;
        Assert.Equal(11, query.Limit!.Value.Value);
        Assert.True(query.Head.Distinct);
        Assert.True(Assert.Single(query.Head.Joins).IsCrossJoin);
        Assert.Same(deletion.Where, query.Head.Where);
        Assert.Equal(["t.id", "t.site"], query.Head.Projection.Select(item =>
            string.Join(".", Assert.IsType<S.Expr.Column>(item.Expression).Item.Parts.Select(p => p.Value))).ToArray());
        Assert.Null(preview.SourceText);
    }

    [Fact]
    public void DerivedQueries_RequireMatchingShapeAndSafeMetadata()
    {
        var insert = SqlDocument.ParseDml(
            "INSERT INTO users (id) SELECT id FROM staging WHERE id = 9", SqlAgentToolType.Postgres);
        Assert.Throws<ArgumentException>(() => insert.WithMutationTarget("a\0b"));
        Assert.Throws<ArgumentException>(() => insert.WithMutationTarget());
        Assert.Throws<ArgumentException>(() => insert.SelectInsertSource(["id", "extra"]));
        var preview = insert.SelectInsertSource(["user.id"]);
        var query = Assert.IsType<S.Statement.QueryStatement>(preview.Syntax).Item;
        var alias = Assert.Single(query.Head.Projection).Alias!.Value;
        Assert.Equal("user.id", alias.Value);
        Assert.True(alias.WasQuoted);
        Assert.NotNull(query.Head.Where);
        Assert.Throws<InvalidOperationException>(() => preview.WithMutationTarget("users"));
        Assert.Throws<InvalidOperationException>(() => preview.SelectByIntegerKey(["id"], "id", 1, 1));
    }
}
