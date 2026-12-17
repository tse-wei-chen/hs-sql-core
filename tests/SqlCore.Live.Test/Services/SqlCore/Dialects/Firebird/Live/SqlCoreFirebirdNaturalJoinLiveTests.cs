using FirebirdSql.Data.FirebirdClient;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreFirebirdNaturalJoinLiveTests
{
    [Fact]
    public async Task NativeNaturalJoinPreservesMergedColumnAndOuterRows()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_FIREBIRD_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Firebird NATURAL JOIN parity requires TEST_FIREBIRD_CONNECTION.");
            Assert.Skip("Firebird NATURAL JOIN parity requires TEST_FIREBIRD_CONNECTION.");
        }
        var token = TestContext.Current.CancellationToken;
        await using var db = new FbConnection(cs);
        await db.OpenAsync(token);
        await using (var cmd = new FbCommand("SELECT MON$SQL_DIALECT FROM MON$DATABASE", db))
            Assert.Equal(3, Convert.ToInt32(await cmd.ExecuteScalarAsync(token)));
        Assert.Equal(3, new FbConnectionStringBuilder(cs).Dialect);
        var prefix = "FBN_" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        var left = prefix + "_L";
        var right = prefix + "_R";
        await Execute("CREATE TABLE " + left + " (ID INTEGER, LVAL INTEGER)");
        try
        {
            await Execute("CREATE TABLE " + right + " (ID INTEGER, RVAL INTEGER)");
            try
            {
                await Execute("INSERT INTO " + left + " VALUES (1,10)");
                await Execute("INSERT INTO " + left + " VALUES (2,20)");
                await Execute("INSERT INTO " + right + " VALUES (1,100)");
                await Execute("INSERT INTO " + right + " VALUES (3,300)");
                var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.Firebird, new Version(5, 0),
                    new HashSet<string>(), new Dictionary<string, string>
                    { ["DATABASE_SQL_DIALECT"] = "3", ["CLIENT_SQL_DIALECT"] = "3" });
                foreach (var (join, expected) in new (string, (int, int?, int?)[])[]
                {
                    ("NATURAL LEFT JOIN", [(1,10,100),(2,20,null)]),
                    ("NATURAL JOIN", [(1,10,100)]),
                    ("NATURAL FULL JOIN", [(1,10,100),(2,20,null),(3,null,300)])
                })
                {
                    var sql = "SELECT ID, LVAL, RVAL FROM " + left + " " + join + " " + right + " ORDER BY ID";
                    var native = await Read(sql, []);
                    Assert.Equal(expected, native);
                    var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Firebird, SqlAgentToolType.Firebird,
                        new SqlPlanValidationContext("firebird-natural-live"), new SqlExecutionPlanPolicy(0), profile, profile);
                    Assert.Equal(native, await Read(compiled.Sql, compiled.Parameters));
                }
            }
            finally { await Execute("DROP TABLE " + right); }
        }
        finally { await Execute("DROP TABLE " + left); }

        async Task Execute(string sql)
        {
            await using var cmd = new FbCommand(sql, db);
            await cmd.ExecuteNonQueryAsync(token);
        }

        async Task<(int, int?, int?)[]> Read(string sql, IEnumerable<SqlParameterValue> parameters)
        {
            await using var cmd = new FbCommand(sql, db);
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Name, p.Value ?? DBNull.Value);
            await using var reader = await cmd.ExecuteReaderAsync(token);
            var result = new List<(int, int?, int?)>();
            while (await reader.ReadAsync(token))
                result.Add((reader.GetInt32(0), reader.IsDBNull(1) ? null : reader.GetInt32(1),
                    reader.IsDBNull(2) ? null : reader.GetInt32(2)));
            return result.ToArray();
        }
    }
}
