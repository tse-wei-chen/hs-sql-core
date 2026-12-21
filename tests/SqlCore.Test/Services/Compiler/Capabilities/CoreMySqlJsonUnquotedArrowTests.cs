using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreMySqlJsonUnquotedArrowTests
{
    private const string Sql = "SELECT payload->>'$.name' AS value FROM events";
    private static SqlProviderCapabilityProfile Profile(int patch) =>
        new(SqlAgentToolType.MySQL, new Version(5, 7, patch));

    [Fact]
    public void NativeTextExtractionPreservesUnquoting()
    {
        var profile = Profile(13);
        var parsed = SqlDocument.ParseQuery(Sql, SqlAgentToolType.MySQL, profile);
        var compiled = SqlCoreFacade.CompileQuery(parsed, SqlAgentToolType.MySQL,
            new SqlPlanValidationContext("mysql-json-text"), new SqlExecutionPlanPolicy(),
            targetProfile: profile);
        Assert.Contains("JSON_UNQUOTE(", compiled.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("JSON_EXTRACT(", compiled.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UnquotedArrowRequiresIndependentTargetVersion()
    {
        var parsed = SqlDocument.ParseQuery(Sql, SqlAgentToolType.MySQL, Profile(13));
        foreach (var target in new SqlProviderCapabilityProfile?[] { null, Profile(12) })
        {
            var error = Assert.Throws<SqlCompilationException>(() =>
                SqlCoreFacade.CompileQuery(parsed, SqlAgentToolType.MySQL,
                    new SqlPlanValidationContext("mysql-json-text-target-version"),
                    new SqlExecutionPlanPolicy(), targetProfile: target));
            Assert.Contains("json.operator.mysql_unquoted_arrow", error.Message);
        }
    }

    [Fact]
    public void UnquotedArrowRequiresItsOwnSourceVersion()
    {
        Assert.Throws<SqlParseException>(() =>
            SqlDocument.ParseQuery(Sql, SqlAgentToolType.MySQL, Profile(12)));
    }

    [Fact]
    public void UnquotedArrowCannotBorrowPostgresTextSemantics()
    {
        var parsed = SqlDocument.ParseQuery(Sql, SqlAgentToolType.MySQL, Profile(13));
        Assert.Throws<SqlCompilationException>(() =>
            SqlCoreFacade.CompileQuery(parsed, SqlAgentToolType.Postgres, new SqlPlanValidationContext("mysql-json-text-cross-target"), new SqlExecutionPlanPolicy(), TestContext.Current.CancellationToken));
    }
}
