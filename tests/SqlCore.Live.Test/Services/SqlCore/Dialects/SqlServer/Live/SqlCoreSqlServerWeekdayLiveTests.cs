using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Microsoft.Data.SqlClient;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqlServerWeekdayLiveTests
{
    [Fact]
    public async Task IsoAndSundayZeroWeekdaysPreserveDatesBeforeAnchorAndNull()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("SQL Server weekday parity requires TEST_SQLSERVER_CONNECTION.");
            Assert.Skip("SQL Server weekday parity requires TEST_SQLSERVER_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        var sql = "SELECT EXTRACT(ISODOW FROM DATE '1899-12-31') AS iso_sun, " +
                  "EXTRACT(DOW FROM DATE '1899-12-31') AS dow_sun, " +
                  "EXTRACT(ISODOW FROM DATE '2021-01-04') AS iso_mon, " +
                  "EXTRACT(DOW FROM DATE '2021-01-09') AS dow_sat, " +
                  "EXTRACT(ISODOW FROM CAST(NULL AS DATE)) AS iso_null, " +
                  "EXTRACT(DOW FROM CAST(NULL AS DATE)) AS dow_null";
        var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer, new SqlPlanValidationContext("sqlserver-weekday-live"),
            new SqlExecutionPlanPolicy(), token);
        await using var db = new SqlConnection(cs);
        for (var retry = 0; ; retry++)
        {
            try { await db.OpenAsync(token); break; }
            catch (SqlException) when (retry < 24 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }
        foreach (var first in new[] { 1, 7 })
        {
            await using var setting = new SqlCommand("SET DATEFIRST " + first, db);
            await setting.ExecuteNonQueryAsync(token);
            await using var command = new SqlCommand(compiled.Sql, db);
            foreach (var parameter in compiled.Parameters)
                command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
            await using var reader = await command.ExecuteReaderAsync(token);
            Assert.True(await reader.ReadAsync(token));
            Assert.Equal(7, reader.GetInt32(0));
            Assert.Equal(0, reader.GetInt32(1));
            Assert.Equal(1, reader.GetInt32(2));
            Assert.Equal(6, reader.GetInt32(3));
            Assert.True(reader.IsDBNull(4));
            Assert.True(reader.IsDBNull(5));
            Assert.False(await reader.ReadAsync(token));
        }
    }
}
