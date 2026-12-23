# HsSqlCore.Compiler.Postgres.Ltree

Count labels in a hierarchy with PostgreSQL `ltree` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Ltree
```

## Compile a query

First verify that `ltree` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.3 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Ltree;

var policy = new SqlExecutionPlanPolicy().UseLtree("addons", "1.3");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_nlevel(branch) FROM shapes",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("ltree-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.nlevel`. Use an `ltree` column. The path `top.child.leaf` contains three labels.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_nlevel` | `nlevel` | 1 |
| `ext_subpath` | `subpath` | 3 |
| `ext_ltree2text` | `ltree2text` | 1 |
| `ext_text2ltree` | `text2ltree` | 1 |

`UseLtree` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
