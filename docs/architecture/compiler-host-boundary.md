# ADR: Compiler/host boundary and upstream release

Status: accepted for the next compatible Core release.

## Decision

Keep one HsSqlCore.Compiler NuGet (net8.0/net10.0, FSharp.Core-only dependency).
Its authority is SQL grammar, typed semantics, capability interpretation,
compile policies, immutable schema/evidence and validated command output.
The Agent owns driver I/O, connection management, authorization, approval,
execution, runtime freshness and audit. Profiles and snapshots are declared
inputs, not live facts or authorization.

The existing published SQLite and SQL Server live assurance factories remain in
the compiler assembly for ABI compatibility. Native observations are internal
Runtime modules; semantic checks and private proof minting remain in Core.
No public arbitrary-metadata-to-proof constructor is introduced. SQLite proof
requires main-schema operands with no TEMP shadow; hosts must revalidate on
the execution connection and maintain execution-time isolation. This does not
prove database instance identity or eliminate the need for transaction fencing.
SQL Server proof binds physical identity and requires same-transaction recheck.
Validation contexts capture the allowed-table set and reject mismatched attached
proof/snapshot combinations. Null/empty table policies retain their existing
unrestricted behavior: the host must supply authorization when required.

## Why not split a package in this release?

The legacy host DTOs are retained in Compatibility/LegacyHostContracts.fs to
keep the published CLR names and assembly identity. Primary compiler APIs do
not consume these DTOs. A new shared package solely for them adds a release
dependency without a compiler use case. A runtime assembly referencing the
compiler for CompiledSqlCommand cannot also be referenced by the compiler to
forward those existing types without introducing a dependency cycle. Moving the
live factories out today would either break public ABI or require a new trusted
proof construction boundary; caller-provided metadata alone is not that boundary.

Do not introduce a new abstractions or runtime package until a concrete independent
consumer and compatible migration justify it. A future breaking version may move
host DTOs to their actual owner and redesign live attestation together with
downstream migration. Until then, the package is driver-free, not entirely free
of legacy ADO.NET entry points. The public I/O signature allowlist and NuGet
dependency/API checks enforce this bounded compatibility debt.

## Structural mutation inspection

`SqlCoreInspection.GetMutationFacts` exposes the closed DML statement kind,
INSERT input form (VALUES, query or DEFAULT VALUES) and presence of a conflict
clause as immutable CLR facts. The text entry point works on the internal F#
AST; the existing ParsedStatement entry point is a one-way import seam.
These are routing facts only. They do not establish source-row cardinality,
physical uniqueness, native support, authorization or permission to execute.
The Agent must still apply its bounded admission rules, physical schema
attestation, approval policy and transaction fences. This API is an additive
step toward removing host-side AST pattern matching, not an approval API.

## Release and verification

Feature pushes do not start a duplicate full matrix. Open/update the PR after
a coherent batch; PR CI covers the integrated candidate. Develop/main pushes
still run the existing full post-merge checks. Only obsolete PR runs may be
cancelled. No test job, database matrix, API compatibility or performance gate
is removed. The exact packed consumer smoke gate runs before NuGet publication.

After all integrated Core checks are green, publish a versioned Core package
and use that exact released package as the Agent upgrade baseline. Agent
migration removes duplicated semantics where Core now owns them, while preserving
native transaction, authorization and approval responsibilities. Do not publish
Agent from an unreleased Core project reference.
