# SQL dialects and compiler APIs

[Compile your first query](../src/HsSqlCore.Compiler/README.md) · [Compiler matrix](compiler-matrix.md) · [Live SQL examples](native-inventory/README.md)

## Contract ownership and migration

The compiler owns SQL grammar, dialect capability interpretation, immutable
schema/compile evidence and parameterized command output. Connection creation,
credentials, native metadata reads, execution timeouts and authorization remain
host responsibilities.

Core 0.4.0 removes the following host contracts.

| Legacy surface | Logical owner |
| --- | --- |
| `BuildDbConnectionModelBase`, `BuildDbConnectionModel` | Host connection configuration |
| `TestDbConnectionBase`, `TestDbConnectionRequest`, `TestDbConnectionVM` | Host connection management |
| `ColumnInfo` | Host/provider metadata DTO |
| `SqlExecutionPolicy` | Host runtime limits and typed compilation policies |
| `QueryExecutionResult`, `ISqlCommandExecutor` | Host query execution |

No type forwarders are provided. Define the required contracts in the host
before upgrading. Use `SqlExecutionPlanPolicy` for query compilation and
enforce runtime limits at the point of execution.

## Compiler API migration

Use `SqlCoreFacade.CompileQuery` and `SqlCoreFacade.CompileDml` directly.
When migrating a parsed DML call with a profile or key assurance, pass
the policy, target profile and conflict target assurance explicitly.
Supply null for any missing optional input. Invalid provider arguments
raise argument exceptions before compilation.

Replace `QueryDefinition`, `DmlDefinition`, condition DTOs, mutable CLR
statements and the mapper with SQL. Parse once with `SqlDocument.ParseQuery`
or `SqlDocument.ParseDml` and use the same document for inspection and
compilation. `SqlMutationBatch.Parse` returns a sequence of validated documents.
Use `SqlSyntax` for read-only structural inspection. Native syntax exposes
F# discriminated unions, options and immutable lists. No public compiler
entry point accepts a caller-built syntax tree.

`WithMutationTarget` takes exact metadata name parts. `SelectMutationRows`,
`SelectByIntegerKey` and `SelectInsertSource` derive queries for the host
to compile under its validation policy. Each operation returns a new document
without source text. Perform source-token checks on the original document.
Temporal parsing returns `DateOnly`, `TimeOnly` or a `SqlSyntax.ScalarValue`
timestamp case. Bind explicit local and offset values distinctly.

Obtain `SqlCoreTryResult<T>` from the facade's Try methods. Applications
can no longer construct a contradictory result with a failure and a value.

## Inspecting static evidence

- SQL Server ranking windows with ORDER BY expose a numeric type family
  for ROW_NUMBER, RANK and DENSE_RANK. Quoted or qualified functions are
  excluded from this inference.
- `SqlCoreInspection.GetMutationFacts` exposes `MatchSourceCount` and
  `MatchEqualities` for UPDATE FROM, DELETE USING and MERGE. The pairs
  preserve operand order for qualified column comparisons under AND.
  OR branches are excluded. Repeated pairs, aliases and same-table
  comparisons remain possible. Verify complete keys and physical identity
  separately before relying on uniqueness.
- `catalog.GetDependents(table.QualifiedName)` returns direct view, index,
  constraint and incoming foreign key dependencies. For a foreign key the
  columns belong to the referenced relation. Use the catalog's structured
  identity, including schema parts. Partial catalogs can omit dependencies.
- Script analysis recognizes PostgreSQL END and ABORT with optional WORK
  or TRANSACTION and SQL Server COMMIT WORK and ROLLBACK WORK. MySQL
  BEGIN/COMMIT/ROLLBACK TRANSACTION and RELEASE without SAVEPOINT retain
  unknown effects. No execution privileges follow from these facts.

## Reproducing the capability ledger

Run this command from the repository root.

```shell
dotnet run -c Release --project tools/HsSqlAgent.SqlCore.Benchmarks -- --capability-ledger docs/capabilities.jsonl
```

Review changes by provider and ID. Each declared capability records the
default status and a server-version-only probe. A null profiled detail
means the explanation is unchanged. IDs beginning with `analysis.` record
SQL, ordered statement results, diagnostics and final state from a known
empty catalog with no server profile. These probes use the static compiler.
Live parity and execution permissions require independent evidence.
CI regenerates the ledger and fails on drift.

