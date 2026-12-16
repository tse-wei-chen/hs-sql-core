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

        // Both source dialects query the same logical user table. RDB$DATABASE
        // is a Firebird system relation, not a portable singleton-row source.
        // Roll back the physical fixture instead of changing compiled SQL.
        await using var transaction = (SqlTransaction)await db.BeginTransactionAsync(token);
        var table = "DOY_" + Guid.NewGuid().ToString("N").ToUpperInvariant();
        await using (var setup = new SqlCommand(
            $"CREATE TABLE {table}(first_date DATE, leap_date DATE, last_date DATE, null_date DATE);" +
            $"INSERT INTO {table} VALUES ('20240101','20240229','20241231',NULL);",
            db, transaction))
            await setup.ExecuteNonQueryAsync(token);

        foreach (var source in new[] { SqlAgentToolType.Postgres, SqlAgentToolType.Firebird })
        {
            var part = source == SqlAgentToolType.Postgres ? "DOY" : "YEARDAY";
            var sql = "SELECT EXTRACT(" + part + " FROM first_date) AS first_day, " +
                      "EXTRACT(" + part + " FROM leap_date) AS leap_day, " +
                      "EXTRACT(" + part + " FROM last_date) AS last_day, " +
                      "EXTRACT(" + part + " FROM null_date) AS null_day FROM " + table;
            var compiled = SqlCoreFacade.CompileQuery(sql, source, SqlAgentToolType.MsSqlServer,
                new SqlPlanValidationContext("sqlserver-day-of-year-live"), new SqlExecutionPlanPolicy(), token);
            await using var command = new SqlCommand(compiled.Sql, db, transaction);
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
        await transaction.RollbackAsync(token);
    }
}
