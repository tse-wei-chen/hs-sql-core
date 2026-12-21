using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Microsoft.Data.Sqlite;
using Xunit;

namespace SqlCore.Integration.Test.Services.SqlCore.Dialects.Sqlite.Live;

public sealed class SqlCoreSqliteTransactionTerminationLiveTests
{
    [Theory]
    [InlineData("ROLLBACK TRANSACTION TO s", "END")]
    [InlineData("ROLLBACK TRANSACTION TO SAVEPOINT s", "END TRANSACTION")]
    public void NativeRollbackAndEndMatchCatalogAfterEachStatement(string rollback, string end)
    {
        var sql = "BEGIN; CREATE TABLE orders(id INTEGER); SAVEPOINT s;" +
            "ALTER TABLE orders ADD COLUMN note TEXT;" + rollback + "; RELEASE s;" +
            "ALTER TABLE orders ADD COLUMN kept TEXT;" + end + ";";
        var report = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        foreach (var step in report.Statements)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = step.Syntax.Text;
            cmd.ExecuteNonQuery();
            using var metadata = db.CreateCommand();
            metadata.CommandText = "PRAGMA main.table_info('orders')";
            using var reader = metadata.ExecuteReader();
            var columns = new List<string>();
            while (reader.Read()) columns.Add(reader.GetString(1).ToUpperInvariant());
            Assert.Equal(SqlStatementAnalysisStatus.Analyzed, step.Status);
            Assert.True(step.CatalogAfter.IsClosedWorld);
            Assert.Equal(step.CatalogAfter.Tables.SelectMany(t => t.Columns).Select(c => c.Name), columns);
        }
        Assert.Empty(report.Diagnostics);
        Assert.False(report.IsCompositionExecutionProof);
    }

    [Theory]
    [InlineData("", "BEGIN WORK")]
    [InlineData("", "START TRANSACTION")]
    [InlineData("BEGIN", "COMMIT WORK")]
    [InlineData("BEGIN", "ROLLBACK WORK")]
    public void NativeInvalidGrammarIsRejectedByDatabaseAndAnalyzer(string prefix, string command)
    {
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var cmd = db.CreateCommand();
        if (prefix.Length != 0)
        {
            cmd.CommandText = prefix;
            cmd.ExecuteNonQuery();
        }
        cmd.CommandText = command;
        Assert.Throws<SqliteException>(() => cmd.ExecuteNonQuery());
        var report = SqlCoreFacade.AnalyzeScript(
            (prefix.Length == 0 ? "" : prefix + ";") + command,
            SqlAgentToolType.Sqlite, SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, report.Statements.Last().Status);
        Assert.False(report.FinalCatalog.IsClosedWorld);
    }
}
