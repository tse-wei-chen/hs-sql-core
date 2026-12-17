using FirebirdSql.Data.FirebirdClient;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreFirebirdLateralLiveTests
{
    [Fact]
    public async Task NativeLateralPreservesMultiplicityAndNullExtension()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_FIREBIRD_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Firebird LATERAL parity requires TEST_FIREBIRD_CONNECTION.");
            Assert.Skip("Firebird LATERAL parity requires TEST_FIREBIRD_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new FbConnection(cs);
        await db.OpenAsync(token);
        var table = "FBL_" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        await Execute("CREATE TABLE " + table + " (ID INTEGER PRIMARY KEY, PARENT_ID INTEGER)");
        try
        {
            foreach (var row in new[] { "1,NULL", "2,NULL", "3,1", "4,1" })
                await Execute("INSERT INTO " + table + " VALUES (" + row + ")");
            var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.Firebird, new Version(4, 0));
            foreach (var (join, tail, expected) in new (string, string, (int, int?)[])[]
            {
                ("LEFT JOIN LATERAL", " ON TRUE", [(1,3),(1,4),(2,null)]),
                ("CROSS JOIN LATERAL", "", [(1,3),(1,4)]),
                ("INNER JOIN LATERAL", " ON TRUE", [(1,3),(1,4)])
            })
            {
                var sql = "SELECT u.ID, q.ID AS CHILD_ID FROM " + table + " u " + join +
                    " (SELECT v.ID FROM " + table + " v WHERE v.PARENT_ID = u.ID) q" + tail +
                    " WHERE u.PARENT_ID IS NULL ORDER BY u.ID, q.ID";
                var native = await Read(sql, []);
                Assert.Equal(expected, native);
                var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Firebird, SqlAgentToolType.Firebird,
                    new SqlPlanValidationContext("firebird-lateral-live"), new SqlExecutionPlanPolicy(0), profile, profile);
                Assert.Equal(native, await Read(compiled.Sql, compiled.Parameters));
            }
        }
        finally { await Execute("DROP TABLE " + table); }

        async Task Execute(string sql)
        {
            await using var cmd = new FbCommand(sql, db);
            await cmd.ExecuteNonQueryAsync(token);
        }

        async Task<(int, int?)[]> Read(string sql, IEnumerable<SqlParameterValue> parameters)
        {
            await using var cmd = new FbCommand(sql, db);
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
            await using var reader = await cmd.ExecuteReaderAsync(token);
            var result = new List<(int, int?)>();
            while (await reader.ReadAsync(token))
                result.Add((reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetInt32(1)));
            return result.ToArray();
        }
    }
}
