# Cross-dialect capability inventory

Baseline: develop merge commit 79d22934d9618e4529b3a55916f7132cf9f46ff5,
matrix 2026-12-30.3. This audit preserves the capability ledger and public compiler APIs;
it adds bounded Firebird ROWS parsing and explicit live profile validation. See [machine-readable baseline](cross-dialect-baseline.json).

## Scope and evidence

The 8,056 ledger lines comprise 7,996 capability declarations and 60
script-analysis records (10 per provider, not capability declarations).
There are 2,018 unique capability IDs. Expanding the union to the six
providers' 30 ordered non-native directions produces 60,540 rows; missing
declarations are explicit rather than omitted. These are capability-ID
slots, **not** 60,540 tested SQL statements or source-syntax guarantees.

| Default status | Count | Version-profile status count |
|---|---:|---:|
| Supported | 1,385 | 1,660 |
| Translated | 214 | 226 |
| Rejected | 6,397 | 6,110 |
| Analysis (no status) | 60 | 60 |

Reproduce from repository root with Node 24:

```sh
node --test tools/cross-dialect/*.test.mjs
node tools/cross-dialect/inventory.mjs
node tools/cross-dialect/review.mjs
diff -u docs/cross-dialect-baseline.json artifacts/cross-dialect/inventory/summary.json
```

The script produces `directions.jsonl`, `rejected.jsonl`, and
`summary.json` and priority-sorted `candidates.jsonl`. CI retains these reports; the large directional inventory
is not duplicated in Git. Every record has its source/target provider,
ID, category, classification, profile status, and evidence state. The
target rejection report includes the original matrix detail, source
candidate set, and historical native scope requirement where available.

## Initial rejection triage

These are mechanical **review queues**, derived from the existing ledger
and native-scope table, not an independent official-document review or
a proof of equivalence.

| Classification | Count | Next step |
|---|---:|---|
| PotentialDirectionalGapReview | 189 | Review exact source and target signatures and semantic preconditions, write native controls, then implement proven gaps. |
| VersionProfileReview | 287 | Check actual server version and features; the ledger already admits a configured profile. |
| EnvironmentPrerequisiteReview | 376 | Attest actual feature, privilege, context or data type before testing. |
| SourcePrerequisiteReview | 39 | Establish source syntax and source runtime conditions first. |
| NativeOnlyContractReview | 5,016 | Existing details contain native-only/same-provider restrictions; do not remove those fences without evidence. |
| OutsideScopeOrUnimplemented | 439 | Historical internal/engine-unimplemented entries are not candidates to enable. |
| NoAdmittedSameIdSourceReview | 51 | No admitted same-ID source found; investigate aliases or legitimate rejection. |

### Reviewed candidate queue

The 189 target/ID records are grouped into 69 capability IDs in
[review.json](../tools/cross-dialect/review.json), with explicit target overrides,
contract risks, next required evidence and public-manual references.
The review script verifies exact ID and target coverage and retains
`reviewed.jsonl` and `review-summary.json` with the CI inventory.

| Triage disposition | Target/ID records |
|---|---:|
| Bounded implementation candidate | 82 |
| Name / overload audit | 39 |
| No general portable contract | 32 |
| Deferred side-effect DML | 18 |
| Profile or environment prerequisite | 16 |
| Existing bounded contract | 2 |
| Total | 189 |

These are engineering triage decisions, not 189 verified translations or
final impossibility findings. In particular, a bounded implementation candidate
has an identified semantic direction but still requires implementation and
individual source-native/target-execution evidence before admission.
The name/overload audit still requires exact signatures; links to vendor reference
manuals are starting points, not claims that every overload has been verified.
No default capability statuses are changed merely because this review exists.

Same-ID matching does not discover differently named equivalents such as
provider-specific function aliases. Native-only classification is a
conservative textual review heuristic, not a final rejection decision.
The original reason stays in the ledger. Priority markers are review
order, not a claim that a feature can be translated.

## Independent live comparisons

The `Cross-dialect semantic inventory` workflow uses the existing
six-provider live runner and driver references. Six independent disposable
database shards seed the same logical data. Each executes its own **raw
native source SQL** and all five foreign-source variants as compiler
output, with the compiler's original bindings; no target SQL is rewritten.

Source schema snapshots record physical catalog spellings: unquoted Oracle and
Firebird identifiers are uppercased; other fixture names retain their spelling.
The initial corpus used default profiles and uncovered 18 rejections: five
Firebird ROWS source parse gaps and 13 FILTER source/target profile prerequisites.
The revised corpus applies explicit bounded FILTER profiles only to COUNT
fixtures: Firebird 4+, SQLite 3.30+, and Oracle Database 26ai. Each independent
runtime attests its version; Oracle's 23.26.x release-update numbering is
distinct from the compiler's 26.0 product gate. Oracle raw FILTER controls
are mandatory, so a product label alone cannot confer semantic credit.

Firebird bounded literal `ROWS m` and `ROWS m TO n` are normalized to the
existing limit/offset AST. The range is inclusive and one-based; `ROWS 0`
and an adjacent empty range (`ROWS 2 TO 1`) return zero rows. Negative,
dynamic, out-of-range and invalid mixed pagination forms remain fail-closed.
See the [Firebird 5 reference](https://www.firebirdsql.org/file/documentation/chunk/en/refdocs/fblangref50/fblangref50-dml.html),
[SQLite 3.30 release notes](https://sqlite.org/releaselog/3_30_0.html),
and [Oracle aggregate functions](https://docs.oracle.com/en/database/oracle/oracle-database/26/sqlrf/Aggregate-Functions.html).

The comparison job joins the six artifacts by fixture and source/target.
It verifies the exact input text, recorded server version, complete
36-slot observations per fixture, and original translated output. The
21 read-only fixtures produce 126 raw native controls and 630
cross-direction comparisons (21 per direction). Native source failures,
parse/compile rejections, target errors, and mismatches are distinct.
Only independently executed matching typed rowsets receive Equivalent.
Unordered results are compared as multisets; duplicate rows, NULL versus
empty string, text versus numeric, and ordered row sequences remain
distinct. The exact numeric data uses exactly representable fractions,
not a tolerance or a broad Decimal/float equivalence claim.

All 21 fixtures are required in all directions; parse/compile rejections,
runtime errors and mismatches fail the comparison job. Reports are
retained even on failure.
A green static inventory is not live SQL evidence.

The fixture table is created only on disposable test databases.
No operational DML, DDL, engine-internal calls, or UDF evaluation are
included in semantic parity in this phase; fixture setup is not
counted. DML state transitions, transaction isolation, exact precision
beyond this fixture, date/time zones, collation, version-specific
profiles, and provider-only types need separate contracts and controls.
The static baseline's Oracle profile (26.0) is not the Oracle image's
server version; the live report records the actual provider version.

## Next implementation sequence

1. Implement bounded candidates from the reviewed queue, prioritizing
   read-only query, expression, aggregate, type and window features.
   Audit exact overload/schema evidence; classify differently named
   equivalents separately.
2. Expand the native control corpus from reviewed native-inventory
   examples, including cross-source expressions, NULL/empty strings,
   ordering/duplicates, numeric boundaries and timestamp/time zone
   behavior. Do not run arbitrary metadata-generated calls.
3. Add explicit profile and environmental tests, then implement only
   verified equivalent lowerings while preserving fail-closed diagnostics.
4. Extend isolated DML parity to resulting rowsets, affected row counts,
   constraints and transactional behavior. Preserve the public API and
   the independent same-provider native proof suite.
