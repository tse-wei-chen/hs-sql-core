# Native call execution evidence

[Inventory run 51914796721](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914796721) · [Per-name results](live-replay.json) · [Compiler inputs](../../tools/native-inventory/replay.json)

Tests run on disposable CI databases. Each fixture enables named native capabilities, compiles the query, binds parameters and reads the complete result. No unreviewed offline SQL is submitted.

| Engine | Pairs | Scalar checked | Row count checked | Execution only | Attempted without passing | No fixture |
|---|---:|---:|---:|---:|---:|---:|
| [Postgres](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914796721/job/160508468712) | 199 | 14 | 21 | 115 | 4 | 45 |
| [Oracle](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914796721/job/160508468737) | 583 | 6 | 0 | 168 | 42 | 367 |
| [Sqlite](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914796721/job/160508468717) | 40 | 9 | 0 | 15 | 1 | 15 |
| [Firebird](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914796721/job/160508468761) | 12 | 4 | 0 | 6 | 2 | 0 |
| Total | 834 | 33 | 21 | 304 | 49 | 427 |

Execution only includes empty result sets and NULL. It does not assert a value. A passing fixture covers one overload on that server build. The comparison job checks previous successes and retains the complete replay files separately from the translation inventory.

PendingSys groups untested Oracle SYS_ names by spelling only. It does not establish that a name is internal or unsafe. Pending includes missing object types, aggregate and trigger contexts, optional services, and calls without a reviewed input. ExcludedStateChange identifies known state changes. NotInPragma means absent from this SQLite build’s function registry. None of these categories counts as a passing execution.

## Alternate SQLite build

The primary CI build of SQLite 3.50.3 does not register SOUNDEX. On the system SQLite 3.46.1 build with SOUNDEX enabled, the exact compiled SQL from [the SQLite artifact](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783/artifacts/17899405693) returned all four expected values. This is additional evidence for one pair and does not change the primary CI counts.

```python
import sqlite3
db = sqlite3.connect(":memory:")
assert db.execute("SELECT sqlite_compileoption_used('SOUNDEX')").fetchone() == (1,)
for value, expected in [("Robert", "R163"), ("Rupert", "R163"), ("Ashcraft", "A226"), ("", "?000")]:
    assert db.execute("SELECT SOUNDEX(@p0)", {"p0": value}).fetchone() == (expected,)
```
