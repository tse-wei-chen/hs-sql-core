using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using MySql.Data.MySqlClient;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreMySqlRenameColumnLiveTests
{
    [Fact]
    public async Task NativeRenameMatchesOrderedColumnAndIndexMetadata()
    {
        var root = Environment.GetEnvironmentVariable("TEST_MYSQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(root))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("MySQL column rename requires TEST_MYSQL_CONNECTION.");
            Assert.Skip("Requires real MySQL and TEST_MYSQL_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        const string sql = "CREATE TABLE orders(id INT NOT NULL, note VARCHAR(32));" +
            "CREATE INDEX ix_orders_note ON orders(id, note);" +
            "ALTER TABLE orders RENAME COLUMN note TO details;";
        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.MySQL, new Version(8, 4),
            new HashSet<string>(), new Dictionary<string, string> { ["LOWER_CASE_TABLE_NAMES"] = "0" });
        var report = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.MySQL,
            SqlCatalogState.KnownEmpty(), profile, token);

        var database = "sqlcore_rename_" + Guid.NewGuid().ToString("N");
        await using var admin = new MySqlConnection(root);
        await admin.OpenAsync(token);
        await using (var cmd = new MySqlCommand("SELECT @@lower_case_table_names", admin))
            Assert.Equal(0, Convert.ToInt32(await cmd.ExecuteScalarAsync(token)));
        await Execute(admin, "CREATE DATABASE `" + database + "`");
        try
        {
            var builder = new MySqlConnectionStringBuilder(root) { Database = database, Pooling = false };
            await using var db = new MySqlConnection(builder.ConnectionString);
            await db.OpenAsync(token);
            foreach (var step in report.Statements)
            {
                await Execute(db, step.Syntax.Text);
                var actualColumns = await Read(db, "SELECT COLUMN_NAME, IS_NULLABLE FROM information_schema.COLUMNS " +
                    "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'orders' ORDER BY ORDINAL_POSITION");
                var actualKeys = await Read(db, "SELECT COLUMN_NAME, INDEX_NAME FROM information_schema.STATISTICS " +
                    "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'orders' AND INDEX_NAME = 'ix_orders_note' ORDER BY SEQ_IN_INDEX");
                Assert.Equal(SqlStatementAnalysisStatus.Analyzed, step.Status);
                var expected = Assert.Single(step.CatalogAfter.Tables);
                Assert.Equal(expected.Columns.Select(c => (c.Name, c.Nullable ? "YES" : "NO")), actualColumns);
                Assert.Equal(expected.Indexes.SelectMany(i => i.Columns.Select(c => (c, i.Name))), actualKeys);
                Assert.True(step.CatalogAfter.IsClosedWorld);
            }
            Assert.Empty(report.Diagnostics);
        }
        finally { await Execute(admin, "DROP DATABASE IF EXISTS `" + database + "`"); }

        async Task Execute(MySqlConnection db, string text)
        {
            await using var cmd = new MySqlCommand(text, db);
            await cmd.ExecuteNonQueryAsync(token);
        }

        async Task<(string, string)[]> Read(MySqlConnection db, string text)
        {
            await using var cmd = new MySqlCommand(text, db);
            await using var reader = await cmd.ExecuteReaderAsync(token);
            var rows = new List<(string, string)>();
            while (await reader.ReadAsync(token)) rows.Add((reader.GetString(0), reader.GetString(1)));
            return rows.ToArray();
        }
    }
}
