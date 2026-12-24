# HsSqlCore.Compiler.Postgres.Unaccent

Remove accents from text with PostgreSQL `unaccent` 1.1+.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Unaccent
```

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Unaccent;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_unaccent(original) FROM words", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy().UseUnaccent());

Console.WriteLine(command.Sql);
```

To execute the SQL, install `unaccent` on the server and use a trusted PostgreSQL `search_path`. Schema and version are optional.

[Function list](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#unaccent) · [Registration options](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#registration-options)
