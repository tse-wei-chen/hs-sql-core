using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Dialects.Firebird.Contracts;

public sealed class SqlCoreFirebirdRenameColumnTests
{
    private static readonly SqlProviderCapabilityProfile Current =
        new(SqlAgentToolType.Firebird, new Version(5, 0));
    private const string Setup = "CREATE TABLE orders(id INTEGER NOT NULL, note VARCHAR(32));" +
        "CREATE INDEX ix_orders_note ON orders(id, note);";
    private const string Rename = "ALTER TABLE orders ALTER COLUMN note TO details;";

    [Theory]
    [InlineData("ALTER TABLE orders ALTER COLUMN note TO details;")]
    [InlineData("ALTER TABLE orders ALTER note TO details;")]
    public void NativeRenamePreservesColumnAndOrderedIndexLineage(string rename)
    {
        var result = Analyze(Setup + rename);
        Assert.Empty(result.Diagnostics);
        Assert.All(result.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        var statement = result.Statements[2];
        Assert.Equal(SqlCatalogOperation.RenameColumn, Assert.Single(statement.Changes).Operation);
        var before = Assert.Single(statement.CatalogBefore.Tables);
        var after = Assert.Single(statement.CatalogAfter.Tables);
        Assert.Equal(new[] { "ID", "NOTE" }, before.Columns.Select(c => c.Name));
        Assert.Equal(new[] { "ID", "DETAILS" }, after.Columns.Select(c => c.Name));
        Assert.Equal(before.Columns[1].TypeName, after.Columns[1].TypeName);
        Assert.Equal(before.Columns[1].Nullable, after.Columns[1].Nullable);
        Assert.Equal(new[] { "ID", "NOTE" }, Assert.Single(before.Indexes).Columns);
        Assert.Equal(new[] { "ID", "DETAILS" }, Assert.Single(after.Indexes).Columns);
        Assert.True(result.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void ConstraintDependentColumnCannotGainKnownRenameProof()
    {
        var result = Analyze("CREATE TABLE orders(id INTEGER NOT NULL, note VARCHAR(32)," +
            " CONSTRAINT uq_orders_note UNIQUE(note));" + Rename);
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, result.Statements[0].Status);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, result.Statements[1].Status);
        Assert.DoesNotContain(result.Statements[1].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Theory]
    [InlineData("ALTER TABLE orders ALTER COLUMN missing TO details;")]
    [InlineData("ALTER TABLE orders ALTER COLUMN note TO id;")]
    [InlineData("ALTER TABLE orders ALTER COLUMN note TYPE INTEGER;")]
    [InlineData("ALTER TABLE orders RENAME COLUMN note TO details;")]
    public void OtherOrInvalidFormsCannotPublishRename(string sql)
    {
        var result = Analyze(Setup + sql);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, result.Statements[2].Status);
        Assert.DoesNotContain(result.Statements[2].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void MissingOrOlderVersionAndOpenWorldRemainDenied()
    {
        foreach (var profile in new SqlProviderCapabilityProfile?[]
                 { null, new(SqlAgentToolType.Firebird, new Version(4, 0)) })
        {
            var result = SqlCoreFacade.AnalyzeScript(Setup + Rename, SqlAgentToolType.Firebird,
                SqlCatalogState.KnownEmpty(), profile, TestContext.Current.CancellationToken);
            Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, result.Statements[2].Status);
            Assert.DoesNotContain(result.Statements[2].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }

        var unknown = SqlCoreFacade.AnalyzeScript(Rename, SqlAgentToolType.Firebird,
            SqlCatalogState.Unknown(), Current, TestContext.Current.CancellationToken);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, Assert.Single(unknown.Statements).Status);
        Assert.False(unknown.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnprovenNamesAndNamespaceCannotPublishKnownRename()
    {
        foreach (var sql in new[]
        {
            Setup + "ALTER TABLE orders ALTER note TO \"mixedCase\";",
            Setup + "ALTER TABLE orders ALTER note TO \"détail\";",
            Setup + "ALTER TABLE orders ALTER note TO " + new string('A', 64) + ";",
            Setup + "ALTER TABLE app.orders ALTER note TO details;"
        })
        {
            var statement = Analyze(sql).Statements.Last();
            Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, statement.Status);
            Assert.DoesNotContain(statement.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }
    }

    private static SqlScriptAnalysisResult Analyze(string sql) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Firebird,
            SqlCatalogState.KnownEmpty(), Current, TestContext.Current.CancellationToken);
}
