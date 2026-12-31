using System.Data.Common;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using FirebirdSql.Data.FirebirdClient;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySql.Data.MySqlClient;
using Npgsql;
using Oracle.ManagedDataAccess.Client;

// A target shard executes the unmodified native source query for its own
// dialect and the unmodified compiler output for each of the other five.
// The comparison job joins source evidence from independent shards.
internal static class CrossDialectReplay
{
    private const string Table = "sqlcore_cross_fixture";
    private sealed record Direction(string source, string target);
    private sealed record Case(string id, string capability, bool ordered, bool required,
        string sql, Dictionary<string,string>? byProvider = null, Direction[]? directions = null, int[]? dateColumns = null, int[]? timestampColumns = null, int[]? booleanColumns = null)
    {
        public string Input(string provider) => byProvider?.GetValueOrDefault(provider) ?? sql;
        public bool HasNative(string provider) => directions == null || directions.Any(d => d.source == provider);
        public IEnumerable<string> SourcesFor(string target) => directions == null
            ? Providers.Where(p => p != target)
            : directions.Where(d => d.target == target).Select(d => d.source);
    }
    private sealed record Cell(string kind, string? value);
    private sealed record Result(int columns, List<Cell[]> rows, string[]? driverTypes);
    private static readonly string[] Providers = ["Firebird", "MsSqlServer", "MySQL", "Oracle", "Postgres", "Sqlite"];
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static async Task Run(string target)
    {
        if (!Providers.Contains(target)) throw new ArgumentException(target);
        var cases = JsonSerializer.Deserialize<Case[]>(File.ReadAllText("tools/cross-dialect/cases.json"), Json)!;
        if (cases.Length == 0 || cases.Select(c => c.id).Distinct().Count() != cases.Length)
            throw new InvalidDataException("Missing or repeated cross-dialect fixtures.");
        foreach (var fixture in cases.Where(c => c.directions != null))
        {
            var directions = fixture.directions!;
            if (directions.Length == 0 || directions.Distinct().Count() != directions.Length ||
                directions.Any(d => !Providers.Contains(d.source) || !Providers.Contains(d.target) ||
                    d.source == d.target || fixture.byProvider == null ||
                    !fixture.byProvider.TryGetValue(d.source, out var sql) || string.IsNullOrWhiteSpace(sql)))
                throw new InvalidDataException("Invalid directed fixture: " + fixture.id);
        }
        var dialect = Enum.Parse<SqlAgentToolType>(target);
        await using var db = await Connect(target);
        var version = db.ServerVersion;
        RequireProfileRuntime(target, version);
        await Setup(db, target);
        var output = new List<object>();
        foreach (var fixture in cases)
        {
            if (fixture.HasNative(target))
            {
                var input = fixture.Input(target);
                try
                {
                    var native = await Read(db, input, null, fixture, target);
                    output.Add(new { kind = "native", source = target, target, version, fixture.id, input,
                        outcome = "Executed", result = native });
                }
                catch (DbException ex)
                {
                    output.Add(new { kind = "native", source = target, target, version, fixture.id, input,
                        outcome = "NativeError", error = ex.Message });
                }
            }
            foreach (var source in fixture.SourcesFor(target))
            {
                var sql = fixture.Input(source);
                var sourceDialect = Enum.Parse<SqlAgentToolType>(source);
                CompiledSqlCommand compiled;
                try
                {
                    var snapshot = new SqlSchemaSnapshot(sourceDialect, "cross-dialect-fixture-v1",
                    [
                        SqlSchemaTable.WithTypes(CatalogIdentifier(source, Table),
                        [
                            new SqlSchemaColumn(CatalogIdentifier(source, "id"), SqlSchemaValueKind.Numeric),
                            new SqlSchemaColumn(CatalogIdentifier(source, "grp"), SqlSchemaValueKind.Numeric),
                            new SqlSchemaColumn(CatalogIdentifier(source, "score"), SqlSchemaValueKind.Numeric),
                            new SqlSchemaColumn(CatalogIdentifier(source, "label"), SqlSchemaValueKind.Text),
                            new SqlSchemaColumn(CatalogIdentifier(source, "amount"), SqlSchemaValueKind.Numeric)
                        ])
                    ]);
                    var document = SqlDocument.ParseQuery(sql, sourceDialect, FixtureProfile(source, fixture));
                    compiled = SqlCoreFacade.CompileQuery(document, dialect,
                        new SqlPlanValidationContext("cross-dialect-audit-v1").WithSchemaSnapshot(snapshot),
                        new SqlExecutionPlanPolicy(0), FixtureProfile(target, fixture));
                }
                catch (SqlParseException ex)
                {
                    output.Add(new { kind = "compiled", source, target, version, fixture.id, input = sql,
                        outcome = "ParseRejected", error = ex.Message });
                    continue;
                }
                catch (SqlCompilationException ex)
                {
                    output.Add(new { kind = "compiled", source, target, version, fixture.id, input = sql,
                        outcome = "CompileRejected", error = ex.Message });
                    continue;
                }
                try
                {
                    var result = await Read(db, compiled.Sql, compiled, fixture, target);
                    output.Add(new { kind = "compiled", source, target, version, fixture.id, input = sql,
                        rendered = compiled.Sql, outcome = "Executed", result });
                }
                catch (DbException ex)
                {
                    output.Add(new { kind = "compiled", source, target, version, fixture.id, input = sql,
                        rendered = compiled.Sql, outcome = "TargetError", error = ex.Message });
                }
            }
        }
        Directory.CreateDirectory("artifacts/cross-dialect/live");
        File.WriteAllText($"artifacts/cross-dialect/live/{target}.json",
            JsonSerializer.Serialize(output, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Console.WriteLine($"{target} {version}: {output.Count} native/compiled observations");
    }

    // These are bounded compiler contracts, not inferred support for all
    // features of a release. A source profile is only credited when its own
    // independently executed shard attests the runtime version and raw SQL.
    private static SqlProviderCapabilityProfile? FixtureProfile(string provider, Case fixture)
    {
        var dialect = Enum.Parse<SqlAgentToolType>(provider);
        if (fixture.capability == "select.recursive_cte")
            return provider switch
            {
                "Firebird" => new(dialect, new Version(4, 0)),
                "MySQL" => new(dialect, new Version(8, 0, 31)),
                "Sqlite" => new(dialect, new Version(3, 39)),
                "Oracle" => new(dialect, new Version(26, 0)),
                "MsSqlServer" => new(dialect, new Version(9, 0)),
                _ => null
            };
        if (fixture.capability is "select.apply_join" or "select.lateral_derived")
            return provider switch
            {
                "Firebird" => new(dialect, new Version(4, 0)),
                "MySQL" => new(dialect, new Version(8, 0, 14)),
                "Oracle" => new(dialect, new Version(26, 0)),
                _ => null
            };
        if (fixture.capability == "join.full" && provider == "Sqlite")
            return new(dialect, new Version(3, 39));
        if (fixture.capability is "window.groups" or "window.exclude")
            return provider switch
            {
                "Oracle" => new(dialect, new Version(26, 0)),
                "Sqlite" => new(dialect, new Version(3, 30)),
                _ => null
            };
        if (fixture.capability == "select.fetch_percent" && provider == "Firebird")
            return new(dialect, new Version(4, 0));
        if (fixture.capability is "set.except_all" or "set.intersect_all" or "select.distinct_on")
            return provider switch
            {
                "Firebird" => new(dialect, new Version(4, 0)),
                "MySQL" => new(dialect, new Version(8, 0, 31)),
                "Sqlite" => new(dialect, new Version(3, 30)),
                _ => null
            };
        if (fixture.capability is not ("aggregate.filtered_count" or "aggregate.filtered_distinct_count"))
            return null;
        return provider switch
        {
            "Firebird" => new(dialect, new Version(4, 0)),
            "Sqlite" => new(dialect, new Version(3, 30)),
            // Oracle Database 26ai 23.26.x release-update version numbering
            // is distinct from the compiler's documented 26.0 product gate.
            "Oracle" => new(dialect, new Version(26, 0)),
            _ => null
        };
    }

    private static void RequireProfileRuntime(string provider, string raw)
    {
        // Do not silently apply profiles to a different/older runtime.
        if (provider == "MySQL")
        {
            var mysql = System.Text.RegularExpressions.Regex.Match(raw, @"[0-9]+\.[0-9]+\.[0-9]+");
            if (!mysql.Success || !Version.TryParse(mysql.Value, out var mysqlVersion) ||
                mysqlVersion < new Version(8, 0, 31))
                throw new InvalidDataException($"Runtime MySQL {raw} does not satisfy the LATERAL and Set ALL profiles.");
            return;
        }
        var match = System.Text.RegularExpressions.Regex.Match(raw, @"[0-9]+\.[0-9]+");
        if (provider is not ("Firebird" or "Sqlite" or "Oracle")) return;
        if (!match.Success || !Version.TryParse(match.Value, out var version))
            throw new InvalidDataException($"Cannot attest {provider} runtime version: {raw}");
        var valid = provider switch
        {
            "Firebird" => version >= new Version(4, 0),
            "Sqlite" => version >= new Version(3, 39),
            "Oracle" => version.Major == 23 && version.Minor >= 26 || version.Major >= 26,
            _ => false
        };
        if (!valid) throw new InvalidDataException($"Runtime {provider} {raw} does not satisfy the candidate runtime profiles.");
    }

    // Snapshot identifiers are exact physical catalog names, not the raw unquoted SQL spelling.
    // Oracle and Firebird fold unquoted fixture identifiers to upper case.
    private static string CatalogIdentifier(string provider, string name) =>
        provider is "Oracle" or "Firebird" ? name.ToUpperInvariant() : name;

    private static async Task<DbConnection> Connect(string provider)
    {
        var cs = Environment.GetEnvironmentVariable("INVENTORY_CONNECTION");
        if (provider != "Sqlite" && string.IsNullOrWhiteSpace(cs))
            throw new InvalidOperationException("INVENTORY_CONNECTION is required for " + provider);
        DbConnection Create() => provider switch
        {
            "Postgres" => new NpgsqlConnection(cs),
            "MySQL" => new MySqlConnection(cs),
            "MsSqlServer" => new SqlConnection(cs),
            "Oracle" => new OracleConnection(cs),
            "Firebird" => new FbConnection(cs),
            "Sqlite" => new SqliteConnection("Data Source=:memory:"),
            _ => throw new ArgumentException(provider)
        };
        for (var attempt=0;;attempt++)
        {
            var db = Create();
            try { await db.OpenAsync(); return db; }
            catch (DbException) when (attempt < 60)
            { await db.DisposeAsync(); await Task.Delay(3000); }
        }
    }

    private static async Task Setup(DbConnection db, string provider)
    {
        // All connections belong to new disposable databases in CI. The flag
        // prevents accidental fixture creation against an application server.
        if (Environment.GetEnvironmentVariable("CROSS_DIALECT_DISPOSABLE") != "1")
            throw new InvalidOperationException("Only a disposable fixture database may be used.");
        await Execute($"CREATE TABLE {Table} (id INTEGER NOT NULL PRIMARY KEY, grp INTEGER NOT NULL, score INTEGER, label VARCHAR(20), amount DECIMAL(12,4))");
        foreach (var values in new[] {
            "1,1,10,'Ada',12.1250", "2,1,NULL,'Bea',-0.2500", "3,1,10,'Bea',0.1250",
            "4,2,-5,NULL,NULL", "5,2,0,'Dana',100.5000", "6,2,0,'Dana',0.0000" })
            await Execute($"INSERT INTO {Table} (id,grp,score,label,amount) VALUES ({values})");
        async Task Execute(string sql)
        {
            await using var command = db.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }
    }

    private static async Task<Result> Read(DbConnection db, string sql, CompiledSqlCommand? compiled, Case fixture, string provider)
    {
        await using var command = db.CreateCommand();
        command.CommandText = sql;
        if (command is OracleCommand oracle) oracle.BindByName = true;
        if (compiled != null)
        {
            foreach (var binding in compiled.Parameters)
            {
                var parameter = command.CreateParameter();
                parameter.ParameterName = command is OracleCommand ? binding.Name.TrimStart(':') : binding.Name;
                parameter.Value = binding.Value ?? DBNull.Value;
                command.Parameters.Add(parameter);
            }
        }
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Cell[]>();
        var dateColumns = fixture.dateColumns ?? [];
        var timestampColumns = fixture.timestampColumns ?? [];
        var booleanColumns = fixture.booleanColumns ?? [];
        var domainColumns = dateColumns.Concat(timestampColumns).Concat(booleanColumns).ToArray();
        if (domainColumns.Distinct().Count() != domainColumns.Length ||
            domainColumns.Any(c => c < 0 || c >= reader.FieldCount))
            throw new InvalidDataException("Invalid declared result domain: " + fixture.id);
        string[]? driverTypes = null;
        while (await reader.ReadAsync())
        {
            // SQLite exposes expression metadata only after the first read.
            if (driverTypes is null && fixture.capability is ("expression.boolean_select" or "select.recursive_cte"))
                driverTypes = Enumerable.Range(0, reader.FieldCount)
                    .Select(i => reader.GetFieldType(i).FullName ?? throw new InvalidDataException("Missing driver type"))
                    .ToArray();
            var values = new Cell[reader.FieldCount];
            for (var column=0;column<values.Length;column++)
                values[column] = reader.IsDBNull(column) ? new("null",null)
                    : dateColumns.Contains(column) ? NormalizeDate(reader.GetValue(column), provider)
                    : timestampColumns.Contains(column) ? NormalizeTimestamp(reader.GetValue(column), provider)
                    : booleanColumns.Contains(column) ? NormalizeBoolean(reader.GetValue(column), provider)
                    : Normalize(reader.GetValue(column));
            rows.Add(values);
        }
        return new(reader.FieldCount,rows,driverTypes);
    }
    // MySQL/SQLite transport comparison truth values as integers. Only
    // explicitly declared Boolean fixture columns may use that encoding;
    // strict 0/1, no truthiness or text coercion.
    private static Cell NormalizeBoolean(object value, string provider)
    {
        if (value is bool b) return new("boolean", b ? "true" : "false");
        if (provider is "MySQL" or "Sqlite")
        {
            var cell = Normalize(value);
            if (cell.kind == "number" && cell.value is "0" or "1")
                return new("boolean", cell.value == "1" ? "true" : "false");
        }
        throw new InvalidDataException("Non-Boolean result from " + provider + ": " + value.GetType().FullName);
    }

    // DATE is a distinct logical domain. SQLite alone transports dates as
    // ISO calendar strings; never reinterpret general text or discard a
    // non-midnight clock value to manufacture semantic equality.
    private static Cell NormalizeDate(object value, string provider)
    {
        var date = value switch
        {
            DateOnly d => d,
            DateTime dt when dt.TimeOfDay == TimeSpan.Zero => DateOnly.FromDateTime(dt),
            string s when provider == "Sqlite" &&
                DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var parsed) => parsed,
            _ => throw new InvalidDataException("Non-date result from " + provider + ": " + value.GetType().FullName)
        };
        return new("date", date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    // No fractional truncation or timezone conversion is permitted. The
    // bounded fixed-interval fixture explicitly expects a local timestamp.
    private static Cell NormalizeTimestamp(object value, string provider)
    {
        const string format = "yyyy-MM-dd HH:mm:ss";
        var stamp = value switch
        {
            DateTime dt when dt.Kind != DateTimeKind.Utc && dt.Ticks % TimeSpan.TicksPerSecond == 0 => dt,
            string s when provider == "Sqlite" &&
                DateTime.TryParseExact(s, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) => parsed,
            _ => throw new InvalidDataException("Non-local whole-second timestamp from " + provider + ": " + value.GetType().FullName)
        };
        return new("timestamp", stamp.ToString(format, CultureInfo.InvariantCulture));
    }

    // Preserve NULL, text, boolean, binary and numeric domains. Numeric
    // transport widths/scales differ; the fixture uses exactly representable
    // decimal fractions so no approximate tolerance or text coercion is used.
    private static Cell Normalize(object value) => value switch
    {
        string s => new("text",s),
        bool b => new("boolean", b ? "true" : "false"),
        byte[] bytes => new("binary", Convert.ToHexString(bytes)),
        decimal d => new("number", d.ToString("G29",CultureInfo.InvariantCulture)),
        double d when double.IsFinite(d) => new("number", d.ToString("R",CultureInfo.InvariantCulture)),
        float f when float.IsFinite(f) => new("number", f.ToString("R",CultureInfo.InvariantCulture)),
        byte or sbyte or short or ushort or int or uint or long or ulong or BigInteger =>
            new("number", Convert.ToString(value,CultureInfo.InvariantCulture)),
        _ => throw new InvalidDataException("Unmodeled result transport type: " + value.GetType().FullName)
    };
}
