using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using BenchmarkDotNet.Attributes;
using HsSqlCore.Compiler.Core.Execution;

[MemoryDiagnoser]
public class FingerprintBufferBenchmarks
{
    [Params(64, 4096, 65536, 1048576)]
    public int Characters { get; set; }

    [Params(false, true)]
    public bool Unicode { get; set; }

    private string payload = null!;
    private string expected = null!;

    [GlobalSetup]
    public void Setup()
    {
        var value = new string(Unicode ? '台' : 'a', Characters);
        payload = "string:" + value;
        IReadOnlyList<object?>[] rows = [new object?[] { value }];
        expected = DmlFingerprintService.ComputeRowSetFingerprint(rows);
        Verify();
    }

    // Match the existing fingerprint framing, excluding canonical string
    // construction so the measured difference is only the buffer strategy.
    private static void AppendLength(IncrementalHash hash, int length)
    {
        Span<byte> prefix = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(prefix, length);
        hash.AppendData(prefix);
    }

    private static void AppendAllocated(IncrementalHash hash, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        AppendLength(hash, bytes.Length);
        hash.AppendData(bytes);
    }

    private static void AppendPooled(IncrementalHash hash, string text)
    {
        var byteCount = Encoding.UTF8.GetByteCount(text);
        var buffer = ArrayPool<byte>.Shared.Rent(byteCount);
        try
        {
            var written = Encoding.UTF8.GetBytes(text.AsSpan(), buffer.AsSpan(0, byteCount));
            AppendLength(hash, written);
            hash.AppendData(buffer.AsSpan(0, written));
        }
        finally
        {
            // SQL literals/parameters can contain sensitive values. Include
            // clearing the full rented array in the cost of this experiment.
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    [Benchmark(Baseline = true)]
    public string Allocate()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendAllocated(hash, "row");
        AppendAllocated(hash, payload);
        AppendAllocated(hash, "count:1");
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    [Benchmark]
    public string RentAndClear()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        AppendAllocated(hash, "row");
        AppendPooled(hash, payload);
        AppendAllocated(hash, "count:1");
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    [GlobalCleanup]
    public void Verify()
    {
        if (Allocate() != expected || RentAndClear() != expected)
            throw new InvalidOperationException("Fingerprint framing or UTF-8 digest changed.");
    }
}
