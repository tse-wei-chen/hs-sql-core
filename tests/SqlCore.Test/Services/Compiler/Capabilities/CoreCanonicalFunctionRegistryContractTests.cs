using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreCanonicalFunctionRegistryContractTests
{
    [Fact]
    public void Floor_AndNativeReplace_EnforceDialectAndArity()
    {
        foreach (var source in Enum.GetValues<SqlAgentToolType>())
        {
            Assert.Contains("REPLACE(", Compile("SELECT REPLACE(name, 'a', 'x') FROM orders", source, source).Sql,
                StringComparison.OrdinalIgnoreCase);
            const string remove = "SELECT REPLACE(name, 'a') FROM orders";
            if (source == SqlAgentToolType.Oracle)
                Assert.Contains("REPLACE(", Compile(remove, source, source).Sql, StringComparison.OrdinalIgnoreCase);
            else
                Assert.Throws<SqlCompilationException>(() => Compile(remove, source, source));
            foreach (var target in Enum.GetValues<SqlAgentToolType>())
            {
                if (source != target)
                    Assert.Contains("native-only", Assert.Throws<SqlCompilationException>(() =>
                        Compile("SELECT REPLACE(name, 'a', 'x') FROM orders", source, target)).Message);
                if (target != SqlAgentToolType.Sqlite)
                    Assert.Contains("FLOOR(", Compile("SELECT FLOOR(amount) FROM orders", source, target).Sql,
                        StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Theory]
    [InlineData("FLOOR(amount, 1)")]
    [InlineData("FLOOR(amount) OVER ()")]
    [InlineData("REPLACE(name, 'a', 'x', 'y')")]
    [InlineData("REPLACE(name, 'a', 'x') OVER ()")]
    public void ScalarContracts_RejectInvalidShapes(string expression) =>
        Assert.Throws<SqlCompilationException>(() => Compile($"SELECT {expression} FROM orders",
            SqlAgentToolType.Postgres, SqlAgentToolType.Postgres));

    [Theory]
    [InlineData(34, "1", false)]
    [InlineData(35, "0", false)]
    [InlineData(35, "1", true)]
    public void SqliteFloor_RequiresVersionAndBuildOption(int minor, string option, bool supported)
    {
        var target = SqlAgentToolType.Sqlite;
        var profile = new SqlProviderCapabilityProfile(target, new Version(3, minor), null, null,
            new Dictionary<string,string> { ["SQLITE_ENABLE_MATH_FUNCTIONS"] = option });
        var entry = Assert.Single(SqlCapabilityMatrix.ForProvider(target, profile).Capabilities, c => c.Id == "function.floor");
        Assert.Equal(supported ? SqlCapabilityStatus.Supported : SqlCapabilityStatus.Rejected, entry.Status);
        var parsed = SqlDocument.ParseQuery("SELECT ABS(FLOOR(amount)) FROM orders", SqlAgentToolType.Postgres);
        CompiledSqlCommand Run(SqlProviderCapabilityProfile? p) => SqlCoreFacade.CompileQuery(parsed, target,
            new SqlPlanValidationContext("floor"), new SqlExecutionPlanPolicy(), p);
        Assert.Contains("function.floor", Assert.Throws<SqlCompilationException>(() => Run(null)).Message);
        if (supported)
            Assert.Contains("FLOOR(", Run(profile).Sql, StringComparison.OrdinalIgnoreCase);
        else
            Assert.Contains("function.floor", Assert.Throws<SqlCompilationException>(() => Run(profile)).Message);
    }

    [Theory]
    [InlineData("LTRIM", "LEADING")]
    [InlineData("RTRIM", "TRAILING")]
    public void Firebird_UsesDirectionalTrim(string function, string direction)
    {
        var sql = Compile($"SELECT {function}(name) FROM orders", SqlAgentToolType.Postgres, SqlAgentToolType.Firebird).Sql;
        Assert.Contains($"TRIM({direction} FROM ", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(function + "(", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Round_SqlServerTargetSuppliesOnlyMissingScale()
    {
        var sql = Compile("SELECT ROUND(amount) FROM orders", SqlAgentToolType.Postgres, SqlAgentToolType.MsSqlServer).Sql;
        Assert.Contains("ROUND([amount], 0)", sql, StringComparison.OrdinalIgnoreCase);
        var explicitScale = Compile("SELECT ROUND(amount, 2) FROM orders", SqlAgentToolType.Postgres, SqlAgentToolType.MsSqlServer).Sql;
        Assert.DoesNotContain(", 0)", explicitScale);
        var qualified = Compile("SELECT dbo.ROUND(amount) FROM orders", SqlAgentToolType.MsSqlServer, SqlAgentToolType.MsSqlServer).Sql;
        Assert.DoesNotContain(", 0)", qualified);
    }

    [Theory]
    [InlineData("SELECT ABS(amount) FROM orders")]
    [InlineData("SELECT ROUND(amount, 2) FROM orders")]
    [InlineData("SELECT SUM(amount) FROM orders")]
    [InlineData("SELECT ROW_NUMBER() OVER (ORDER BY id) FROM orders")]
    public void Compile_RepresentativeDirectPortableFunctions_RemainSupported(string sql)
    {
        var command = Compile(
            sql,
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres);

        Assert.False(string.IsNullOrWhiteSpace(command.Sql));
    }

    [Fact]
    public void Compile_DirectPortableFunctionArity_RemainsCanonicalPlanContract()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT ROUND(amount, 1, 2) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres));

        Assert.Contains("ROUND", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("1-2", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_WindowFunction_StillRequiresOver()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT LAG(amount) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres));

        Assert.Contains("LAG", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("requires an OVER clause", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_ScalarFunction_StillRejectsOver()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT ABS(amount) OVER (ORDER BY id) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres));

        Assert.Contains("ABS", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("does not support OVER", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_AggregateRole_StillRejectsWherePlacement()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT id FROM orders WHERE SUM(amount) > 0",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres));

        Assert.Contains(
            "Aggregate function 'SUM'",
            error.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_CountDistinctWildcard_RemainsRejectedByCanonicalPlanShapeContract()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT COUNT(DISTINCT *) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres));

        Assert.Contains("COUNT(DISTINCT *)", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("not a valid Core aggregate shape", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_FilterModifier_RemainsEnabledForCanonicalAggregate()
    {
        var command = Compile(
            "SELECT SUM(amount) FILTER (WHERE amount > 0) FROM orders",
            SqlAgentToolType.Postgres,
            SqlAgentToolType.Postgres);

        Assert.Contains("FILTER", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Compile_MySqlGroupConcatInWhere_StillUsesCanonicalAggregatePlacement()
    {
        var error = Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT name FROM users WHERE GROUP_CONCAT(name) = 'x'",
            SqlAgentToolType.MySQL,
            SqlAgentToolType.MySQL));

        Assert.Contains(
            "Aggregate function 'CORE_STRING_AGG'",
            error.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(
        "SELECT DATEADD(DAY, 1, created_at) FROM orders",
        SqlAgentToolType.MsSqlServer,
        "DATEADD(")]
    [InlineData(
        "SELECT DATEDIFF(DAY, created_at, completed_at) FROM orders",
        SqlAgentToolType.MsSqlServer,
        "DATEDIFF(")]
    [InlineData(
        "SELECT EXTRACT(YEAR FROM created_at) FROM orders",
        SqlAgentToolType.Postgres,
        "EXTRACT(")]
    [InlineData(
        "SELECT DATE_FORMAT(created_at, '%Y-%m-%d') FROM orders",
        SqlAgentToolType.MySQL,
        "DATE_FORMAT(")]
    [InlineData(
        "SELECT TO_DATE(value, 'YYYY-MM-DD') FROM records",
        SqlAgentToolType.Postgres,
        "TO_DATE(")]
    [InlineData(
        "SELECT CHARINDEX('x', name) FROM users",
        SqlAgentToolType.MsSqlServer,
        "CHARINDEX(")]
    [InlineData(
        "SELECT JSON_EXTRACT(payload, '$.id') FROM events",
        SqlAgentToolType.MySQL,
        "JSON_EXTRACT(")]
    [InlineData(
        "SELECT JSON_SET(payload, '$.id', 1) FROM events",
        SqlAgentToolType.MySQL,
        "JSON_SET(")]
    [InlineData(
        "SELECT REGEXP_LIKE(name, '^a') FROM users",
        SqlAgentToolType.MySQL,
        "REGEXP_LIKE(")]
    [InlineData(
        "SELECT CURRENT_DATE FROM users",
        SqlAgentToolType.Postgres,
        "CURRENT_DATE")]
    [InlineData(
        "SELECT CURRENT_TIME FROM users",
        SqlAgentToolType.Postgres,
        "CURRENT_TIME")]
    [InlineData(
        "SELECT CURRENT_TIMESTAMP FROM users",
        SqlAgentToolType.Postgres,
        "CURRENT_TIMESTAMP")]
    [InlineData(
        "SELECT STRING_AGG(name, ',') FROM users",
        SqlAgentToolType.Postgres,
        "STRING_AGG(")]
    public void Compile_SpecializedCanonicalFunction_NativeLoweringRegistryPreservesDispatch(
        string sql,
        SqlAgentToolType provider,
        string expectedSql)
    {
        var command = Compile(sql, provider, provider);

        Assert.Contains(expectedSql, command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CORE_", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    private static CompiledSqlCommand Compile(
        string sql,
        SqlAgentToolType sourceDialect,
        SqlAgentToolType targetProvider) =>
        SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(sql, sourceDialect),
            targetProvider,
            new SqlPlanValidationContext("canonical-function-registry-v1"),
            new SqlExecutionPlanPolicy());
}
