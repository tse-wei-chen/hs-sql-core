# HsSqlCore.Compiler

Compile SQL without opening a database connection. Requires .NET 8 or .NET 10.

```sh
dotnet add package HsSqlCore.Compiler
```

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT id FROM users WHERE id = 1", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy());

Console.WriteLine(command.Sql);
```

The generated SQL uses `@p0` for `1`. Bind the values in `command.Parameters` with your database driver before execution.

The two `pg` arguments select the input and output dialects. This example uses the 0.4.0 API.

[Mutations, scripts and DDL](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/compiler-api.md) · [Extensions](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md) · [Migration](https://github.com/tse-wei-chen/hs-sql-core/blob/main/src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)
