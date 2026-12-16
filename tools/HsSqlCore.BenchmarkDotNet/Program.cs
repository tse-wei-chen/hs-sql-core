using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters.Json;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using HsSqlAgent.SqlCore.Core.Compilation;
using HsSqlAgent.SqlCore.Core.Pipeline;
using HsSqlAgent.SqlCore.Enums;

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
    throw new ArgumentException("Usage: --smoke|--baseline <artifact-directory>");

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
