using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Microsoft.Data.SqlClient;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqlServerDayOfYearLiveTests
{
    [Fact]
    public async Task DayOfYearPreservesNumberingLeapBoundaryAndNull()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("SQL Server day-of-year requires TEST_SQLSERVER_CONNECTION.");
            Assert.Skip("SQL Server day-of-year requires TEST_SQLSERVER_CONNECTION.");
        }
        var token = TestContext.Current.CancellationToken;
        await using var db = new SqlConnection(cs);
        for (var retry = 0; ; retry++)
        {
            try { await db.OpenAsync(token); break; }
            catch (SqlException) when (retry < 24 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }

        foreach (var source in new[] { SqlAgentToolType.Postgres, SqlAgentToolType.Firebird })
        {
            var part = source == SqlAgentToolType.Postgres ? "DOY" : "YEARDAY";
            var sql = "SELECT EXTRACT(" + part + " FROM DATE '2024-01-01') AS first_day, " +
                      "EXTRACT(" + part + " FROM DATE '2024-02-29') AS leap_day, " +
                      "EXTRACT(" + part + " FROM DATE '2024-12-31') AS last_day, " +
                      "EXTRACT(" + part + " FROM CAST(NULL AS DATE)) AS null_day" +
                      (source == SqlAgentToolType.Firebird ? " FROM RDB$DATABASE" : "");
            var compiled = SqlCoreFacade.CompileQuery(sql, source, SqlAgentToolType.MsSqlServer,
                new SqlPlanValidationContext("sqlserver-day-of-year-live"), new SqlExecutionPlanPolicy(), token);
            await using var command = new SqlCommand(compiled.Sql, db);
            foreach (var parameter in compiled.Parameters)
                command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
            await using var reader = await command.ExecuteReaderAsync(token);
            Assert.True(await reader.ReadAsync(token));
            var offset = source == SqlAgentToolType.Firebird ? 1 : 0;
            Assert.Equal(1 - offset, reader.GetInt32(0));
            Assert.Equal(60 - offset, reader.GetInt32(1));
            Assert.Equal(366 - offset, reader.GetInt32(2));
            Assert.True(reader.IsDBNull(3));
            Assert.False(await reader.ReadAsync(token));
        }
    }
}
