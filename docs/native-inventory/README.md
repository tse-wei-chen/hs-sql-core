# Six-provider SQL inventory

[CI evidence for this snapshot](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51350398105) · [Source revisions](../../tools/native-inventory/sources.json) · [SHA-256 manifest](../../tools/native-inventory/sha256.json) · [Comparison totals](summary.json) · [Compiler matrix](../compiler-matrix.md)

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

## Compiler changes since this snapshot

Matrix `2026-12-25.1` covers all 15 non-function provider/ID pairs from the original CI queue. Run `dotnet build tools/native-inventory/live/Live.csproj` and `node tools/native-inventory/assess.mjs --grammar-only` from the repository root to verify them offline. The command prints the inputs, rendered query SQL and analyzed transaction operations. The historical CI indexes and rejection counts retain their original evidence.

| Grammar | Providers | Supported form |
|---|---|---|
| TRUNCATE TABLE | PostgreSQL, MySQL, SQL Server, Oracle | One qualified `schema.table` without options. Destructive compilation requires independent live checks and approval. |
| TABLESAMPLE or SAMPLE | PostgreSQL, MySQL, SQL Server, Oracle | Native literal sample sizes. Both MySQL 8.4+ profiles require `MYSQL_HEATWAVE=1` to attest the [HeatWave secondary engine](https://dev.mysql.com/doc/heatwave/en/mys-hw-select.html). |
| PIVOT and UNPIVOT | SQL Server, Oracle | Single measure, fixed IN list. SQL Server requires an output alias. |
| SAVEPOINT | MySQL, Firebird, Oracle | Use `AnalyzeScript` for transaction semantics. The fixtures start a MySQL transaction with `START TRANSACTION` and a Firebird transaction with `SET TRANSACTION`. Oracle accepts an initial savepoint. |

Table clauses are query-only and require matching source and target dialects. The [matrix](../compiler-matrix.md) also covers 23 previously pending function pairs, including POSITION, SUBSTR, SUBSTRING and OVERLAY. Compiler coverage and live database verification are tracked separately.

## Current review queue

[review.jsonl](review.jsonl) groups 1,700 provider candidates into 1,690 distinct IDs, ordered by provider count and ID. The counts indicate evidence availability only. For instance, the SQL Server system object catalog does not enumerate all scalar built-ins.

### Changes since [the previous snapshot](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51330224210)

The last live CI run reduced the queue from 1,825 to 1,738 provider/ID pairs. [The audit](review-delta.json) records 87 previously pending pairs with successful compiled examples and 0 new candidates. Rejected spellings remain pending even if another provider supports the same name.

The [Oracle rejection log](oracle-rejected-examples.jsonl) records 25 array examples and two sparse vector examples from [the diagnostic run](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51333889472/job/158588623820). All 27 remain pending. Each error applies to the recorded query, including any outer wrapper. The results do not rule out other input types or server versions.

### Offline compiler assessment

Compiler checks covered 15 grammar and 23 function pairs, reducing the queue from 1,738 to 1,700 pairs. Live results remain tied to the CI run above.

[Assessment totals](assessments.json) and [all inputs and outcomes](assessments.jsonl) cover 1,830 queries for all 1,700 remaining provider/ID pairs. Every row links back to its source and live evidence. These probes do not open a database connection.

| Outcome | Pairs | Interpretation |
|---|---:|---|
| Unregistered | 1,660 | All sampled calls reached Core's missing-function diagnostic for the requested name. |
| Compiled | 5 | At least one query compiled. Check the emitted SQL and execute a controlled example before claiming runtime support. |
| CompileRejected | 32 | Core rejected the sampled calls for another reason, including dialect and profile requirements. |
| ParseRejected | 3 | The query parser rejected the sampled syntax. |

The [probe generator](../../tools/native-inventory/assess.mjs) samples catalog argument counts, registration minima and a few syntax-specific examples. It tries zero through three arguments when counts are unavailable. The default profile, placeholder column types and syntax choices limit the findings. A missing registration does not establish that a catalog entry is a public SQL function or that all overloads fail. Internal names, optional modules and stateful operations require separate review. Only explicit fixtures go to the live databases.

### Exclusions and internal functions

[Side-effect exclusions](excluded.jsonl) retain provider-specific evidence and reasons for omitting sequence changes, locks, administrative operations, large object writes and extension loading. The [exact names](../../tools/native-inventory/exclusions.json) are checked against the inventory. Unlisted functions still require review.

MySQL entries in [reviewed.jsonl](reviewed.jsonl) must have only internal function factories in the pinned `sql/item_create.cc`. A public registration or live catalog reference keeps the name pending.

### PostgreSQL catalog review

[reviewed.jsonl](reviewed.jsonl) retains every catalog decision, including overload signatures, OIDs and source/live references. The [classifier](../../tools/native-inventory/review-postgres.mjs) requires the pinned pg_proc.dat and the live pg_catalog to agree on every overload by OID, name, ordered argument types and result type. A name stays pending if any overload lacks a confirmed role or an exact signature match.

- For operator implementations, the pinned source omits the function description under the convention in pg_proc.dat lines 15 to 20. The running server must also link the function through pg_operator.oprcode.
- For type I/O, aggregate support and access methods, both an upstream description and an OID link from pg_type, pg_aggregate or pg_amproc are required.
- Internal signatures use the exact PostgreSQL internal pseudo-type. Callbacks return a trigger or handler pseudo-type.

Catalog roles are separate from compiler support. Some routines can also be invoked directly. The classification records why they were removed from general scalar discovery and preserves the evidence for further review.

## Compiled examples

The six jobs executed 1,070 compiler-generated commands in total. The `compiled` object in each probe file records the input, SQL, result, engine version and SQLite math build flag. These tests cover one example per function and target.

A [separate PostgreSQL extensions job](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51350398105) verified [host-supplied extension bindings](../extension-functions.md) for pgvector, pg_trgm, fuzzystrmatch, unaccent, cube, earthdistance, ltree and hstore across two schemas. Its data stays outside the baseline and review queue.

- `FLOOR(-1.75)` uses PostgreSQL input and returns -2 on every target. SQLite needs a [3.35+ build](https://www.sqlite.org/releaselog/3_35_0.html) with [math functions enabled](https://www.sqlite.org/lang_mathfunc.html). Set the target profile's `SQLITE_ENABLE_MATH_FUNCTIONS` entry in `SessionSettings` to `"1"` only after establishing this build option. The live tool checks `PRAGMA compile_options` for `ENABLE_MATH_FUNCTIONS`. The default and version-only profiles lack this evidence, which explains their rejection even when the example runs.
- `ACOS`, `ASIN`, `ATAN`, `COS`, `EXP`, `SIN`, `SQRT` and `TAN` have the same SQLite requirements. The examples use 0.5 and compare results with .NET Math using an absolute tolerance of 1e-9. Out-of-domain behavior and numeric coercions follow the target engine.
- `REPLACE('abc', 'b', 'x')` uses same-provider input and returns `axc`. Firebird inputs include explicit casts. [Oracle also permits omission of the third argument](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/REPLACE.html). Cross-provider translation remains disabled because NULL handling, collations and truncation can change results.

## Interpretation

- Static extraction reads 20 pinned files. The scanner removes semantic actions and comments, splits outer grammar alternatives and retains nested groups. SQLite Lemon rules use one entry per production. Registration macros can include optional builds, tests and placeholders. Counts guard against drift but cannot prove exhaustive extraction.
- SQL Server uses Microsoft's parser and AST definitions. Oracle uses a community grammar. Neither exposes the server's complete internal grammar. MySQL and Firebird catalog queries supplement their source registries. SQL Server system objects, PostgreSQL internal routines and Oracle metadata may contain internal names.
- Runtime versions are captured in [summary.json](summary.json). SQLite's bundled library, container patch levels and Oracle's reported server version can differ from source revisions or compiler profiles. The evidence is specific to the installed build and configuration.
- Comparison runs only after all six source and catalog extracts. It matches function names and a small explicit set of grammar aliases. `NameOverlap` indicates a shared ID. `ReviewCandidate` marks a name needing review, including a rejected provider spelling without compiled evidence. `ReviewedCatalogRole` indicates a confirmed PostgreSQL role or MySQL internal registration. `ExcludedSideEffect` records an explicit exclusion. `VerifiedForm` records an executed [SQL form](../../tools/native-inventory/translated.json) without a separate matrix ID. `NoMappedEvidence` indicates a matrix row without a mapped input. Inputs with no mapping retain their line and kind in the unmapped artifact and have no ID in the index. Neither matches nor misses establish behavioral equivalence or implementation gaps.
- Raw examples use isolated databases and fixed statements. An error applies to that statement. SQL Server's unary ROUND is lowered to an explicit scale of zero. Firebird uses directional TRIM for unqualified unary LTRIM and RTRIM. Compiler tests check generated SQL separately from the engine examples.

## Reproduce

Run the [workflow](../../.github/workflows/native-inventory.yml) on a branch by pushing a change to its watched files. The workflow uses independent disposable server containers and in-memory SQLite. It publishes `native-sources`, six `live-*` archives and `native-comparison`. To rebuild this snapshot locally from the repository root with Node 24 and GitHub CLI, use an empty artifact destination.

```sh
node tools/native-inventory/extract.mjs
gh run download 51350398105 -p 'live-*' -D artifacts/ci-live
node tools/native-inventory/compare.mjs
dotnet build tools/native-inventory/live/Live.csproj
node tools/native-inventory/assess.mjs
node docs/native-inventory/build-index.mjs
gh run download 51330224210 -n native-comparison -D artifacts/baseline-comparison
node tools/native-inventory/review-delta.mjs artifacts/baseline-comparison artifacts/native-comparison
```

The extractor downloads missing files under `artifacts/native-src`, verifies their hashes and checks per-file row counts against [expected.json](../../tools/native-inventory/expected.json). Review upstream changes before updating any pins, hashes or counts. For a new run, substitute its run ID and review the snapshot totals and source revisions.

To capture a catalog independently, set `INVENTORY_CONNECTION` for an isolated database and run `dotnet run --project tools/native-inventory/live -- Postgres` with the desired provider key. SQLite ignores the connection setting. The live tool issues only the fixed metadata queries and constant SQL examples in [Program.cs](../../tools/native-inventory/live/Program.cs) and the [dialect fixtures](../../tools/native-inventory/cases). Store each output under `artifacts/ci-live/live-<provider>/<provider>.jsonl` before comparison.

To check the project matrix separately, run `dotnet build src/HsSqlCore.Compiler -f net10.0` followed by `dotnet fsi tools/inventory.fsx`. Only use `--write` when intentionally refreshing the compiler snapshot.
