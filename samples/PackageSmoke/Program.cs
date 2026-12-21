using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;

var allowedTables = new HashSet<string>(["users"], StringComparer.OrdinalIgnoreCase);
var validation = new SqlPlanValidationContext("package-smoke", allowedTables);
// The packaged contract must retain the original policy, even if the host
// subsequently reuses or changes its mutable input collection.
allowedTables.Clear();
allowedTables.Add("orders");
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

    // Test the new API against the actual restored package, including
    // trimming and Native AOT. Facts are structural, not a compiler verdict.
    var facts = SqlCoreInspection.GetMutationFacts(
        "INSERT INTO users (id) VALUES (1)", provider, null);
    Require(facts.Kind == SqlStatementKind.Insert &&
        facts.InsertSource == SqlInsertSourceKind.Values && !facts.HasConflict,
        $"Mutation routing facts were lost for {provider}");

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

    // Use the public result contract and require the precise policy diagnostic,
    // not just any exception or a generic failed result.
    var denied = SqlCoreFacade.TryCompileQuery("SELECT id FROM orders", provider, provider,
        validation, new SqlExecutionPlanPolicy());
    Require(!denied.Success &&
        denied.ErrorCode == "SQL_POLICY_DENIED" &&
        denied.TypedDiagnostics.Any(d => d.Code == "SQL_POLICY_TABLE_NOT_ALLOWED"),
        $"Captured table policy was bypassed or lost its diagnostic for {provider}");

    Console.WriteLine($"{provider}|{query.Command.PlanFingerprint}|{mutation.PlanFingerprint}|{invalid.TypedDiagnostics[0].Code}");
}

var script = SqlCoreFacade.ParseScript("SELECT 1; SELECT 2;", SqlAgentToolType.Postgres);
Require(script.Statements.Count == 2, "Script statement segmentation was lost.");
Console.WriteLine($"script|{script.Statements.Count}");

// Verify declared capability facts are immutable and ambiguous settings
// fail closed in the actual packaged API, including trimmed/AOT consumers.
var modes = new HashSet<string> { "ANSI_QUOTES" };
var settings = new Dictionary<string, string> { ["group_concat_max_len"] = "1024" };
var profile = new SqlProviderCapabilityProfile(SqlAgentToolType.MySQL,
    new Version(8, 4), modes, settings);
modes.Clear();
settings["group_concat_max_len"] = "2048";
Require(profile.HasSessionMode("ansi_quotes") &&
    profile.GetSessionSetting("GROUP_CONCAT_MAX_LEN") == "1024",
    "Packaged capability facts were mutable.");
try
{
    _ = new SqlProviderCapabilityProfile(SqlAgentToolType.MsSqlServer,
        new Version(13, 0), new HashSet<string>(), new Dictionary<string, string>
        {
            ["CONCAT_NULL_YIELDS_NULL"] = "ON",
            ["concat_null_yields_null"] = "OFF"
        });
    throw new InvalidOperationException("Contradictory session facts were accepted.");
}
catch (ArgumentException error) when (error.ParamName == "sessionSettings")
{
    // Expected fail-closed declaration boundary.
}

var analysis = SqlCoreFacade.AnalyzeScript(
    "BEGIN; UPDATE users SET id = 2 WHERE id = 1; ROLLBACK;", SqlAgentToolType.Postgres);
Require(analysis.Statements.Count == 3 && !analysis.IsCompositionExecutionProof,
    "Static script analysis must never become an execution grant.");

static void Require(bool valid, string message)
{
    if (!valid) throw new InvalidOperationException(message);
}

