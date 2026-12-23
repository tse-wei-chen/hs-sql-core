# HsSqlCore.Compiler

Compile queries and mutations into parameterized SQL, preview schema changes, or analyze scripts in .NET 8 and .NET 10 applications. The compiler supports PostgreSQL, MySQL, SQL Server, Oracle, SQLite and Firebird.

## Install

```sh
dotnet add package HsSqlCore.Compiler
```

The examples use the 0.4.0 API. Choose a NuGet or local package source containing a compatible version. The shared `HsSqlCore.Compiler.Abstractions` dependency is installed automatically.

## Compile a query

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

The first dialect argument describes the input SQL. The second selects the output dialect. Here the validation context allows `users`, the policy limits rows to 20, and the value `1` appears in `command.Parameters`. Bind each parameter by name and value with your database driver. Your application checks permissions and controls execution.

## Compile a mutation

Using the same imports and validation context, compile a bounded update.

```csharp
var mutation = SqlCoreFacade.CompileDml(
    "UPDATE users SET name = 'Ada' WHERE id = 7",
    SqlAgentToolType.Postgres, SqlAgentToolType.Postgres, validation);

Console.WriteLine(mutation.Sql);
```

For repeated inspection and compilation, parse once with `SqlDocument.ParseQuery` or `SqlDocument.ParseDml`. A successful parse alone does not guarantee that compilation will succeed. A transformation may require server versions, session settings or schema evidence.

## Analyze a script without executing it

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Script;

var analysis = SqlCoreFacade.AnalyzeScript(
    "CREATE TABLE demo (id INT); SELECT id FROM demo;",
    new SqlScriptAnalysisOptions(
        SqlAgentToolType.Postgres,
        SqlCatalogState.KnownEmpty()));

Console.WriteLine(analysis.EffectCoverage);
```

`KnownEmpty()` is an **explicit caller assertion** about the starting virtual catalog. Without it, analysis starts from an unknown/open-world catalog. Neither state proves the real database schema.

## Preview a schema change

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Ddl;
using HsSqlCore.Compiler.Enums;

var options = new DdlCompilationOptions(
    SqlAgentToolType.Postgres,
    SqlAgentToolType.Postgres);

var preview = SqlCoreFacade.PreviewDdl(
    "CREATE TABLE public.demo (id INTEGER NOT NULL)",
    options);

Console.WriteLine(preview.Plan.Command.Sql);
Console.WriteLine(preview.AuthorizesExecution); // False
```

The preview compares the supplied virtual catalog with the expected schema after the change. It does not inspect or modify a live database.

## Further reading

- [Dialect support and compiler APIs](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/compiler-api.md)
- [PostgreSQL extension packages](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md)
- [Compatibility and migration](https://github.com/tse-wei-chen/hs-sql-core/blob/main/src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)

The compilation APIs run offline. The separate `SqliteUpdateFromKeyAssurance.VerifyLive` and `SqlServerCteUniqueKeyAssurance.VerifyLive` helpers read a caller-owned open connection. The host must revalidate evidence in the execution environment and enforce authorization.
