# HsSqlCore.Compiler.Abstractions

Define a scalar function in an extension library.

```sh
dotnet add package HsSqlCore.Compiler.Abstractions
```

```csharp
using HsSqlCore.Compiler.Abstractions;

public sealed class Metrics : ISqlExtension
{
    public string Name => "metrics";
    public string Provider => "Postgres";
    public string Version => ISqlExtension.UnknownVersion;

    public void Register(ISqlExtensionBuilder builder) =>
        builder.AddFunction(new SqlScalarFunction("ext_score", "score", 1));
}
```

In an application referencing this library and `HsSqlCore.Compiler`, register the extension with `new SqlExecutionPlanPolicy().WithExtension(new Metrics())`. PostgreSQL resolves `score` through its search path.

[Host example and explicit schema binding](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