## Capabilities

Support depends on statement shape, provider, version, compilation policy and proof inputs.

| Family | Compilation | Static analysis |
| --- | --- | --- |
| DQL | `CompileQuery`: supported SELECT shapes and proven dialect transformations | Query binding, dependencies and diagnostics through script analysis |
| DML | `CompileDml`: supported INSERT / UPDATE / DELETE and bounded conflict / MERGE forms | Modeled mutation effects and dependencies, with explicit uncertainty |
| DDL | `CompileDdl`, limited PostgreSQL `CompileDdlBatch`, immutable plans and static `PreviewDdl` | Modeled schema changes, virtual catalog evolution and dependencies |

MySQL `->>` text extraction requires explicit MySQL 5.7.13+ source and target profiles. It lowers to `JSON_UNQUOTE(JSON_EXTRACT(column, path))` for a JSON column and constant modeled path. JSON null text is distinct from missing-path SQL NULL; other providers remain fail-closed.

Oracle native window `GROUPS` and `EXCLUDE` require explicit source and target ServerVersion 21.0+ profiles. GROUPS requires ORDER BY peer keys; cross-provider Oracle peer-frame compilation remains fail-closed.

Firebird native `LATERAL` derived tables require explicit source and target ServerVersion 4.0+ profiles. CROSS, INNER and LEFT JOIN preserve preceding-source correlation; cross-provider lowering remains fail-closed.

Firebird native NATURAL JOIN is enabled for explicit source and target Firebird 5.0+ profiles declaring DATABASE_SQL_DIALECT=3 and CLIENT_SQL_DIALECT=3. Both declared facts are included in compile evidence; hosts must attest the actual runtime. Cross-provider lowering remains fail-closed. Older Firebird versions are not yet proven by this contract.

SQLite 3.25+ static DDL analysis supports single unqualified `ALTER TABLE ... RENAME COLUMN ... TO ...` with an explicit version, simple ASCII identifiers, a canonical closed known Catalog and no unproven view/constraint dependencies. Ordered standalone index keys follow the rename. This does not admit RENAME into the executable DDL compiler whitelist.

Firebird 5.0+ static DDL analysis admits native `ALTER TABLE ... ALTER [COLUMN] old TO new` with an explicit version, simple single-part canonical ASCII names, a closed known Catalog, and no unproven view/constraint dependencies. Standalone ordered index keys follow the rename. Older versions and executable DDL rename remain outside this proof.

MySQL 8.0.11+ static DDL analysis admits single unqualified `ALTER TABLE ... RENAME COLUMN ... TO ...` under an explicit LOWER_CASE_TABLE_NAMES=0 profile, lowercase ASCII names, and a closed known Catalog without unproven view/key dependencies or residual implicit FK indexes. Ordered standalone index keys follow the rename. CHANGE COLUMN, other identifier modes and executable DDL rename remain outside this proof.

SQL Server 2022+ static DDL analysis admits exact `EXEC[UTE] sys.sp_rename N'dbo.table.column', N'new_column', N'COLUMN'` with three positional string literals, a declared proven catalog collation, bounded simple ASCII names, a closed known dbo Catalog and no unproven view/key dependencies. This does not authorize execution, general EXEC, variables, other object types, or automatic module rewriting. The executable DDL whitelist remains unchanged.

SQLite script analysis recognizes `BEGIN DEFERRED`, `BEGIN IMMEDIATE`, and `BEGIN EXCLUSIVE` with optional `TRANSACTION`. It also recognizes native `END [TRANSACTION]` as commit and `ROLLBACK TRANSACTION TO [SAVEPOINT] name` as savepoint rollback. Non-native `BEGIN WORK`, `START TRANSACTION`, `COMMIT WORK`, and `ROLLBACK WORK` do not establish known transaction state. They share the existing logical Catalog snapshot and savepoint boundaries; this is not proof of native lock acquisition, isolation, successful execution or rollback, or permission to execute caller-authored transaction scripts.

