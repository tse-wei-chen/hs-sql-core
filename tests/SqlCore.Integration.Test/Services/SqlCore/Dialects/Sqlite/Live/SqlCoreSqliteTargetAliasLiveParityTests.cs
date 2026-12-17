using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.SqlParsing;
using Microsoft.Data.Sqlite;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqliteTargetAliasLiveParityTests
{
    [Theory]
    [InlineData(SqlAgentToolType.Sqlite, false, false)]
    [InlineData(SqlAgentToolType.Sqlite, true, false)]
    [InlineData(SqlAgentToolType.Postgres, false, false)]
    [InlineData(SqlAgentToolType.Postgres, true, false)]
    [InlineData(SqlAgentToolType.Firebird, false, false)]
    [InlineData(SqlAgentToolType.Firebird, true, false)]
    [InlineData(SqlAgentToolType.Sqlite, false, true)]
    [InlineData(SqlAgentToolType.Sqlite, true, true)]
    public async Task NativeAndCompiledAliasMutationsHaveIdenticalRows(
        SqlAgentToolType source, bool delete, bool withCte)
    {
        var token = TestContext.Current.CancellationToken;
        await using var db = new SqliteConnection("Data Source=:memory:");
        await db.OpenAsync(token);
        await using (var setup = db.CreateCommand())
        {
            setup.CommandText = "CREATE TABLE native_rows(id INTEGER PRIMARY KEY, qty INTEGER);" +
                "CREATE TABLE compiled_rows(id INTEGER PRIMARY KEY, qty INTEGER);" +
                "INSERT INTO native_rows VALUES(1,10),(2,20),(3,NULL);" +
                "INSERT INTO compiled_rows SELECT * FROM native_rows;" +
                "CREATE TABLE source_ids(id INTEGER);" +
                "INSERT INTO source_ids VALUES(2),(2),(NULL);";
            await setup.ExecuteNonQueryAsync(token);
        }

        string Statement(string table)
        {
            var prefix = withCte ? "WITH picked AS (SELECT id FROM source_ids) " : "";
            var predicate = withCte ? "t.id IN (SELECT id FROM picked)" : "t.id = 2";
            return prefix + (delete
                ? "DELETE FROM " + table + " AS t WHERE " + predicate
                : "UPDATE " + table + " AS t SET qty = t.qty + 5 WHERE " + predicate);
        }

        await using (var native = db.CreateCommand())
        {
            native.CommandText = Statement("native_rows");
            Assert.Equal(1, await native.ExecuteNonQueryAsync(token));
        }

        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.Sqlite, Version.Parse(db.ServerVersion));
        var parsed = CoreSqlTextParser.ParseDml(Statement("compiled_rows"), source,
            source == SqlAgentToolType.Sqlite ? profile : null);
        var compiled = CoreDmlCompiler.CreateDefault().Compile(parsed, SqlAgentToolType.Sqlite,
            new SqlPlanValidationContext("sqlite-alias-live",
                new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "compiled_rows", "source_ids" }),
            targetProfile: profile);
        await using (var command = db.CreateCommand())
        {
            command.CommandText = compiled.Sql;
            foreach (var p in compiled.Parameters)
                command.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
            Assert.Equal(1, await command.ExecuteNonQueryAsync(token));
        }

        async Task<string[]> Snapshot(string table)
        {
            await using var read = db.CreateCommand();
            read.CommandText = "SELECT id, qty FROM " + table + " ORDER BY id";
            await using var reader = await read.ExecuteReaderAsync(token);
            var rows = new List<string>();
            while (await reader.ReadAsync(token))
                rows.Add(reader.GetInt32(0) + ":" + (reader.IsDBNull(1) ? "NULL" : reader.GetInt32(1).ToString()));
            return rows.ToArray();
        }

        var expected = delete ? new[] { "1:10", "3:NULL" } : new[] { "1:10", "2:25", "3:NULL" };
        Assert.Equal(expected, await Snapshot("native_rows"));
        Assert.Equal(expected, await Snapshot("compiled_rows"));
    }
}
