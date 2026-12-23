# Register extension functions per query

The application owns the installed extension inventory. Keep optional packages out of the default dialect matrix. Build a policy from trusted catalog observations for the database you will execute against. The compiler performs no discovery or installation.

For example, a PostgreSQL application can expose [pgvector's Euclidean distance function](https://github.com/pgvector/pgvector#vector-functions) under a local alias. This example assumes the host has verified the version, schema, function ownership and expected overload. See the [executable example](../tools/native-inventory/live/VectorExample.cs) for the catalog query.

```csharp
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Postgres.Pgvector;

var pg = SqlAgentToolType.Postgres;
var policy = new SqlExecutionPlanPolicy().UsePgvector("addons", "0.8.1");
var command = SqlCoreFacade.CompileQuery(
    "SELECT ext_l2_distance(lhs, rhs) FROM vectors", pg, pg,
    new SqlPlanValidationContext("vector-search"), policy);
```

The input columns must already have compatible types. The compiler resolves the alias to the qualified function `addons.l2_distance` and keeps the argument expressions in the normal parameterization pipeline.

## Optional packages and composition

Install `HsSqlCore.Compiler` and `HsSqlCore.Compiler.Postgres.Pgvector` in the application. Both depend on `HsSqlCore.Compiler.Abstractions`. Until publication, use the local packages as in the [package smoke test](../samples/ExtensionSmoke/ExtensionSmoke.csproj).

## Combining PostgreSQL packages

Each package references only the shared abstractions. Install the packages needed by the host. Use the schema and version observed in the target database.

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

var combined = policy.UsePgTrgm("addons", "1.6")
    .UseFuzzystrmatch("spelling", "1.2")
    .UseUnaccent("spelling", "1.1");
```

The [live test](../tools/native-inventory/live/VectorExample.cs) verifies extension ownership and argument types before executing all 40 bindings. It composes `ext_similarity(ext_unaccent(original), normalized)` across schemas. Each alias selects one arity. For example, `ext_levenshtein` takes two text arguments. The host remains responsible for checking types and overloads.

The spatial example combines `ext_cube_dim(ext_ll_to_earth(lat, lon))` and calls `ext_earth()` without arguments. Install cube and earthdistance together in a trusted schema. The isolated CI database adds that schema to the search path so earthdistance can resolve cube functions. The compiler does not set the application search path. The same policy also handles ltree paths and hstore keys.

To compose pgvector 0.8.0 or newer with a [custom extension](../src/HsSqlCore.Compiler.Abstractions/README.md), pass the observed schema and extension version.

```csharp
var combined = policy.WithExtension(myThirdPartyExtension);
```

An extension library needs only Abstractions. Implement `ISqlExtension` and register descriptors through the builder. The host executes that code at registration time, so use only trusted libraries. `WithExtension` merges bindings with those on the policy. `WithExtensionFunctions` replaces the entire set. Duplicate aliases are rejected.

The pgvector package registers `ext_l2_distance`, `ext_cosine_distance`, `ext_inner_product`, `ext_vector_dims`, and `ext_vector_norm` in the observed schema. It does not discover the installation, validate overloads or types, install pgvector, or provide vector operators or types. The query-only and provider restrictions below apply equally to these bindings.

## Scope and limits

- Each call to `WithExtensionFunctions` returns a new policy and replaces the complete binding set. Aliases start with `ext_`, are case-insensitive and must be unique. Use separate aliases for different arities. Only unquoted, unqualified calls in queries participate.
- Source and target must both match the binding provider. The provider must support qualified function calls. Schema and function names are single unquoted ASCII identifiers subject to provider case folding. Raw SQL templates, type declarations, operator syntax such as `<=>`, aggregates, window functions and DML extension bindings are outside this API.
- Registration supplies a name and an argument count. It does not prove argument types, privileges, purity or overload resolution. Keep the schema under trusted ownership and execute under a restricted role. A table whitelist or strict opaque-function policy can still reject the qualified call. Registration does not restrict other native calls permitted by the existing query policy.
- The sorted manifest, including version and schema, contributes to the effective policy version and fingerprints. Rebuild it after a package upgrade or database switch. Keep separate policies for tenants with different installations.
- CI installs the extension only in a dedicated PostgreSQL service. It checks all five bindings using vectors `[1,0]` and `[4,4]`, including a Euclidean distance of 5. The normal PostgreSQL inventory runs independently.
