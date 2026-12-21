using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;

internal static class SqlCoreSuspensionProfiler
{
    // Observe first-chance exceptions outside all timing/GC benchmark loops.
    // Scope to the synchronous compiler thread and its actual assembly.
    public static void Run(BenchmarkCase[] cases, BenchmarkOptions options)
    {
        var assembly = typeof(SqlCoreFacade).Assembly;
        var owner = Environment.CurrentManagedThreadId;
        Dictionary<string, int>? active = null;
        var rows = new List<object>();
        void OnException(object? sender, FirstChanceExceptionEventArgs e)
        {
            if (active is null || Environment.CurrentManagedThreadId != owner)
                return;
            var type = e.Exception.GetType();
            if (type.Assembly != assembly)
                return;
            var name = type.FullName ?? type.Name;
            active[name] = active.GetValueOrDefault(name) + 1;
        }

        AppDomain.CurrentDomain.FirstChanceException += OnException;
        try
        {
            foreach (var provider in Enum.GetValues<SqlAgentToolType>())
            {
                var basic = new SqlPlanValidationContext("sqlcore-suspension-profile-v1");
                string Name(string value) => provider is SqlAgentToolType.Oracle or SqlAgentToolType.Firebird
                    ? value.ToUpperInvariant() : value;
                var snapshot = new SqlSchemaSnapshot(provider, "suspension-proof-v1", new[] {
                    SqlSchemaTable.WithTypes(Name("users"), new[] {
                        new SqlSchemaColumn(Name("id"), SqlSchemaValueKind.Numeric),
                        new SqlSchemaColumn(Name("name"), SqlSchemaValueKind.Text) }) });
                var strict = basic.WithSchemaSnapshot(snapshot);
                foreach (var mode in new[] { "default", "schema" })
                {
                    foreach (var benchmark in cases.Where(c => mode == "default" || !c.IsDml))
                    {
                        var context = mode == "schema" ? strict : basic;
                        var expected = benchmark.Compile(provider, context);
                        for (var i = 0; i < options.Warmup; i++)
                            BenchmarkCase.AssertEquivalent(expected, benchmark.Compile(provider, context), provider, benchmark.Name);
                        var samples = new List<Dictionary<string, int>>();
                        for (var i = 0; i < options.Iterations; i++)
                        {
                            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
                            CompiledSqlCommand actual;
                            active = counts;
                            try { actual = benchmark.Compile(provider, context); }
                            finally { active = null; }
                            BenchmarkCase.AssertEquivalent(expected, actual, provider, benchmark.Name);
                            samples.Add(counts);
                        }
                        var types = samples.SelectMany(s => s.Keys).Distinct(StringComparer.Ordinal)
                            .Order(StringComparer.Ordinal).ToArray();
                        rows.Add(new
                        {
                            Provider = provider.ToString(), Case = benchmark.Name, Mode = mode,
                            OutputDigest = BenchmarkCase.OutputDigest(expected),
                            Samples = samples.Count,
                            Exceptions = types.Select(type => new
                            {
                                Type = type,
                                Counts = samples.Select(s => s.GetValueOrDefault(type)).ToArray()
                            }).ToArray()
                        });
                    }
                }
            }
        }
        finally
        {
            active = null;
            AppDomain.CurrentDomain.FirstChanceException -= OnException;
        }

        var expectedRows = Enum.GetValues<SqlAgentToolType>().Length *
            (cases.Length + cases.Count(c => !c.IsDml));
        if (rows.Count != expectedRows || expectedRows != 78)
            throw new InvalidOperationException("Incomplete default/strict schema suspension corpus.");

        var json = JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            framework = RuntimeInformation.FrameworkDescription,
            iterations = options.Iterations,
            warmup = options.Warmup,
            results = rows
        }, new JsonSerializerOptions { WriteIndented = true });
        if (options.Output is { } path)
        {
            var full = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, json);
        }
        else Console.WriteLine(json);
    }
}
