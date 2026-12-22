using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreNativeOnlyFunctionTests
{
    private static readonly SqlAgentToolType[] All = Enum.GetValues<SqlAgentToolType>();
    private static readonly SqlAgentToolType[] NoSqlServer = All.Where(p => p != SqlAgentToolType.MsSqlServer).ToArray();
    private static readonly SqlAgentToolType[] NoOracle = All.Where(p => p != SqlAgentToolType.Oracle).ToArray();
    private static readonly SqlAgentToolType[] Hyperbolic = [SqlAgentToolType.Postgres, SqlAgentToolType.Firebird, SqlAgentToolType.Sqlite, SqlAgentToolType.Oracle];
    private static readonly SqlAgentToolType[] InverseHyperbolic = [SqlAgentToolType.Postgres, SqlAgentToolType.Firebird, SqlAgentToolType.Sqlite];
    private static readonly SqlAgentToolType[] Padding = [SqlAgentToolType.Postgres, SqlAgentToolType.Firebird, SqlAgentToolType.MySQL, SqlAgentToolType.Oracle];
    private static readonly SqlAgentToolType[] ReverseAndCot = [SqlAgentToolType.Postgres, SqlAgentToolType.Firebird, SqlAgentToolType.MySQL, SqlAgentToolType.MsSqlServer];

    public static IEnumerable<object[]> Cases()
    {
        foreach (var (names, providers, arity) in new[] {
            ("SIGN", All, 1), ("POWER", All, 2), ("ATAN2 MOD", NoSqlServer, 2),
            ("LN", NoSqlServer, 1), ("PI", NoOracle, 0), ("LOG10", NoOracle, 1),
            ("DEGREES RADIANS", NoOracle.Where(p => p != SqlAgentToolType.Firebird).ToArray(), 1),
            ("COSH SINH TANH", Hyperbolic, 1), ("ACOSH ASINH ATANH", InverseHyperbolic, 1),
            ("REVERSE COT", ReverseAndCot, 1), ("LPAD RPAD", Padding, 3),
            ("LOG", All, 2), ("LOG", NoOracle.Where(p => p != SqlAgentToolType.Firebird).ToArray(), 1),
            ("TRUNC", Hyperbolic, 1), ("TRUNC", Hyperbolic.Where(p => p != SqlAgentToolType.Sqlite).ToArray(), 2),
            ("POW", [SqlAgentToolType.Postgres, SqlAgentToolType.MySQL, SqlAgentToolType.Sqlite], 2),
            ("LOG2", [SqlAgentToolType.MySQL, SqlAgentToolType.Sqlite], 1),
            ("ASCII", ReverseAndCot.Where(p => p != SqlAgentToolType.Firebird).Append(SqlAgentToolType.Oracle).ToArray(), 1),
            ("CHR INITCAP", [SqlAgentToolType.Postgres, SqlAgentToolType.Oracle], 1),
            ("TRANSLATE", [SqlAgentToolType.Postgres, SqlAgentToolType.Oracle, SqlAgentToolType.MsSqlServer], 3),
            ("BIT_LENGTH", [SqlAgentToolType.Postgres, SqlAgentToolType.Firebird, SqlAgentToolType.MySQL], 1),
            ("OCTET_LENGTH", [SqlAgentToolType.Postgres, SqlAgentToolType.Firebird, SqlAgentToolType.MySQL, SqlAgentToolType.Sqlite], 1),
            ("MD5", [SqlAgentToolType.Postgres, SqlAgentToolType.MySQL], 1),
            ("HEX", [SqlAgentToolType.MySQL, SqlAgentToolType.Sqlite], 1),
            ("SOUNDEX", [SqlAgentToolType.Oracle, SqlAgentToolType.MySQL, SqlAgentToolType.MsSqlServer], 1),
            ("SPACE", [SqlAgentToolType.MySQL, SqlAgentToolType.MsSqlServer], 1),
            ("DATALENGTH", [SqlAgentToolType.MsSqlServer], 1),
            ("STDDEV_POP STDDEV_SAMP VAR_POP VAR_SAMP", Padding, 1),
            ("STDDEV VARIANCE", [SqlAgentToolType.Postgres, SqlAgentToolType.MySQL, SqlAgentToolType.Oracle], 1),
            ("STDEV STDEVP VAR VARP", [SqlAgentToolType.MsSqlServer], 1) })
            foreach (var name in names.Split(' '))
                foreach (var provider in providers)
                    yield return [name, provider, arity];
        foreach (var provider in new[] { SqlAgentToolType.MsSqlServer, SqlAgentToolType.Sqlite })
            yield return ["UNICODE", provider, 1];
        foreach (var name in new[] { "LPAD", "RPAD" })
            foreach (var provider in Padding.Where(p => p != SqlAgentToolType.MySQL))
                yield return [name, provider, 2];
    }

    private static SqlProviderCapabilityProfile SqliteProfile(string option = "1", int minor = 43) =>
        new(SqlAgentToolType.Sqlite, new Version(3, minor), null, null,
            new Dictionary<string, string> { ["SQLITE_ENABLE_MATH_FUNCTIONS"] = option });

    private static CompiledSqlCommand Compile(string name, int arity, SqlAgentToolType source, SqlAgentToolType target, SqlProviderCapabilityProfile? profile = null)
    {
        var args = string.Join(", ", Enumerable.Repeat("value", arity));
        var parsed = SqlDocument.ParseQuery($"SELECT {name}({args}) FROM items", source);
        return SqlCoreFacade.CompileQuery(parsed, target, new SqlPlanValidationContext("native-functions"), new SqlExecutionPlanPolicy(), profile);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void NativeFunctionsCompileOnlyForSameProvider(string name, SqlAgentToolType provider, int arity)
    {
        var profile = provider == SqlAgentToolType.Sqlite ? SqliteProfile() : null;
        Assert.Contains(name + "(", Compile(name, arity, provider, provider, profile).Sql, StringComparison.OrdinalIgnoreCase);
        foreach (var target in All.Where(p => p != provider))
            Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, target, target == SqlAgentToolType.Sqlite ? SqliteProfile() : null));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void NativeFunctionsRejectInvalidArity(string name, SqlAgentToolType provider, int arity)
    {
        var invalid = name is "LPAD" or "RPAD" ? 4 : name is "LOG" or "TRUNC" ? 3 : arity + 1;
        Assert.Throws<SqlCompilationException>(() => Compile(name, invalid, provider, provider, provider == SqlAgentToolType.Sqlite ? SqliteProfile() : null));
    }

    [Fact]
    public void MySqlPaddingRequiresThreeArguments()
    {
        foreach (var name in new[] { "LPAD", "RPAD" })
            Assert.Throws<SqlCompilationException>(() => Compile(name, 2, SqlAgentToolType.MySQL, SqlAgentToolType.MySQL));
    }

    [Fact]
    public void ProviderSpecificArityIsEnforced()
    {
        foreach (var provider in new[] { SqlAgentToolType.Oracle, SqlAgentToolType.Firebird })
            Assert.Throws<SqlCompilationException>(() => Compile("LOG", 1, provider, provider));
        Assert.Throws<SqlCompilationException>(() => Compile("TRUNC", 2, SqlAgentToolType.Sqlite, SqlAgentToolType.Sqlite, SqliteProfile()));
    }

    public static IEnumerable<object[]> AggregateCases() => Cases().Where(row =>
        ((string)row[0]) is "STDDEV_POP" or "STDDEV_SAMP" or "VAR_POP" or "VAR_SAMP" or "STDDEV" or "VARIANCE" or "STDEV" or "STDEVP" or "VAR" or "VARP");

    [Theory]
    [MemberData(nameof(AggregateCases))]
    public void NativeAggregatesRejectModifiers(string name, SqlAgentToolType provider, int arity)
    {
        Assert.Equal(1, arity);
        foreach (var expression in new[] { $"{name}(DISTINCT value)", $"{name}(value) OVER ()", $"{name}(value) FILTER (WHERE value > 0)" })
        {
            var parsed = SqlDocument.ParseQuery($"SELECT {expression} FROM items", provider);
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(parsed, provider,
                new SqlPlanValidationContext("native-functions"), new SqlExecutionPlanPolicy(), null));
        }
    }

    public static IEnumerable<object[]> SqliteCases() =>
        Cases().Where(row => (SqlAgentToolType)row[1] == SqlAgentToolType.Sqlite);

    [Theory]
    [MemberData(nameof(SqliteCases))]
    public void SqliteRequiresDeclaredCapabilities(string name, SqlAgentToolType provider, int arity)
    {
        if (name is "HEX" or "UNICODE")
        {
            Assert.Contains(name + "(", Compile(name, arity, provider, provider).Sql, StringComparison.OrdinalIgnoreCase);
            return;
        }
        Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, provider));
        Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, provider, SqliteProfile("1", name == "OCTET_LENGTH" ? 42 : 34)));
        if (name is "SIGN" or "OCTET_LENGTH")
            Assert.Contains(name + "(", Compile(name, arity, provider, provider, SqliteProfile("0")).Sql, StringComparison.OrdinalIgnoreCase);
        else
            Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, provider, SqliteProfile("0")));
    }
}
