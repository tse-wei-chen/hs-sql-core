param(
    [Parameter(Mandatory = $true)][string]$BaselineAssembly,
    [Parameter(Mandatory = $true)][string]$CandidateAssembly,
    [string]$OutputDirectory = 'artifacts/syntax-parity'
)

$ErrorActionPreference = 'Stop'
$runner = 'tools/HsSqlAgent.TestGovernance/bin/Release/net10.0/HsSqlAgent.TestGovernance.dll'
$corpus = 'tests/SqlCore.Test/SyntaxCorpus'
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

$cases = @(
    @('sql-main-compatibility-floor.json', 'sql-intentional-breaking-allowlist.json'),
    @('sql-generated-compatibility-floor.json', 'sql-generated-intentional-breaking-allowlist.json'),
    @('sql-generated-recursive-compatibility-floor.json', 'sql-generated-recursive-intentional-breaking-allowlist.json'),
    @('sql-generated-postgres-native-compatibility-floor.json', 'sql-generated-postgres-native-intentional-breaking-allowlist.json'),
    @('sql-generated-postgres-quoted-function-compatibility-floor.json', 'sql-generated-intentional-breaking-allowlist.json'),
    @('sql-generated-postgres-distinct-from-compatibility-floor.json', 'sql-generated-intentional-breaking-allowlist.json'),
    @('sql-generated-cast-type-compatibility-floor.json', 'sql-generated-intentional-breaking-allowlist.json'),
    @('sql-generated-oracle-native-compatibility-floor.json', 'sql-generated-oracle-native-intentional-breaking-allowlist.json'),
    @('sql-generated-profile-sensitive-compatibility-floor.json', 'sql-generated-profile-sensitive-intentional-breaking-allowlist.json'),
    @('sql-generated-dml-compatibility-floor.json', 'sql-generated-dml-intentional-breaking-allowlist.json'),
    @('sql-generated-dml-predicate-compatibility-floor.json', 'sql-generated-dml-predicate-intentional-breaking-allowlist.json')
)

foreach ($case in $cases) {
    $name = [IO.Path]::GetFileNameWithoutExtension($case[0])
    $source = Join-Path $corpus $case[0]
    $allowlist = Join-Path $corpus $case[1]
    $baseline = Join-Path $OutputDirectory "$name-baseline.json"
    $candidate = Join-Path $OutputDirectory "$name-candidate.json"
    & dotnet $runner syntax-parity run $BaselineAssembly $source $baseline
    if ($LASTEXITCODE -ne 0) { throw "Baseline capture failed: $name" }
    & dotnet $runner syntax-parity run $CandidateAssembly $source $candidate
    if ($LASTEXITCODE -ne 0) { throw "Candidate capture failed: $name" }
    & dotnet $runner syntax-parity compare $baseline $candidate $allowlist
    if ($LASTEXITCODE -ne 0) { throw "Syntax compatibility failed: $name" }
}

& dotnet $runner syntax-parity verify-negative $CandidateAssembly (Join-Path $corpus 'sql-negative-syntax-contract.json')
if ($LASTEXITCODE -ne 0) { throw 'Negative syntax contract failed.' }
