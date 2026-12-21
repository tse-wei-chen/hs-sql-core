using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Microsoft.Data.Sqlite;
using Xunit;

namespace SqlCore.Integration.Test.Services.SqlCore.Dialects.Sqlite.Live;

public sealed class SqlCoreSqliteCatalogIdentifierLiveTests
{
    [Fact]
    public void NativeDistinctUnicodeColumnsMatchCatalogWithoutUnicodeFolding()
    {
        const string ddl = "CREATE TABLE orders(\"ä\" INTEGER, \"Ä\" INTEGER, item TEXT);";
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = ddl;
        cmd.ExecuteNonQuery();
        cmd.CommandText = "PRAGMA main.table_info('orders')";
        var columns = new List<string>();
        using (var reader = cmd.ExecuteReader())
            while (reader.Read()) columns.Add(reader.GetString(1));
        Assert.Equal(new[] { "ä", "Ä", "item" }, columns);
        var report = Analyze(ddl);
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, Assert.Single(report.Statements).Status);
        Assert.Equal(new[] { "ä", "Ä", "ITEM" }, Assert.Single(report.FinalCatalog.Tables).Columns.Select(c => c.Name));
    }

    [Theory]
    [InlineData("CREATE TABLE \"ä\"(id INTEGER);", "DROP TABLE \"Ä\";")]
    [InlineData("CREATE TABLE orders(\"ä\" INTEGER);", "SELECT orders.\"Ä\" FROM orders;")]
    [InlineData("CREATE TABLE orders(\"ä\" INTEGER);", "UPDATE orders SET \"Ä\" = 1;")]
    public void NativeMissingUnicodeObjectNeverGetsKnownCatalogProof(string ddl, string sql)
    {
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = ddl;
        cmd.ExecuteNonQuery();
        cmd.CommandText = sql;
        Assert.Throws<SqliteException>(() => cmd.ExecuteNonQuery());
        var report = Analyze(ddl + sql);
        var step = report.Statements[1];
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, step.Status);
        Assert.NotEqual(SqlCatalogBindingStatus.Verified, step.NameBinding);
        Assert.DoesNotContain(step.Changes,
            c => c.Operation == SqlCatalogOperation.DropTable && c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void ConditionalDropKeepsDistinctNativeUnicodeIndex()
    {
        const string sql = "CREATE TABLE orders(id INTEGER); CREATE INDEX \"ä\" ON orders(id);" +
            "DROP INDEX IF EXISTS \"Ä\";";
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
        cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='index' AND tbl_name='orders'";
        Assert.Equal("ä", (string?)cmd.ExecuteScalar());
        var report = Analyze(sql);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        Assert.Empty(report.Statements[2].Changes);
        Assert.Equal("ä", Assert.Single(Assert.Single(report.FinalCatalog.Tables).Indexes).Name);
    }

    private static SqlScriptAnalysisResult Analyze(string sql) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
}
