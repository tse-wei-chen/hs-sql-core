using System.Reflection;
using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Contracts;

public class SqlCoreNullabilityContractTests
{
    private static readonly NullabilityInfoContext Nullability = new();

    [Fact]
    public void Document_OptionalSourceProfile_IsNullable()
    {
        var profile = typeof(SqlDocument).GetProperty(nameof(SqlDocument.SourceProfile))!;
        Assert.Equal(NullabilityState.Nullable, Nullability.Create(profile).ReadState);
        Assert.False(profile.CanWrite);
    }

    [Fact]
    public void ParsedSyntax_RequiredMembersAreNonNullable()
    {
        foreach (var property in new[]
        {
            typeof(SqlDocument).GetProperty(nameof(SqlDocument.Syntax))!,
            typeof(S.SelectItem).GetProperty(nameof(S.SelectItem.Expression))!,
            typeof(S.Identifier).GetProperty(nameof(S.Identifier.Parts))!
        })
        {
            Assert.Equal(NullabilityState.NotNull, Nullability.Create(property).ReadState);
            Assert.False(property.CanWrite);
        }
    }

    [Fact]
    public void SqlNullValues_AreNullableButCompilerResultsAreNot()
    {
        var parameterValue = typeof(SqlParameterValue).GetProperty(nameof(SqlParameterValue.Value))!;
        Assert.Equal(NullabilityState.Nullable, Nullability.Create(parameterValue).ReadState);

        var compile = typeof(SqlCoreFacade)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method =>
                method.Name == nameof(SqlCoreFacade.CompileQuery)
                && method.GetParameters() is var p
                && p.Length == 5
                && p[0].ParameterType == typeof(string)
                && p[3].ParameterType == typeof(SqlPlanValidationContext));
        Assert.Equal(NullabilityState.NotNull, Nullability.Create(compile.ReturnParameter).ReadState);

        var tryCompile = typeof(SqlCoreFacade)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method =>
                method.Name == nameof(SqlCoreFacade.TryCompileQuery)
                && method.GetParameters().Length == 5);
        var tryReturn = Nullability.Create(tryCompile.ReturnParameter);
        Assert.Equal(NullabilityState.NotNull, tryReturn.ReadState);
        Assert.Equal(NullabilityState.NotNull, Assert.Single(tryReturn.GenericTypeArguments).ReadState);
    }
}
