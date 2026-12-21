using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Microsoft.Data.SqlClient;
using Xunit;

namespace SqlCore.Live.Test.Services.SqlCore.Dialects.SqlServer.Live;

public sealed class SqlCoreSqlServerRenameColumnLiveTests
{
    [Fact]
    public async Task NativeSystemProcedureMatchesOrderedColumnsAndIndexKeys()
    {
        var root = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(root))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("SQL Server column rename requires TEST_SQLSERVER_CONNECTION.");
            Assert.Skip("Requires real SQL Server and TEST_SQLSERVER_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        const string collation = "Latin1_General_100_CI_AS";
        const string sql = "CREATE TABLE dbo.orders(id INT NOT NULL, note NVARCHAR(32));" +
            "CREATE INDEX ix_orders_note ON dbo.orders(id, note);" +
            "EXEC sys.sp_rename N'dbo.orders.note', N'details', N'COLUMN';" +
            "EXECUTE sys.sp_rename 'dbo.orders.details', 'label', 'COLUMN';";
        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.MsSqlServer, new Version(16, 0),
            new HashSet<string>(), new Dictionary<string, string> { ["CATALOG_COLLATION"] = collation });
        var report = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.MsSqlServer,
            SqlCatalogState.KnownEmpty(), profile, token);

        var database = "sqlcore_rename_" + Guid.NewGuid().ToString("N");
        await using var admin = new SqlConnection(root);
        await admin.OpenAsync(token);
        await Execute(admin, "CREATE DATABASE [" + database + "] COLLATE " + collation, token);
        try
        {
            var builder = new SqlConnectionStringBuilder(root) { InitialCatalog = database, Pooling = false };
            await using var db = new SqlConnection(builder.ConnectionString);
            await db.OpenAsync(token);
            await using (var cmd = new SqlCommand(
                "SELECT CONVERT(nvarchar(128), DATABASEPROPERTYEX(DB_NAME(), 'Collation'))", db))
                Assert.Equal(collation, (string?)await cmd.ExecuteScalarAsync(token));
            // Native execution is the independent oracle; analysis alone never executes SQL.
            foreach (var step in report.Statements)
            {
                await Execute(db, step.Syntax.Text, token);
                var actual = await Read(db, "SELECT name, is_nullable FROM sys.columns " +
                    "WHERE object_id = OBJECT_ID(N'dbo.orders') ORDER BY column_id", token);
                var keys = await IndexKeys(db, token);
                Assert.Equal(SqlStatementAnalysisStatus.Analyzed, step.Status);
                var expected = Assert.Single(step.CatalogAfter.Tables);
                Assert.Equal(expected.Columns.Select(c => (c.Name, c.Nullable)), actual);
                Assert.Equal(expected.Indexes.SelectMany(i => i.Columns), keys);
                Assert.True(step.CatalogAfter.IsClosedWorld);
            }
            Assert.Empty(report.Diagnostics);
        }
        finally
        {
            await Execute(admin, "ALTER DATABASE [" + database + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE", CancellationToken.None);
            await Execute(admin, "DROP DATABASE [" + database + "]", CancellationToken.None);
        }

        static async Task Execute(SqlConnection db, string text, CancellationToken ct)
        {
            await using var cmd = new SqlCommand(text, db);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        static async Task<(string, bool)[]> Read(SqlConnection db, string text, CancellationToken ct)
        {
            await using var cmd = new SqlCommand(text, db);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var rows = new List<(string, bool)>();
            while (await reader.ReadAsync(ct))
                rows.Add((reader.GetString(0).ToUpperInvariant(), reader.GetBoolean(1)));
            return rows.ToArray();
        }

        static async Task<string[]> IndexKeys(SqlConnection db, CancellationToken ct)
        {
            await using var cmd = new SqlCommand(
                "SELECT c.name FROM sys.indexes i JOIN sys.index_columns k ON i.object_id=k.object_id AND i.index_id=k.index_id " +
                "JOIN sys.columns c ON c.object_id=k.object_id AND c.column_id=k.column_id " +
                "WHERE i.object_id=OBJECT_ID(N'dbo.orders') AND i.name=N'ix_orders_note' AND k.key_ordinal>0 ORDER BY k.key_ordinal", db);
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            var rows = new List<string>();
            while (await reader.ReadAsync(ct)) rows.Add(reader.GetString(0).ToUpperInvariant());
            return rows.ToArray();
        }
    }
}
