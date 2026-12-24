using System.Runtime.CompilerServices;
using Xunit.Sdk;

internal static class RequiredValueExtensions
{
    public static T Required<T>([System.Diagnostics.CodeAnalysis.NotNull] this T? value, [CallerArgumentExpression(nameof(value))] string? expression = null)
        where T : class =>
        value ?? throw new XunitException($"Expected {expression} to have a value.");
}
