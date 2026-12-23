#!/usr/bin/env bash
# Exercise the actual nupkg, not a project reference or a same-version feed copy.
set -euo pipefail
shopt -s nullglob

package_directory="${1:?Usage: smoke-compiler-package.sh <package-directory>}"
: "${NUGET_PACKAGES:?An isolated NuGet cache is required}"
packages=("$package_directory"/HsSqlCore.Compiler.[0-9]*.nupkg)
[[ "${#packages[@]}" -eq 1 ]] || {
    echo "Expected exactly one HsSqlCore.Compiler nupkg" >&2
    exit 1
}
package="${packages[0]}"
version="${package##*/}"
version="${version#HsSqlCore.Compiler.}"
version="${version%.nupkg}"
cache_version="${version,,}"
sample=samples/PackageSmoke/PackageSmoke.csproj

dotnet restore "$sample" -p:SqlCorePackageVersion="$version" \
    --source "$package_directory" --source https://api.nuget.org/v3/index.json --no-cache
# NuGet's global package directory uses lowercase IDs and versions.
restored="$NUGET_PACKAGES/hssqlcore.compiler/$cache_version/hssqlcore.compiler.$cache_version.nupkg"
cmp "$package" "$restored"
id=HsSqlCore.Compiler.Abstractions
lower="${id,,}"
cmp "$package_directory/$id.$version.nupkg" "$NUGET_PACKAGES/$lower/$cache_version/$lower.$cache_version.nupkg"

for framework in net8.0 net10.0; do
    dotnet run --project "$sample" --framework "$framework" \
        -p:SqlCorePackageVersion="$version" --no-restore
done

sample=samples/ExtensionSmoke/ExtensionSmoke.csproj
dotnet restore "$sample" -p:SqlCorePackageVersion="$version" \
    --source "$package_directory" --source https://api.nuget.org/v3/index.json --no-cache
for extension in Pgvector PgTrgm Fuzzystrmatch Unaccent Cube Earthdistance Ltree Hstore; do
    id=HsSqlCore.Compiler.Postgres.$extension
    lower="${id,,}"
    cmp "$package_directory/$id.$version.nupkg" "$NUGET_PACKAGES/$lower/$cache_version/$lower.$cache_version.nupkg"
done
for framework in net8.0 net10.0; do
    dotnet run --project "$sample" --framework "$framework" \
        -p:SqlCorePackageVersion="$version" --no-restore
done
