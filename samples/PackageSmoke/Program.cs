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
