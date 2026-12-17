using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteRenameColumnTests
{
    private const string Setup = "CREATE TABLE orders(id INTEGER NOT NULL, note TEXT);" +
        "CREATE INDEX ix_orders_note ON orders(id, note);";
    private const string Rename = "ALTER TABLE orders RENAME COLUMN note TO details;";
    private static readonly SqlProviderCapabilityProfile Current =
        new(SqlAgentToolType.Sqlite, new Version(3, 25));

    [Fact]
    public void ProvenRenamePreservesColumnOrderAndIndexLineage()
    {
        var report = Analyze(Setup + Rename, Current);
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        var statement = report.Statements[2];
        Assert.Equal(SqlCatalogOperation.RenameColumn, Assert.Single(statement.Changes).Operation);
        var before = Assert.Single(statement.CatalogBefore.Tables);
        var after = Assert.Single(statement.CatalogAfter.Tables);
        Assert.Equal("note", before.Columns[1].Name, ignoreCase: true);
        Assert.Equal("details", after.Columns[1].Name, ignoreCase: true);
        Assert.Equal(before.Columns[0].Name, after.Columns[0].Name);
        Assert.Equal(before.Columns[1].TypeName, after.Columns[1].TypeName);
        Assert.Equal(before.Columns[1].Nullable, after.Columns[1].Nullable);
        Assert.Equal(before.Columns.Select(c => c.Name), Assert.Single(before.Indexes).Columns);
        Assert.Equal(after.Columns.Select(c => c.Name), Assert.Single(after.Indexes).Columns);
        Assert.True(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnspecifiedOrOlderRuntimeCannotProveRename()
    {
        foreach (var profile in new SqlProviderCapabilityProfile?[]
                 { null, new(SqlAgentToolType.Sqlite, new Version(3, 24)) })
        {
            var report = Analyze(Setup + Rename, profile);
            Assert.Equal(SqlStatementAnalysisStatus.Unsupported, report.Statements[2].Status);
            Assert.False(report.FinalCatalog.IsClosedWorld);
            Assert.DoesNotContain(report.Statements[2].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }
    }

    [Theory]
    [InlineData("ALTER TABLE orders RENAME COLUMN missing TO details;")]
    [InlineData("ALTER TABLE orders RENAME COLUMN note TO ID;")]
    [InlineData("ALTER TABLE orders RENAME TO renamed;")]
    public void InvalidOrDifferentOperationCannotPublishKnownRename(string sql)
    {
        var report = Analyze(Setup + sql, Current);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, report.Statements[2].Status);
        Assert.DoesNotContain(report.Statements[2].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void UnknownCatalogCannotProveRename()
    {
        var report = SqlCoreFacade.AnalyzeScript(Rename, SqlAgentToolType.Sqlite,
            SqlCatalogState.Unknown(), Current, TestContext.Current.CancellationToken);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, Assert.Single(report.Statements).Status);
        Assert.False(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnprovenIdentifiersAndConstraintDependenciesRemainDenied()
    {
        foreach (var sql in new[]
        {
            Setup + "ALTER TABLE orders RENAME COLUMN note TO \"détail\";",
            Setup + "ALTER TABLE main.orders RENAME COLUMN note TO details;",
            "CREATE TABLE orders(id INTEGER UNIQUE, note TEXT);" + Rename
        })
        {
            var statement = Analyze(sql, Current).Statements.Last();
            Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, statement.Status);
            Assert.DoesNotContain(statement.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }
    }

    private static SqlScriptAnalysisResult Analyze(string sql, SqlProviderCapabilityProfile? profile) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), profile, TestContext.Current.CancellationToken);
}
