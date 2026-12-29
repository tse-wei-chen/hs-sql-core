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

## Replay checks

The inventory workflow exercises the 834 historical pairs on disposable servers. Check the latest `native-comparison` artifact for `replay-summary.json` and per-name `*.replay.jsonl` results. The checked-in [snapshot](live-replay.md) records the run linked there.

Use `checks.json` in the same artifact for a count of all 834 pairs after follow-up checks. Each pair appears in one category. The primary evidence and any negative controls remain in `*.replay.jsonl`. The comparator lists all failing follow-ups for a provider in a single run. Missing results, differences between literal and rendered queries, unexpected engine errors and incorrect values fail the job.

| Result | What was checked |
|---|---|
| Verified | The compiled call returned the expected scalar. |
| RowCountChecked | The compiled call returned an exact or minimum number of rows. Oracle paired calls also check the column type against direct SQL. |
| ContextVerified / OwnerVerified | A full SQL statement or an owning operation returned the expected result. The raw scalar status remains separate. |
| Described | Oracle parsed both projections and returned the same column type. The function body was not run. |
| DescribeRejected / ExecutionFailed | The server rejected the projection or the execution. Compare the direct and compiled errors. |
| NotInPragma | SQLite lacked the registration and rejected the test statement. |

For the 278 scalar gaps in run 51952751014, 223 additional compiler inputs complement the 55 verified contexts and callbacks. The Oracle pairs use reviewed columns on one-row fixtures. The `Describe` group uses `DBMS_SQL` without executing opaque internal operations, file access or stateful calls. The `Compare` group fetches results. A paired rejection is recorded separately from successful calls. No historical assessment SQL is submitted to the server.

[Oracle paired controls](../../tools/native-inventory/oracle-pair-controls.json) pin the input, mode, and observed type or exact error from the [Oracle job](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/51958653899/job/160647049412). The live job succeeded and its downstream comparison rejected 20 diagnostics. These controls retain the raw rejections, including the `SYS_OP_OIDVALUE` argument that Oracle interpreted as a table name. A failed scalar probe does not establish that the full SQL construct is unavailable. Independent grammar checks cover forms such as `GRAPH_TABLE` and `MODEL`.

PostgreSQL uses a nonempty WAL summary, a collated B-tree, and one OID allocation in the disposable cluster. SQLite logging and debug checks run only in the inventory process. The alternate SOUNDEX build is reported independently. Existing positive results cannot regress to rejections or weaker checks. A missing fixture requires verified context or owner evidence, or a confirmed SQLite absence.

### Native execution for the 205 outstanding pairs at 3030d60

Read `native-execution.json` in the comparison artifact for the original SQL,
original error, provider, release and any new native execution evidence.
`checks.json` includes these outcomes exactly once across all 834 pairs.

| Status | Meaning |
|---|---|
| Executed | The same engine release executed the named native function in a reviewed projection, fetched one row and matched the expected scalar. |
| ExecutedDDL | The named operation ran in DDL. Physical index entries are checked after creation and two DML operations. This does not establish a scalar signature. |
| EngineOnly | The Firebird client API executed the registered function using BLR. The SQL parser still rejects the spelling. |
| ExecutedOtherVersion | The native call succeeded on another release. The target release still lacks a positive result. |
| ExcludedSideEffect | Executing this probe could change database or session state. The reason is recorded per pair. |
| Unresolved | No verified native execution. This includes alternatives, descriptions and expected rejections. |

The Oracle runner uses the fixtures in `NativeReplay.cs` and the exact queries
in [oracle-execution.json](../../tools/native-inventory/oracle-execution.json).
Some results are opaque to the client. SQL checks their content, length or
nullness on the server. A scalar check on nullness demonstrates execution
only, without asserting the full value. The XML DB checks return the root
element name and the URI of the built-in configuration document. The file
locator round trip never opens a file.

The two DATAOBJ projections bind the live data object ID of the P1 partition
from USER_OBJECTS and check its position. Each observation records the bound
ID as partId. The ACL checks read SYSTEMACL and SESSIONACL in the disposable
PDB without granting privileges. SYS_OP_IIX is checked on the server for
the encoded test key. Returning its opaque object directly to SQL*Plus can
terminate that client. XML2OBJECT is checked by reading the resulting ITEM_ID.

