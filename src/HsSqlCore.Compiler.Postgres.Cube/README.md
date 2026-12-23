# HsSqlCore.Compiler.Postgres.Cube

Measure the distance between points with PostgreSQL `cube` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Cube
```

## Compile a query

First verify that `cube` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.5 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Cube;

var policy = new SqlExecutionPlanPolicy().UseCube("addons", "1.5");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_cube_distance(a, b) FROM shapes",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("cube-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.cube_distance`. Use `cube` values for both operands. The points `(0,0)` and `(3,4)` are `5` units apart.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_cube_dim` | `cube_dim` | 1 |
| `ext_cube_distance` | `cube_distance` | 2 |
| `ext_cube_ll_coord` | `cube_ll_coord` | 2 |
| `ext_cube_ur_coord` | `cube_ur_coord` | 2 |
| `ext_cube_is_point` | `cube_is_point` | 1 |
| `ext_cube_union` | `cube_union` | 2 |
| `ext_cube_inter` | `cube_inter` | 2 |

`UseCube` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