SQLite static identifier matching folds ASCII only, including delimited identifiers, and preserves non-ASCII spelling across Catalog, binder and name-validation paths. The bounded ASCII-only column-rename dependency proof is unchanged. Catalog snapshots created by earlier versions that already lost original Unicode spelling must be rebuilt from trusted source DDL; the lost identity cannot be recovered. This is not a new live metadata or execution assurance contract.

The six dialects do not have identical support. Cross-provider compilation requires
proven transformations. Parsing a statement does not imply compilation support.
SQLite single-table UPDATE/DELETE target aliases require explicit AS syntax
and independent SQLite 3.35+ source/target version profiles. Alias-qualified
predicates preserve mutation scope, including native SQLite read-only statement
CTEs. Cross-provider statement CTEs, joined mutation and RETURNING alias
combinations remain fail-closed.
MySQL 8.0.31+ native `INTERSECT ALL` and `EXCEPT ALL` require an explicit
version profile on each applicable source or target side. Duplicate and NULL
multiplicity are covered by MySQL 8.4 live integer tests; this is not a proof
of arbitrary cross-provider character collation or type coercion equivalence.
Raw `EXTRACT(field FROM value)` source grammar is dialect-gated: PostgreSQL
accepts its modeled native fields; Firebird retains native `WEEKDAY`/`YEARDAY`;
MySQL admits proven simple calendar/clock fields but rejects session-dependent
`EXTRACT(WEEK ...)` until `default_week_format` is proven; Oracle admits its
bounded native calendar/clock/timezone fields. SQL Server and SQLite reject
non-native source `EXTRACT` at Parse (previously these could reach
compile-stage source validation). Target rendering capabilities are separate,
and do not make unsupported source spellings valid.
The Query `EXTRACT` model supports a proven PostgreSQL↔Firebird mapping for
ISO-8601 `WEEK` and Sunday-zero `DOW` (Firebird spells it `WEEKDAY`).
The same ISO `WEEK` source semantic is now supported by MySQL and SQLite
targets: MySQL uses explicit `WEEK(date, 3)`, not the session-default week
mode; SQLite derives integer ISO week 1–53 from the ordinal day of the week's
Thursday, without requiring SQLite 3.46 `%V` support. Existing #670
source-grammar fences ensure only PostgreSQL/Firebird `EXTRACT(WEEK ...)`
are admitted; Oracle targets use `TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'IW'))`
for date-valued operands, emitting the operand once. SQL Server targets use
`DATEPART(ISO_WEEK, CAST(value AS DATE))` for date-valued operands.
The native ISO datepart is independent of `DATEFIRST`; SQL Server live
coverage checks cross-year weeks 1/53 and NULL under settings 1 and 7.
Real MySQL 8.4 and in-memory SQLite tests also compare these boundaries.
SQL Server source DATEPART(ISO_WEEK/ISOWK/ISOWW, value) and PostgreSQL
DATE_PART('week', value) normalize to the same ISO semantic field. SQL Server
DATEPART(WEEK/WK/WW, value) depends on DATEFIRST; unproven WEEK(...) source
functions (including MySQL's session-default WEEK) fail closed instead of
silently becoming ISO weeks. Target support does not relax these source fences.
PostgreSQL `ISODOW` numbers Monday=1 through Sunday=7; the Firebird
translation applies `MOD(WEEKDAY + 6, 7) + 1` with an explicit `SMALLINT`
result. Source Firebird `ISODOW` is still invalid, and Firebird native
`WEEKDAY` remains Sunday-zero. One Firebird 5 physical readback covers
Sunday/Monday/Saturday values and the native return type.
PostgreSQL `ISODOW` also targets MySQL (`WEEKDAY(date) + 1`)
and SQLite (`STRFTIME('%w', date)` converted through integer modulo). SQL Server targets use normalized `DATEDIFF(day, anchor, CAST(value AS DATE))` modulo 7, anchored to Monday 1900-01-01 for ISODOW and Sunday 1900-01-07 for DOW; the result is independent of DATEFIRST for date-valued operands.
PostgreSQL Sunday-zero `DOW` and native Firebird `WEEKDAY` also target
MySQL using `DAYOFWEEK(CAST(date AS DATE)) - 1`, and SQLite using
`CAST(STRFTIME('%w', date) AS INTEGER)`; `EXTRACT(DOW ...)` remains
PostgreSQL-only source syntax. This mapping is for date-valued operands,
not a guarantee of timezone-aware timestamp coercion parity.
Their native numbering is not ISO and the compiler retains the
source meaning; non-PostgreSQL `ISODOW` source spelling is rejected.
The MySQL 8.4 and in-memory SQLite physical differential paths
verify Sunday=7, Monday=1, Saturday=6. Oracle targets use Gregorian `TRUNC(CAST(value AS DATE))` and normalized `MOD` against fixed Monday/Sunday date anchors. The date operand is emitted once; date-valued results do not depend on NLS_TERRITORY or NLS_CALENDAR.
Firebird target also supports native `HOUR`, `MINUTE`, and `SECOND` using
a `TIME` cast, without truncating clock values to `DATE`. Fractional seconds
follow Firebird's native `TIME` precision (up to four decimal places);
this is not a guarantee of arbitrary PostgreSQL microsecond precision.
Firebird target `QUARTER` uses `(EXTRACT(MONTH) + 2) / 3` with integer
division and an outer `SMALLINT` cast to match native result metadata;
it does not require Firebird 5's native `EXTRACT(QUARTER)`.
Physical differential parity is exercised against Firebird 5. The source-side
acceptance of native Firebird `QUARTER` still depends on the server version.
Oracle targets use `CEIL(EXTRACT(MONTH FROM CAST(value AS DATE)) / 3)`
for Gregorian quarters, emitting the date operand once. Native Oracle
`EXTRACT(QUARTER)` source syntax remains rejected.
PostgreSQL `EXTRACT(DOY)` (January 1 = 1) and Firebird
`EXTRACT(YEARDAY)` (January 1 = 0) are distinct source fields.
The compiler lowers PostgreSQL DOY to Firebird `YEARDAY + 1`
and Firebird YEARDAY to PostgreSQL `DOY - 1` with a SMALLINT
result; wrong dialect source spellings fail during parsing.
MySQL target now uses native `DAYOFYEAR(CAST(value AS DATE))`;
SQLite uses `CAST(STRFTIME('%j', value) AS INTEGER)`; SQL Server uses
`DATEPART(DAYOFYEAR, CAST(value AS DATE))` for date-valued operands.
Oracle targets use `TO_NUMBER(TO_CHAR(CAST(value AS DATE), 'DDD', 'NLS_CALENDAR=Gregorian'))` to select Gregorian day-of-year explicitly rather than relying on the session calendar.
For Firebird-source YEARDAY, each target subtracts 1 to retain 0..365.
PostgreSQL-only `DOY` source spelling is rejected for other dialects.
Leap-year boundaries are verified against Firebird 5, MySQL 8.4 and
in-memory SQLite; no cross-provider timezone coercion is claimed.
PostgreSQL `EXTRACT(ISOYEAR)` returns the ISO week-year, not necessarily the
calendar year: 2018-12-31 belongs to ISO year 2019, while 2021-01-01
belongs to ISO year 2020. MySQL 8.4 targets use
`YEARWEEK(CAST(date AS DATE), 3) DIV 100`; SQLite targets compute the year
of the week's Thursday with `DATE(date, '-3 days', 'weekday 4')` and
`STRFTIME('%Y')` converted to `INTEGER`. This avoids requiring SQLite
3.46+ `%G` support. SQL Server 2022+ targets require an explicit 16.0+
capability profile and compute the Thursday with
`YEAR(DATEADD(day, 3, DATETRUNC(iso_week, CAST(value AS DATE))))`.
The operand is emitted once and date-valued results are independent of
DATEFIRST. No cross-provider timezone coercion equivalence is claimed.
Firebird 5.0+ also requires an explicit target profile. It derives the
ISO week's Thursday from the nonnegative day offset relative to Monday
0001-01-01 using integer division by seven and DATEADD. The date operand
is emitted once, and the bounded Thursday stays within the DATE range.
Oracle targets derive the ISO year's Thursday with
`EXTRACT(YEAR FROM (TRUNC(CAST(value AS DATE), 'IW') + 3))`,
using Gregorian date semantics independently of NLS_CALENDAR.
Only PostgreSQL `ISOYEAR` source syntax is admitted; missing/older SQL Server
and Firebird profiles remain fail-closed. No BCE or timezone equivalence
is claimed.
Other unproven date-part mappings remain provider-specific and fail-closed.

Query compilation also checks that normalization/validation has not introduced
additional named data-source references after binding. This **does not** expand
views, functions, or other database-side effects, and cannot grant data-access
permissions. PostgreSQL Query with a table whitelist admits a bounded set of
window functions pinned to `pg_catalog`; other unproven functions remain
policy-denied. Host read-only enforcement and least-privilege DB credentials
remain necessary.

`ParseScript` / `AnalyzeScript` also cover bounded DCL, transaction, session,
utility and procedural models. Analysis simulates catalog/effects in statement
order and reports uncertainty; it does not determine actual affected rows or
replace a database optimizer.

Compilation requires no human approval. Consumers receive SQL, parameters and
plans, and choose their own execution workflow.

**U6 Script Execution decision: NO-GO.** Static `AnalyzeScript` evidence,
including typed dependencies and modeled savepoint rollback, is never an
executable Script Plan. For supported multi-DML atomic operations use the
existing Host-owned `execute_dml_sql` workflow and its independent approval;
do not wrap it in caller `BEGIN`/`COMMIT`. See the
[U6 Script Execution decision record](../src/HsSqlCore.Compiler/U6-script-execution-decision.md) for
the proof-gap matrix and exact reopening criteria.

## Other compiler APIs

| API | Purpose |
| --- | --- |
| `CompileQuery` / `TryCompileQuery` | Validate and render a query under an explicit policy |
| `CompileDml` / `TryCompileDml` | Validate and render a bounded mutation under DML policy and applicable proof requirements |
| `CompileDdl` / `TryCompileDdl` | Compile an explicitly supported single DDL operation into an immutable schema plan |
| `CompileDdlBatch` / `TryCompileDdlBatch` | Compile the limited, proven PostgreSQL DDL batch topologies |
| `PreviewDdl` / `TryPreviewDdl` | Inspect a static before/expected-after schema change |
| `ParseScript` / `AnalyzeScript` | Inspect multi-statement SQL, catalog effects, dependencies, and uncertainty |

Use the `SqlCoreFacade` APIs from `HsSqlCore.Compiler`. More advanced overloads accept typed source/target capability profiles, compilation policies, proof inputs, and cancellation tokens.

## Compile a mutation



```csharp
using System;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

var validation = new SqlPlanValidationContext("demo");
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

## Package boundary

SqlCore contains dialect-aware parsing, source spans, binding, typed semantics,
source/target capability checks, compilation, immutable plans and static analysis.
Database drivers, connections, transactions and execution belong to the consumer.

Unsupported syntax, ambiguous identities and unproven transformations are rejected.
The package does not claim complete SQL grammar or cross-dialect equivalence.

## Public API compatibility

**0.5.0 changes the assembly identity.** Replace direct references to
`HsSqlAgent.SqlCore.dll` with `HsSqlCore.Compiler.dll`, update assembly-qualified
type names and rebuild all consumers. The NuGet ID remains `HsSqlCore.Compiler`.

**0.4.0 breaks source and binary compatibility with 0.1–0.3.** Move connection,
metadata and execution contracts into the host. Replace query builder DTOs
with SQL or immutable `SqlDocument` instances. Use `SqlCoreFacade.CompileQuery` and
`SqlCoreFacade.CompileDml` in place of instance compilers. Obtain try results
from the facade. Replace
the namespace prefix `HsSqlAgent.SqlCore` with `HsSqlCore.Compiler` and
rebuild all consumers, including plugins.

CI compares both target frameworks against the [0.4.0 document API](https://github.com/tse-wei-chen/hs-sql-core/commit/a7eab23ffae89ab4f930b7b33de51912ec221547).
CI builds the baseline under the new assembly name. ApiCompat checks public API changes, including parameter renames,
without a suppression list. The baseline is a development commit.

Both pull-request package validation and the NuGet publication workflow restore
the exact locally packed candidate into an isolated NuGet cache, compare the
restored package bytes, and execute the same standalone six-dialect C# consumer
on .NET 8 and .NET 10. Publication must pass this consumer gate before acquiring
NuGet credentials. Agent applications should upgrade against the released
compiler version rather than temporary project references.

Separate tests cover SQL semantics, diagnostics, execution policy and runtime behavior.
