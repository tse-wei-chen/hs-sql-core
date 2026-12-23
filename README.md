# HS SQL Core

Compile SQL into parameterized commands, preview schema changes and analyze scripts without a database connection. HS SQL Core is written in F# and exposes a C# API for .NET 8 and .NET 10.

Supported dialects include PostgreSQL, MySQL, SQL Server, Oracle, SQLite and Firebird. You can compile for the input dialect or choose a different target when the compiler can preserve the statement’s meaning.

## Quick start

```sh
dotnet add package HsSqlCore.Compiler
```

This example uses the 0.4.0 API. Check [NuGet](https://www.nuget.org/packages/HsSqlCore.Compiler) for published versions. For unpublished builds, use a local package source.

```csharp
using System;
using System.Collections.Generic;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

var validation = new SqlPlanValidationContext(
    "user-lookup",
    new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "users" });

var command = SqlCoreFacade.CompileQuery(
    "SELECT id FROM users WHERE id = 1",
    SqlAgentToolType.Postgres,
    SqlAgentToolType.Postgres,
    validation,
    new SqlExecutionPlanPolicy(20));

Console.WriteLine(command.Sql);
foreach (var parameter in command.Parameters)
    Console.WriteLine(parameter.Value);
```

The first dialect describes the input and the second selects the target. The example prints the SQL followed by the filter value `1` and row limit `20`.

```sql
SELECT "id" FROM "users" WHERE ("id" = @p0) LIMIT @p1
```
Your application authorizes access, binds the parameters and executes the SQL with its own driver.

[Runnable C# sample](samples/PackageSmoke) · [Mutations, DDL and script analysis](src/HsSqlCore.Compiler/README.md) · [Dialect and API reference](docs/compiler-api.md)

## Choose a package

| Package and usage | Use it for |
| --- | --- |
| [HsSqlCore.Compiler](src/HsSqlCore.Compiler/README.md) | Compile SQL and inspect statements, plans and scripts |
| [HsSqlCore.Compiler.Abstractions](src/HsSqlCore.Compiler.Abstractions/README.md) | Write an extension library without taking a compiler dependency |

For PostgreSQL, add only the packages you need alongside `HsSqlCore.Compiler`. Each link includes installation, registration and a query example.

| Optional package | PostgreSQL extension | Use it for |
| --- | --- | --- |
| [HsSqlCore.Compiler.Postgres.Pgvector](src/HsSqlCore.Compiler.Postgres.Pgvector/README.md) | `vector` | Vector distance, inner product and dimensions |
| [HsSqlCore.Compiler.Postgres.PgTrgm](src/HsSqlCore.Compiler.Postgres.PgTrgm/README.md) | `pg_trgm` | Trigram similarity and word matching |
| [HsSqlCore.Compiler.Postgres.Fuzzystrmatch](src/HsSqlCore.Compiler.Postgres.Fuzzystrmatch/README.md) | `fuzzystrmatch` | Edit distance and phonetic matching |
| [HsSqlCore.Compiler.Postgres.Unaccent](src/HsSqlCore.Compiler.Postgres.Unaccent/README.md) | `unaccent` | Accent removal |
| [HsSqlCore.Compiler.Postgres.Cube](src/HsSqlCore.Compiler.Postgres.Cube/README.md) | `cube` | Multidimensional points and boxes |
| [HsSqlCore.Compiler.Postgres.Earthdistance](src/HsSqlCore.Compiler.Postgres.Earthdistance/README.md) | `earthdistance` | Geographic distance and coordinate conversion |
| [HsSqlCore.Compiler.Postgres.Ltree](src/HsSqlCore.Compiler.Postgres.Ltree/README.md) | `ltree` | Hierarchical paths |
| [HsSqlCore.Compiler.Postgres.Hstore](src/HsSqlCore.Compiler.Postgres.Hstore/README.md) | `hstore` | Key-value lookups and JSON conversion |

[Combine packages and verify installations](docs/extension-functions.md) · [Extension sample](samples/ExtensionSmoke)

## Check SQL support

| Question | Where to look |
| --- | --- |
| Can I compile this feature for my target? | [Compiler matrix](docs/compiler-matrix.md) lists default support and rejection reasons by dialect. |
| Does a version or profile change the result? | [Capability ledger](docs/capabilities.jsonl) records the default and profiled results for each provider and ID. |
| Which queries ran on a real server? | [Six-engine inventory](docs/native-inventory/README.md) links to tested versions, compiled examples, observed results and remaining candidates. |

These reports measure different things. One successful query covers a particular input and server configuration. Engine catalogs include internal routines and omit some SQL syntax, so dividing the example count by the catalog size would give a misleading coverage percentage.

## Development and upgrades

- [Build, test and contribute](CONTRIBUTING.md)
- [Compiler and host responsibilities](docs/architecture/compiler-host-boundary.md)
- [Release compatibility and migration](src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)

**0.4.0 breaks source and binary compatibility with 0.1–0.3.** Replace the old `HsSqlAgent.SqlCore` package and namespace prefix with `HsSqlCore.Compiler` and rebuild consumers. Reference only one of the two packages because they share the same assembly name.

[Apache 2.0 license](LICENSE)
