# HsSqlCore.Compiler.Abstractions

Reference this package from an extension library targeting .NET 8 or .NET 10.
It contains C# contracts with no NuGet dependencies.

```csharp
using HsSqlCore.Compiler.Abstractions;

public sealed class Metrics(string schema, string version) : ISqlExtension
{
    public string Name => "metrics";
    public string Version => version;
    public string Provider => "Postgres";

    public void Register(ISqlExtensionBuilder builder) =>
        builder.AddFunction(new SqlScalarFunction("ext_score", schema, "score", 1));
}
```

An application can pass this extension to `SqlExecutionPlanPolicy.WithExtension`
after verifying the installation. The policy snapshots the descriptors.
Registration does not grant database permissions. Only use trusted extension
packages, since their registration code runs in the application process.
