using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Ddl;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.SqlParsing;

// Compiler-only inventory. No connection, provider commands or SQL execution.
internal static class CompilerAssessment
{
    private static object Probe(SqlAgentToolType provider, string id, string sql)
    {
        if (id.StartsWith("ddl.", StringComparison.Ordinal))
        {
            var ddl = SqlCoreFacade.TryCompileDdl(sql, new DdlCompilationOptions(provider, provider));
            return new { sql, outcome = ddl.Success ? "Compiled" : "DdlRejected", code = ddl.ErrorCode };
        }
        if (id.StartsWith("transaction.", StringComparison.Ordinal))
        {
            var statement = SqlCoreFacade.ParseScript(sql, provider).Statements.Single();
            return new { sql, outcome = "Script" + statement.Status, kind = statement.Kind.ToString() };
        }
        try
        {
            var command = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, provider), provider,
                new SqlPlanValidationContext("offline-inventory"), new SqlExecutionPlanPolicy(), null);
            return new { sql, outcome = "Compiled", output = command.Sql };
        }
        catch (SqlParseException ex)
        {
            return new { sql, outcome = "ParseRejected", code = ex.Diagnostic?.Code, message = ex.Message };
        }
        catch (SqlCompilationException ex)
        {
            var missing = id.StartsWith("function.", StringComparison.Ordinal) &&
                ex.Message.Contains($"Function '{id[9..].ToUpperInvariant()}' is not registered for source dialect ", StringComparison.Ordinal);
            return new { sql, outcome = missing ? "Unregistered" : "CompileRejected",
                code = ex.Diagnostic?.Code, message = ex.Message };
        }
    }

    public static void Run()
    {
        while (Console.ReadLine() is { } line)
        {
            using var json = JsonDocument.Parse(line);
            var row = json.RootElement;
            var provider = Enum.Parse<SqlAgentToolType>(row.GetProperty("provider").GetString()!);
            var id = row.GetProperty("id").GetString()!;
            var probes = row.GetProperty("queries").EnumerateArray()
                .Select(q => Probe(provider, id, q.GetString()!)).ToArray();
            Console.WriteLine(JsonSerializer.Serialize(new { provider = provider.ToString(), id, probes }));
        }
    }
}
