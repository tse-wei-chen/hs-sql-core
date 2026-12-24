using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.SqlParsing;

if (args.Length == 2 && args[0] == "--hotpaths")
{
    var hotConfig = ManualConfig.Create(DefaultConfig.Instance)
        .AddJob(Job.ShortRun
            .DontEnforcePowerPlan()
            .WithEnvironmentVariable("DOTNET_TieredCompilation", "1")
            .WithEnvironmentVariable("DOTNET_TieredPGO", "1")
            .WithGcServer(true))
        .AddExporter(JsonExporter.Full)
        .WithArtifactsPath(Path.GetFullPath(args[1]));
    var hotSummary = BenchmarkRunner.Run<CompilerHotPathBenchmarks>(hotConfig);
    if (hotSummary.HasCriticalValidationErrors || hotSummary.Reports.Length != 4 ||
        hotSummary.Reports.Any(report => !report.Success || report.ResultStatistics is null))
        throw new InvalidOperationException("Expected four parser and compiler measurements.");
    return;
}

if (args.Length == 2 && args[0] == "--pool-production-probe")
{
    FingerprintProductionProbe.Run(args[1]);
    return;
}

if (args.Length == 2 && args[0] == "--pool-evidence")
{
    var poolConfig = ManualConfig.Create(DefaultConfig.Instance)
        .AddJob(Job.ShortRun)
        .AddExporter(JsonExporter.Full)
        .WithArtifactsPath(Path.GetFullPath(args[1]));
    var poolSummary = BenchmarkRunner.Run<FingerprintBufferBenchmarks>(poolConfig);
    if (poolSummary.HasCriticalValidationErrors || poolSummary.Reports.Length != 16 ||
        poolSummary.Reports.Any(report => !report.Success || report.ResultStatistics is null))
        throw new InvalidOperationException("Expected all 16 fingerprint buffer measurements.");
    return;
}

if (args.Length != 2 || args[0] is not ("--smoke" or "--baseline"))
    throw new ArgumentException("Usage: --smoke|--baseline|--hotpaths|--pool-evidence|--pool-production-probe <path>");

var config = ManualConfig.Create(DefaultConfig.Instance)
    .AddJob(args[0] == "--smoke" ? Job.Dry : Job.ShortRun)
    .AddExporter(JsonExporter.Full)
    .WithArtifactsPath(Path.GetFullPath(args[1]));

var summary = BenchmarkRunner.Run<CompilerBenchmarks>(config);
if (summary.HasCriticalValidationErrors || summary.Reports.Length != 48 ||
    summary.Reports.Any(report => !report.Success || report.ResultStatistics is null))
    throw new InvalidOperationException("Expected 48 successfully measured provider/workload cases.");

[MemoryDiagnoser]
public class CompilerBenchmarks
{
    [ParamsAllValues]
    public SqlAgentToolType Provider { get; set; }

    [ParamsSource(nameof(Workloads))]
    public string Workload { get; set; } = null!;

    public IEnumerable<string> Workloads => BenchmarkCorpus.Create().Select(item => item.Name);

    private BenchmarkCase benchmark = null!;
    private SqlPlanValidationContext context = null!;
    private CompiledSqlCommand expected = null!;

    [GlobalSetup]
    public void Setup()
    {
        benchmark = BenchmarkCorpus.Create().Single(item => item.Name == Workload);
        context = new SqlPlanValidationContext("sqlcore-benchmark-v1");
        expected = Compile();
        BenchmarkCase.AssertEquivalent(expected, Compile(), Provider, Workload);
    }

    [Benchmark]
    public CompiledSqlCommand Compile() => benchmark.Compile(Provider, context);

    [GlobalCleanup]
    public void Verify() =>
        BenchmarkCase.AssertEquivalent(expected, Compile(), Provider, Workload);
}

[MemoryDiagnoser]
[DisassemblyDiagnoser(maxDepth: 1, filters: new[]
{
    "*RewriteLexer*tryKeyword*", "*RewriteLexer*wordKind*", "*CompileEvidenceBuilder*appendCapabilities*"
})]
public class CompilerHotPathBenchmarks
{
    private const SqlAgentToolType Provider = SqlAgentToolType.Postgres;
    private readonly SqlPlanValidationContext context = new("sqlcore-benchmark-v1");
    private BenchmarkCase benchmark = null!;
    private CompiledSqlCommand expected = null!;

    [Params("query-filter-order", "query-derived-32")]
    public string Workload { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        benchmark = BenchmarkCorpus.Create().Single(item => item.Name == Workload);
        expected = Compile();
    }

    [Benchmark]
    public SqlDocument Parse() => SqlDocument.ParseQuery(benchmark.Sql, Provider);

    [Benchmark]
    public CompiledSqlCommand Compile() => benchmark.Compile(Provider, context);

    [GlobalCleanup]
    public void Verify()
    {
        var actual = Compile();
        BenchmarkCase.AssertEquivalent(expected, actual, Provider, Workload);
        if (expected.CompileEvidence!.EvidenceFingerprint != actual.CompileEvidence!.EvidenceFingerprint)
            throw new InvalidOperationException("Compile evidence changed between invocations.");
    }
}
