using System.Globalization;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Oracle.ManagedDataAccess.Client;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreOracleIsoYearLiveTests
{
    [Theory]
    [InlineData("ISOYEAR")]
    [InlineData("WEEK")]
    [InlineData("QUARTER")]
    public async Task IsoCalendarPartMatchesGregorianDateOracleUnderDifferentSessionCalendars(string part)
    {
        var cs = Environment.GetEnvironmentVariable("TEST_ORACLE_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Oracle ISO year parity requires TEST_ORACLE_CONNECTION.");
            Assert.Skip("Oracle ISO year parity requires TEST_ORACLE_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new OracleConnection(cs);
        for (var attempt = 0; ; attempt++)
        {
            try { await db.OpenAsync(token); break; }
            catch (OracleException) when (attempt < 60 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }

        var dates = part == "QUARTER"
            ? new[] { "2024-01-01", "2024-03-31", "2024-04-01", "2024-07-01", "2024-10-01", "2024-12-31", "2024-02-29" }
            : new[] { "1899-12-31", "2018-12-31", "2021-01-01", "2021-01-04", "2000-02-29", "9999-12-31" };
        var sql = "SELECT " + string.Join(", ", dates.Select((date, i) =>
            "EXTRACT(" + part + " FROM DATE '" + date + "') AS y" + i)) +
            ", EXTRACT(" + part + " FROM CAST(NULL AS DATE)) AS null_year";
        var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Postgres,
            SqlAgentToolType.Oracle, new SqlPlanValidationContext("oracle-iso-year-live"),
            new SqlExecutionPlanPolicy(), token);

        foreach (var setting in new[] { "Gregorian", "Thai Buddha" })
        {
            using var alter = new OracleCommand("ALTER SESSION SET NLS_CALENDAR = '" + setting + "'", db);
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
            {
                var date = DateTime.ParseExact(dates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                var expected = part switch
                {
                    "ISOYEAR" => ISOWeek.GetYear(date),
                    "WEEK" => ISOWeek.GetWeekOfYear(date),
                    "QUARTER" => (date.Month - 1) / 3 + 1,
                    _ => throw new InvalidOperationException("Unexpected date part.")
                };
                Assert.Equal(expected, reader.GetInt32(i));
            }
            Assert.True(reader.IsDBNull(dates.Length));
            Assert.False(await reader.ReadAsync(token));
        }
    }
}
