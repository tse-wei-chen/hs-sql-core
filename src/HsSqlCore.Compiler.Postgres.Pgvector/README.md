# HsSqlCore.Compiler.Postgres.Pgvector

Rank embeddings by distance with PostgreSQL `vector` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Pgvector
```

## Compile a query

First verify that `vector` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **0.8.0 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;

var policy = new SqlExecutionPlanPolicy().UsePgvector("addons", "0.8.0");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_l2_distance(lhs, rhs) FROM vectors",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("vector-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.l2_distance`. Both columns must hold compatible vectors of the same dimension. For `[1,0]` and `[4,4]` the Euclidean distance is `5`.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_l2_distance` | `l2_distance` | 2 |
| `ext_cosine_distance` | `cosine_distance` | 2 |
| `ext_inner_product` | `inner_product` | 2 |
| `ext_vector_dims` | `vector_dims` | 1 |
| `ext_vector_norm` | `vector_norm` | 1 |

`UsePgvector` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