The disposable PDB contains a multivalue index and a two-component PCA model
trained on replay_training. VECTOR_EMBEDDING maps (4,5) and (1,1) into that
basis. Their Euclidean distance must remain five to six decimal places.
Three SYS_PLSQL probes use a query-local function on five rows. Each checks
the sum of the doubled inputs and observes function slot zero for the call
count (five), CPU or I/O (nonnegative, since resource usage may vary).
Only SYS_ET_IMAGE_TO_BLOB requires a separate SYS session. SYSTEM receives
ORA-03001 on this build. The container runs one fixed projection in SQL*Plus
as SYS and records the user and server release alongside the observed length.
This does not establish availability for an ordinary database user.

PostgreSQL 17 rejects both legacy ACL functions. The separate 7.4.30 job
builds an unmodified, pinned upstream release and runs the two functions on
in-memory ACL arrays in single-user mode. It checks membership after addition
and removal without granting privileges or starting a network listener.

For SYS_OP_CSCONV, XMLQUERYVAL and the five XML path calls marked with `call`, the
Oracle job runs the original projection and the compiler-generated expression
in the same scalar check. Both must return the pinned value. The compiled
SYS_OP_COUNTCHG probe retains its parse-time block history literal.

The Firebird test builds against the pinned 5.0.4 release and uses the client
library in the same disposable container. Each read-only request sends two small positive integer operands
to BIN_SHL_ROT or BIN_SHR_ROT. The three samples per direction check
[evlBinShift2 in Firebird 5.0.4](https://github.com/FirebirdSQL/firebird/blob/v5.0.4/src/jrd/SysFunction.cpp#L2287-L2314).
It uses `sizeof(SINT64)` (8) for the complementary shift and keeps the
high bits. For example, the right callback on (2, 1) returns (2 << 7) | (2 >> 1)
= 257. The DSQL rejection and explicit 32-bit rotation tests remain separate.

A missing observation, wrong version, changed projection, unexpected error,
incorrect cardinality or incorrect result in the verified set fails CI.
Unresolved cases emit a workflow warning and stay outside both execution counts.
The historical regression checks below do not establish positive native coverage.

### Follow-up checks for the 199 rejections on 4594fc0

[Recovery inputs](../../tools/native-inventory/recovery.json) cover 190 Oracle, six PostgreSQL, two Firebird and one SQLite case. Compare the original and the follow-up side by side in each `*.replay.jsonl` row. The follow-up is in `recovery` and has its own `recovery-summary.json`. The original status and the exact negative controls are retained.

* The target profile is checked before a diagnostic projection. A nonempty `targetRejection` means the versioned compiler rejected the original call even with its name enabled. A plan with `VerifiedArity` requires the matrix to expose only the verified argument count on Oracle 23.26. In the other guarded cases the matrix rejects the name. In those cases the historical control uses an unversioned grammar profile to obtain the SQL for comparison. SQLite uses the separate SOUNDEX-enabled build profile for this projection.
* `Compiled` checks one value, sometimes inside the required SQL context. `Compare` checks a typed projection against its direct SQL equivalent. `Describe` and `LiteralDescribe` only parse and describe. The latter admits fixed projections listed in `OraclePairReplay.DescribeLiteral` for SQL grammar requiring literal operands. Context, owner, and alternate build checks link to their respective evidence.
* `Alternative` and `CompiledAlternative` check a specific example with other SQL operations. These include numeric JSON arrays, unsigned 32-bit rotations over a BIGINT, and exact ACL array element changes. These examples establish neither general equivalence nor support for a missing function. No automatic substitution is performed.
* `Restricted` requires a compiler rejection and independent server evidence. Unimplemented operations, unsupported calling conventions and missing owner contexts cannot pass as scalar values.
* The disposable Oracle 23.26.3 database supplies its newer zone file to a separate test database running Oracle 23.26.0. During the temporary DBMS_DST prepare window, `ORA_DST_AFFECTED` and `ORA_DST_ERROR` must return zero for the fixed UTC timestamp. [ORA_DST_CONVERT](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/ORA_DST_CONVERT.html) must reject the same input with ORA-30092 during preparation. The job requires a newer zone file, verifies the actual server version and closes the window in a finally block without upgrading. These scalar checks are reported separately as `AlternateRelease`. For Oracle 23.26, `ORACLE_DST_PREPARE=1` attests that a prepare window exists. Conversion requires `ORACLE_DST_UPGRADE=1` during an actual upgrade. For SQLite, `SQLITE_SOUNDEX=1` attests registration. Both require the individual native name setting as well.

For this cohort alone, `recovery-199.json` records a single status for every
provider/name pair, the follow-up method and the evidence version. It includes
[16 additional rejected statements](../../tools/native-inventory/oracle-rejections.json)
from the [Oracle job](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52075348925/job/161019729214)
as historical diagnostics only. They do not count as successful calls.
In 30 projections the live runner also compiles the marked expression against
the same fixture and executes it inside the original result check. Both values
must match the pinned scalar. A successful direct query alone cannot satisfy
one of these compiler checks.

The SYS_OP_CSCONV fixture uses a physical column and two literal character sets
as in the [Oracle migration guide](https://docs.oracle.com/cd/E15847_01/doc/doc.112/e14853.pdf#page=106).

### The 89 outstanding names at 29efd6f

The [follow-up inputs](../../tools/native-inventory/followup-89.json) cover the
86 Oracle and three PostgreSQL names left unresolved in that revision.
The comparison artifact `followup-89.json` preserves each statement, mode,
value, column type and error. Descriptions have no fetched rows. PostgreSQL 17
must return SQLSTATE 0A000 on the schema-qualified controls. An Oracle result
requires review and a pinned expectation in `oracle-execution.json` before
receiving native credit.

[Public SQL controls](../../tools/native-inventory/oracle-public.json) also
compile all 31 non-array alternative queries, execute the emitted SQL with its
parameters and compare one scalar against the original expected value. The
LISTAGG case reads members of the analytic hierarchy through a view. The
object case checks serialization of the XML element, without asserting a
binary representation. These checks include XMLQUERY with PASSING and
XMLCAST with AS NUMBER or AS VARCHAR2(n). On the tested Oracle 23.26+
profile the compiler also handles IS JSON STRICT, JSON_TEXTCONTAINS with
a literal path, one top-level GROUP BY ROLLUP key, and XMLSERIALIZE with
CONTENT, AS VARCHAR2(n) and NO INDENT. The public examples remain separate
from named native executions. The `control` mode uses
the current run's paired rejection and checks it against the original SQL
and error. Do not invoke private window or pivot operators as callbacks.
The [original Oracle attempt](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52112345041/job/161138470706)
lost the session during the window experiment and reported an internal
error for the hierarchy expression. The fixtures avoid both shapes.

The SYS_XQ_ATOMCNVCHK control checks that a quoted ASCII digit with type
code 2 and mode 1 returns a non-null value. All three operands in this
form are literals in the generated SQL. The test compares direct SQL and
the compiled expression in the same CASE for '7'. This checks nullness only.
The [all-column query](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52114025897/job/161143712943)
and [CHAR column with literal flags](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52114689608/job/161145873161)
both produced ORA-01760. The latter remains a separate follow-up query.

### Direct scalar checks for the 78 names at 93fa2be

`native-78.json` records the 75 Oracle and three PostgreSQL names remaining
at this revision. Its denominator is independent of current outcomes.
Each [new query](../../tools/native-inventory/oracle-values.json) selects the
named function directly on a fixture. For credit, the live provider and
release, statement, single fetched row and non-null scalar must all match
a checked-in expectation. Unpinned observations are available for review.
Descriptions, expected errors, wrappers that only check for NULL, DDL and
compatibility queries cannot decrease the outstanding count. A completed
inventory run can still have unresolved names. The comparison job reports
both counts in its step summary.

The Oracle XMLIndex tests read the actual locator, path ID, object and
column numbers from a single document and its index in the disposable PDB.
[Run 52223572754](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52223572754)
recorded ORA-00600 [16608] for one SYS_XMLLOCATOR_GETSVAL call using
the index object ID and document ROWID. This call is retained as
`priorIncident` outside the active query list. It supplies no value or
credit. The other 11 locator queries still run. New internal errors fail
the comparison.
The original window and pivot negative controls remain unchanged.

#### Direct queries on both Oracle patches

The two Oracle jobs each run the same [native statements](../../tools/native-inventory/oracle-native-forms.json)
on separate disposable databases. Each writes `Oracle.forms.jsonl`. These
cases cover all 75 Oracle names, including read-only scalar calls for the
seven private operators. No window or pivot callback is invoked. A
failed query remains failed even when the comparison job succeeds.
`native-78.json` groups the results in `forms`. Each name can earn at most
one `proof` on 23.26.3. Results on 23.26.4 are stored as `secondProof`
and counted separately in `formRuns`. PostgreSQL 17.12 is unchanged.

All 27 array names also run against a table with stored JSON arrays and
JSON numeric scalars. Some scalar calls additionally read stored VARRAYs. For a pair
of test cases, both different expected values must match on the same
release. These pairs cover binary payloads, extracted XML values and the
detail and subtotal rows of a materialized rollup.

The XMLIndex path table RID must match the row containing both the indexed
XMLType and its original CLOB. The query compares their character streams
and checks the table segment before using the owning table number, named
CLOB column number, ROWID and locator. Both the short and long documents
require a unique matching leaf path and the exact string `needle`.
A missing path blocks only that query. A failed
collection setup blocks only the queries that read that table. These
records have a `fixtureError` and receive no execution credit.

[Run 52328952987](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52328952987)
lost the 23.26.3 session at the two-child parent locator query. On 23.26.4
the same query returned ORA-00600 [qmixpmSetMarkOffsetInLocator:1].
The runner omits that document and rejects its query before dispatch.
The report retains both outcomes as `priorParentIncident`. The function
stays in the original cohort. Neither incident supplies a passing result.
Completed observations are logged individually in case a session failure
prevents artifact upload.

In a disposable 23.26.3 database, a CDATA leaf produced an XMLIndex
locator but the scalar fetch lost the session (ORA-03113). An eight-argument
`SYS_XQMKNODEREF` query on stored binary XML also lost its session during
fetch. Keep both experiments out of the live manifest. The existing
plain-text leaves and six-argument probe remain in the comparison. Neither
session loss supplies a value.

The [Deep Security access predicates](https://docs.oracle.com/en/database/oracle/oracle-database/26/ddscg/use-access-check-functions.html)
and ACL projections require a host that supports them. To opt in on Oracle 23.26.2 or later in
the 23.26 line, set `ORACLE_DEEP_SEC=1` and the individual `NATIVE_` setting.
This controls compilation only. It neither configures the database nor
grants any privileges. The compiler preserves direct references and the
literal `'SELECT'` in the row and column forms. Both direct and compiled
queries must fetch the expected Boolean for the predicates. The ACL
functions return RAW grant identifiers. Use the table alias as the first
argument and a column reference for the column form.

```sql
SELECT SYS_GET_ACLIDS(a) FROM replay_app.replay_acl a;
SELECT SYS_GET_ACLIDS(a,'SELECT') FROM replay_app.replay_acl a;
SELECT SYS_GET_COL_ACLIDS(a,masked) FROM replay_app.replay_acl a;
```

#### The 41 Oracle names at 171371c

`native-41.json` is a fixed subset of `native-78.json`. It uses the same
proofs and reports 23.26.4 separately. A failed setup is listed as blocked.
An error, an empty result, a type description, a null value, or a query
without an independently determined answer gives no credit.

In the two disposable Oracle Free containers, `INVENTORY_ORACLE_FIXTURES=1`
enables additional tests only for the loopback FREEPDB1 service.

* The [local Deep Sec tutorial](https://docs.oracle.com/en/database/oracle/oracle-database/26/ddscg/oracle-deep-data-security-guide.pdf)
  describes the end-user setup. A schema without login credentials owns
  two tables with two rows each. A local end user has a session role and
  separate grants for row 7 in the first table and row 8 in the second.
  The runner verifies the identity, visible rows and masked columns
  before testing the predicates and ACL calls. The administrator reads
  the two grant names from `DBA_DATA_GRANTS` and resolves their distinct
  IDs with `TO_ACLID`. The restricted reader must return both eight-byte
  IDs through the original and compiled SQL for each tested signature.
  The dictionary lookup by itself supplies no execution credit.
* Two Oracle Loader external tables point at the same disposable file.
  The direct and compiled `SYS_OP_XTROWIDTOOBJ` queries must return the
  distinct table IDs read independently from the Oracle dictionary.

[Run 52338954462](https://github.com/tse-wei-chen/hs-sql-core/actions/runs/52338954462)
recorded ORA-00600 [msqhcs:calcHrColMD] for both HIER_COLUMN measures
on 23.26.3 and 23.26.4. Keep those SQL statements in the incident record.
The standalone HIER_COLUMN query still runs and the name remains in all
denominators. New internal errors still fail comparison.

The HIER_LISTAGG analytic view cases project the exact named measure with a single
`ADD MEASURES` expression. The only filter selects the leaf level. XML
cases read two distinct stored documents and compare the returned values
against the checked-in text. The comparison never executes a translation
to determine an expected answer.

#### Compiling an Oracle multivalue index

`CompileDdl` accepts the following form for Oracle 23.26 with
`NATIVE_JSON_MKMVI=1` on the target profile.

```sql
CREATE MULTIVALUE INDEX ix_lines ON orders (
  JSON_MKMVI(JSON_TABLE(payload, '$' COLUMNS (
    NESTED PATH '$.LineItems[*]' COLUMNS (
      itemkey ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
    )
  )))
)
```

The compiler preserves JSON member case and quotes SQL identifiers.
This grammar permits a local table, one array member and one raw comparison
key. It grants no scalar capability. Schema preview keeps the expression
index unverified. The inventory executes the original and compiled DDL on
separate tables, then checks 2, 5 and 3 physical keys respectively after
creation, insertion and update for each index.

### Native SQL checks for the 88 unresolved names at cd3424b

The comparison file `native-88.json` includes only the original names. It
keeps scalar executions, index DDL, unresolved entries and the separate
patch release identifiable. The candidate queries alone do not confer credit.
The 27 unimplemented Oracle array calls use identical SQL in 23.26.3 and
23.26.4. The second release reads no compiler compatibility settings.
A change from ORA-40569 requires reviewing the new result on that release.

The [direct projections](../../tools/native-inventory/oracle-execution.json)
check the following results on Oracle Free 23.26.3. Each `verifyQuery` array
names the operations explicitly enabled for compiling the entire statement.
The live job executes the resulting command with its parameters and records
it in `Oracle.queries.jsonl`. The comparison checks the count of each native
call, server release, single row and exact scalar against the direct query.

The [Oracle access check examples](https://docs.oracle.com/en/database/oracle/oracle-database/26/ddscg/use-access-check-functions.html)
pass column references to `ORA_IS_COLUMN_AUTHORIZED` and the optional
third argument of `ORA_CHECK_DATA_PRIVILEGE`. Their row and column forms
are checked separately against the same one-row partition.

For key vectors the modeled form uses literal ID 1, one column per key clause
and an identical GROUP BY expression for each projected key. A payload
requires LOAD KEYS and slot 0 of type NUMBER. The original column-only
diagnostics remain rejected on 23.26. JSON search paths and the labels 1
and 2 are literals. Search terms and XML timestamp input remain parameters.

* `JSON_CHECK(jval,)` uses a stored JSON object with the options slot empty.
  `JSON_COMPARE(arr,arr2,(STRICT))` checks ascending, equal and descending
  pairs in one row and must return `-1/0/1`.
* `JSON_TEXTCONTAINS2` runs against the JSON search index. The two score
  predicates use distinct labels and require one hit for `abc` and zero
  hits for `missingword`. A three-argument predicate without a score
  label is also supported. Paths are literals in both forms.
* The replay gathers table and partition statistics for the one-row
  `REPLAY_PARTITION` fixture before the key vector queries. With missing
  statistics, all three joins raised ORA-62034 on a newly created table.
  `SYS_OP_KEY_VECTOR_CREATE` and `SYS_OP_KEY_VECTOR_USE` project their
  grouped keys and join on the generated IDs. For the single key 7, the
  IDs are both 0 and `SYS_OP_KEY_VECTOR_SUCCEEDED` returns `01` in hex.
  `SYS_OP_KEY_VECTOR_PAYLOAD` reads slot 0 of `LOAD KEYS (k)` as a NUMBER
  and must return 7.
* `SYS_XMLCONV` converts a leap-day timestamp with a nonzero UTC offset.
  Formatting the converted value must preserve both the time and `+08:00`.
* On a 23.26 target, the compiler rejects the original wrong arities
  for `JSON_CHECK`, `JSON_COMPARE` and `SYS_XMLCONV`. It also rejects a
  column where the search path, label or node comparison mode must be a
  literal. Unversioned replay retains the original negative controls.
* `SYS_OPTXICMP` compares the root element and its child using mode 2.
  Separate reference evaluations have produced both -1 and 1, even for
  the same path. Verify only the difference between distinct nodes with
  `ABS` in both statements. A zero result, NULL or any magnitude other
  than 1 fails. The raw signed comparisons remain in the follow-up log.
* `SYS_XQSEQTYPMATCH` is checked on an XMLType table. The CASE statement
  distinguishes absent input (-1), non-null output (1) and null output (0).
  The latter is a null check only. `native-88.json` includes `nullChecks`
  as a subset of executed projections so they can be reported separately.
* `SYS_XMLI_LOC_ISTEXT` uses the paired LOCATOR and PATHID from the same
  [XMLIndex path table](https://docs.oracle.com/en/database/oracle/oracle-database/26/adxdb/XMLIndex_Unstructured_Component.html).
  Both paths have the value `needle`. Direct and compiler-rendered calls
  must return `a=1,r=0` in path-name order. The compiler rejects a single
  argument on 23.26.
* `JSON_MKMVI` is tested explicitly inside [CREATE MULTIVALUE INDEX](https://dev.to/mongodb/why-doesnt-oracle-multi-value-index-optimize-sort-like-mongodb-does-with-its-multi-key-index-2b5c).
  Index statistics must show 2 keys at build, 5 after insertion and 3 after
  update. A direct scalar call is still rejected.
* PostgreSQL 17.12 raises feature-not-supported in the bodies of
  [both shell handlers](https://github.com/postgres/postgres/blob/REL_17_12/src/backend/utils/adt/pseudotypes.c#L303-L320)
  and [xmlvalidate](https://github.com/postgres/postgres/blob/REL_17_12/src/backend/utils/adt/xml.c#L1120-L1127).
  The native calls stay in the replay and receive no execution credit.

#### Oracle 23.26 numeric arrays

Set `ORACLE_JSON_ARRAY_COMPAT=1` and the individual `NATIVE_ARRAY_…=1` on
an Oracle 23.26 target to opt in. With `NATIVE_ARRAY_SIZE=1`, for example,
`SELECT ARRAY_SIZE(arr) FROM samples` counts elements using JSON_TABLE.
Without the compatibility setting the 23.26 native call remains rejected
with ORA-40569. The matrix identifies the translation. These definitions
describe the explicit profile only.

* Use non-null JSON arrays of numbers with optional JSON nulls. Array results
  are SQL/JSON text within the default VARCHAR2 limit. MAX, MIN and LISTAGG
  ignore nulls. LISTAGG uses the session's number formatting. JSON_TABLE
  uses NULL ON ERROR on numeric columns so JSON nulls retain their ordinal.
  Other nonnumeric elements are outside this profile and can map to SQL NULL.
* Positions start at zero. POSITION gives the first index or SQL NULL.
  CONTAINS, OVERLAP and COMPARE (JSON equality) return 1 or 0. REMOVE drops
  all matches. INSERT and REMOVE_AT require literal positions.
* SLICE and GENERATE_RANGE exclude the stop value. GENERATE_RANGE takes
  an optional positive step. Positions, bounds and steps are integer literals
  from 0 through 1000000, with a limit of 10000 generated elements.
* AGG takes a value and deterministic sort key. CONSTRUCT accepts 1 to 16
  operands. COMPACT variants omit nulls. CAT preserves order. FLATTEN handles
  one level of nesting. INTERSECT and EXCEPT retain left-hand order and
  multiplicity. DISTINCT and UNION sort unique values. TO_OBJECT expects
  pairs of unique string keys and numeric values.
* The [compiled cases](../../tools/native-inventory/oracle-array-compat.json)
  include duplicate, empty, null, literal-bind and range tests. Translation
  tests and original native rejections have independent assertions.

### SQLite optional functions

The bundled build must still reject the ten missing names. A separate [test shell](../../tools/native-inventory/build-sqlite-optional.sh) is built from the pinned SQLite 3.46.0 source revision with debug, offset, unknown-function and user-authentication options. Internal test functions are enabled only on that shell. The runner executes the [compiler projections](../../tools/native-inventory/sqlite-optional.json) on a fixed one-row database, checks the source identifier, row count and values, and records them in `Sqlite.optional.json`. The user-authentication fixture checks the result length on synthetic data. The shell is discarded at the end of the job. These ten results and the separate SOUNDEX check are grouped under `AlternateBuild`.

## Opt-in compiler coverage (2026-12-28.1)

The 834 provider/name pairs in the historical queue have an experimental opt-in native call path.
For example, a PostgreSQL target profile with session setting
`NATIVE_CURRENT_SETTING=1` enables `SELECT current_setting('server_version')`.
Enable individual names only after confirming the exact overload, privileges,
side effects and installed extensions on that server. No wildcard is supported.
These settings are compiler attestations and do not install server features.

The allowlist covers the names in 899 historical examples in assessments.jsonl and additional
argument counts. The current Oracle RATIO_TO_REPORT probe supplies the required OVER clause.
Extra overloads include PostgreSQL default arguments, Oracle
XML, JSON and statistical calls, and SQLite FTS auxiliary functions. For
example, FTS5 uses `highlight(ft, 0, '[', ']')` and
`snippet(ft, 0, '[', ']', '...', 5)` with an active full-text cursor.
The target settings are `NATIVE_HIGHLIGHT=1` and `NATIVE_SNIPPET=1`.
The default matrix reports these entries as rejected until explicitly enabled.
Run `dotnet test --project tests/SqlCore.Test/SqlCore.Test.csproj --filter-class '*CoreNativeInventoryFixtureTests'`
to check same-provider rendering, rejection without the setting, and rejection
on SQL Server. The probes do not establish operand types, aggregate or window
semantics, special keyword syntax, or successful execution. Some sampled
arities are guesses. Do not execute generated probes against a live database.
The queue and assessments below describe the pre-change CI snapshot. For current
execution results, see [live replay evidence](live-replay.md).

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

Run the [workflow](../../.github/workflows/native-inventory.yml) on a branch by pushing a change to its watched files. The workflow uses independent disposable server containers and in-memory SQLite. It publishes `native-sources`, six catalog archives, `live-OracleArrays` and `native-comparison`. Use Node 24, GitHub CLI and an empty destination. Choose a successful run for the exact fixture revision being reviewed.

### Refresh live evidence

From the repository root, download the matching artifacts and job metadata. Review the per-name changes before committing a new baseline. An error recorded in that baseline remains a failed execution and CI checks its exact message. A successful result must retain its previous level of validation.

```sh
run=$(node -p "require('./docs/native-inventory/live-replay.json').run")
gh run download "$run" -p 'live-*' -D artifacts/ci-live
gh run view "$run" --json databaseId,headSha,jobs,conclusion > artifacts/ci-live/run.json
node tools/native-inventory/snapshot-replay.mjs artifacts/ci-live
```

### Rebuild the catalog

The catalog indexes at the top of this page are historical. To generate a new catalog from the live archives above, use the following commands. The original run predates the replay files required by the current comparison job.

```sh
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
