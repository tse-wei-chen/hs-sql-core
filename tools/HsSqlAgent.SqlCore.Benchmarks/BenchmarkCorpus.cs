using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

internal static class BenchmarkCorpus
{
    public static BenchmarkCase[] Create() =>
    [
        new BenchmarkCase("query-filter-order", "SELECT id, name FROM users WHERE id >= 42 ORDER BY id", false),
        new BenchmarkCase("query-cte", "WITH filtered AS (SELECT id FROM users WHERE id >= 5) SELECT id FROM filtered", false),
        new BenchmarkCase("dml-update", "UPDATE users SET name = 'Alice' WHERE id = 10", true),
        new BenchmarkCase("dml-delete", "DELETE FROM users WHERE id = 10", true),
        new BenchmarkCase("dml-insert", "INSERT INTO users (id, name) VALUES (10, 'Alice')", true),
        new BenchmarkCase("query-union", "SELECT id FROM users WHERE id = 11 UNION ALL SELECT id FROM users WHERE id = 22", false),
        new BenchmarkCase("query-derived-32", NestedDerived(32), false),
        new BenchmarkCase("query-scalar-32", NestedScalar(32), false)
    ];

    private static string NestedDerived(int depth)
    {
        var sql = "SELECT id FROM users WHERE id = 11";
        for (var i = 0; i < depth; i++)
            sql = $"SELECT d{i}.id FROM ({sql}) d{i}";
        return sql;
    }

    private static string NestedScalar(int depth)
    {
        var sql = "SELECT id FROM users WHERE id = 11";
        for (var i = 0; i < depth; i++)
            sql = $"SELECT ({sql}) AS id FROM users";
        return sql;
    }
}

internal sealed record BenchmarkCase(string Name, string Sql, bool IsDml)
{
    public CompiledSqlCommand Compile(SqlAgentToolType provider, SqlPlanValidationContext context) =>
        IsDml
            ? SqlCoreFacade.CompileDml(Sql, provider, provider, context)
            : SqlCoreFacade.CompileQuery(Sql, provider, provider, context, new SqlExecutionPlanPolicy(100));

    public static string OutputDigest(CompiledSqlCommand command) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new { command.Sql,
                Parameters = command.Parameters.Select(p => new {
                    Type = p.Value?.GetType().FullName, p.Value }) }))));

    public static void AssertEquivalent(
        CompiledSqlCommand expected,
        CompiledSqlCommand actual,
        SqlAgentToolType provider,
        string name)
    {
        if (!string.Equals(expected.Sql, actual.Sql, StringComparison.Ordinal) ||
            !expected.Parameters.Select(p => p.Value).SequenceEqual(actual.Parameters.Select(p => p.Value)) ||
            !string.Equals(expected.PlanFingerprint, actual.PlanFingerprint, StringComparison.Ordinal))
            throw new InvalidOperationException(
                $"Non-deterministic SqlCore compilation: {provider}/{name}.");
    }
}
