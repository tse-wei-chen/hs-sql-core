using HsSqlAgent.SqlCore.Core.Execution;
using Xunit;

namespace SqlAgent.Test.Services;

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
}
