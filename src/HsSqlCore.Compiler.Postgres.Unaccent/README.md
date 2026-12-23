# HsSqlCore.Compiler.Postgres.Unaccent

Remove accents from text with PostgreSQL `unaccent` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Unaccent
```

## Compile a query

First verify that `unaccent` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.1 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Unaccent;

var policy = new SqlExecutionPlanPolicy().UseUnaccent("spelling", "1.1");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_unaccent(original) FROM words",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("unaccent-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `spelling.unaccent`. With the default rules, the `text` value `café` becomes `cafe`. The alias selects the one-argument overload.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_unaccent` | `unaccent` | 1 |

`UseUnaccent` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
