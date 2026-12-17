using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteCatalogIdentifierTests
{
    [Fact]
    public void DistinctNonAsciiNamesRemainDistinctWhileAsciiCaseFolds()
    {
        var report = Analyze("CREATE TABLE orders(\"ä\" INTEGER, \"Ä\" INTEGER, item TEXT);" +
            "SELECT orders.\"ä\", orders.\"Ä\", orders.ITEM FROM ORDERS;");
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, report.Statements[0].Status);
        Assert.Equal(new[] { "ä", "Ä", "ITEM" }, Assert.Single(report.FinalCatalog.Tables).Columns.Select(c => c.Name));
        Assert.Equal(SqlCatalogBindingStatus.Verified, report.Statements[1].NameBinding);
        Assert.True(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void DifferentUnicodeTableCannotPublishKnownDrop()
    {
        var report = Analyze("CREATE TABLE \"ä\"(id INTEGER); DROP TABLE \"Ä\";");
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, report.Statements[0].Status);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, report.Statements[1].Status);
        Assert.DoesNotContain(report.Statements[1].Changes,
            c => c.Operation == SqlCatalogOperation.DropTable && c.Certainty == SqlCatalogKnowledge.Known);
        Assert.Equal("ä", Assert.Single(report.Statements[1].CatalogBefore.Tables).Name);
    }

    [Theory]
    [InlineData("SELECT orders.\"Ä\" FROM orders;")]
    [InlineData("UPDATE orders SET \"Ä\" = 1;")]
    public void DifferentUnicodeColumnCannotAcquireNameBindingProof(string sql)
    {
        var report = Analyze("CREATE TABLE orders(\"ä\" INTEGER);" + sql);
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, report.Statements[0].Status);
        Assert.NotEqual(SqlCatalogBindingStatus.Verified, report.Statements[1].NameBinding);
        Assert.False(report.IsCompositionExecutionProof);
    }

    [Fact]
    public void ConditionalDropDoesNotConfuseUnicodeIndexNames()
    {
        var report = Analyze("CREATE TABLE orders(id INTEGER); CREATE INDEX \"ä\" ON orders(id);" +
            "DROP INDEX IF EXISTS \"Ä\";");
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        Assert.Empty(report.Statements[2].Changes);
        Assert.Equal("ä", Assert.Single(Assert.Single(report.FinalCatalog.Tables).Indexes).Name);
    }

    private static SqlScriptAnalysisResult Analyze(string sql) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
}
