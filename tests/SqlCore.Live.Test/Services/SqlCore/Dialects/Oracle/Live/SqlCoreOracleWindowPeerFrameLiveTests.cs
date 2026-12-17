using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Oracle.ManagedDataAccess.Client;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreOracleWindowPeerFrameLiveTests
{
    [Fact]
    public async Task GroupsAndExclusionsMatchNativeOraclePeerMembership()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_ORACLE_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Oracle peer-frame parity requires TEST_ORACLE_CONNECTION.");
            Assert.Skip("Oracle peer-frame parity requires TEST_ORACLE_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new OracleConnection(cs);
        for (var attempt = 0; ; attempt++)
        {
            try { await db.OpenAsync(token); break; }
            catch (OracleException) when (attempt < 60 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }

        var table = "peer_" + Guid.NewGuid().ToString("N")[..12];
        await Execute("CREATE TABLE " + table + " (id INTEGER PRIMARY KEY, grp INTEGER, amount INTEGER)");
        try
        {
            foreach (var values in new[] { "1,1,2", "2,1,3", "3,2,7", "4,3,11" })
                await Execute("INSERT INTO " + table + " VALUES (" + values + ")");

            const string groups = "GROUPS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW";
            var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.Oracle, new Version(21, 0));
            foreach (var (frame, expected) in new (string, long?[])[]
            {
                ("GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW", [5,5,12,18]),
                (groups + " EXCLUDE NO OTHERS", [5,5,12,23]),
                (groups + " EXCLUDE CURRENT ROW", [3,2,5,12]),
                (groups + " EXCLUDE GROUP", [null,null,5,12]),
                (groups + " EXCLUDE TIES", [2,3,12,23])
            })
            {
                var sql = "SELECT id, SUM(amount) OVER (ORDER BY grp " + frame +
                    ") AS total FROM " + table + " ORDER BY id";
                var native = await Snapshot(sql, []);
                Assert.Equal(expected, native);
                var compiled = SqlCoreFacade.CompileQuery(sql,
                    SqlAgentToolType.Oracle, SqlAgentToolType.Oracle,
                    new SqlPlanValidationContext("oracle-peer-frame-live"),
                    new SqlExecutionPlanPolicy(0), profile, profile);
                Assert.Equal(native, await Snapshot(compiled.Sql, compiled.Parameters));
            }
        }
        finally { await Execute("DROP TABLE " + table + " PURGE"); }

        async Task Execute(string sql)
        {
            using var cmd = new OracleCommand(sql, db);
            await cmd.ExecuteNonQueryAsync(token);
        }

        async Task<long?[]> Snapshot(string sql, IEnumerable<SqlParameterValue> parameters)
        {
            using var cmd = new OracleCommand(sql, db) { BindByName = true };
            foreach (var p in parameters)
                cmd.Parameters.Add(new OracleParameter(p.Name.TrimStart(':'), p.Value ?? DBNull.Value));
            await using var reader = await cmd.ExecuteReaderAsync(token);
            var result = new List<long?>();
            while (await reader.ReadAsync(token))
                result.Add(reader.IsDBNull(1) ? null : reader.GetInt64(1));
            return result.ToArray();
        }
    }
}
