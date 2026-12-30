# Six-provider SQL inventory

[CI evidence for this snapshot](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51894050332) · [Source revisions](../../tools/native-inventory/sources.json) · [SHA-256 manifest](../../tools/native-inventory/sha256.json) · [Comparison totals](summary.json) · [Compiler matrix](../compiler-matrix.md)

Each provider index groups names by kind. The `source` and `live` arrays point to one-based lines in that provider's raw JSONL artifacts. Repeated names can have different argument signatures, conditions or grammar alternatives. Probe files preserve SQL, observed results and errors.

| Index | Source baseline | Rules | Top-level alternatives | Source rows | Catalog rows | Examples |
|---|---|---:|---:|---:|---:|---|
| [PostgreSQL](Postgres.jsonl) | 17.0 | 727 | 3,407 | 8,352 | 5,308 | [SQL](Postgres.probes.jsonl) |
| [MySQL](MySQL.jsonl) | 8.4.0 | 945 | 3,125 | 4,295 | 1,031 | [SQL](MySQL.probes.jsonl) |
| [SQLite](Sqlite.jsonl) | 3.46.0 | 135 | 411 | 590 | 321 | [SQL](Sqlite.probes.jsonl) |
| [Firebird](Firebird.jsonl) | 5.0.4 | 693 | 2,234 | 2,316 | 943 | [SQL](Firebird.probes.jsonl) |
| [SQL Server](MsSqlServer.jsonl) | Microsoft ScriptDOM TSql160 | 1,643 | 2,454 | 3,527 | 8,060 | [SQL](MsSqlServer.probes.jsonl) |
| [Oracle](Oracle.jsonl) | ANTLR grammars-v4 PL/SQL | 1,238 | 4,739 | 7,226 | 5,624 | [SQL](Oracle.probes.jsonl) |
| Total | | 5,381 | 16,370 | 26,306 | 21,287 | |

## Grammar coverage

Matrix `2026-12-26.5` covers all 15 non-function provider/ID pairs from the original CI queue. Run `dotnet build tools/native-inventory/live/Live.csproj` and `node tools/native-inventory/assess.mjs --grammar-only` from the repository root to verify them offline. The command prints the inputs, rendered query SQL and analyzed transaction operations.

