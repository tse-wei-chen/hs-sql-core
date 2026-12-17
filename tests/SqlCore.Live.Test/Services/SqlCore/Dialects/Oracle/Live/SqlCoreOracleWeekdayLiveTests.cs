using System.Globalization;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Oracle.ManagedDataAccess.Client;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreOracleWeekdayLiveTests
{
    [Fact]
    public async Task WeekdayNumbersMatchGregorianDatesAcrossSessionSettings()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_ORACLE_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Oracle weekday parity requires TEST_ORACLE_CONNECTION.");
            Assert.Skip("Oracle weekday parity requires TEST_ORACLE_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new OracleConnection(cs);
        for (var attempt = 0; ; attempt++)
        {
            try { await db.OpenAsync(token); break; }
            catch (OracleException) when (attempt < 60 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }

        var dates = new[] { "1899-12-30", "1899-12-31", "1900-01-01", "1900-01-07", "2000-02-29", "9999-12-31" };
        var expressions = dates.SelectMany((date, i) => new[]
        {
            "EXTRACT(ISODOW FROM DATE '" + date + "') AS i" + i,
            "EXTRACT(DOW FROM DATE '" + date + "') AS d" + i
        });
        var sql = "SELECT " + string.Join(", ", expressions) +
                  ", EXTRACT(ISODOW FROM CAST(NULL AS DATE)) AS ni, EXTRACT(DOW FROM CAST(NULL AS DATE)) AS nd";
        var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Postgres,
            SqlAgentToolType.Oracle, new SqlPlanValidationContext("oracle-weekday-live"),
            new SqlExecutionPlanPolicy(), token);

        foreach (var (territory, calendar) in new[] { ("AMERICA", "Gregorian"), ("UNITED KINGDOM", "Thai Buddha") })
        {
            using var territoryCommand = new OracleCommand("ALTER SESSION SET NLS_TERRITORY = '" + territory + "'", db);
            await territoryCommand.ExecuteNonQueryAsync(token);
            using var calendarCommand = new OracleCommand("ALTER SESSION SET NLS_CALENDAR = '" + calendar + "'", db);
            await calendarCommand.ExecuteNonQueryAsync(token);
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
            {
                var dow = (int)DateTime.ParseExact(dates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture).DayOfWeek;
                Assert.Equal(dow == 0 ? 7 : dow, reader.GetInt32(2 * i));
                Assert.Equal(dow, reader.GetInt32(2 * i + 1));
            }
            Assert.True(reader.IsDBNull(2 * dates.Length));
            Assert.True(reader.IsDBNull(2 * dates.Length + 1));
            Assert.False(await reader.ReadAsync(token));
        }
    }
}
