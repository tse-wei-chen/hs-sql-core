# Native call execution evidence

[Inventory run 51952751014](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51952751014) · [Per-name results](live-replay.json) · [Inputs at that revision](https://github.com/tse-wei-chen/hs-sql-core/blob/0e5a6f49e6b78f5de1310a5968f33684ebea0891/tools/native-inventory/replay.json)

This is the regression baseline before the additional [replay fixtures](../../tools/native-inventory/replay.json). The 288 names without a scalar fixture include 10 confirmed SQLite absences and 278 pending scalar calls. Of the latter, 49 Oracle contexts and six PostgreSQL callbacks already had separate successful checks.

For a newer run, use `native-comparison/checks.json` for the follow-up outcomes, `replay-summary.json` for the original controls and `*.replay.jsonl` for both results by name. [How to interpret the results](README.md#replay-checks).

| Engine | Pairs | Scalar checked | Row count checked | Execution only | Attempted without passing | No fixture |
|---|---:|---:|---:|---:|---:|---:|
| [Postgres 17.12](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51952751014/job/160628450192) | 199 | 58 | 126 | 0 | 3 | 12 |
| [Oracle 23.26.3.0.0](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51952751014/job/160628450240) | 583 | 105 | 175 | 0 | 39 | 264 |
| [Sqlite 3.50.3](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51952751014/job/160628450228) | 40 | 27 | 0 | 0 | 1 | 12 |
| [Firebird LI-V5.0.4.1812](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51952751014/job/160628450272) | 12 | 9 | 1 | 0 | 2 | 0 |
| Total | 834 | 199 | 302 | 0 | 45 | 288 |

Row count checks assert exact cardinality or a minimum for variable system catalogs. They do not establish scalar correctness. All fixtures now require a value or row count assertion.

## Cases without a fixture

| Engine | Pending review | Oracle SYS_ names | Excluded state changes | Absent from SQLite registry |
|---|---:|---:|---:|---:|
| Postgres | 11 | 0 | 1 | 0 |
| Oracle | 98 | 166 | 0 | 0 |
| Sqlite | 0 | 0 | 2 | 10 |
| Firebird | 0 | 0 | 0 | 0 |

SYS_ groups names by spelling only. None of these cases counts as passing. Never submit the historical assessment inputs as a batch.

## Failures at this baseline

- Postgres · 0A000: aclinsert is no longer supported (1) `aclinsert`
- Postgres · 0A000: aclremove is no longer supported (1) `aclremove`
- Postgres · 42P22: could not determine which collation to use for string comparison (1) `btvarstrequalimage`
- Oracle · ORA-40569: Unimplemented JSON feature. (27) `array_agg`, `array_append`, `array_cat`, `array_compact`, `array_compare`, `array_construct`, `array_construct_compact`, `array_contains`, `array_distinct`, `array_except`, `array_flatten`, `array_generate_range`, `array_insert`, `array_intersect`, `array_max`, `array_min`, `array_overlap`, `array_position`, `array_prepend`, `array_remove`, `array_remove_at`, `array_size`, `array_slice`, `array_sort`, `array_to_object`, `array_to_string`, `array_union`
- Oracle · ORA-00906: missing left parenthesis (1) `json_compare`
- Oracle · ORA-40444: JSON processing error (1) `json_id`
- Oracle · ORA-03001: unimplemented feature (1) `lobnvl`
- Oracle · ORA-30091: secondary translation table not loaded (3) `ora_dst_affected`, `ora_dst_convert`, `ora_dst_error`
- Oracle · ORA-19226: XPTY0006 - XQuery dynamic type mismatch:  expected  got (3) `sys_xqbaseuri`, `sys_xqdocuri`, `sys_xqfnroot`
- Oracle · ORA-00938: not enough arguments for function (1) `sys_xqmknoderef`
- Oracle · ORA-00904: "TO_TIME": invalid identifier (1) `to_time`
- Oracle · ORA-00904: "TO_TIME_TZ": invalid identifier (1) `to_time_tz`
- Sqlite · SQLite Error 1: 'no such function: SOUNDEX'. (1) `soundex`
- Firebird · Dynamic SQL Error SQL error code = -804 Function unknown BIN_SHL_ROT (1) `bin_shl_rot`
- Firebird · Dynamic SQL Error SQL error code = -804 Function unknown BIN_SHR_ROT (1) `bin_shr_rot`

These failures are pinned by name and exact error. Current tests also require the original SQL to reproduce each rejection independently of the renderer.

## Alternate SQLite build

The [system SQLite check](../../tools/native-inventory/check-soundex.py) ran `SELECT SOUNDEX(@p0)` on SQLite 3.46.1 with four inputs. Its evidence is in `live-Sqlite/Sqlite.soundex.json`. The primary build totals above remain separate.
