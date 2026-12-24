# PostgreSQL extension functions

Install `HsSqlCore.Compiler` and the [extension package](../README.md#choose-a-package) you need. Use matching versions from NuGet or a local package source. The packages compile SQL offline. Your application verifies the installation, function signatures and permissions.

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

## Registration options

All eight packages support the same call patterns. Use the returned policy.

```csharp
var policy = new SqlExecutionPlanPolicy();
var automatic = policy.UsePgvector();
var qualified = policy.UsePgvector(schema: "public");
var versioned = policy.UsePgvector(version: "0.8.1");
var explicitBinding = policy.UsePgvector(schema: "public", version: "0.8.1");
```

- Omit `schema` to generate an unqualified call such as `"l2_distance"(lhs, rhs)`. PostgreSQL resolves it through the connection's `search_path`. Use only trusted schemas on that path. Specify the actual schema if resolution needs to be fixed. `public` is an example.
- Omit `version` to record `unknown` and skip the minimum-version check. Supplying a version checks the declared value against the package minimum. No registration method queries the server.
- Schema and version contribute to plan fingerprints. Rebuild the policy when changing installations or tenants.

## Combining packages

| Package suffix under `HsSqlCore.Compiler.Postgres` | Extension | Minimum accepted version | Bindings |
|---|---|---|---:|
| [Pgvector](../src/HsSqlCore.Compiler.Postgres.Pgvector) | vector | 0.8.0 | 5 |
| [PgTrgm](../src/HsSqlCore.Compiler.Postgres.PgTrgm) | pg_trgm | 1.6 | 4 |
| [Fuzzystrmatch](../src/HsSqlCore.Compiler.Postgres.Fuzzystrmatch) | fuzzystrmatch | 1.2 | 7 |
| [Unaccent](../src/HsSqlCore.Compiler.Postgres.Unaccent) | unaccent | 1.1 | 1 |
| [Cube](../src/HsSqlCore.Compiler.Postgres.Cube) | cube | 1.5 | 7 |
| [Earthdistance](../src/HsSqlCore.Compiler.Postgres.Earthdistance) | earthdistance | 1.1 | 7 |
| [Ltree](../src/HsSqlCore.Compiler.Postgres.Ltree) | ltree | 1.3 | 4 |
| [Hstore](../src/HsSqlCore.Compiler.Postgres.Hstore) | hstore | 1.8 | 5 |

```csharp
using HsSqlCore.Compiler.Postgres.PgTrgm;
using HsSqlCore.Compiler.Postgres.Fuzzystrmatch;
using HsSqlCore.Compiler.Postgres.Unaccent;

var combined = policy.UsePgTrgm()
    .UseFuzzystrmatch()
    .UseUnaccent();
```

The [live tests](../tools/native-inventory/live/VectorExample.cs) exercise default registration and verify explicitly qualified bindings in two schemas. The test schemas `addons` and `spelling` are local fixture names. Install `cube` and `earthdistance` together in a trusted schema on the search path.

## Custom bindings

Use the [Metrics example](../src/HsSqlCore.Compiler.Abstractions/README.md) from a referenced library.

```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

var pg = SqlAgentToolType.Postgres;
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_score(value) FROM measurements", pg, pg,
    new SqlPlanValidationContext("demo"),
    new SqlExecutionPlanPolicy().WithExtension(new Metrics()));

Console.WriteLine(command.Sql);
```

To fix the schema, use `new SqlScalarFunction("ext_score", "public", "score", 1)`. Only register trusted libraries. `WithExtension` merges bindings, while `WithExtensionFunctions` replaces them. Aliases must be unique, start with `ext_` and have a fixed argument count.

## Scope

Only unquoted, unqualified aliases in queries participate. Both dialects must match the provider. The compiler accepts scalar calls and leaves overload selection and type checking to the database. Table allowlists and strict native-function policies can reject extension calls even after registration. The compiler does not install extensions, change the connection search path or authorize execution.

## Function reference

### Pgvector

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_l2_distance` | `l2_distance` | 2 |
| `ext_cosine_distance` | `cosine_distance` | 2 |
| `ext_inner_product` | `inner_product` | 2 |
| `ext_vector_dims` | `vector_dims` | 1 |
| `ext_vector_norm` | `vector_norm` | 1 |

### PgTrgm

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_similarity` | `similarity` | 2 |
| `ext_word_similarity` | `word_similarity` | 2 |
| `ext_strict_word_similarity` | `strict_word_similarity` | 2 |
| `ext_show_trgm` | `show_trgm` | 1 |

### Fuzzystrmatch

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_levenshtein` | `levenshtein` | 2 |
| `ext_levenshtein_less_equal` | `levenshtein_less_equal` | 3 |
| `ext_soundex` | `soundex` | 1 |
| `ext_difference` | `difference` | 2 |
| `ext_metaphone` | `metaphone` | 2 |
| `ext_dmetaphone` | `dmetaphone` | 1 |
| `ext_dmetaphone_alt` | `dmetaphone_alt` | 1 |

### Unaccent

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_unaccent` | `unaccent` | 1 |

### Cube

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_cube_dim` | `cube_dim` | 1 |
| `ext_cube_distance` | `cube_distance` | 2 |
| `ext_cube_ll_coord` | `cube_ll_coord` | 2 |
| `ext_cube_ur_coord` | `cube_ur_coord` | 2 |
| `ext_cube_is_point` | `cube_is_point` | 1 |
| `ext_cube_union` | `cube_union` | 2 |
| `ext_cube_inter` | `cube_inter` | 2 |

### Earthdistance

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_earth` | `earth` | 0 |
| `ext_ll_to_earth` | `ll_to_earth` | 2 |
| `ext_earth_distance` | `earth_distance` | 2 |
| `ext_latitude` | `latitude` | 1 |
| `ext_longitude` | `longitude` | 1 |
| `ext_sec_to_gc` | `sec_to_gc` | 1 |
| `ext_gc_to_sec` | `gc_to_sec` | 1 |

### Ltree

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_nlevel` | `nlevel` | 1 |
| `ext_subpath` | `subpath` | 3 |
| `ext_ltree2text` | `ltree2text` | 1 |
| `ext_text2ltree` | `text2ltree` | 1 |

### Hstore

| Query alias | PostgreSQL function | Arguments |
| --- | --- | ---: |
| `ext_akeys` | `akeys` | 1 |
| `ext_avals` | `avals` | 1 |
| `ext_exist` | `exist` | 2 |
| `ext_defined` | `defined` | 2 |
| `ext_hstore_to_jsonb` | `hstore_to_jsonb` | 1 |
