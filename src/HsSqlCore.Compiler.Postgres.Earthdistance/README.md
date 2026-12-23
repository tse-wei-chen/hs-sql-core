# HsSqlCore.Compiler.Postgres.Earthdistance

Convert coordinates to an Earth location with PostgreSQL `earthdistance` 1.1+. Install `cube` in the same trusted schema.

```sh
dotnet add package HsSqlCore.Compiler
dotnet add package HsSqlCore.Compiler.Postgres.Earthdistance
```

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Earthdistance;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_ll_to_earth(lat, lon) FROM shapes", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy().UseEarthdistance());

Console.WriteLine(command.Sql);
```

To execute the SQL, install `earthdistance` on the server and use a trusted PostgreSQL `search_path`. Schema and version are optional.

[Function list](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#earthdistance) · [Registration options](https://github.com/tse-wei-chen/hs-sql-core/blob/main/docs/extension-functions.md#registration-options)
