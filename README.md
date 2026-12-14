# HS SQL Core

HS SQL Core is a driver-free SQL compiler and static analysis library for .NET.
The compiler supports bounded, provider-specific SQL capabilities across PostgreSQL,
MySQL, SQL Server, SQLite, Oracle and Firebird. It does not execute SQL.

The project and package ID are `HsSqlCore.Compiler`. The existing assembly and
namespaces remain `HsSqlAgent.SqlCore` to preserve compatibility. See the
[compiler documentation](src/HsSqlCore.Compiler/README.md).
The assembly version is held at the source baseline's `3.2.0.0` independently
of the new package version. Consumers must replace the old package reference;
the old and new packages contain the same assembly identity and should not be
referenced together.

## Test coverage

HS SQL Core was extracted from `hs-sql-agent` at commit
`fd4255ee0c20751c21b6ec332c62c3e88d800d19`. The repository preserves the
source Git history, including the earlier Agent project history.
The old `SqlAgent.Test` files under `tests/_migration` and mixed-purpose governance
files are migration inputs, not a standalone complete test suite. The
[test migration map](tests/TEST-MIGRATION-MAP.csv) records each source file's
current location and identifies the cases that still require Agent integration.

- `tests/SqlCore.Test` runs the migrated offline compiler contracts and grammar matrices.
- `tests/SqlCore.Integration.Test` runs independent in-memory SQLite parity cases.
- `tests/SqlCore.Live.Test` contains physical database parity cases; its CI jobs
  require PostgreSQL, MySQL, SQL Server, Firebird or Oracle services, and enforce
  exact execution counts and zero skips.
- The extraction parity workflow checks inherited syntax floors, negative diagnostics,
  and CLR signatures against the original source commit; pull requests are also
  checked against their base when it has the standalone layout.

## Publishing

After CI passes and the change lands on `main`, publish a stable GitHub Release
tagged `v<VersionPrefix>` using the version in `Directory.Build.props`.
For a preview, run Publish NuGet manually from `main` with a suffix such as
`alpha.1`. Both paths use NuGet trusted publishing with the `NUGET_USER`
repository secret and a policy for `nuget-publish.yml`.

## Local build

```sh
dotnet build hs-sql-core.slnx
dotnet test --project tests/SqlCore.Test/SqlCore.Test.csproj
dotnet test --project tests/SqlCore.Integration.Test/SqlCore.Integration.Test.csproj
dotnet pack src/HsSqlCore.Compiler/HsSqlCore.Compiler.fsproj -c Release --version-suffix alpha.1
```
