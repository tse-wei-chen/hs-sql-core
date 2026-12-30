# HS SQL Core

Compile parameterized SQL and analyze scripts on .NET 8 and .NET 10. Supports PostgreSQL, MySQL, SQL Server, Oracle, SQLite and Firebird.

## Quick start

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

[More examples](docs/compiler-api.md) · [Runnable sample](samples/PackageSmoke) · [Published versions](https://www.nuget.org/packages/HsSqlCore.Compiler)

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

## SQL support

[Compiler matrix](docs/compiler-matrix.md) · [Version profiles](docs/capabilities.jsonl) · [Live database results](docs/native-inventory/README.md) · [Cross-dialect inventory](docs/cross-dialect-inventory.md)

## Resources

[API reference](docs/compiler-api.md) · [Migration](src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md) · [Contributing](CONTRIBUTING.md) · [License](LICENSE)
