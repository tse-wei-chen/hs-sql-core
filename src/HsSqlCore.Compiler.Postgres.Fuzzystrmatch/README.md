# HsSqlCore.Compiler.Postgres.Fuzzystrmatch

Measure spelling differences with PostgreSQL `fuzzystrmatch` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Fuzzystrmatch
```

## Compile a query

First verify that `fuzzystrmatch` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.2 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;

var policy = new SqlExecutionPlanPolicy().UseFuzzystrmatch("spelling", "1.2");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_levenshtein(original, normalized) FROM words",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("fuzzystrmatch-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `spelling.levenshtein`. Use two `text` columns. Changing `cat` to `cut` costs one edit. The alias selects the two-argument overload.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_levenshtein` | `levenshtein` | 2 |
| `ext_levenshtein_less_equal` | `levenshtein_less_equal` | 3 |
| `ext_soundex` | `soundex` | 1 |
| `ext_difference` | `difference` | 2 |
| `ext_metaphone` | `metaphone` | 2 |
| `ext_dmetaphone` | `dmetaphone` | 1 |
| `ext_dmetaphone_alt` | `dmetaphone_alt` | 1 |

`UseFuzzystrmatch` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
