# HsSqlCore.Compiler.Postgres.Hstore

List the keys of a map with PostgreSQL `hstore` 1.8+.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Hstore
```

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Hstore;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_akeys(attrs) FROM shapes", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy().UseHstore());

Console.WriteLine(command.Sql);
```

To execute the SQL, install `hstore` on the server and use a trusted PostgreSQL `search_path`. Schema and version are optional.

[Function list](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#hstore) · [Registration options](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#registration-options)
