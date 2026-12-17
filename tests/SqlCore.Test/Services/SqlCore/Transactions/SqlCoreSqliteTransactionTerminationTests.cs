using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteTransactionTerminationTests
{
    [Theory]
    [InlineData("END")]
    [InlineData("END TRANSACTION")]
    public void NativeEndAliasCommitsCatalogSnapshot(string end)
    {
        var report = Analyze("BEGIN; CREATE TABLE orders(id INTEGER);" + end + ";");
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        Assert.Equal(SqlScriptStatementKind.Transaction, report.Statements[2].Syntax.Kind);
        Assert.Equal(SqlTransactionState.Outside, report.FinalTransaction);
        Assert.True(report.FinalCatalog.IsClosedWorld);
        Assert.Single(report.FinalCatalog.Tables);
        Assert.False(report.IsCompositionExecutionProof);
    }

    [Theory]
    [InlineData("ROLLBACK TRANSACTION TO s")]
    [InlineData("ROLLBACK TRANSACTION TO SAVEPOINT s")]
    public void NativeRollbackToAliasRetainsOuterTransaction(string rollback)
    {
        var report = Analyze("BEGIN; CREATE TABLE orders(id INTEGER); SAVEPOINT s;" +
            "ALTER TABLE orders ADD COLUMN note TEXT;" + rollback + "; RELEASE s; COMMIT;");
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        Assert.Equal(SqlTransactionState.Active, report.Statements[4].TransactionAfter);
        Assert.Equal(SqlTransactionState.Outside, report.FinalTransaction);
        Assert.Equal("ID", Assert.Single(Assert.Single(report.FinalCatalog.Tables).Columns).Name);
        Assert.True(report.FinalCatalog.IsClosedWorld);
        Assert.False(report.IsCompositionExecutionProof);
    }

    [Theory]
    [InlineData("", "BEGIN WORK")]
    [InlineData("", "START TRANSACTION")]
    [InlineData("BEGIN;", "COMMIT WORK")]
    [InlineData("BEGIN;", "ROLLBACK WORK")]
    public void NonNativeTransactionSpellingsCannotPublishKnownState(string prefix, string command)
    {
        var report = Analyze(prefix + command + ";");
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, report.Statements.Last().Status);
        Assert.Equal(SqlTransactionState.Unknown, report.FinalTransaction);
        Assert.False(report.FinalCatalog.IsClosedWorld);
        Assert.False(report.IsCompositionExecutionProof);
    }

    [Fact]
    public void MissingSavepointCannotMintRestoredSnapshot()
    {
        var report = Analyze("BEGIN; ROLLBACK TRANSACTION TO SAVEPOINT missing;");
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, report.Statements[1].Status);
        Assert.Equal(SqlTransactionState.Unknown, report.FinalTransaction);
        Assert.False(report.FinalCatalog.IsClosedWorld);
    }

    private static SqlScriptAnalysisResult Analyze(string sql) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
}
