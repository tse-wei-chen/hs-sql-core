using FirebirdSql.Data.FirebirdClient;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Xunit;

namespace SqlCore.Live.Test.Services.SqlCore.Dialects.Firebird.Live;

public sealed class SqlCoreFirebirdRenameColumnLiveTests
{
    [Fact]
    public async Task NativeRenameMatchesOrderedColumnAndIndexMetadata()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_FIREBIRD_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true",
                StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Firebird column rename parity requires TEST_FIREBIRD_CONNECTION.");
            Assert.Skip("Firebird column rename parity requires TEST_FIREBIRD_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        var prefix = "FBR_" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        var table = prefix + "_T";
        var index = prefix + "_I";
        var sql = "CREATE TABLE " + table + "(ID INTEGER NOT NULL, NOTE VARCHAR(32));" +
            "CREATE INDEX " + index + " ON " + table + "(ID, NOTE);" +
            "ALTER TABLE " + table + " ALTER COLUMN NOTE TO DETAILS;" +
            "ALTER TABLE " + table + " ALTER DETAILS TO LABEL;";
        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.Firebird, new Version(5, 0));
        var result = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Firebird,
            SqlCatalogState.KnownEmpty(), profile, token);

        await using var db = new FbConnection(cs);
        await db.OpenAsync(token);
        var created = false;
        try
        {
            foreach (var statement in result.Statements)
            {
                // The native execution in this isolated test is the independent oracle.
                await Execute(statement.Syntax.Text);
                created = true;
                var actualColumns = await Names(
                    "SELECT TRIM(RDB$FIELD_NAME) FROM RDB$RELATION_FIELDS " +
                    "WHERE RDB$RELATION_NAME = @name ORDER BY RDB$FIELD_POSITION", table);
                var actualKeys = await Names(
                    "SELECT TRIM(RDB$FIELD_NAME) FROM RDB$INDEX_SEGMENTS " +
                    "WHERE RDB$INDEX_NAME = @name ORDER BY RDB$FIELD_POSITION", index);
                Assert.Equal(SqlStatementAnalysisStatus.Analyzed, statement.Status);
                var expected = Assert.Single(statement.CatalogAfter.Tables);
                Assert.Equal(expected.Columns.Select(c => c.Name), actualColumns);
                Assert.Equal(expected.Indexes.SelectMany(i => i.Columns), actualKeys);
            }
            Assert.Empty(result.Diagnostics);
            Assert.True(result.FinalCatalog.IsClosedWorld);
        }
        finally
        {
            if (created) await Execute("DROP TABLE " + table);
        }

        async Task Execute(string text)
        {
            await using var cmd = new FbCommand(text, db);
            await cmd.ExecuteNonQueryAsync(token);
        }

        async Task<string[]> Names(string text, string name)
        {
            await using var cmd = new FbCommand(text, db);
            cmd.Parameters.AddWithValue("@name", name);
            await using var reader = await cmd.ExecuteReaderAsync(token);
            var values = new List<string>();
            while (await reader.ReadAsync(token)) values.Add(reader.GetString(0));
            return values.ToArray();
        }
    }
}
