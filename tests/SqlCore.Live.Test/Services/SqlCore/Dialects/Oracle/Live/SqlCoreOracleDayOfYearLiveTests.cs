using System.Globalization;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Oracle.ManagedDataAccess.Client;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreOracleDayOfYearLiveTests
{
    [Fact]
    public async Task DayOfYearPreservesGregorianNumberingAcrossSessionCalendars()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_ORACLE_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Oracle day-of-year parity requires TEST_ORACLE_CONNECTION.");
            Assert.Skip("Oracle day-of-year parity requires TEST_ORACLE_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new OracleConnection(cs);
        for (var attempt = 0; ; attempt++)
        {
            try { await db.OpenAsync(token); break; }
            catch (OracleException) when (attempt < 60 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }

        var dates = new[] { "2024-01-01", "2024-02-29", "2024-12-31", "2023-12-31", "1900-03-01", "2000-03-01" };
        foreach (var source in new[] { SqlAgentToolType.Postgres, SqlAgentToolType.Firebird })
        {
            var part = source == SqlAgentToolType.Postgres ? "DOY" : "YEARDAY";
            var offset = source == SqlAgentToolType.Postgres ? 0 : 1;
            var sql = "SELECT " + string.Join(", ", dates.Select((date, i) =>
                "EXTRACT(" + part + " FROM DATE '" + date + "') AS y" + i)) +
                ", EXTRACT(" + part + " FROM CAST(NULL AS DATE)) AS null_day";
            var compiled = SqlCoreFacade.CompileQuery(sql, source,
                SqlAgentToolType.Oracle, new SqlPlanValidationContext("oracle-year-day-live"),
                new SqlExecutionPlanPolicy(), token);

            foreach (var calendar in new[] { "Gregorian", "Persian" })
            {
                using var alter = new OracleCommand("ALTER SESSION SET NLS_CALENDAR = '" + calendar + "'", db);
                await alter.ExecuteNonQueryAsync(token);
                using var command = new OracleCommand(compiled.Sql, db) { BindByName = true };
                foreach (var parameter in compiled.Parameters)
                {
                    if (parameter.Value is DateTime date)
                        command.Parameters.Add(new OracleParameter(parameter.Name.TrimStart(':'), OracleDbType.Date) { Value = date });
                    else
                        command.Parameters.Add(new OracleParameter(parameter.Name.TrimStart(':'), parameter.Value ?? DBNull.Value));
                }
                await using var reader = await command.ExecuteReaderAsync(token);
                Assert.True(await reader.ReadAsync(token));
                for (var i = 0; i < dates.Length; i++)
                    Assert.Equal(DateTime.ParseExact(dates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture).DayOfYear - offset, reader.GetInt32(i));
                Assert.True(reader.IsDBNull(dates.Length));
                Assert.False(await reader.ReadAsync(token));
            }
        }
    }
}
