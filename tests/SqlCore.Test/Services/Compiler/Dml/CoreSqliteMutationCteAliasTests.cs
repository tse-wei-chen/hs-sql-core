using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Dml;

public sealed class CoreSqliteMutationCteAliasTests
{
    private static readonly SqlProviderCapabilityProfile Profile =
        new(SqlAgentToolType.Sqlite, new Version(3, 35));
    private const string Prefix = "WITH picked AS (SELECT id FROM source_ids) ";

    [Theory]
    [InlineData("UPDATE users AS u SET qty = u.qty + 5 WHERE u.id IN (SELECT id FROM picked)", SqlStatementKind.Update)]
    [InlineData("DELETE FROM users AS u WHERE u.id IN (SELECT id FROM picked)", SqlStatementKind.Delete)]
    public void OrdinaryReadOnlyCteAndAliasPreserveNativeMutation(string sql, SqlStatementKind kind)
    {
        var command = Compile(Prefix + sql, "users", "source_ids");
        Assert.Equal(kind, command.Kind);
        Assert.StartsWith("WITH ", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(" AS ", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("WHERE", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("UPDATE users AS u SET qty = 0 WHERE u.id IN (SELECT id FROM picked)", "users")]
    [InlineData("DELETE FROM users AS u WHERE u.id IN (SELECT id FROM picked)", "source_ids")]
    public void AliasAndCteCannotHidePhysicalReadOrWriteTarget(string sql, string allowed)
    {
        var parsed = SqlDocument.ParseDml(Prefix + sql, SqlAgentToolType.Sqlite, Profile);
        var error = Assert.Throws<UnauthorizedAccessException>(() => SqlCoreFacade.CompileDml(
            parsed, SqlAgentToolType.Sqlite,
            new SqlPlanValidationContext("sqlite-cte-alias-denial",
                new HashSet<string>(StringComparer.OrdinalIgnoreCase) { allowed }),
            targetProfile: Profile, policy: null, conflictTargetAssurance: null));
        Assert.Contains(allowed == "users" ? "source_ids" : "users", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static CompiledSqlCommand Compile(string sql, params string[] allowed) =>
        SqlCoreFacade.CompileDml(
            SqlDocument.ParseDml(sql, SqlAgentToolType.Sqlite, Profile),
            SqlAgentToolType.Sqlite,
            new SqlPlanValidationContext("sqlite-cte-alias",
                new HashSet<string>(allowed, StringComparer.OrdinalIgnoreCase)),
            targetProfile: Profile, policy: null, conflictTargetAssurance: null);
}
