using System.Text.Json;
using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreOracleArrayCompatibilityTests
{
    private const SqlAgentToolType Oracle = SqlAgentToolType.Oracle;
    public static IEnumerable<object[]> Cases()
    {
        using var resource = typeof(CoreOracleArrayCompatibilityTests).Assembly
            .GetManifestResourceStream("SqlCore.Test.NativeInventory.oracle-array-compat.json")!;
        using var doc = JsonDocument.Parse(resource);
        foreach (var item in doc.RootElement.EnumerateArray())
            yield return [item.GetProperty("name").GetString()!, item.GetProperty("input").GetString()!];
    }

    private static SqlProviderCapabilityProfile Profile(string name, bool enable, bool individual) =>
        new(Oracle, new Version(23,26,3), null, null, new Dictionary<string,string> {
            ["NATIVE_" + name.ToUpperInvariant()] = individual ? "1" : "0",
            ["ORACLE_JSON_ARRAY_COMPAT"] = enable ? "1" : "0"
        });

    private static CompiledSqlCommand Compile(string sql, SqlProviderCapabilityProfile profile) =>
        SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql,Oracle),Oracle,
            new SqlPlanValidationContext("oracle-arrays"),new SqlExecutionPlanPolicy(),profile);

    [Theory]
    [MemberData(nameof(Cases))]
    public void TranslationRequiresBothSettingsAndNeverRendersTheMissingName(string name, string input)
    {
        var target = Profile(name,true,true);
        var capability = Assert.Single(SqlCapabilityMatrix.ForProvider(Oracle,target).Capabilities,
            c => c.Id == "function."+name);
        Assert.Equal(SqlCapabilityStatus.Translated,capability.Status);
        Assert.Contains("SQL/JSON",capability.Detail);
        var command = Compile(input,target);
        Assert.DoesNotContain(name+"(",command.Sql,StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CORE_INVENTORY_",command.Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(input,Profile(name,false,true)));
        Assert.Throws<SqlCompilationException>(() => Compile(input,Profile(name,true,false)));
    }

    [Theory]
    [InlineData("ARRAY_SLICE(numbers,lo,3)")]
    [InlineData("ARRAY_INSERT(numbers,1)")]
    [InlineData("ARRAY_REMOVE_AT(numbers,'0]')")]
    [InlineData("ARRAY_SIZE(numbers,opts)")]
    [InlineData("ARRAY_GENERATE_RANGE(0,10,0)")]
    [InlineData("ARRAY_GENERATE_RANGE(0,10001)")]
    [InlineData("ARRAY_GENERATE_RANGE(0,1000001,1000)")]
    public void RejectsUnverifiedShapeOrUnsafeBounds(string expr)
    {
        var profile = Profile(expr.Split('(')[0],true,true);
        Assert.Throws<SqlCompilationException>(() => Compile("SELECT "+expr+" FROM replay_arrays",profile));
    }

    [Fact]
    public void IndexIsGrammarAndPayloadIsBound()
    {
        var compiled = Compile("SELECT ARRAY_INSERT(numbers,1,827) FROM replay_arrays", Profile("array_insert",true,true));
        Assert.Contains("INSERT '$[1]'",compiled.Sql);
        Assert.DoesNotContain("827",compiled.Sql);
        Assert.Single(compiled.Parameters);
    }
}
