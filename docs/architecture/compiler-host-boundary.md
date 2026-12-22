# ADR: Compiler/host boundary and upstream release

Status: accepted for the breaking Core 0.4.0 release.

## Decision

HsSqlCore.Compiler targets net8.0 and net10.0 and references FSharp.Core
and HsSqlCore.Compiler.Abstractions. The latter publishes only dependency-free
C# extension descriptors and registration interfaces. Optional packages such as
HsSqlCore.Compiler.Postgres.Pgvector reference Abstractions independently.
The application selects trusted packages and provides observed installation
metadata. The compiler retains its own AST and compilation pipeline.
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

## Removed host contracts

Core 0.4.0 removes the nine [host contracts](../../src/HsSqlCore.Compiler/README.md#contract-ownership-and-migration).
No forwarding assembly or replacement runtime package is provided.
Hosts own connection settings, connection tests, provider metadata mapping,
execution policy, result collection and command execution. The two live
assurance factories above are the only public database I/O entry points.

## Structural mutation inspection

`SqlCoreInspection.GetMutationFacts` exposes the closed DML statement kind,
INSERT input form (VALUES, query or DEFAULT VALUES) and presence of a conflict
clause as immutable CLR facts. Both text and document entry points use the same native F# syntax.
`SqlDocument.ParseQuery` and `SqlDocument.ParseDml` preserve source dialect and
profile. Compilation accepts validated documents or SQL. A caller cannot
replace the statement, supply a mutable tree, or relabel the source dialect.
Derived documents use exact metadata identifiers and carry no stale SQL.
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
