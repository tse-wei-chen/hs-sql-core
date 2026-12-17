# HsSqlCore.Compiler 0.3.0 — release and migration evidence

This document describes the 0.3.0 candidate relative to the released 0.2.0
package (tag `v0.2.0`, commit `3e117af4e9ababc02a10f3883175182ec7be2c71`).
The package version in source is not evidence of publication. Verify the actual
GitHub release and NuGet feed before upgrading a downstream application.

## SQL capabilities

- SQL Server target: proven ISO week, ISO/Sunday-zero weekday, one-/zero-based
  day-of-year mappings and ISO week-year for supported SQL Server 2022+ profiles.
- Oracle target: bounded date-valued ISO week/year, weekdays, Gregorian
  day-of-year and quarter mappings. Source grammar remains independently gated.
- Firebird target: ISO week-year translation within the documented date subset.
- MySQL: native INTERSECT ALL / EXCEPT ALL with explicit 8.0.31+ profile,
  and JSON unquoted arrow extraction for the documented constant-path subset
  with explicit 5.7.13+ source and target profiles.
- SQLite: conditional standalone index removal and native UPDATE/DELETE target
  aliases with explicit 3.35+ profiles, including bounded read-only mutation CTEs.
- PostgreSQL: preserve statement boundaries after quoted routine and DO bodies;
  no authorization to execute arbitrary procedural SQL.

For the precise grammar, version, operand and cross-dialect fences see the
[compiler reference](README.md). The Oracle GROUPS/EXCLUDE work in open PR #61
is not included in this candidate unless independently merged and verified.

## Contract and security changes

- Capability session modes/settings and validation allowed-table sets are captured
  at construction. Rebuild the profile or context when a host policy changes;
  never rely on mutating a previously supplied collection.
- Conflicting case-insensitive session setting names with different values now
  raise ArgumentException at profile construction. Missing facts remain missing.
- SQLite and SQL Server live key proofs cannot be attached to a mismatched schema
  snapshot. The inconsistent context is rejected earlier with ArgumentException.
- SQLite key attestation explicitly reads main and refuses TEMP-shadowed or
  attached-only operands; it checks the schema cookie around metadata reads.
  This is not an instance identity guarantee. Revalidate on the execution
  connection and preserve host transaction/approval fences.
- Oracle NLS_SORT is now included in compile evidence. Evidence fingerprints for
  profiles declaring this fact intentionally change. Do not reuse cached or
  pending approval artifacts across a compiler upgrade without revalidation.
- Legacy host DTOs and database-I/O entry points retain CLR identities for
  compatibility. No new shared-contract package is required. See the
  [compiler/host ADR](../../docs/architecture/compiler-host-boundary.md).

## What the compiler does not authorize

| API | Output | Not an execution grant |
| --- | --- | --- |
| ParseScript | Syntax, source spans, statement families | Semantic or live proof |
| AnalyzeScript | Static effects, dependencies, transaction composition | Native COMMIT/ROLLBACK, physical row sets or approvals |
| CompileQuery / TryCompileQuery | Parameterized query | Physical privileges or authenticated tool access |
| CompileDml / TryCompileDml | Supported mutation commands | Approval challenge or COMMIT |
| CompileDdl / CompileDdlBatch / PreviewDdl | Bounded schema plans or static diffs | Live schema freshness or DDL approval |

The compiler remains authoritative for SQL semantics. Agent owns connection
management, live transaction fencing, authorization, approval, execution and
audit. Analyze-only TCL, DCL, Session, Utility and Procedural statements do not
become executable simply because the Core package is updated.

## Release gate

1. Complete integrated PR CI and post-merge develop verification, including six
   database parity, published API baselines, performance and constrained stack.
2. Promote the reviewed develop commit to main. Verify the promoted main head.
3. Create a stable release tag matching VersionPrefix only after the gates pass.
   The publish job checks main ancestry, package structure and the actual
   restored standalone package consumer on net8.0 and net10.0 before login/push.
4. Confirm the exact version is available on NuGet and restore it independently.
   Only then update the Agent central package reference.

This release keeps the existing assembly identity and .NET 8/.NET 10 targets.
The published 0.1.0 and 0.2.0 API checks remain required; the candidate is not
itself a published compatibility baseline.

## Agent migration and rollback

Use a single downstream upgrade PR. Review the earlier contract exceptions,
immutable policy inputs, changed evidence fingerprints and live assurance
restrictions. Retain the native database drivers and provider metadata checks.
Run six-database integration, DQL/DML/DDL and approval/transaction regressions,
host package/HTTP/MCP contract tests, and verify four default read/query tools
with DML/DDL opt-in as appropriate. Keep the deployed version pinned until
these checks pass. Never retry an unknown transaction outcome or carry old
approval artifacts across the upgrade without reconciliation.

Do not weaken a compiler safety check to accommodate stale host assumptions.
A failed release gate stops promotion; it does not imply the published 0.2.0
package has changed.
