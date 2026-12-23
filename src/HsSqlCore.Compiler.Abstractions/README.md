# HsSqlCore.Compiler.Abstractions

Use this package to build a SQL extension library for .NET 8 or .NET 10. It supplies C# contracts and has no NuGet dependencies. Applications that only compile SQL can install `HsSqlCore.Compiler` directly.

## Install in the extension library

```sh
dotnet add package HsSqlCore.Compiler.Abstractions
```

Use the same package version as the host application. For an unpublished build, select a local package source containing that version.

## Declare a scalar function

Add the following class to the library. This example maps the query alias `ext_score(value)` to the PostgreSQL function `score` in a schema supplied by the host.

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

Give each alias a unique `ext_` name. Pass the schema and function as separate, unquoted identifiers. The last argument specifies the exact number of SQL arguments. Give each supported overload its own alias.

## Register in the application

Reference the library containing `Metrics` and install `HsSqlCore.Compiler` in the application. After checking the installation, substitute the observed schema and version for the example values.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

var policy = new SqlExecutionPlanPolicy()
    .WithExtension(new Metrics("addons", "1.0"));

var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_score(value) FROM measurements",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("metrics-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.score`. `WithExtension` snapshots the bindings into a new policy and preserves existing registrations. Only load trusted packages because registration runs in your application process. The host verifies database permissions, ownership and argument types before execution.

[Extension API and examples](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
