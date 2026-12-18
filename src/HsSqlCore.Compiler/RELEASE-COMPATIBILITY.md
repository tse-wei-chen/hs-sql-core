# HsSqlCore.Compiler 0.4.0 — candidate release and migration evidence

This is the proposed next minor version, relative to the 0.3.0 release
(tag `v0.3.0`, commit `a9b0b1cebdbf2aff2dfd676e42588d02c35773e9`).
See the [0.3.0 migration guide](https://github.com/tse-wei-chen/hs-sql-core/blob/v0.3.0/src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)
for earlier contract changes. A VersionPrefix in source is not proof of publication.
The candidate must be reconciled with the final reviewed develop head before promotion.

## SQL capabilities since 0.3.0

- Oracle: native window GROUPS and EXCLUDE for explicit source and target
  21.0+ profiles; GROUPS requires ORDER BY peer keys. No cross-provider
  peer-frame equivalence is asserted.
- Firebird: native LATERAL for explicit source and target 4.0+ profiles;
  native NATURAL JOIN for explicit 5.0+ profiles with both database and
  client SQL dialect 3. Cross-provider lowering remains fail-closed.
- Static column-rename analysis for SQLite 3.25+, Firebird 5.0+,
  MySQL 8.0.11+ and SQL Server 2022+, within their documented identifier,
  version, catalog and dependency proofs. This does not extend the
  executable DDL whitelist.
- SQLite: explicit BEGIN modes, END [TRANSACTION] and ROLLBACK TRANSACTION
  TO [SAVEPOINT] aliases. Non-native WORK and START TRANSACTION variants
  no longer establish known SQLite transaction state. No live lock,
  commit, rollback or transaction execution authority is inferred.

See the [compiler reference](README.md) for exact version and proof fences.
SQLite static name identity now folds ASCII case only, preserving non-ASCII
spelling across Catalog, binder, name/type validation and DML/DDL analysis
(PR #81). Conditional DROP INDEX no longer conflates distinct Unicode names.
Existing snapshots that lost original Unicode spelling must be rebuilt from
trusted source DDL. This is not a claim of expanded live metadata assurance.
PR #81 passed all ten CI workflows, with 27,610 Core unit tests and 292 SQLite
integration tests across net8.0/net10.0, zero failures or skips. The integrated
candidate must independently pass its own gates before promotion.

## Additive inspection contract

`SqlCoreInspection.GetMutationFacts` classifies the internal DML DU by
`SqlStatementKind`, `SqlInsertSourceKind` and `HasConflict`.
The text overload accepts an explicit source profile (or null).
The compatibility ParsedStatement overload consumes its current Statement;
raw SQL revalidation is not a replacement for that authoritative AST.
DEFAULT VALUES inspection is available on the native text path without
extending the legacy AST. Non-DML is rejected.

These facts do not imply provider support, semantic validation, a row bound,
physical schema evidence or permission to execute. Do not move the Agent's
native admission/approval decisions into the compiler. In the Agent migration,
avoid invoking the text and compatibility overloads on the same statement
just to compute the same facts. Prefer one authoritative inspection per
routing boundary; measure any additional parse or legacy conversion before
replacing existing hot-path guards.

## Compatibility and release gates

- Preserve the published CLR assembly identity, net8.0/net10.0 targets and
  FSharp.Core-only dependency. Retain earlier 0.1.0 and 0.2.0 ABI checks;
  add immutable 0.3.0 tag-commit ABI/parameter-name checks.
- Verify the exact packed consumer (including mutation inspection) on both
  frameworks, and the existing trimmed and Native AOT paths.
- Complete integrated PR CI and post-merge develop verification, including
  database parity, stack safety, resource and performance evidence.
- Reconcile release notes and resolve known correctness blockers before
  promoting the reviewed develop commit to main. Verify the promoted head.
- Create a stable release tag matching VersionPrefix only after all gates
  pass. The release workflow checks main ancestry, exact package structure,
  and restores the actual packed consumer before NuGet publication.
- Verify the exact version on NuGet and restore independently before changing
  the Agent package reference. Never overwrite the published 0.3.0 package.

## Agent migration and rollback

Use a single downstream upgrade PR based on the released Core version.
Preserve the Agent's native provider checks, physical schema attestation,
source/target table authorization, approval challenge and transaction fences.
Run all six database integrations, DQL/DML/DDL, package and HTTP/MCP contract
tests, with four default read/query tools and mutation tools opt-in.
Revalidate pending approvals and evidence across a compiler upgrade;
never automatically retry an unknown transaction outcome.

This candidate does not add a runtime or abstractions package, change the
legacy host DTO assembly identity or authorize caller-authored transaction
scripts. A failed release gate stops promotion.
