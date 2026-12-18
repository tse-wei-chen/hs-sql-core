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

This example allows access to the `users` table and compiles a PostgreSQL query.
The result keeps the value `1` in the parameter collection, separate from the SQL text.

```csharp
using System;
using System.Collections.Generic;
using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;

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

The compilation APIs do not open database connections. The legacy host-facing
`SqliteUpdateFromKeyAssurance.VerifyLive` and `SqlServerCteUniqueKeyAssurance.VerifyLive`
APIs are explicit exceptions: they read a caller-owned open connection to mint
live evidence. SQLite catalog observations are isolated from proof validation;
the evidence constructor remains private. The host must still revalidate the
proof in the execution environment and enforce authorization. These APIs remain
in the compiler assembly for published CLR compatibility; the package is
driver-free, not entirely I/O-free.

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

Every pull request runs NuGet-to-NuGet API compatibility checks against the
immutable published **0.1.0**, **0.2.0** and **0.3.0** commits
([`0d8084c364a7`](https://github.com/tse-wei-chen/hs-sql-core/commit/0d8084c364a7b3f33ea2e88f18cefd847506c801),
[`3e117af4e9ab`](https://github.com/tse-wei-chen/hs-sql-core/commit/3e117af4e9ababc02a10f3883175182ec7be2c71),
[`a9b0b1cebdbf`](https://github.com/tse-wei-chen/hs-sql-core/commit/a9b0b1cebdbf2aff2dfd676e42588d02c35773e9)).
The CI packs each baseline and candidate for `net8.0` and `net10.0`, verifies both
assemblies are present, and uses Microsoft's pinned **ApiCompat** tool to
reject removed or incompatible CLR APIs, including changed public parameter
names. Additive APIs are allowed; changing a baseline requires a deliberate
compatibility/versioning decision, not simply updating a snapshot.

Both pull-request package validation and the NuGet publication workflow restore
the exact locally packed candidate into an isolated NuGet cache, compare the
restored package bytes, and execute the same standalone six-dialect C# consumer
on .NET 8 and .NET 10. Publication must pass this consumer gate before acquiring
NuGet credentials. Agent applications should upgrade against the released
compiler version rather than temporary project references.

This gate protects published .NET consumer contracts. SQL semantic parity,
diagnostics, execution policy and runtime behavior remain covered by separate
test and database-parity checks; passing API compatibility does not establish
behavioral equivalence. The check does not publish a package.

## Release changes and migration

See the [Current release compatibility and migration guide](src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)
for the capability changes, safety contract differences and Core-first upgrade
sequence. A version in source is a candidate until published on NuGet.

## Upgrading from HsSqlAgent.SqlCore

Replace the old package reference with `HsSqlCore.Compiler`. Keep your existing
`HsSqlAgent.SqlCore` imports. Both packages provide the same assembly, so reference only one.

Licensed under [Apache 2.0](https://github.com/tse-wei-chen/hs-sql-core/blob/main/LICENSE).
