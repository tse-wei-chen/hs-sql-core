# HsSqlCore.Compiler.Postgres.Pgvector

Rank embeddings by distance with PostgreSQL `vector` 0.8.0+.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Pgvector
```

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_l2_distance(lhs, rhs) FROM vectors", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy().UsePgvector());

Console.WriteLine(command.Sql);
```

To execute the SQL, install `vector` on the server and use a trusted PostgreSQL `search_path`. Schema and version are optional.

[Function list](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#pgvector) · [Registration options](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#registration-options)
