using System.Diagnostics;
using System.Text.Json;
using HsSqlCore.Compiler.Core.Execution;

internal static class FingerprintProductionProbe
{
    // Measure the actual public API, including canonicalization, not
    // an imitation of either compiler implementation.
    public static void Run(string path)
    {
        var results = new List<object>();
        foreach (var size in new[] { 64, 4096, 65536, 65537 })
        foreach (var unicode in new[] { false, true })
        {
            IReadOnlyList<object?>[] rows = [new object?[] {
                new string(unicode ? '台' : 'a', size - 7)
            }];
            string Compute() => DmlFingerprintService.ComputeRowSetFingerprint(rows);
            var expected = Compute();
            for (var i = 0; i < 50; i++)
                if (Compute() != expected) throw new InvalidOperationException("Fingerprint drift.");
            var before = GC.GetAllocatedBytesForCurrentThread();
            var start = Stopwatch.GetTimestamp();
            const int iterations = 500;
            for (var i = 0; i < iterations; i++)
                if (Compute() != expected) throw new InvalidOperationException("Fingerprint drift.");
            var elapsed = Stopwatch.GetElapsedTime(start);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            results.Add(new {
                FramedCharacters = size, Unicode = unicode, Digest = expected,
                Iterations = iterations, BytesPerOperation = (double)allocated / iterations,
                MicrosecondsPerOperation = elapsed.TotalMicroseconds / iterations
            });
        }
        File.WriteAllText(path, JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
    }
}
