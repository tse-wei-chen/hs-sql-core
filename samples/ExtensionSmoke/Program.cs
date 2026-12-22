using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;

var policy = new SqlExecutionPlanPolicy().UsePgvector("addons", "0.8.1");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_l2_distance(lhs, rhs) FROM vectors", SqlAgentToolType.Postgres,
    SqlAgentToolType.Postgres, new SqlPlanValidationContext("extension-smoke"), policy);
if (!command.Sql.Contains("addons.l2_distance(", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("The packaged pgvector binding did not produce the expected SQL.");
Console.WriteLine(command.Sql);
