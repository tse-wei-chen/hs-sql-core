# HsSqlCore.Compiler.Postgres.PgTrgm

Compare text using trigrams with PostgreSQL `pg_trgm` and HS SQL Core on .NET 8 or .NET 10.

## Install

Use matching versions of both packages from NuGet or a local package source containing the build.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.PgTrgm
```

## Compile a query

First verify that `pg_trgm` is installed, that it owns the expected function signatures, and that your database role can call them. This package accepts version **1.6 or later**. Replace the example schema and version with the values observed on your server.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.PgTrgm;

var policy = new SqlExecutionPlanPolicy().UsePgTrgm("addons", "1.6");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_similarity(original, normalized) FROM words",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres,
    new SqlPlanValidationContext("pg_trgm-example"), policy);

Console.WriteLine(command.Sql);
```

The generated SQL calls `addons.similarity`. Use two `text` columns. Identical nonempty words such as `cafe` score `1`.

## Available functions

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_similarity` | `similarity` | 2 |
| `ext_word_similarity` | `word_similarity` | 2 |
| `ext_strict_word_similarity` | `strict_word_similarity` | 2 |
| `ext_show_trgm` | `show_trgm` | 1 |

`UsePgTrgm` returns a new policy. Pass that policy to the compiler. The application installs the database extension, binds parameters and executes the command. This package depends only on `HsSqlCore.Compiler.Abstractions`.

[Combine extensions and verify signatures](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
