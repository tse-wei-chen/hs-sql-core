using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteConditionalDropIndexTests
{
    private static SqlScriptAnalysisResult Analyze(string sql, SqlCatalogState? catalog = null) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            catalog ?? SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);

    [Fact]
    public void ExistingStandaloneIndexIsRemovedAndSecondDropIsNoOp()
    {
        var report = Analyze("CREATE TABLE orders(id INTEGER);" +
            "CREATE INDEX ix_id ON orders(id);" +
            "DROP INDEX IF EXISTS ix_id; DROP INDEX IF EXISTS ix_id;");
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        Assert.Equal(SqlCatalogOperation.DropIndex, Assert.Single(report.Statements[2].Changes).Operation);
        Assert.Empty(report.Statements[3].Changes);
        Assert.Same(report.Statements[3].CatalogBefore, report.Statements[3].CatalogAfter);
        Assert.Empty(Assert.Single(report.FinalCatalog.Tables).Indexes);
        Assert.True(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnknownCatalogCannotProveNoOp()
    {
        var statement = Assert.Single(Analyze("DROP INDEX IF EXISTS ix_unknown;",
            SqlCatalogState.Unknown()).Statements);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, statement.Status);
        Assert.DoesNotContain(statement.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void ImplicitConstraintIndexCannotBeDroppedOrProvenAbsent()
    {
        var report = Analyze("CREATE TABLE orders(id INTEGER UNIQUE);" +
            "DROP INDEX IF EXISTS sqlite_autoindex_orders_1;");
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, report.Statements[0].Status);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, report.Statements[1].Status);
        Assert.DoesNotContain(report.Statements[1].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void QualifiedNamespaceRemainsUnproven()
    {
        var statement = Assert.Single(Analyze("DROP INDEX IF EXISTS aux.ix_id;").Statements);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, statement.Status);
        Assert.DoesNotContain(statement.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }
}
