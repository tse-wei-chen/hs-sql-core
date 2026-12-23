# HS SQL Core

Compile SQL into parameterized commands or analyze a script without connecting to a database.
HS SQL Core is an F# library for .NET 8 and .NET 10 with a C# API.

It supports PostgreSQL, MySQL, SQL Server, Oracle, SQLite and Firebird.
You can use the same dialect for input and output, or choose another target
when the compiler can preserve the meaning of the statement.

## Install

```shell
dotnet add package HsSqlCore.Compiler
```

This installs the current stable version from [NuGet](https://www.nuget.org/packages/HsSqlCore.Compiler). Pin an explicit package version when reproducible restores are required.

## Compile a query

The example uses the 0.4.0 namespaces. For 0.3.0, use the
`HsSqlAgent.SqlCore` prefix in place of `HsSqlCore.Compiler` in each import.

This example allows access to the `users` table and compiles a PostgreSQL query.
The result keeps the value `1` in the parameter collection, separate from the SQL text.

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

Your application supplies the database driver, checks permissions and executes
the command. You can also inspect the compiled result without executing it.

The compiler depends on `HsSqlCore.Compiler.Abstractions`. The optional PostgreSQL packages for pgvector, pg_trgm, fuzzystrmatch, unaccent, cube, earthdistance, ltree and hstore use the same contracts. See [registering extension functions](docs/extension-functions.md) for setup and package availability.

The compilation APIs do not open database connections. The legacy host-facing
`SqliteUpdateFromKeyAssurance.VerifyLive` and `SqlServerCteUniqueKeyAssurance.VerifyLive`
APIs are explicit exceptions: they read a caller-owned open connection to mint
live evidence. SQLite catalog observations are isolated from proof validation;
the evidence constructor remains private. The host must still revalidate the
proof in the execution environment and enforce authorization. These APIs remain
in the driver-free compiler assembly and perform I/O through the host.

## What can I do with the compiler?

| Task | API |
| --- | --- |
| Validate a query and bind literal values | `CompileQuery` |
| Compile supported inserts, updates and deletes | `CompileDml` |
| Inspect the expected effect of a schema change | `CompileDdl`, `PreviewDdl` |
| Trace dependencies and schema changes across a script | `ParseScript`, `AnalyzeScript` |

A statement can parse successfully and still fail compilation. Support depends
on the source and target dialects, database versions and available schema information.
When the compiler cannot verify a transformation, it rejects the statement.

[Dialect and API reference](https://github.com/tse-wei-chen/hs-sql-core/blob/main/src/HsSqlCore.Compiler/README.md) · [Runnable C# example](https://github.com/tse-wei-chen/hs-sql-core/tree/main/samples/PackageSmoke) · [Build and test](https://github.com/tse-wei-chen/hs-sql-core/blob/main/CONTRIBUTING.md)

## Compiler and host package boundary

See [the architecture decision](docs/architecture/compiler-host-boundary.md)
for the release boundary, legacy API inventory, live-proof requirements and
Core-first downstream upgrade sequence.

## Public API compatibility

**0.4.0 breaks source and binary compatibility with 0.1–0.3.** Move connection,
metadata and execution contracts into the host. Replace query builder DTOs
with SQL or immutable `SqlDocument` instances. Use `SqlCoreFacade.CompileQuery` and
`SqlCoreFacade.CompileDml` in place of instance compilers. Obtain try results
from the facade. Replace
the namespace prefix `HsSqlAgent.SqlCore` with `HsSqlCore.Compiler` and
rebuild all consumers, including plugins. The assembly file remains
`HsSqlAgent.SqlCore.dll`.

CI compares both target frameworks against the [0.4.0 document API](https://github.com/tse-wei-chen/hs-sql-core/commit/a7eab23ffae89ab4f930b7b33de51912ec221547).
ApiCompat checks for breaking changes, including public parameter renames,
without a suppression list. The baseline is a development commit.

Both pull-request package validation and the NuGet publication workflow restore
the exact locally packed candidate into an isolated NuGet cache, compare the
restored package bytes, and execute the same standalone six-dialect C# consumer
on .NET 8 and .NET 10. Publication must pass this consumer gate before acquiring
NuGet credentials. Agent applications should upgrade against the released
compiler version rather than temporary project references.

Separate tests cover SQL semantics, diagnostics, execution policy and runtime behavior.

## Release changes and migration

See the [Current release compatibility and migration guide](src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)
for the capability changes, safety contract differences and Core-first upgrade
sequence. A version in source is a candidate until published on NuGet.

## Upgrading from HsSqlAgent.SqlCore

Replace the old package reference with `HsSqlCore.Compiler`. Change the prefix of all
`HsSqlAgent.SqlCore` imports to `HsSqlCore.Compiler` and rebuild your application. Both packages provide the same assembly, so reference only one.

Licensed under [Apache 2.0](https://github.com/tse-wei-chen/hs-sql-core/blob/main/LICENSE).
