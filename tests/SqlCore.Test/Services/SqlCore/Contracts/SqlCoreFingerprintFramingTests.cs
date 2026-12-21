using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using HsSqlCore.Compiler.Core.Execution;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Contracts;

public sealed class SqlCoreFingerprintFramingTests
{
    [Fact]
    public void EmptyRowSet_PreservesPublishedLengthPrefixedDigest()
    {
        Assert.Equal("0ad4e8f202f1401443352a8ea513c8f3a3631751d17673716c7cceb1cf53552b",
            DmlFingerprintService.ComputeRowSetFingerprint(Array.Empty<IReadOnlyList<object?>>()));
    }

    [Fact]
    public void UnicodeAndTypedValues_PreserveUtf8LengthAndBigEndianDigest()
    {
        IReadOnlyList<object?>[] rows = [new object?[] { "台灣🙂", null, 42 }];
        Assert.Equal("771ef1dddceaf415167f5d3f3527953f9605df074cb6075a5adad64992607b2b",
            DmlFingerprintService.ComputeRowSetFingerprint(rows));
    }

    [Theory]
    [InlineData(4095, false)]
    [InlineData(4096, true)]
    [InlineData(65536, true)]
    [InlineData(65537, false)]
    public void PayloadBoundaries_PreserveOriginalUtf8Fingerprint(int framedCharacters, bool unicode)
    {
        // Seven characters belong to the canonical "string:" prefix.
        var value = new string(unicode ? '台' : 'a', framedCharacters - 7);
        IReadOnlyList<object?>[] rows = [new object?[] { value }];
        using var original = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var fragment in new[] { "row", "string:" + value, "count:1" })
        {
            var bytes = Encoding.UTF8.GetBytes(fragment);
            var length = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
            original.AppendData(length);
            original.AppendData(bytes);
        }
        var expected = Convert.ToHexString(original.GetHashAndReset()).ToLowerInvariant();
        Assert.Equal(expected, DmlFingerprintService.ComputeRowSetFingerprint(rows));
    }

}
