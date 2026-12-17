using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteBeginModeTests
{
    [Theory]
    [InlineData("BEGIN DEFERRED")]
    [InlineData("BEGIN IMMEDIATE TRANSACTION")]
    [InlineData("BEGIN EXCLUSIVE")]
    public void ExplicitBeginModesPreserveSavepointAndCommitBoundaries(string begin)
    {
        var report = Analyze(begin + "; CREATE TABLE orders(id INTEGER);" +
            "SAVEPOINT s; ALTER TABLE orders ADD COLUMN note TEXT;" +
            "ROLLBACK TO s; RELEASE s; COMMIT;");
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        Assert.Equal(SqlTransactionState.Active, report.Statements[0].TransactionAfter);
        Assert.Equal(SqlTransactionState.Active, report.Statements[4].TransactionAfter);
        Assert.Equal(SqlTransactionState.Outside, report.FinalTransaction);
        Assert.Equal("ID", Assert.Single(Assert.Single(report.FinalCatalog.Tables).Columns).Name);
        Assert.True(report.FinalCatalog.IsClosedWorld);
        Assert.False(report.IsCompositionExecutionProof);
    }

    [Fact]
    public void ExplicitModeDoesNotMakeNestedBeginLegal()
    {
        var report = Analyze("BEGIN IMMEDIATE; BEGIN EXCLUSIVE; ROLLBACK;");
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, report.Statements[0].Status);
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, report.Statements[1].Status);
        Assert.Equal(SqlTransactionState.Unknown, report.FinalTransaction);
        Assert.False(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnmodeledModifiersAndOtherDialectsRemainDenied()
    {
        foreach (var (dialect, sql) in new[]
        {
            (SqlAgentToolType.Sqlite, "BEGIN IMMEDIATE EXCLUSIVE;"),
            (SqlAgentToolType.Postgres, "BEGIN IMMEDIATE;"),
            (SqlAgentToolType.MySQL, "BEGIN EXCLUSIVE;")
        })
        {
            var report = SqlCoreFacade.AnalyzeScript(sql, dialect, SqlCatalogState.KnownEmpty(),
                TestContext.Current.CancellationToken);
            Assert.Equal(SqlStatementAnalysisStatus.Unsupported, Assert.Single(report.Statements).Status);
            Assert.False(report.FinalCatalog.IsClosedWorld);
            Assert.False(report.IsCompositionExecutionProof);
        }
    }

    private static SqlScriptAnalysisResult Analyze(string sql) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
}
