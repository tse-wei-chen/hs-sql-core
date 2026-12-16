using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Microsoft.Data.Sqlite;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteConditionalDropIndexParityTests
{
    [Fact]
    public void ConditionalDropMatchesPhysicalIndexCatalogAndNoOp()
    {
        const string sql = "CREATE TABLE orders(id INTEGER);" +
            "CREATE INDEX ix_id ON orders(id);" +
            "DROP INDEX IF EXISTS ix_id;" +
            "DROP INDEX IF EXISTS ix_id;" +
            "DROP INDEX IF EXISTS orders;";
        var result = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite, SqlCatalogState.KnownEmpty());
        Assert.Empty(result.Diagnostics);
        Assert.All(result.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));

        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        foreach (var statement in result.Statements)
        {
            using var change = db.CreateCommand();
            change.CommandText = statement.Syntax.Text;
            change.ExecuteNonQuery();
            using var read = db.CreateCommand();
            read.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='index'";
            Assert.Equal(statement.CatalogAfter.Tables.Sum(t => t.Indexes.Count),
                Convert.ToInt32(read.ExecuteScalar()));
        }
    }
}