| Grammar | Providers | Supported form |
|---|---|---|
| TRUNCATE TABLE | PostgreSQL, MySQL, SQL Server, Oracle | One qualified `schema.table` without options. Destructive compilation requires independent live checks and approval. |
| TABLESAMPLE or SAMPLE | PostgreSQL, MySQL, SQL Server, Oracle | Native literal sample sizes. Both MySQL 8.4+ profiles require `MYSQL_HEATWAVE=1` to attest the [HeatWave secondary engine](https://dev.mysql.com/doc/heatwave/en/mys-hw-select.html). |
| PIVOT and UNPIVOT | SQL Server, Oracle | Single measure, fixed IN list. SQL Server requires an output alias. |
| SAVEPOINT | MySQL, Firebird, Oracle | Use `AnalyzeScript` for transaction semantics. The fixtures start a MySQL transaction with `START TRANSACTION` and a Firebird transaction with `SET TRANSACTION`. Oracle accepts an initial savepoint. |

Table clauses are query-only and require matching source and target dialects. The [matrix](../compiler-matrix.md) also covers 23 previously pending function pairs, including POSITION, SUBSTR, SUBSTRING and OVERLAY. Compiler coverage and live database verification are tracked separately.

[Live replay evidence](live-replay.md) tracks individual opt-in executions independently of the original CI queue. The inventory workflow tests reviewed inputs on disposable servers and checks prior successes for regressions.

## Compiler scope for the 834 historical names

The [scope table](../../src/HsSqlCore.Compiler/Capabilities/NativeScope.tsv)
is embedded in the compiler. A row groups exact names on **one** provider
with the same scope and requirement. The live runner reads that resource
before dispatch. Comparison checks every provider/name against the
[original queue](historical-review.jsonl). An addition, omission, duplicate
or attempt to run a private entry fails the check.

| Provider | Public | Conditional | Internal | Unimplemented | Total |
|---|---:|---:|---:|---:|---:|
| Oracle | 12 | 230 | 307 | 34 | 583 |
| PostgreSQL | 7 | 110 | 77 | 5 | 199 |
| SQLite | 0 | 26 | 14 | 0 | 40 |
| Firebird | 0 | 10 | 0 | 2 | 12 |
| Total | 19 | 376 | 398 | 41 | 834 |

These counts cover the historical queue only. They do not measure the
full dialects or the number of verified queries.

* **Public** requires a documented operation and a pinned value on the
  target database in each run. The compiled statement itself must project
  the requested operation, execute unchanged and yield the expected
  non-null value in one row. A missing proof fails comparison.
* **Conditional** records a dependency such as a release, build option,
  role, model, extension, cursor, input type or enclosing clause. The
  requirement column names the dependency. Hosts must attest the actual
  environment and overload. Some operations only have a grammar or context
  check. Check the per-name result before relying on a particular call.
* **Internal** records implementation callbacks, test helpers, hidden
  catalog routines and names for which we could not establish a public
  SQL contract. This is a conservative compiler decision. Finding a
  working invocation does not by itself establish such a contract.
  The compiler rejects these names even with a matching opt-in, including
  bare quoted built-ins and names under SYS or pg_catalog. The runner
  excludes them before execution. Application-defined functions in other
  schemas retain their existing identifier rules.
* **Unimplemented** retains a negative result for the reviewed engine.
  It includes features removed from this release and engine routines
  unavailable as SQL. It says nothing about future server releases.
  An explicitly enabled Oracle JSON array translation has matrix status
  `Translated` and cannot supply native evidence.

Public and conditional entries still require their individual
`NATIVE_<NAME>=1` settings. For example, PostgreSQL
`NATIVE_CURRENT_SETTING=1` enables the reviewed session function.
An opt-in does not grant privileges, install extensions, validate a
model, or make every overload valid. See the [matrix](../compiler-matrix.md)
for additional restrictions. The original 899 assessment expressions
remain offline inputs only.

### Review criteria

Use vendor documentation for the **exact** spelling and SQL position.
The Oracle [SQL reference](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/toc.htm)
documents [SYS_OP_ZONE_ID](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/SYS_OP_ZONE_ID.html),
[SYS_CONNECT_BY_PATH](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/SYS_CONNECT_BY_PATH.html)
and [SYS_XMLGEN](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/SYS_XMLGEN.html).
A prefix rule would have removed these along with implementation callbacks.
Review [analytic view expressions](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/analytic-view-measure-expressions.html),
[calendar functions](https://docs.oracle.com/en/database/oracle/oracle-database/26/adfns/advanced-sql-extensions-calendar-and-aggregation-filters.html),
[PostgreSQL functions](https://www.postgresql.org/docs/17/functions.html),
[SQLite extensions](https://sqlite.org/fts5.html) and
[Firebird scalar functions](https://firebirdsql.org/file/documentation/chunk/en/refdocs/fblangref50/fblangref50-functions.html)
under their documented conditions. A public view, operator or aggregate
does not establish a contract for its implementation routine.

| Inventory name | Public SQL tested separately |
|---|---|
| `SYS_OP_RANKM` | `RANK() OVER (ORDER BY v)` |
| `SYS_OP_PIVOT` | `PIVOT` |
| `SYS_OP_GROUPING` | `GROUPING(k)` with `ROLLUP` |
| `SYS_XQRYVARGET` | `XMLQUERY` with a named passing variable |
| `SYS_XMLLOCATOR_GETSVAL` | `XMLTABLE` with an explicit column path |

Oracle Free 23.26.3 and 23.26.4 run those five database checks independently.
The two documented Deep Sec predicates also require a restricted reader,
a data role and the expected visible and masked column results from both
the original and compiled statements. The second patch never supplies a
missing primary result.

The [Oracle multivalue index](https://docs.oracle.com/en/database/oracle/oracle-database/26/adjsn/creating-multivalue-function-based-indexes-json_exists.html)
fixture uses the public JSON_TABLE form. Set `ORACLE_MULTIVALUE_INDEX=1` on
an Oracle 23.26 target to compile this limited numeric array shape.

```sql
CREATE MULTIVALUE INDEX ix_lines ON orders (
  JSON_TABLE(payload, '$.LineItems[*]' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
    COLUMNS (itemkey NUMBER PATH '$'))
)
```

The direct and compiled indexes must have 2, 5 and 3 entries after the
initial build, insert and update. Index evidence gives no credit to the
private scalar `JSON_MKMVI`.

### Reading CI results

The `native-comparison` artifact contains `scope-834.json` with an entry
per provider/name and `checks.json` with totals by scope. Only
`result=NativeValue` counts. Context checks, row counts, alternate builds,
nulls, metadata, setup failures, rejected calls and excluded names earn
zero credit. The target release, recorded SQL and fetched values can be
inspected separately. Store protected credentials outside fixtures.

### Conditional value checks

The baseline on `develop` at `99cb1d5` had 48 verified conditional calls
out of 376. The remaining 328 are in `conditional-328.json`. The
[probe definitions](../../tools/native-inventory/value-cases.json) cover
all 328 entries, including checks for missing database prerequisites. `remaining.json` lists every entry still lacking proof, with a
blocker. The [fixed follow-up list](../../tools/native-inventory/followup-34.json)
contains the 34 unresolved names at `3dd5fb6`. Compare `followup-34.json`
with `regressions.json` to see new evidence and any previously verified
cases that lost proof separately.

* `valueProof` records the submitted source, compiler output, executed SQL,
  control, version and returned values. The compiled command must run
  unchanged. Deterministic cases compare every returned value with a native
  control on the same server. Pinned fixtures also check concrete results.
  Empty sets and null values do not qualify.
* PostgreSQL JSON record sources bind a JSON literal and declare the
  record columns in FROM. The supported field types are INTEGER, TEXT and
  BOOLEAN. Event checks run in a rolled-back transaction. A second session
  imports the exported snapshot and compares visibility.
* Oracle 23.26 uses `NATIVE_<NAME>=1` for each operation.
  `ORACLE_MINING_MODEL=1` enables two attributes per USING clause.
  `ORACLE_ANALYTIC_VIEW=1` enables named hierarchy measures and FACT ROWS.
  The pattern form supports one repeated variable and a numeric threshold.
  `ORA_END_USER_CONTEXT.USERNAME` requires `ORACLE_DEEP_SEC=1` and a
  configured end-user session. The two DST prepare probes target the
  dedicated 23.26.0 instance. Once prepare has ended, the workflow opens
  an upgrade window in that same disposable container, reads an existing
  UTC value with `ORA_DST_CONVERT` and destroys the container. Only the
  workflow runs the PDB restart through local SQL*Plus. The client checks
  the upgrade state and timestamp including its offset. All three records
  distinguish the fixture version from the primary 23.26.3 database.
* Oracle collection and mining functions return their elements via
  `TABLE`. Prediction bounds expose both interval endpoints. Prediction
  cost uses the stored scoring matrix with `COST MODEL`. Object methods
  return actual geometry coordinates and URI text. `HIER_HAS_CHILDREN`
  is a condition in an analytic view calculated measure. Its fixture
  checks both leaf values and the parent total. Bare calls remain blocked.
* `SHARD_CHUNK_ID` requires a sharded root table
  `REPLAY_SHARDS.REPLAY_SHARD_ROOT` with a unique sharding key `K` and
  an `EXPECTED_CHUNK` column populated from the shard catalog. The probe
  checks `ALL_TABLES.SHARDED` and compares each nonempty result with its
  independently mapped chunk in key order. Different keys can share one
  chunk. See the [Oracle SQL reference](https://docs.oracle.com/cd/G47991_01/sqlrf/sql-language-reference.pdf#page=214).
* `BFILENAME` reads the bytes from the open file locator. The Real
  Application Security check uses a separate connection, detaches the
  application session and destroys it by ID. No session ID is logged.
* For `MODEL`, `QUALIFY`, `COLLATE`, `SUBMULTISET OF`, SQL/JSON, graph and
  tree queries the comparison pins the entire rendered statement and
  checks the values selected by that statement. Oracle LONG conversion
  compiles the full `INSERT … SELECT TO_LOB` and reads the CLOB from
  a transaction-local target before rollback.
* SQLite MATCH checks the exact ordered matches against a mixed FTS5
  fixture. The tokenizer check compares module bytes with a repeated
  lookup and a different tokenizer. Only per-run keyed digests leave
  the process. `Sqlite.bundled-values.jsonl` records the original client's
  actual commands and results, including missing-function errors.
  `Sqlite.build-values.jsonl` records a separate 3.50.3
  build with `SQLITE_SOUNDEX` and `SQLITE_ENABLE_OFFSET_SQL_FUNC`.
  Its offsets are checked against the record headers and UTF-8 data
  in the database file. Neither option is credited to the bundled build.
* Generated values use specific checks. Firebird consumes the actual output
  in a decrypt or signature verification step, with no keys in the artifacts.
  Oracle compares vector dimensions, finite components and per-row variation.
  [Oracle VECTOR_RANDOM](https://docs.oracle.com/en/database/oracle/oracle-database/26/nfcoa/vector-data-type.html)
  must return the same three finite components in all four rows of each
  statement. The two sessions may agree. Both queries must execute.
  Large binary values are recorded as SHA-256 digests.
* Missing or duplicate probes, scope violations and a failed `required`
  check fail comparison. Other failed value checks remain in the report.
  `missing-environment.json` lists the absent sharded fixture and missing
  [SQLite build options](https://www.sqlite.org/lang_corefunc.html) when detected.
  `validation-failures.json` lists other unresolved checks. Both groups
  remain unverified in `remaining.json` and in the full denominator.

To check the SQL without opening database connections, build the live tool
and run `dotnet tools/native-inventory/live/bin/Debug/net10.0/Live.dll --check-values`.
This step verifies compilation only.

The [previous observations](a7bf9e1.tsv) come from
[run 52473138413](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52473138413).
`historicalCheck` is the old replay label. `observation` records the later
scalar result or observed error codes where available. Neither is live
evidence. The new comparison preserves these fixed subsets.

* `scope-67.json` covers 28 investigations, 37 engine limitations and
  two ACL helpers that previously returned values.
* `native-28.json` and `engine-37.json` keep those first two sets separate.
  The other four engine limitations in the full inventory are PostgreSQL
  17 ACLINSERT and ACLREMOVE and Firebird 5 BIN_SHL_ROT and BIN_SHR_ROT.
* The previously isolated eight incident or callback cases and three
  earlier value cases remain visible in the full 834-name file.

[Earlier replay notes and incident records](https://github.com/tse-wei-chen/hs-sql-core/blob/a7bf9e10a7c77ddea9e5bcbfe28b24e43b5698fb/docs/native-inventory/README.md#replay-checks)
describe the retired diagnostics. Do not dispatch those historical probes.
A new internal error, lost connection, or timeout fails the live checks.

## Historical review queue

The [historical queue](historical-review.jsonl) records the provider/ID pairs awaiting review in that snapshot. Each pair has a historical [offline assessment](assessments.jsonl). A zero count means the snapshot had no unmatched candidates for the provider. For example, SQL Server system objects do not enumerate every scalar built-in.

### Changes since [the MySQL baseline](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51891861873)

| Provider | Previous queue | Newly executed | Catalog roles | Excluded | Pending in snapshot |
|---|---:|---:|---:|---:|---:|
| PostgreSQL | 497 | 216 | 0 | 82 | 199 |
| Oracle | 1,092 | 33 | 476 | 0 | 583 |
| SQLite | 51 | 11 | 0 | 0 | 40 |
| Firebird | 21 | 9 | 0 | 0 | 12 |
| SQL Server | 0 | 0 | 0 | 0 | 0 |
| MySQL | 0 | 0 | 0 | 0 | 0 |
| Total | 1,661 | 269 | 476 | 82 | 834 |

The [audit](review-delta.json) records each newly executed ID, each exclusion, and counts by catalog role. All 269 new examples compiled and executed with the expected result. There were no new candidates or unexplained removals. One passing example covers only the tested shape and server configuration.

- PostgreSQL and Oracle support single-key `PERCENTILE_CONT` and `PERCENTILE_DISC` with `WITHIN GROUP`. PostgreSQL also supports ordered-set `MODE()`.
- SQLite `FORMAT` and `STRING_AGG` require source versions 3.38 and 3.44 respectively. `FTS5_SOURCE_ID` requires an FTS5-enabled build. `LIKELIHOOD` emits a validated decimal probability while binding the value argument.
- Firebird supports `FIRST_DAY` and `LAST_DAY` with `OF … FROM` and native hash algorithm syntax. The [Firebird 5.0.4 job](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51893053181/job/160439109795) rejected `BIN_SHL_ROT` and `BIN_SHR_ROT` as unknown functions. Both were pending in this snapshot.
- Oracle requires a literal `USERENV` attribute at prepare time. The compiler limits this to known attributes. `LNNVL` accepts a simple comparison.

The [Oracle rejection log](oracle-rejected-examples.jsonl) records 25 array examples and two sparse vector examples from [the diagnostic run](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51333889472/job/158588623820). All 27 were pending in this snapshot. Each error applies to the recorded query, including any outer wrapper. The results do not rule out other input types or server versions.

### Historical offline compiler assessment

[Assessment totals](assessments.json) and [all inputs and outcomes](assessments.jsonl) record the offline results for the historical queue. Every row links back to its source and live evidence. These probes do not open a database connection; their outcomes predate the opt-in compiler coverage above.

| Outcome | Pairs | Interpretation |
|---|---:|---|
| Unregistered | 810 | All sampled calls reached Core's missing-function diagnostic for the requested name. |
| Compiled | 0 | At least one query compiled. Check the emitted SQL and execute a controlled example before claiming runtime support. |
| CompileRejected | 21 | Core rejected the sampled calls for another reason, including dialect and profile requirements. |
| ParseRejected | 3 | The query parser rejected the sampled syntax. |

The [probe generator](../../tools/native-inventory/assess.mjs) samples catalog argument counts, registration minima and a few syntax-specific examples. It tries zero through three arguments when counts are unavailable. The default profile, placeholder column types and syntax choices limit the findings. A missing registration does not establish that a catalog entry is a public SQL function or that all overloads fail. Internal names, optional modules and stateful operations require separate review. Only explicit fixtures go to the live databases.

### Exclusions and internal functions

[Side-effect exclusions](excluded.jsonl) retain provider-specific evidence and reasons for omitting sequence changes, locks, administrative operations, large object writes and extension loading. The [exact names](../../tools/native-inventory/exclusions.json) are checked against the inventory. Unlisted functions still require review.

MySQL entries in [reviewed.jsonl](reviewed.jsonl) must have only internal function factories in the pinned `sql/item_create.cc`. A public registration or live catalog reference keeps the name pending.

### Oracle catalog review

The [Oracle reviewer](../../tools/native-inventory/review-oracle.mjs) matches a single live function reference against the [pinned display-name records](../../tools/native-inventory/oracle-display-names.json) from Oracle 23.26.3.0.0. For example, the catalog describes `OPTTAD` as `+`. The reviewer checks the identifier, name, arity, type, display classification, description and analytic and aggregate flags. Additional evidence or a changed signature keeps the item pending. The compiler does not expose these catalog names as SQL calls.

### PostgreSQL catalog review

[reviewed.jsonl](reviewed.jsonl) retains every catalog decision, including overload signatures, OIDs and source/live references. The [classifier](../../tools/native-inventory/review-postgres.mjs) requires the pinned pg_proc.dat and the live pg_catalog to agree on every overload by OID, name, ordered argument types and result type. A name stays pending if any overload lacks a confirmed role or an exact signature match.

- For operator implementations, the pinned source omits the function description under the convention in pg_proc.dat lines 15 to 20. The running server must also link the function through pg_operator.oprcode.
- For type I/O, aggregate support and access methods, both an upstream description and an OID link from pg_type, pg_aggregate or pg_amproc are required.
- Internal signatures use the exact PostgreSQL internal pseudo-type. Callbacks return a trigger or handler pseudo-type.

Catalog roles are separate from compiler support. Some routines can also be invoked directly. The classification records why they were removed from general scalar discovery and preserves the evidence for further review.

## Compiled examples

The six jobs executed 1,395 compiler-generated commands in total. The `compiled` object in each probe file records the input, SQL, result, engine version and SQLite math build flag. These tests cover one example per function and target.

A [separate PostgreSQL extensions job](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51894050332) verified [host-supplied extension bindings](../extension-functions.md) for pgvector, pg_trgm, fuzzystrmatch, unaccent, cube, earthdistance, ltree and hstore across two schemas. Its data stays outside the baseline and review queue.

- `FLOOR(-1.75)` uses PostgreSQL input and returns -2 on every target. SQLite needs a [3.35+ build](https://www.sqlite.org/releaselog/3_35_0.html) with [math functions enabled](https://www.sqlite.org/lang_mathfunc.html). Set the target profile's `SQLITE_ENABLE_MATH_FUNCTIONS` entry in `SessionSettings` to `"1"` only after establishing this build option. The live tool checks `PRAGMA compile_options` for `ENABLE_MATH_FUNCTIONS`. The default and version-only profiles lack this evidence, which explains their rejection even when the example runs.
- `ACOS`, `ASIN`, `ATAN`, `COS`, `EXP`, `SIN`, `SQRT` and `TAN` have the same SQLite requirements. The examples use 0.5 and compare results with .NET Math using an absolute tolerance of 1e-9. Out-of-domain behavior and numeric coercions follow the target engine.
- `REPLACE('abc', 'b', 'x')` uses same-provider input and returns `axc`. Firebird inputs include explicit casts. [Oracle also permits omission of the third argument](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/REPLACE.html). Cross-provider translation remains disabled because NULL handling, collations and truncation can change results.

## Interpretation

- Static extraction reads 20 pinned files. The scanner removes semantic actions and comments, splits outer grammar alternatives and retains nested groups. SQLite Lemon rules use one entry per production. Registration macros can include optional builds, tests and placeholders. Counts guard against drift but cannot prove exhaustive extraction.
- SQL Server uses Microsoft's parser and AST definitions. Oracle uses a community grammar. Neither exposes the server's complete internal grammar. MySQL and Firebird catalog queries supplement their source registries. SQL Server system objects, PostgreSQL internal routines and Oracle metadata may contain internal names.
- Runtime versions are captured in [summary.json](summary.json). SQLite's bundled library, container patch levels and Oracle's reported server version can differ from source revisions or compiler profiles. The evidence is specific to the installed build and configuration.
- Comparison runs only after all six source and catalog extracts. It matches function names and a small explicit set of grammar aliases. `NameOverlap` indicates a shared ID. `ReviewCandidate` marks a name needing review, including a rejected provider spelling without compiled evidence. `ReviewedCatalogRole` indicates a confirmed PostgreSQL role, MySQL internal registration or Oracle display name. `ExcludedSideEffect` records an explicit exclusion. `VerifiedForm` records an executed [SQL form](../../tools/native-inventory/translated.json) without a separate matrix ID. `NoMappedEvidence` indicates a matrix row without a mapped input. Inputs with no mapping retain their line and kind in the unmapped artifact and have no ID in the index. Neither matches nor misses establish behavioral equivalence or implementation gaps.
- Raw examples use isolated databases and fixed statements. An error applies to that statement. SQL Server's unary ROUND is lowered to an explicit scale of zero. Firebird uses directional TRIM for unqualified unary LTRIM and RTRIM. Compiler tests check generated SQL separately from the engine examples.

## Reproduce

Run the [workflow](../../.github/workflows/native-inventory.yml) on a branch by pushing a change to its watched files. The workflow uses independent disposable server containers and in-memory SQLite. It publishes `native-sources`, six catalog archives, `live-OraclePublic` and `native-comparison`. Use Node 24, GitHub CLI and an empty destination. Choose a successful run for the exact fixture revision being reviewed.

### Inspect the current scope

```sh
gh run download "$run" -n native-comparison -D artifacts/native-comparison
node -p "require('./artifacts/native-comparison/scope-834.json').summary"
node --test tools/native-inventory/*.test.mjs
```

The old `snapshot-replay.mjs` reads the archived format only. Preserve the
historical input set when revising the scope table.

### Rebuild the catalog

The catalog indexes at the top of this page are historical. To generate a new catalog from the live archives above, use the following commands. Download the matching live artifacts before comparison.

```sh
gh run download "$run" -p 'live-*' -D artifacts/ci-live
node tools/native-inventory/extract.mjs
node tools/native-inventory/compare.mjs
dotnet build tools/native-inventory/live/Live.csproj
node tools/native-inventory/assess.mjs
node docs/native-inventory/build-index.mjs
gh run download 51891861873 -n native-comparison -D artifacts/baseline-comparison
node tools/native-inventory/review-delta.mjs artifacts/baseline-comparison artifacts/native-comparison > docs/native-inventory/review-delta.json
```

The extractor downloads missing files under `artifacts/native-src`, verifies their hashes and checks per-file row counts against [expected.json](../../tools/native-inventory/expected.json). Review upstream changes before updating any pins, hashes or counts. For a new run, substitute its run ID and review the snapshot totals and source revisions.

To capture a catalog independently, set `INVENTORY_CONNECTION` for an isolated database and run `dotnet run --project tools/native-inventory/live -- Postgres` with the desired provider key. SQLite ignores the connection setting. The live tool issues only the fixed metadata queries and constant SQL examples in [Program.cs](../../tools/native-inventory/live/Program.cs) and the [dialect fixtures](../../tools/native-inventory/cases). Store each output under `artifacts/ci-live/live-<provider>/<provider>.jsonl` before comparison.

To check the project matrix separately, run `dotnet build src/HsSqlCore.Compiler -f net10.0` followed by `dotnet fsi tools/inventory.fsx`. Only use `--write` when intentionally refreshing the compiler snapshot.
