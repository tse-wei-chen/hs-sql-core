using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Microsoft.Data.Sqlite;
using Xunit;

namespace SqlCore.Integration.Test.Services.SqlCore.Dialects.Sqlite.Live;

public sealed class SqlCoreSqliteBeginModeLiveTests
{
    [Theory]
    [InlineData("BEGIN DEFERRED TRANSACTION", "COMMIT")]
    [InlineData("BEGIN IMMEDIATE", "ROLLBACK")]
    [InlineData("BEGIN EXCLUSIVE TRANSACTION", "ROLLBACK")]
    public void NativeSchemaSnapshotsMatchStaticTransactionBoundaries(string begin, string end)
    {
        var sql = "CREATE TABLE orders(id INTEGER);" + begin + ";" +
            "ALTER TABLE orders ADD COLUMN note TEXT;" + end + ";";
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
            Assert.Equal(Assert.Single(step.CatalogAfter.Tables).Columns.Select(c => c.Name), columns);
        }
        Assert.Empty(report.Diagnostics);
        Assert.False(report.IsCompositionExecutionProof);
    }
}
