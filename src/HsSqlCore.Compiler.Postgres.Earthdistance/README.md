# HsSqlCore.Compiler.Postgres.Earthdistance

Convert coordinates to an Earth location with PostgreSQL `earthdistance` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Earthdistance
```

## Compile a query

First verify that `earthdistance` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.1 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Earthdistance;

var policy = new SqlExecutionPlanPolicy().UseEarthdistance("addons", "1.1");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_ll_to_earth(lat, lon) FROM shapes",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("earthdistance-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.ll_to_earth`. Use `double precision` columns in degrees, latitude first. The result has PostgreSQL type `earth`. Install `cube` and `earthdistance` together in a trusted schema and configure the database search path to resolve their dependencies. Add the Cube package only if the query also uses its aliases.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_earth` | `earth` | 0 |
| `ext_ll_to_earth` | `ll_to_earth` | 2 |
| `ext_earth_distance` | `earth_distance` | 2 |
| `ext_latitude` | `latitude` | 1 |
| `ext_longitude` | `longitude` | 1 |
| `ext_sec_to_gc` | `sec_to_gc` | 1 |
| `ext_gc_to_sec` | `gc_to_sec` | 1 |

`UseEarthdistance` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
