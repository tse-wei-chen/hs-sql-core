using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Models;
using System.Reflection;
using System.Data.Common;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCorePackageBoundaryTests
{
    [Fact]
    public void CompilerSurface_IsOwnedByFSharpSqlCoreAssembly()
    {
        var coreAssembly = typeof(SqlCoreFacade).Assembly;
        var contractsAssembly = typeof(CoreSqlTextParser).Assembly;

        Assert.Equal("HsSqlAgent.SqlCore", coreAssembly.GetName().Name);
        Assert.Same(coreAssembly, typeof(CoreSqlCompiler).Assembly);
        Assert.Same(coreAssembly, typeof(CoreDmlCompiler).Assembly);

        Assert.Same(coreAssembly, contractsAssembly);
        Assert.Same(coreAssembly, typeof(SqlCapabilityMatrix).Assembly);
        Assert.Same(coreAssembly, typeof(SqlTemporalLiteralParser).Assembly);

    }

    [Fact]
    public void PrimaryCompilerApis_DoNotExposeLegacyHostContracts()
    {
        var hostTypes = new HashSet<Type>
        {
            typeof(BuildDbConnectionModelBase), typeof(BuildDbConnectionModel),
            typeof(TestDbConnectionBase), typeof(TestDbConnectionRequest), typeof(TestDbConnectionVM),
            typeof(ColumnInfo), typeof(SqlExecutionPolicy),
            typeof(QueryExecutionResult), typeof(ISqlCommandExecutor)
        };
        foreach (var api in new[] { typeof(SqlCoreFacade), typeof(CoreSqlCompiler), typeof(CoreDmlCompiler), typeof(CoreSqlTextParser) })
        {
            foreach (var method in api.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Assert.DoesNotContain(method.ReturnType, hostTypes);
                foreach (var parameter in method.GetParameters())
                    Assert.DoesNotContain(parameter.ParameterType, hostTypes);
            }
        }
    }

    [Fact]
    public void PublicDatabaseIoBoundary_IsLimitedToPublishedHostCompatibilityAndLiveProofs()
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
            typeof(ISqlCommandExecutor),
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

        foreach (var assembly in new[] { typeof(SqlCoreFacade).Assembly, typeof(CoreSqlTextParser).Assembly })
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
