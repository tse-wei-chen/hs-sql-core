using System.Data;
using System.Globalization;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;
using Microsoft.Data.SqlClient;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCoreSqlServerIsoYearLiveTests
{
    [Fact]
    public async Task IsoYearPreservesBoundaryDatesAndNullRegardlessOfDateFirst()
    {
        var cs = Environment.GetEnvironmentVariable("TEST_SQLSERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(cs))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("SQL Server ISO year parity requires TEST_SQLSERVER_CONNECTION.");
            Assert.Skip("SQL Server ISO year parity requires TEST_SQLSERVER_CONNECTION.");
        }

        var token = TestContext.Current.CancellationToken;
        await using var db = new SqlConnection(cs);
        for (var retry = 0; ; retry++)
        {
            try { await db.OpenAsync(token); break; }
            catch (SqlException) when (retry < 24 && !token.IsCancellationRequested)
            { await Task.Delay(TimeSpan.FromSeconds(3), token); }
        }

        var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.MsSqlServer,
            Version.Parse(db.ServerVersion));
        var dates = new[] { "0001-01-01", "1899-12-31", "2018-12-31", "2021-01-01", "9999-12-31" };
        var sql = "SELECT " + string.Join(", ", dates.Select((date, i) =>
            "EXTRACT(ISOYEAR FROM CAST('" + date + "' AS DATE)) AS y" + i)) +
            ", EXTRACT(ISOYEAR FROM CAST(NULL AS DATE)) AS null_year";
        var compiled = SqlCoreFacade.CompileQuery(sql, SqlAgentToolType.Postgres,
            SqlAgentToolType.MsSqlServer, new SqlPlanValidationContext("sqlserver-iso-year-live"),
            new SqlExecutionPlanPolicy(), profile);

        foreach (var first in new[] { 1, 7 })
        {
            await using var setting = new SqlCommand("SET DATEFIRST " + first, db);
            await setting.ExecuteNonQueryAsync(token);
            await using var command = new SqlCommand(compiled.Sql, db);
            foreach (var parameter in compiled.Parameters)
            {
                // Every DateTime in this date-only corpus represents a SQL DATE.
                // AddWithValue would infer legacy datetime (minimum year 1753).
                if (parameter.Value is DateTime date)
                    command.Parameters.Add(parameter.Name, SqlDbType.Date).Value = date;
                else
                    command.Parameters.AddWithValue(parameter.Name, parameter.Value ?? DBNull.Value);
            }
            await using var reader = await command.ExecuteReaderAsync(token);
            Assert.True(await reader.ReadAsync(token));
            for (var i = 0; i < dates.Length; i++)
                Assert.Equal(ISOWeek.GetYear(DateTime.ParseExact(dates[i], "yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    reader.GetInt32(i));
            Assert.True(reader.IsDBNull(dates.Length));
            Assert.False(await reader.ReadAsync(token));
        }
    }
}
