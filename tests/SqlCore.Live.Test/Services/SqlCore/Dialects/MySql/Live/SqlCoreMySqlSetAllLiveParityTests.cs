using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.SqlParsing;
using HsSqlAgent.SqlCore.Enums;
using MySql.Data.MySqlClient;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreMySqlSetAllLiveParityTests
{
    [Fact]
    public async Task NativeSetAllRetainsDuplicateAndNullMultiplicity()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_MYSQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("MySQL SET ALL requires TEST_MYSQL_CONNECTION.");
            Assert.Skip("MySQL SET ALL requires TEST_MYSQL_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new MySqlConnection(
            new MySqlConnectionStringBuilder(cs) { Pooling = false }.ConnectionString);
        await db.OpenAsync(token);
        await using (var setup = new MySqlCommand(
            "CREATE TEMPORARY TABLE setall_left(n INT NULL);" +
            "CREATE TEMPORARY TABLE setall_right(n INT NULL);" +
            "INSERT INTO setall_left VALUES (NULL),(NULL),(1),(1),(1),(2);" +
            "INSERT INTO setall_right VALUES (NULL),(1),(1),(3);", db))
            await setup.ExecuteNonQueryAsync(token);

        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.MySQL, new Version(8, 0, 31));
        foreach (var op in new[] { "INTERSECT ALL", "EXCEPT ALL" })
        {
            var sql = "SELECT n FROM setall_left " + op + " SELECT n FROM setall_right";
            var expected = op == "INTERSECT ALL" ? new[] { "1", "1", "NULL" } : new[] { "1", "2", "NULL" };
            Assert.Equal(expected, await Snapshot(db, sql, [], token));
            foreach (var source in new[] { SqlAgentToolType.MySQL, SqlAgentToolType.Postgres })
            {
                var parsed = CoreSqlTextParser.ParseQuery(sql, source,
                    source == SqlAgentToolType.MySQL ? profile : null);
                var compiled = CoreSqlCompiler.CreateDefault().Compile(parsed, SqlAgentToolType.MySQL,
                    new SqlPlanValidationContext("mysql-set-all-live"), new SqlExecutionPlanPolicy(0), profile);
                Assert.Equal(expected, await Snapshot(db, compiled.Sql, compiled.Parameters, token));
            }
        }
    }

    private static async Task<string[]> Snapshot(MySqlConnection db, string sql,
        IEnumerable<SqlParameterValue> parameters, CancellationToken token)
    {
        await using var command = new MySqlCommand(sql, db);
        foreach (var p in parameters)
            command.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync(token);
        var rows = new List<string>();
        while (await reader.ReadAsync(token))
            rows.Add(reader.IsDBNull(0) ? "NULL" : reader.GetInt32(0).ToString(System.Globalization.CultureInfo.InvariantCulture));
        return rows.OrderBy(x => x, StringComparer.Ordinal).ToArray();
    }
}
