using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Architecture;

public sealed class CompilerBoundaryTests
{
    [Fact]
    public void Compiler_KeepsRewriteImplementationInternal()
    {
        const string implementation = "HsSqlCore.Compiler.Rewrite";
        Assert.DoesNotContain(typeof(SqlCoreFacade).Assembly.GetExportedTypes(),
            type => type.Namespace == implementation ||
                    type.Namespace?.StartsWith(implementation + ".", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void Compiler_HasNoDirectDatabaseDriverReferences()
    {
        string[] drivers =
        [
            "Microsoft.Data.SqlClient", "System.Data.SqlClient", "Npgsql",
            "MySqlConnector", "MySql.Data", "Microsoft.Data.Sqlite", "System.Data.SQLite",
            "Oracle.ManagedDataAccess", "FirebirdSql.Data.FirebirdClient"
        ];

        Assert.DoesNotContain(typeof(SqlCoreFacade).Assembly.GetReferencedAssemblies(),
            reference => drivers.Contains(reference.Name, StringComparer.OrdinalIgnoreCase));
    }
}
