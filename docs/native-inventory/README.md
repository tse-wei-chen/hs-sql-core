# Six-provider SQL inventory

[CI evidence for this snapshot](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51022077459) · [Source revisions](../../tools/native-inventory/sources.json) · [SHA-256 manifest](../../tools/native-inventory/sha256.json) · [Comparison totals](summary.json) · [Compiler matrix](../compiler-matrix.md)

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

## Review queue

[review.jsonl](review.jsonl) groups 4,518 provider candidates into 4,287 distinct IDs. It orders candidates by the number of providers with evidence, then by ID. The 23 IDs with evidence from at least four providers appear first. Each provider has separate counts for source and runtime rows. The counts indicate evidence availability only. For instance, the SQL Server system object catalog does not enumerate all scalar built-ins.

## Compiled examples

Each of the six jobs runs ten parameterized commands emitted by the compiler. The `compiled` object in each probe file records the input, SQL, result, engine version and SQLite math build flag. These tests cover one example per function and target.

A [separate pgvector job](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51022077459/job/157524360199) verified [host-supplied extension bindings](../extension-functions.md) against vector 1.0.0. Its data stays outside the baseline and review queue.

- `FLOOR(-1.75)` uses PostgreSQL input and returns -2 on every target. SQLite needs a [3.35+ build](https://www.sqlite.org/releaselog/3_35_0.html) with [math functions enabled](https://www.sqlite.org/lang_mathfunc.html). Set the target profile's `SQLITE_ENABLE_MATH_FUNCTIONS` entry in `SessionSettings` to `"1"` only after establishing this build option. The live tool checks `PRAGMA compile_options` for `ENABLE_MATH_FUNCTIONS`. The default and version-only profiles lack this evidence, which explains their rejection even when the example runs.
- `ACOS`, `ASIN`, `ATAN`, `COS`, `EXP`, `SIN`, `SQRT` and `TAN` have the same SQLite requirements. The examples use 0.5 and compare results with .NET Math using an absolute tolerance of 1e-9. Out-of-domain behavior and numeric coercions follow the target engine.
- `REPLACE('abc', 'b', 'x')` uses same-provider input and returns `axc`. Firebird inputs include explicit casts. [Oracle also permits omission of the third argument](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/REPLACE.html). Cross-provider translation remains disabled because NULL handling, collations and truncation can change results.

## Interpretation

- Static extraction reads 20 pinned files. The scanner removes semantic actions and comments, splits outer grammar alternatives and retains nested groups. SQLite Lemon rules use one entry per production. Registration macros can include optional builds, tests and placeholders. Counts guard against drift but cannot prove exhaustive extraction.
- SQL Server uses Microsoft's parser and AST definitions. Oracle uses a community grammar. Neither exposes the server's complete internal grammar. MySQL and Firebird catalog queries supplement their source registries. SQL Server system objects, PostgreSQL internal routines and Oracle metadata may contain internal names.
- Runtime versions are captured in [summary.json](summary.json). SQLite's bundled library, container patch levels and Oracle's reported server version can differ from source revisions or compiler profiles. The evidence is specific to the installed build and configuration.
- Comparison runs only after all six source and catalog extracts. It matches function names and a small explicit set of grammar aliases. `NameOverlap` indicates a shared ID. `ReviewCandidate` indicates no exact matrix ID. `NoMappedEvidence` indicates a matrix row without a mapped input. Inputs with no mapping retain their line and kind in the unmapped artifact and have no ID in the index. Neither matches nor misses establish behavioral equivalence or implementation gaps.
- Raw examples use isolated databases and fixed statements. An error applies to that statement. SQL Server's unary ROUND is lowered to an explicit scale of zero. Firebird uses directional TRIM for unqualified unary LTRIM and RTRIM. Compiler tests check generated SQL separately from the engine examples.

## Reproduce

Run the [workflow](../../.github/workflows/native-inventory.yml) on a branch by pushing a change to its watched files. The workflow uses independent disposable server containers and in-memory SQLite. It publishes `native-sources`, six `live-*` archives and `native-comparison`. To rebuild this snapshot locally from the repository root with Node 24 and GitHub CLI, use an empty artifact destination.

```sh
node tools/native-inventory/extract.mjs
gh run download 51022077459 -p 'live-*' -D artifacts/ci-live
node tools/native-inventory/compare.mjs
node docs/native-inventory/build-index.mjs
```

The extractor downloads missing files under `artifacts/native-src`, verifies their hashes and checks per-file row counts against [expected.json](../../tools/native-inventory/expected.json). Review upstream changes before updating any pins, hashes or counts. For a new run, substitute its run ID and review the snapshot totals and source revisions.

To capture a catalog independently, set `INVENTORY_CONNECTION` for an isolated database and run `dotnet run --project tools/native-inventory/live -- Postgres` with the desired provider key. SQLite ignores the connection setting. The live tool issues only the fixed metadata queries and constant SQL examples in [Program.cs](../../tools/native-inventory/live/Program.cs). Store each output under `artifacts/ci-live/live-<provider>/<provider>.jsonl` before comparison.

To check the project matrix separately, run `dotnet build src/HsSqlCore.Compiler -f net10.0` followed by `dotnet fsi tools/inventory.fsx`. Only use `--write` when intentionally refreshing the compiler snapshot.
