using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Microsoft.Data.Sqlite;
using Xunit;

namespace SqlCore.Integration.Test.Services.SqlCore.Dialects.Sqlite.Live;

public sealed class SqlCoreSqliteRenameColumnLiveTests
{
    [Fact]
    public void RenameCatalogMatchesNativeColumnsAndOrderedIndexKeys()
    {
        const string sql = "CREATE TABLE orders(id INTEGER NOT NULL, note TEXT);" +
            "CREATE INDEX ix_orders_note ON orders(id, note);" +
            "ALTER TABLE orders RENAME COLUMN note TO details;";
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        using var version = db.CreateCommand();
        version.CommandText = "SELECT sqlite_version()";
        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.Sqlite,
            Version.Parse((string)version.ExecuteScalar()!));

        // Analyze before executing; this harness alone mutates the database.
        var report = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Sqlite,
            SqlCatalogState.KnownEmpty(), profile, TestContext.Current.CancellationToken);
        Assert.Empty(report.Diagnostics);
        foreach (var statement in report.Statements)
        {
            Assert.Equal(SqlStatementAnalysisStatus.Analyzed, statement.Status);
            using var cmd = db.CreateCommand();
            cmd.CommandText = statement.Syntax.Text;
            cmd.ExecuteNonQuery();
            var expected = Assert.Single(statement.CatalogAfter.Tables);
            Assert.Equal(expected.Columns.Select(c => (c.Name.ToUpperInvariant(), c.TypeName.ToUpperInvariant(), c.Nullable)),
                Columns());
            foreach (var index in expected.Indexes)
                Assert.Equal(index.Columns.Select(c => c.ToUpperInvariant()), IndexColumns());
        }
        Assert.True(report.FinalCatalog.IsClosedWorld);

        (string, string, bool)[] Columns()
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = "PRAGMA main.table_info('orders')";
            using var reader = cmd.ExecuteReader();
            var rows = new List<(string, string, bool)>();
            while (reader.Read())
                rows.Add((reader.GetString(1).ToUpperInvariant(), reader.GetString(2).ToUpperInvariant(),
                    reader.GetInt64(3) == 0));
            return rows.ToArray();
        }

        string[] IndexColumns()
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = "PRAGMA main.index_info('ix_orders_note')";
            using var reader = cmd.ExecuteReader();
            var rows = new List<string>();
            while (reader.Read()) rows.Add(reader.GetString(2).ToUpperInvariant());
            return rows.ToArray();
        }
    }
}
