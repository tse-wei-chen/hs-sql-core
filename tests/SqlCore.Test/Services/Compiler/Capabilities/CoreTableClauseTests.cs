using HsSqlCore.Compiler;
using Xunit;
using static HsSqlCore.Compiler.Enums.SqlAgentToolType;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreTableClauseTests
{
    private static readonly SqlProviderCapabilityProfile HeatWave = new(MySQL,
        new Version(8, 4), null, null, new Dictionary<string, string> { ["MYSQL_HEATWAVE"] = "1" });

    private static CompiledSqlCommand Compile(string sql, SqlAgentToolType provider,
        SqlPlanValidationContext? context = null, SqlAgentToolType? target = null,
        SqlProviderCapabilityProfile? profile = null) =>
        SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, provider, profile), target ?? provider,
            context ?? new SqlPlanValidationContext("table-clauses"),
            new SqlExecutionPlanPolicy(), target is null ? profile : null);

    [Theory]
    [InlineData(Postgres, "samples TABLESAMPLE SYSTEM (10)", "TABLESAMPLE pg_catalog.system (10)")]
    [InlineData(Postgres, "samples AS s TABLESAMPLE BERNOULLI (12.5) REPEATABLE (42)",
        "\"samples\" AS \"s\" TABLESAMPLE pg_catalog.bernoulli (12.5) REPEATABLE (42)")]
    [InlineData(MySQL, "samples TABLESAMPLE SYSTEM (10)", "TABLESAMPLE SYSTEM (10)")]
    [InlineData(MySQL, "samples s TABLESAMPLE BERNOULLI (1)", "TABLESAMPLE BERNOULLI (1)")]
    [InlineData(MsSqlServer, "samples TABLESAMPLE (10 PERCENT)", "TABLESAMPLE SYSTEM (10 PERCENT)")]
    [InlineData(MsSqlServer, "samples s TABLESAMPLE SYSTEM (150 ROWS) REPEATABLE (7)",
        "[samples] AS [s] TABLESAMPLE SYSTEM (150 ROWS) REPEATABLE (7)")]
    [InlineData(Oracle, "samples SAMPLE (10)", "SAMPLE (10)")]
    [InlineData(Oracle, "samples SAMPLE BLOCK (0.5) SEED (4294967295) s", "SAMPLE BLOCK (0.5) SEED (4294967295) \"S\"")]
    [InlineData(MsSqlServer, "samples PIVOT (SUM(v) FOR k IN ([a],[b])) p",
        "PIVOT (SUM([v]) FOR [k] IN ([a], [b])) AS [p]")]
    [InlineData(MsSqlServer, "samples UNPIVOT (v FOR k IN (a,b)) u", "UNPIVOT ([v] FOR [k] IN ([a], [b])) AS [u]")]
    [InlineData(Oracle, "samples PIVOT (SUM(v) FOR k IN (1,2)) p", "PIVOT (SUM(\"V\") FOR \"K\" IN (1, 2)) \"P\"")]
    [InlineData(Oracle, "samples UNPIVOT (v FOR k IN (a,b)) u", "UNPIVOT (\"V\" FOR \"K\" IN (\"A\", \"B\")) \"U\"")]
    [InlineData(Oracle, "samples UNPIVOT INCLUDE NULLS (v FOR k IN (a,b)) u", "UNPIVOT INCLUDE NULLS")]
    public void NativeTableClausesKeepTheirShape(SqlAgentToolType provider, string source, string fragment)
    {
        var sql = $"SELECT * FROM {source} WHERE id = 7";
        var profile = provider == MySQL ? HeatWave : null;
        var command = Compile(sql, provider, profile: profile);
        Assert.Contains(fragment, command.Sql, StringComparison.Ordinal);
        Assert.Single(command.Parameters);
        Assert.Throws<SqlCompilationException>(() => Compile(sql, provider, target: Sqlite, profile: profile));
    }

    [Theory]
    [InlineData(Postgres, "samples TABLESAMPLE SYSTEM (-1)")]
    [InlineData(Postgres, "samples TABLESAMPLE SYSTEM (101)")]
    [InlineData(Postgres, "samples TABLESAMPLE SYSTEM (f())")]
    [InlineData(Postgres, "samples TABLESAMPLE foo (1)")]
    [InlineData(Postgres, "samples TABLESAMPLE (5 PERCENT)")]
    [InlineData(Oracle, "samples TABLESAMPLE SYSTEM (10)")]
    [InlineData(Oracle, "samples SAMPLE (100)")]
    [InlineData(Oracle, "samples SAMPLE (0)")]
    [InlineData(Oracle, "samples SAMPLE (5) SEED (4294967296)")]
    [InlineData(Oracle, "samples PIVOT (SUM(v) FOR k IN (f())) p")]
    [InlineData(Oracle, "samples PIVOT (SUM(v) FOR k IN (1,)) p")]
    [InlineData(MsSqlServer, "samples TABLESAMPLE BERNOULLI (1)")]
    [InlineData(MsSqlServer, "samples TABLESAMPLE (2.5 ROWS)")]
    [InlineData(MsSqlServer, "samples PIVOT (SUM(v) FOR k IN (a,b))")]
    [InlineData(MsSqlServer, "samples PIVOT (evil(v) FOR k IN (a,b)) p")]
    [InlineData(MsSqlServer, "samples PIVOT (SUM(v) FOR k IN (1,2)) p")]
    [InlineData(MsSqlServer, "samples UNPIVOT (v FOR k IN ()) u")]
    [InlineData(MsSqlServer, "samples UNPIVOT (v FOR k IN (a,b)) u; DROP TABLE users")]
    [InlineData(MySQL, "samples TABLESAMPLE SYSTEM (5) REPEATABLE (1)")]
    [InlineData(Sqlite, "samples TABLESAMPLE SYSTEM (5)")]
    [InlineData(Firebird, "samples PIVOT (MAX(v) FOR k IN (1)) p")]
    [InlineData(Postgres, "samples UNPIVOT (v FOR k IN (a,b)) u")]
    public void UnsupportedAndMalformedFormsAreRejected(SqlAgentToolType provider, string source)
    {
        var error = Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(
            $"SELECT * FROM {source}", provider, provider == MySQL ? HeatWave : null));
        Assert.NotNull(error.Diagnostic?.Span);
    }

    [Fact]
    public void SamplingRequiresHeatWaveOnBothSides()
    {
        const string sql = "SELECT * FROM samples TABLESAMPLE SYSTEM (10)";
        foreach (var profile in new SqlProviderCapabilityProfile?[]
        {
            null, new(MySQL, new Version(8, 4)),
            new(MySQL, new Version(8, 3), null, null, new Dictionary<string, string> { ["MYSQL_HEATWAVE"] = "1" })
        })
        {
            Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(sql, MySQL, profile));
            var doc = SqlDocument.ParseQuery(sql, MySQL, HeatWave);
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(doc, MySQL,
                new SqlPlanValidationContext("sampling"), new SqlExecutionPlanPolicy(), profile));
        }
    }

    [Theory]
    [InlineData(Postgres, 9, 4, "samples TABLESAMPLE SYSTEM (10)")]
    [InlineData(MsSqlServer, 8, 0, "samples PIVOT (COUNT(v) FOR k IN (a,b)) p")]
    [InlineData(Oracle, 10, 2, "samples UNPIVOT (v FOR k IN (a,b)) u")]
    public void OlderDeclaredVersionsFailOnEitherSide(SqlAgentToolType provider, int major, int minor, string source)
    {
        var sql = $"SELECT * FROM {source}";
        var old = new SqlProviderCapabilityProfile(provider, new Version(major, minor));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(sql, provider, old));
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, provider),
            provider, new SqlPlanValidationContext("versions"), new SqlExecutionPlanPolicy(), old));
    }

    [Fact]
    public void OraclePivotUsesEscapedStructuralConstants()
    {
        var result = Compile("SELECT p.label FROM samples PIVOT (MAX(v) FOR k IN ('a''b' AS label)) p WHERE id = 8", Oracle);
        Assert.Contains("IN ('a''b' AS \"LABEL\")", result.Sql);
        Assert.Single(result.Parameters);
    }

    [Theory]
    [InlineData("samples")]
    [InlineData("(SELECT id, k, v FROM samples WHERE id > 0) AS src")]
    public void PivotBindsPhysicalInputsAndExposesOnlyResultColumns(string source)
    {
        var context = new SqlPlanValidationContext("pivot").WithSchemaSnapshot(
            new SqlSchemaSnapshot(MsSqlServer, "v1", [new SqlSchemaTable("samples", ["id", "k", "v"])]));
        string Query(string column, string measure) =>
            $"SELECT p.id, p.{column} FROM {source} PIVOT (AVG({measure}) FOR k IN ([a],[b])) p";
        Assert.Contains("[p].[a]", Compile(Query("a", "v"), MsSqlServer, context).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(Query("v", "v"), MsSqlServer, context));
        Assert.Throws<SqlCompilationException>(() => Compile(Query("a", "missing"), MsSqlServer, context));
        var policy = new SqlPlanValidationContext("deny", new HashSet<string> { "other" });
        Assert.Throws<UnauthorizedAccessException>(() => Compile(Query("a", "v"), MsSqlServer, policy));
    }

    [Fact]
    public void RotationRejectsAmbiguousAndRepeatedInputs()
    {
        var context = new SqlPlanValidationContext("rotation").WithSchemaSnapshot(
            new SqlSchemaSnapshot(MsSqlServer, "v1", [new SqlSchemaTable("samples", ["id", "k", "v"])]));
        Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT p.id FROM (SELECT id,v,v,k FROM samples) s PIVOT (AVG(v) FOR k IN ([a])) p", MsSqlServer, context));
        Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT u.id FROM samples UNPIVOT (a FOR b IN (v,v)) u", MsSqlServer, context));
    }

    [Fact]
    public void UnpivotBindsCteWithoutAddingPhysicalTables()
    {
        const string sql = "WITH c AS (SELECT id,a,b FROM samples) SELECT u.v, u.k FROM c UNPIVOT (v FOR k IN (a,b)) u";
        var policy = new SqlPlanValidationContext("cte", new HashSet<string> { "samples" });
        Assert.Contains("UNPIVOT", Compile(sql, MsSqlServer, policy).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(
            "WITH c AS (SELECT id FROM samples) SELECT * FROM c TABLESAMPLE SYSTEM (1)", Postgres));
    }

    [Fact]
    public void SamplingPreservesTableScopeAndCannotBeUsedForMutation()
    {
        const string sql = "SELECT s.id FROM samples s TABLESAMPLE SYSTEM (5) JOIN users u ON s.id = u.id";
        Assert.Contains("\"s\".\"id\"", Compile(sql, Postgres).Sql);
        var context = new SqlPlanValidationContext("restricted", new HashSet<string> { "users" });
        Assert.Throws<UnauthorizedAccessException>(() => Compile(sql, Postgres, context));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(
            "INSERT INTO users (id) SELECT id FROM samples TABLESAMPLE SYSTEM (10)", Postgres));
        Assert.Contains("\"sample\".\"id\"", Compile("SELECT sample.id FROM samples sample", Postgres).Sql);
    }
}
