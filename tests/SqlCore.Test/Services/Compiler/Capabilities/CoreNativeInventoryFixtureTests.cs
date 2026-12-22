using System.Text.Json;
using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreNativeInventoryFixtureTests
{
    private static readonly SqlAgentToolType[] Providers = Enum.GetValues<SqlAgentToolType>();
    private static SqlProviderCapabilityProfile Profile(SqlAgentToolType provider) => new(provider,
        provider switch
        {
            SqlAgentToolType.Postgres => new Version(17, 0),
            SqlAgentToolType.MySQL => new Version(8, 4),
            SqlAgentToolType.Firebird => new Version(5, 0),
            SqlAgentToolType.MsSqlServer => new Version(16, 0),
            SqlAgentToolType.Oracle => new Version(26, 0),
            SqlAgentToolType.Sqlite => new Version(3, 50, 3),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        }, null, null, provider == SqlAgentToolType.Sqlite
            ? new Dictionary<string, string> { ["SQLITE_ENABLE_MATH_FUNCTIONS"] = "1" }
            : null);

    public static IEnumerable<object[]> Fixtures()
    {
        var assembly = typeof(CoreNativeInventoryFixtureTests).Assembly;
        foreach (var provider in Providers)
        {
            var resource = $"SqlCore.Test.NativeInventory.{provider}.json";
            using var stream = assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Missing resource {resource}");
            using var json = JsonDocument.Parse(stream);
            foreach (var entry in json.RootElement.EnumerateObject())
                yield return [provider, entry.Name, entry.Value[0].GetString()!];
        }
    }

    private static CompiledSqlCommand Compile(string expression, SqlAgentToolType source, SqlAgentToolType target) =>
        SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery($"SELECT {expression} FROM samples", source), target,
            new SqlPlanValidationContext("native-inventory"), new SqlExecutionPlanPolicy(), Profile(target));

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void InventoryFunctionsCompileForTheirProvider(SqlAgentToolType provider, string name, string args)
    {
        var expression = $"{name}({args})";
        Assert.False(string.IsNullOrWhiteSpace(Compile(expression, provider, provider).Sql));
        foreach (var target in Providers.Where(target => target != provider))
            Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, target));
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, "JSON_INSERT('{}', '$.x', 1, '$.y')")]
    [InlineData(SqlAgentToolType.Sqlite, "JSON_OBJECT('x')")]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_BUILD_OBJECT('x', 1, 'y')")]
    [InlineData(SqlAgentToolType.Sqlite, "JSON_REPLACE('{}', '$.x')")]
    public void RejectsIncompletePairs(SqlAgentToolType provider, string expression) =>
        Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, provider));

    public static IEnumerable<object[]> RegressionAggregates()
    {
        foreach (var name in "CORR COVAR_POP COVAR_SAMP REGR_AVGX REGR_AVGY REGR_COUNT REGR_INTERCEPT REGR_R2 REGR_SLOPE REGR_SXX REGR_SXY REGR_SYY".Split(' '))
            foreach (var provider in new[] { SqlAgentToolType.Postgres, SqlAgentToolType.Oracle, SqlAgentToolType.Firebird })
                yield return [name, provider];
    }

    [Theory]
    [MemberData(nameof(RegressionAggregates))]
    public void RegressionAggregatesAreNativeOnlyAndRequireTwoPlainArguments(string name, SqlAgentToolType provider)
    {
        Assert.Contains(name + "(", Compile($"{name}(a, b)", provider, provider).Sql, StringComparison.OrdinalIgnoreCase);
        foreach (var expression in new[] { $"{name}(a)", $"{name}(a, b, c)", $"{name}(DISTINCT a, b)", $"{name}(a, b) OVER ()" })
            Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, provider));
        foreach (var target in Providers.Where(target => target != provider))
            Assert.Throws<SqlCompilationException>(() => Compile($"{name}(a, b)", provider, target));
    }
}
