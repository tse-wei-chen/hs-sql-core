# HsSqlCore.Compiler.Postgres.Hstore

List the keys of a map with PostgreSQL `hstore` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Hstore
```

## Compile a query

First verify that `hstore` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.8 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Hstore;

var policy = new SqlExecutionPlanPolicy().UseHstore("addons", "1.8");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_akeys(attrs) FROM shapes",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("hstore-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.akeys`. Use an `hstore` column. For a single entry `color => blue`, the result is a `text[]` containing `color`.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_akeys` | `akeys` | 1 |
| `ext_avals` | `avals` | 1 |
| `ext_exist` | `exist` | 2 |
| `ext_defined` | `defined` | 2 |
| `ext_hstore_to_jsonb` | `hstore_to_jsonb` | 1 |

`UseHstore` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
