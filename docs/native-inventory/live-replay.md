# Native call execution evidence

[Inventory run 51915275979](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51915275979) · [Per-name results](live-replay.json) · [Compiler inputs](../../tools/native-inventory/replay.json)

Tests run on disposable CI databases. Each fixture enables named native capabilities, compiles the query, binds parameters and reads the complete result. No unreviewed offline SQL is submitted.

| Engine | Pairs | Scalar checked | Row count checked | Execution only | Attempted without passing | No fixture |
|---|---:|---:|---:|---:|---:|---:|
| [Postgres](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51915275979/job/160510006078) | 199 | 15 | 21 | 115 | 3 | 45 |
| [Oracle](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51915275979/job/160510006140) | 583 | 6 | 0 | 175 | 35 | 367 |
| [Sqlite](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51915275979/job/160510006118) | 40 | 9 | 0 | 15 | 1 | 15 |
| [Firebird](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51915275979/job/160510006087) | 12 | 4 | 0 | 6 | 2 | 0 |
| Total | 834 | 34 | 21 | 311 | 41 | 427 |

Execution only includes empty result sets and NULL. It does not assert a value. A passing fixture covers one overload on that server build. The comparison job checks previous successes and retains the complete replay files separately from the translation inventory.

PendingSys groups untested Oracle SYS_ names by spelling only. It does not establish that a name is internal or unsafe. Pending includes missing object types, aggregate and trigger contexts, optional services, and calls without a reviewed input. ExcludedStateChange identifies known state changes. NotInPragma means absent from this SQLite build’s function registry. None of these categories counts as a passing execution.

## Remaining execution failures

- Oracle 23.26.3.0.0 returned ORA-40569 (unimplemented JSON feature) on 27 array calls with typed JSON operands. Three ORA_DST calls need secondary time zone data. TO_LOB needs a migration statement context. TO_TIME and TO_TIME_TZ were rejected as identifiers. JSON_COMPARE and JSON_ID remain unresolved.
- PostgreSQL 17.12 reports ACLINSERT and ACLREMOVE as no longer supported. BTVARSTREQUALIMAGE requires a collation context absent from the scalar probe.
- Firebird 5.0.4.1812 reports BIN_SHL_ROT and BIN_SHR_ROT as unknown functions.
- SQLite 3.50.3 lacks SOUNDEX. See the alternate build below.

Of the 427 pairs without a live fixture, 12 are explicitly excluded for state changes, 10 were absent from the SQLite registry, 235 are unreviewed Oracle SYS_ names and 170 need additional review. The remaining queue is not a safety allowlist. In particular, do not invoke internal callbacks, execute application code, or change database state to increase coverage.

## Alternate SQLite build

The primary CI build of SQLite 3.50.3 does not register SOUNDEX. On the system SQLite 3.46.1 build with SOUNDEX enabled, the exact compiled SQL from [the SQLite artifact](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51914405783/artifacts/17899405693) returned all four expected values. This is additional evidence for one pair and does not change the primary CI counts.

```python
import sqlite3
db = sqlite3.connect(":memory:")
assert db.execute("SELECT sqlite_compileoption_used('SOUNDEX')").fetchone() == (1,)
for value, expected in [("Robert", "R163"), ("Rupert", "R163"), ("Ashcraft", "A226"), ("", "?000")]:
    assert db.execute("SELECT SOUNDEX(@p0)", {"p0": value}).fetchone() == (expected,)
```
