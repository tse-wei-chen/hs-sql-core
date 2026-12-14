# HS SQL Core

HS SQL Core is a driver-free SQL compiler and static analysis library for .NET.
The compiler supports bounded, provider-specific SQL capabilities across PostgreSQL,
MySQL, SQL Server, SQLite, Oracle and Firebird. It does not execute SQL.

The project and package ID are `HsSqlCore.Compiler`. The existing assembly and
namespaces remain `HsSqlAgent.SqlCore` to preserve compatibility. See the
[compiler documentation](src/HsSqlAgent.SqlCore/README.md).
The assembly version is held at the source baseline's `3.2.0.0` independently
of the new package version. Consumers must replace the old package reference;
the old and new packages contain the same assembly identity and should not be
referenced together.

## Extraction status

This is a local, incomplete extraction from `hs-sql-agent` at commit
`fd4255ee0c20751c21b6ec332c62c3e88d800d19`. The repository preserves the
source Git history, including the earlier Agent project history.
The old `SqlAgent.Test` files under `tests/_migration` and mixed-purpose governance
files are migration inputs, not a standalone complete test suite. The
[test migration map](tests/TEST-MIGRATION-MAP.csv) records each source file's
current location and flags Agent-coupled and mixed database cases for review.

- `tests/SqlCore.Test` runs the migrated offline compiler contracts and grammar matrices.
- `tests/SqlCore.Integration.Test` runs independent in-memory SQLite parity cases.
- `tests/SqlCore.Live.Test` contains physical database parity cases; its CI jobs
  require PostgreSQL, MySQL, SQL Server, Firebird or Oracle services, and enforce
  exact execution counts and zero skips. These service jobs still need a real CI run.
- The extraction parity workflow checks inherited syntax floors, negative diagnostics,
  and CLR signatures against the original source commit; pull requests are also
  checked against their base when it has the standalone layout. Comparison against
  the published legacy NuGet package and the remaining mixed cases are not complete.

The new package has not been published.

```sh
dotnet build hs-sql-core.slnx
dotnet test --project tests/SqlCore.Test/SqlCore.Test.csproj
dotnet test --project tests/SqlCore.Integration.Test/SqlCore.Integration.Test.csproj
dotnet pack src/HsSqlAgent.SqlCore/HsSqlCore.Compiler.fsproj -c Release --version-suffix alpha.1
```
