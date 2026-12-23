# Working on HS SQL Core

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

## README maintenance

- Keep the root README focused on first use, package selection and links to evidence. Update it when the entry point, supported platforms or package list changes.
- Each `src/<package>/README.md` is the NuGet usage page for that package. Include installation, a minimal C# example and what the caller should expect. For PostgreSQL extensions, keep the required version, alias names and argument counts in sync with the registration code.
- Put detailed dialect behavior in [the compiler reference](docs/compiler-api.md), upgrade instructions in [release compatibility](src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md) and cross-package setup in [the extension guide](docs/extension-functions.md).
- Keep capability counts, examples and review totals in [the generated matrix](docs/compiler-matrix.md) and [the inventory](docs/native-inventory/README.md). A new function or CI run alone needs no root README entry.

## Publishing

Prepare the version and release notes on a feature branch into `develop`.
After integrated CI passes, promote the reviewed candidate to `main` and
verify the promoted head. Publish a stable GitHub Release tagged
`v<VersionPrefix>` using the version in `Directory.Build.props`.
The publish workflow rejects a stable tag not reachable from main and verifies
the exact packed consumer on both target frameworks before publishing.
Confirm NuGet availability before changing downstream Agent package references.
See [release compatibility](src/HsSqlCore.Compiler/RELEASE-COMPATIBILITY.md).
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
