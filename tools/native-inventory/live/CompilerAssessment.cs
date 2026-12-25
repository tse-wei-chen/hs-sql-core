using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Ddl;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.SqlParsing;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.Script;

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
            var report = SqlCoreFacade.AnalyzeScript(sql, provider, SqlCatalogState.KnownEmpty());
            var operations = report.Statements.Select(s => s.TransactionProvenance.ControlOperation).ToArray();
            var verified = report.Diagnostics.Count == 0 &&
                report.Statements.All(s => s.Status == SqlStatementAnalysisStatus.Analyzed) &&
                operations.Contains(SqlTransactionControlOperation.Savepoint) &&
                operations.Contains(SqlTransactionControlOperation.RollbackToSavepoint);
            return new { sql, outcome = verified ? "ScriptAnalyzed" : "ScriptUnsupported",
                operations = operations.Select(op => op.ToString()) };
        }
        try
        {
            var profile = provider == SqlAgentToolType.MySQL && id == "select.tablesample"
                ? new SqlProviderCapabilityProfile(provider, new Version(8, 4), null, null,
                    new Dictionary<string, string> { ["MYSQL_HEATWAVE"] = "1" })
                : null;
            var command = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, provider, profile), provider,
                new SqlPlanValidationContext("offline-inventory"), new SqlExecutionPlanPolicy(), profile);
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
