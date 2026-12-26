# Native call execution evidence

[Inventory run 51914405783](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783) · [Per-name results](live-replay.json) · [Compiler inputs](../../tools/native-inventory/replay.json)

Tests run on disposable CI databases. Each fixture enables named native capabilities, compiles the query, binds parameters and reads the complete result. No unreviewed offline SQL is submitted.

| Engine | Pairs | Scalar checked | Row count checked | Execution only | Attempted without passing | No fixture |
|---|---:|---:|---:|---:|---:|---:|
| [Postgres](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783/job/160507102400) | 199 | 14 | 21 | 113 | 3 | 48 |
| [Oracle](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783/job/160507102419) | 583 | 3 | 0 | 150 | 43 | 387 |
| [Sqlite](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783/job/160507102425) | 40 | 9 | 0 | 15 | 1 | 15 |
| [Firebird](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783/job/160507102385) | 12 | 4 | 0 | 6 | 2 | 0 |
| Total | 834 | 30 | 21 | 284 | 49 | 450 |

Execution only includes empty result sets and NULL. It does not assert a value. A passing fixture covers one overload on that server build. The comparison job checks previous successes and retains the complete replay files separately from the translation inventory.

PendingSys groups untested Oracle SYS_ names by spelling only. It does not establish that a name is internal or unsafe. Pending includes missing object types, aggregate and trigger contexts, optional services, and calls without a reviewed input. ExcludedStateChange identifies known state changes. NotInPragma means absent from this SQLite build’s function registry. None of these categories counts as a passing execution.
