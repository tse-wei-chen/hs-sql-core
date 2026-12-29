# HsSqlCore.Compiler release compatibility

## Native SQL scope in matrix 2026-12-29.1

Review the [per-provider inventory](../../docs/native-inventory/README.md#compiler-scope-for-the-834-historical-names)
before upgrading. The experimental `NATIVE_*` settings no longer authorize
private callbacks or unavailable native calls. This changes compilation
for consumers that explicitly enabled those names. Remove those opt-ins
and select a documented operation where the application needs one.
Oracle multivalue indexes now use a numeric `JSON_TABLE` column and
`ORACLE_MULTIVALUE_INDEX=1`. The former `JSON_MKMVI` wrapper and
`NATIVE_JSON_MKMVI` setting cannot authorize an index. The opt-in
SQL/JSON array compatibility path now reports `Translated`.

## Migrating to 0.5.0

The compiler assembly changes from `HsSqlAgent.SqlCore.dll` to `HsSqlCore.Compiler.dll`.
The NuGet ID and public namespace remain `HsSqlCore.Compiler`. Rebuild consumers and plugins.
Update direct references, assembly-qualified type names and plugin load paths.
CI builds the 0.4.0 API baseline under the new assembly name to compare public signatures.
Existing binaries referencing the old identity require recompilation.

## Migrating from 0.3.0 and earlier

In addition to the namespace change, the release removes 143 public types
and 13 members. The [compiler migration guide](README.md#compiler-api-migration)
covers the instance compilers, builder DTOs, CLR syntax, temporal values, mapper and result constructors.

Core 0.4.0 removes the nine [legacy host contracts](README.md#contract-ownership-and-migration).
Move those responsibilities into the host before upgrading. A namespace
change alone cannot restore these types. Consumers depending on the old
host API must remain on 0.3.0 until migrated.

The remaining public types move from `HsSqlAgent.SqlCore` to
`HsSqlCore.Compiler`. Recompile all consumers. The NuGet ID remains
`HsSqlCore.Compiler`. Version 0.4.0 still used `HsSqlAgent.SqlCore.dll`.

1. Upgrade all projects together. Replace the prefix in C# `using`, F# `open`
   and fully qualified type references.
2. Check reflection lookups, configuration and persisted CLR type names.
   Migrate stored names before reading them with 0.4.0.
3. Rebuild the application, libraries and plugins together. If any dependency
   still requires the previous types, stay on 0.3.0 until it is rebuilt.
4. For rollback, restore the previous application binaries, package versions
   and compatible configuration and data as a unit.

See the [0.3.0 migration guide](https://github.com/tse-wei-chen/hs-sql-core/blob/v0.3.0/src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md)
for earlier contract changes. A VersionPrefix in source is not proof of publication.
The candidate must be reconciled with the final reviewed develop head before promotion.

## SQL capabilities since 0.3.0

The [static evidence guide](README.md#inspecting-static-evidence) covers
ranking window type checks, composite match inspection, catalog dependencies
and provider-specific transaction controls.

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

## Document inspection

`SqlCoreInspection.GetMutationFacts` accepts SQL with a source profile or
a parsed `SqlDocument`. Both paths classify the statement kind, conflict
presence and insert source, including DEFAULT VALUES. The host uses the
original parsed document for source checks and owns physical schema proof,
authorization, approval and transaction fencing.

## Compatibility and release gates

- Verify the new `HsSqlCore.Compiler` assembly identity, net8.0/net10.0 targets and
  dependencies on FSharp.Core and HsSqlCore.Compiler.Abstractions. Check both frameworks and public parameter
  names against the 0.4.0 document API (`a7eab23f`). After publication,
  pin the immutable 0.4.0 release commit.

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

The host owns execution. Caller-authored transaction scripts remain outside
the execution contract. A failed release gate stops promotion.

## Optional extension packages

`HsSqlCore.Compiler.Abstractions` contains the extension contracts, and `HsSqlCore.Compiler.Postgres.Pgvector` supplies pgvector bindings. These are candidate packages and cannot be restored from NuGet until published. Applications can compose `.UsePgvector(schema, version)` with third-party `ISqlExtension` implementations via `WithExtension`. The latter merges bindings; direct `WithExtensionFunctions` replaces the complete set. See [extension functions](../../docs/extension-functions.md) for supported scope and limitations.
