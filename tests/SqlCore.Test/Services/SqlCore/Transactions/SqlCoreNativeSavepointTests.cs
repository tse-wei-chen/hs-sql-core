using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Transactions;

public sealed class SqlCoreNativeSavepointTests
{
    private static SqlScriptAnalysisResult Analyze(SqlAgentToolType provider, string sql) =>
        SqlCoreFacade.AnalyzeScript(sql, provider, SqlCatalogState.KnownEmpty(),
            TestContext.Current.CancellationToken);

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, "START TRANSACTION;", "RELEASE SAVEPOINT point1;")]
    [InlineData(SqlAgentToolType.Oracle, "", "")]
    [InlineData(SqlAgentToolType.Firebird, "SET TRANSACTION;", "RELEASE SAVEPOINT point1;")]
    public void RollbackRetainsTheMarkAndNeverClaimsRuntimeProof(
        SqlAgentToolType provider, string begin, string release)
    {
        var report = Analyze(provider,
            $"{begin} SAVEPOINT point1; ROLLBACK WORK TO SAVEPOINT Point1; ROLLBACK TO POINT1; {release} COMMIT;");
        Assert.Empty(report.Diagnostics);
        Assert.True(report.FinalCatalog.IsClosedWorld);
        Assert.Equal(SqlTransactionState.Outside, report.FinalTransaction);
        Assert.All(report.Statements, s =>
        {
            Assert.Equal(SqlScriptStatementKind.Transaction, s.Kind);
            Assert.Equal(SqlScriptParseStatus.Unsupported, s.Syntax.Status);
            Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status);
            Assert.False(s.TransactionProvenance.IsServerRollbackProven);
            Assert.Empty(s.Changes);
        });
        var marks = report.TransactionProvenance.Where(p => p.SavepointName is not null).ToArray();
        Assert.Equal(release.Length == 0 ? 3 : 4, marks.Length);
        Assert.Equal(SqlTransactionControlOperation.Savepoint, marks[0].ControlOperation);
        Assert.Equal(SqlTransactionControlOperation.RollbackToSavepoint, marks[1].ControlOperation);
        Assert.Equal(SqlTransactionControlOperation.RollbackToSavepoint, marks[2].ControlOperation);
        Assert.All(marks, p =>
        {
            Assert.Equal("POINT1", p.SavepointName);
            Assert.Equal(SqlTransactionState.Active, p.TransactionAfter);
        });
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, "BEGIN;")]
    [InlineData(SqlAgentToolType.Oracle, "")]
    [InlineData(SqlAgentToolType.Firebird, "SET TRANSACTION;")]
    public void ReusingANameMovesTheMarkWithoutLeavingAnOlderCopy(SqlAgentToolType provider, string begin)
    {
        var report = Analyze(provider,
            $"{begin} SAVEPOINT a; SAVEPOINT b; SAVEPOINT A; ROLLBACK TO b; ROLLBACK TO a;");
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, report.Statements[^2].Status);
        var missing = report.Statements[^1];
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, missing.Status);
        Assert.Contains(missing.Diagnostics, d => d.Code == "SQL_TRANSACTION_SAVEPOINT_UNKNOWN");
        Assert.Null(missing.TransactionProvenance.SavepointName);
        Assert.Equal(SqlTransactionState.Unknown, report.FinalTransaction);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, "START TRANSACTION;", "RELEASE SAVEPOINT a")]
    [InlineData(SqlAgentToolType.Firebird, "SET TRANSACTION;", "RELEASE SAVEPOINT a ONLY")]
    public void NamedReleasePreservesNewerMarks(SqlAgentToolType provider, string begin, string release)
    {
        var report = Analyze(provider,
            $"{begin} SAVEPOINT a; SAVEPOINT b; {release}; ROLLBACK TO b; COMMIT;");
        Assert.Empty(report.Diagnostics);
        Assert.Equal(SqlTransactionControlOperation.ReleaseSavepoint,
            report.Statements[3].TransactionProvenance.ControlOperation);
        Assert.Equal(SqlTransactionState.Outside, report.FinalTransaction);
    }

    [Fact]
    public void FirebirdRegularReleaseAlsoRemovesNewerMarks()
    {
        var report = Analyze(SqlAgentToolType.Firebird,
            "SET TRANSACTION; SAVEPOINT a; SAVEPOINT b; RELEASE SAVEPOINT a; ROLLBACK TO b;");
        Assert.Contains(report.Statements[^1].Diagnostics, d => d.Code == "SQL_TRANSACTION_SAVEPOINT_UNKNOWN");
        Assert.Equal(SqlTransactionState.Unknown, report.FinalTransaction);
    }

    [Fact]
    public void FirebirdSavepointRollbackRestoresTheCatalogWithoutEndingTheTransaction()
    {
        var report = Analyze(SqlAgentToolType.Firebird,
            "SET TRANSACTION; CREATE TABLE orders(id INTEGER); SAVEPOINT a; " +
            "ALTER TABLE orders ADD note VARCHAR(12); ROLLBACK TO a; COMMIT;");
        Assert.Empty(report.Diagnostics);
        Assert.Equal(2, Assert.Single(report.Statements[3].CatalogAfter.Tables).Columns.Count);
        Assert.Equal(SqlTransactionState.Active, report.Statements[4].TransactionAfter);
        Assert.Equal(SqlTransactionRollbackScope.StaticCatalog, report.Statements[4].TransactionProvenance.RollbackScope);
        Assert.Single(Assert.Single(report.FinalCatalog.Tables).Columns);
        Assert.Equal(SqlTransactionState.Outside, report.FinalTransaction);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Oracle, "NUMBER", "", "")]
    [InlineData(SqlAgentToolType.Firebird, "INTEGER", "SET TRANSACTION;", "RELEASE SAVEPOINT a ONLY;")]
    public void DmlReconciliationUsesTheExactRemainingMark(
        SqlAgentToolType provider, string type, string begin, string release)
    {
        var report = Analyze(provider,
            $"CREATE TABLE orders(id {type}); {begin} SAVEPOINT a; INSERT INTO orders(id) VALUES (1); " +
            $"SAVEPOINT b; {release} INSERT INTO orders(id) VALUES (2); ROLLBACK TO b; COMMIT;");
        Assert.Empty(report.Diagnostics);
        Assert.Equal(2, report.DmlEffectReconciliations.Count);
        var first = report.DmlEffectReconciliations[0];
        var second = report.DmlEffectReconciliations[1];
        Assert.Equal(SqlDmlEffectDisposition.StaticCommitBoundary, first.Disposition);
        Assert.Equal(report.Statements.Count - 1, first.BoundaryStatementIndex);
        Assert.Equal(SqlDmlEffectDisposition.StaticRollbackExpected, second.Disposition);
        Assert.Equal(report.Statements.Count - 2, second.BoundaryStatementIndex);
        Assert.False(second.IsServerRollbackProven);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Firebird, "SAVEPOINT point1")]
    [InlineData(SqlAgentToolType.Firebird, "START TRANSACTION")]
    [InlineData(SqlAgentToolType.Firebird, "SET TRANSACTION; SAVEPOINT a; RELEASE a")]
    [InlineData(SqlAgentToolType.MySQL, "BEGIN; SAVEPOINT a; RELEASE SAVEPOINT a ONLY")]
    [InlineData(SqlAgentToolType.Oracle, "SAVEPOINT a; RELEASE SAVEPOINT a")]
    [InlineData(SqlAgentToolType.Oracle, "SAVEPOINT _invalid")]
    [InlineData(SqlAgentToolType.Oracle, "SAVEPOINT a; ROLLBACK TO SAVEPOINT a EXTRA")]
    public void InvalidGrammarOrMissingTransactionCannotEstablishASnapshot(SqlAgentToolType provider, string sql)
    {
        var report = Analyze(provider, sql);
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, report.Statements[^1].Status);
        Assert.Equal(SqlTransactionState.Unknown, report.FinalTransaction);
        Assert.False(report.FinalCatalog.IsClosedWorld);
        Assert.Null(report.Statements[^1].TransactionProvenance.SavepointName);
    }
}
