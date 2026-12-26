using HsSqlCore.Compiler;
using System.Reflection;
using System.Data.Common;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Contracts;

public sealed class SqlCorePackageBoundaryTests
{
    [Fact]
    public void CompilerSurface_IsOwnedByFSharpSqlCoreAssembly()
    {
        var coreAssembly = typeof(SqlCoreFacade).Assembly;
        var contractsAssembly = typeof(SqlDocument).Assembly;

        Assert.Equal("HsSqlCore.Compiler", coreAssembly.GetName().Name);
        Assert.Null(coreAssembly.GetType("HsSqlCore.Compiler.Core.Pipeline.CoreSqlCompiler"));
        Assert.Null(coreAssembly.GetType("HsSqlCore.Compiler.Core.Pipeline.CoreDmlCompiler"));

        Assert.Same(coreAssembly, contractsAssembly);
        Assert.Same(coreAssembly, typeof(SqlCapabilityMatrix).Assembly);
        Assert.Same(coreAssembly, typeof(SqlTemporalLiteralParser).Assembly);

    }

    [Theory]
    [InlineData("BuildDbConnectionModelBase")]
    [InlineData("BuildDbConnectionModel")]
    [InlineData("TestDbConnectionBase")]
    [InlineData("TestDbConnectionRequest")]
    [InlineData("TestDbConnectionVM")]
    [InlineData("ColumnInfo")]
    [InlineData("SqlExecutionPolicy")]
    [InlineData("QueryExecutionResult")]
    [InlineData("ISqlCommandExecutor")]
    public void RemovedHostContractsAreAbsentInEveryNamespace(string name)
    {
        var assembly = typeof(SqlCoreFacade).Assembly;
        Assert.DoesNotContain(assembly.GetTypes(), type => type.Name == name);
        Assert.DoesNotContain(assembly.GetForwardedTypes(), type => type.Name == name);
    }

    [Fact]
    public void PublicDatabaseIoBoundary_IsLimitedToLiveProofs()
    {
        var assembly = typeof(SqlCoreFacade).Assembly;
        var owners = assembly.GetExportedTypes()
            .Where(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance |
                BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Any(method => method.GetParameters().Any(parameter =>
                    typeof(DbConnection).IsAssignableFrom(parameter.ParameterType) ||
                    typeof(DbTransaction).IsAssignableFrom(parameter.ParameterType))))
            .ToHashSet();
        Assert.True(owners.SetEquals(new[]
        {
            typeof(SqliteUpdateFromKeyAssurance),
            typeof(SqlServerCteUniqueKeyAssurance)
        }), string.Join(", ", owners.Select(type => type.FullName)));
    }

    [Fact]
    public void SqlCoreAssemblies_DoNotReferenceRuntimeDatabaseDriversOrDapper()
    {
        var forbidden = new[]
        {
            "Dapper",
            "SqlKata",
            "MySql.Data",
            "Npgsql",
            "Microsoft.Data.Sqlite",
            "Microsoft.Data.SqlClient",
            "Oracle.ManagedDataAccess",
            "Oracle.ManagedDataAccess.Core",
            "FirebirdSql.Data.FirebirdClient"
        };

        foreach (var assembly in new[] { typeof(SqlCoreFacade).Assembly, typeof(SqlDocument).Assembly })
        {
            var references = assembly
                .GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(name => name is not null)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var dependency in forbidden)
                Assert.DoesNotContain(dependency, references);
        }
    }
}
