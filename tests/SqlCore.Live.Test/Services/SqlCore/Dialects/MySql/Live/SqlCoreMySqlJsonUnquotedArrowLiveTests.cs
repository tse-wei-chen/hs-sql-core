using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Enums;
using MySql.Data.MySqlClient;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreMySqlJsonUnquotedArrowLiveTests
{
    [Fact]
    public async Task NativeUnquotingPreservesTextJsonNullAndMissingPath()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_MYSQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("MySQL JSON text parity requires TEST_MYSQL_CONNECTION.");
            Assert.Skip("MySQL JSON text parity requires TEST_MYSQL_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new MySqlConnection(cs);
        await db.OpenAsync(token);
        await using (var setup = new MySqlCommand("""
            CREATE TEMPORARY TABLE json_text_rows(id INT PRIMARY KEY, payload JSON);
            INSERT INTO json_text_rows VALUES
                (1, JSON_OBJECT('v', 'hello')),
                (2, JSON_OBJECT('v', 42)),
                (3, '{"v":null}'),
                (4, '{}'),
                (5, NULL),
                (6, JSON_OBJECT('v', JSON_ARRAY(1,2)));
            """, db))
            await setup.ExecuteNonQueryAsync(token);

        const string sql = "SELECT id, payload->>'$.v' AS value FROM json_text_rows ORDER BY id";
        var expected = await Snapshot(db, sql, [], token);
        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.MySQL, new Version(8, 4));
        var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.MySQL, SqlAgentToolType.MySQL,
            new SqlPlanValidationContext("mysql-json-text-live"), new SqlExecutionPlanPolicy(0), profile, profile);
        var actual = await Snapshot(db, compiled.Sql, compiled.Parameters, token);

        Assert.Equal(new string?[] { "hello", "42", "null", null, null, "[1, 2]" }, expected);
        Assert.Equal(expected, actual);
    }

    private static async Task<string?[]> Snapshot(MySqlConnection db, string sql,
        IEnumerable<SqlParameterValue> parameters, CancellationToken token)
    {
        await using var command = new MySqlCommand(sql, db);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync(token);
        var values = new List<string?>();
        while (await reader.ReadAsync(token))
            values.Add(reader.IsDBNull(1) ? null : reader.GetString(1));
        return values.ToArray();
    }
}
