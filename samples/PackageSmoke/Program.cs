using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;

var validation = new SqlPlanValidationContext(
    "package-smoke",
    new HashSet<string>(["users"], StringComparer.OrdinalIgnoreCase));
var command = SqlCoreFacade.CompileQuery(
    "SELECT id FROM users WHERE id = 1", SqlAgentToolType.Postgres,
    SqlAgentToolType.Postgres, validation, new SqlExecutionPlanPolicy(20));

if (!command.Sql.Contains("SELECT", StringComparison.OrdinalIgnoreCase) ||
    !command.Parameters.Any(parameter => Equals(parameter.Value, 1)))
    throw new InvalidOperationException("The packaged compiler did not produce the expected parameterized query.");

Console.WriteLine("Packaged compiler produced a parameterized query.");

// Exercise the compiler-owned scalar domain on all supported providers.
// The trim job compares these exact observations against untrimmed execution.
foreach (var provider in Enum.GetValues<SqlAgentToolType>())
{
    var query = SqlCoreFacade.CompileQueryWithFacts(
        "SELECT id FROM users WHERE id = 7", provider, provider,
        validation, new SqlExecutionPlanPolicy(20));
    Require(query.Command.Parameters.Any(parameter => Equals(parameter.Value, 7))
        && query.Facts.ReferencedTables.Contains("users", StringComparer.OrdinalIgnoreCase)
        && query.Command.CompileEvidence is not null,
        $"Query evidence or typed parameter was lost for {provider}");

    var mutation = SqlCoreFacade.CompileDml(
        "UPDATE users SET name = 'Ada' WHERE id = 7", provider, provider, validation);
    Require(mutation.Parameters.Any(parameter => Equals(parameter.Value, "Ada"))
        && mutation.Parameters.Any(parameter => Equals(parameter.Value, 7))
        && mutation.CompileEvidence is not null,
        $"Mutation evidence or typed parameter was lost for {provider}");

    var invalid = SqlCoreFacade.TryCompileQuery(
        "SELECT FROM", provider, provider, validation, new SqlExecutionPlanPolicy());
    Require(!invalid.Success && invalid.TypedDiagnostics.Count > 0,
        $"Grammar rejection was lost for {provider}");

    try
    {
        SqlCoreFacade.CompileDml("DELETE FROM users", provider, provider, validation);
        throw new InvalidOperationException($"Mutation policy was bypassed for {provider}");
    }
    catch (UnauthorizedAccessException)
    {
        // Expected fail-closed default mutation policy.
    }

    Console.WriteLine($"{provider}|{query.Command.PlanFingerprint}|{mutation.PlanFingerprint}|{invalid.TypedDiagnostics[0].Code}");
}

var script = SqlCoreFacade.ParseScript("SELECT 1; SELECT 2;", SqlAgentToolType.Postgres);
Require(script.Statements.Count == 2, "Script statement segmentation was lost.");
Console.WriteLine($"script|{script.Statements.Count}");

static void Require(bool valid, string message)
{
    if (!valid) throw new InvalidOperationException(message);
}

