# HsSqlCore.Compiler.Postgres.Ltree

Count labels in a hierarchy with PostgreSQL `ltree` 1.3+.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Ltree
```

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Ltree;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_nlevel(branch) FROM shapes", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy().UseLtree());

Console.WriteLine(command.Sql);
```

To execute the SQL, install `ltree` on the server and use a trusted PostgreSQL `search_path`. Schema and version are optional.

[Function list](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#ltree) · [Registration options](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#registration-options)
