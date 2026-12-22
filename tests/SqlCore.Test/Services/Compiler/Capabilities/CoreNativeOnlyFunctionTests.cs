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
        foreach (var (provider, names, min, max) in new (SqlAgentToolType, string, int, int)[] {
            (SqlAgentToolType.Postgres, "LEFT RIGHT ATAN2D", 2, 2),
            (SqlAgentToolType.Postgres, "ACOSD ASIND ATAND COSD COTD SIND TAND CBRT SCALE MIN_SCALE TRIM_SCALE QUOTE_IDENT QUOTE_LITERAL QUOTE_NULLABLE", 1, 1),
            (SqlAgentToolType.Postgres, "WIDTH_BUCKET", 4, 4), (SqlAgentToolType.Postgres, "SPLIT_PART", 3, 3), (SqlAgentToolType.Postgres, "BTRIM", 1, 2),
            (SqlAgentToolType.Firebird, "LEFT RIGHT BIN_SHL BIN_SHR", 2, 2), (SqlAgentToolType.Firebird, "ASCII_CHAR ASCII_VAL BIN_NOT", 1, 1),
            (SqlAgentToolType.Firebird, "BIN_AND BIN_OR BIN_XOR", 2, 8), (SqlAgentToolType.Firebird, "MAXVALUE MINVALUE", 1, 8),
            (SqlAgentToolType.MySQL, "LEFT RIGHT STRCMP FIND_IN_SET", 2, 2), (SqlAgentToolType.MySQL, "BIN OCT ORD CRC32 BIT_COUNT LCASE UCASE TO_BASE64 QUOTE DAYOFMONTH DAYOFWEEK DAYOFYEAR WEEKDAY WEEKOFYEAR", 1, 1),
            (SqlAgentToolType.MySQL, "CONV SUBSTRING_INDEX", 3, 3), (SqlAgentToolType.MySQL, "MID", 2, 3), (SqlAgentToolType.MySQL, "ELT FIELD", 2, 8),
            (SqlAgentToolType.Oracle, "ASCIISTR LENGTHB LENGTHC LENGTH2 LENGTH4 NCHR COMPOSE", 1, 1), (SqlAgentToolType.Oracle, "BITAND", 2, 2), (SqlAgentToolType.Oracle, "NVL2", 3, 3),
            (SqlAgentToolType.Oracle, "INSTRB INSTRC INSTR2 INSTR4", 2, 4), (SqlAgentToolType.Oracle, "SUBSTRB SUBSTRC SUBSTR2 SUBSTR4", 2, 3),
            (SqlAgentToolType.MsSqlServer, "LEFT RIGHT PATINDEX DIFFERENCE ATN2", 2, 2), (SqlAgentToolType.MsSqlServer, "NCHAR CHAR ISNUMERIC ISDATE SQUARE", 1, 1),
            (SqlAgentToolType.MsSqlServer, "STUFF", 4, 4), (SqlAgentToolType.MsSqlServer, "QUOTENAME", 1, 2),
            (SqlAgentToolType.Sqlite, "TYPEOF QUOTE LIKELY UNLIKELY", 1, 1), (SqlAgentToolType.Sqlite, "GLOB TIMEDIFF", 2, 2),
            (SqlAgentToolType.Sqlite, "PRINTF CHAR JULIANDAY TIME DATETIME UNIXEPOCH", 1, 8), (SqlAgentToolType.Sqlite, "STRFTIME", 2, 8) })
            foreach (var name in names.Split(' '))
            {
                yield return [name, provider, min];
                if (min != max) yield return [name, provider, max];
                if (max == 8 && provider == SqlAgentToolType.Sqlite) yield return [name, provider, 127];
            }
        foreach (var provider in new[] { SqlAgentToolType.MsSqlServer, SqlAgentToolType.Sqlite })
            yield return ["UNICODE", provider, 1];
        foreach (var name in new[] { "LPAD", "RPAD" })
            foreach (var provider in Padding.Where(p => p != SqlAgentToolType.MySQL))
                yield return [name, provider, 2];
    }

    private static (int min, int max) Arity(string name, SqlAgentToolType provider, int arity) => name switch
    {
        "BIN_AND" or "BIN_OR" or "BIN_XOR" or "ELT" or "FIELD" or "STRFTIME" => (2, 8),
        "MAXVALUE" or "MINVALUE" or "PRINTF" or "JULIANDAY" or "TIME" or "DATETIME" or "UNIXEPOCH" => (1, 8),
        "CHAR" when provider == SqlAgentToolType.Sqlite => (1, 8),
        "BTRIM" or "QUOTENAME" => (1, 2),
        "MID" or "SUBSTRB" or "SUBSTRC" or "SUBSTR2" or "SUBSTR4" => (2, 3),
        "INSTRB" or "INSTRC" or "INSTR2" or "INSTR4" => (2, 4),
        "LPAD" or "RPAD" => (provider == SqlAgentToolType.MySQL ? 3 : 2, 3),
        "LOG" => (provider is SqlAgentToolType.Oracle or SqlAgentToolType.Firebird ? 2 : 1, 2),
        "TRUNC" => (1, provider == SqlAgentToolType.Sqlite ? 1 : 2),
        _ => (arity, arity)
    };

    private static bool SqliteNoMath(string name) => name is "HEX" or "UNICODE" or "TYPEOF" or "QUOTE" or "GLOB" or "LIKELY" or "UNLIKELY" or "PRINTF" or "CHAR" or "JULIANDAY" or "TIME" or "DATETIME" or "STRFTIME" or "UNIXEPOCH" or "TIMEDIFF";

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
        var (min, max) = Arity(name, provider, arity);
        if (max == 8 && provider == SqlAgentToolType.Sqlite) max = 127;
        if (max == 8 && provider is SqlAgentToolType.Firebird or SqlAgentToolType.MySQL) max = int.MaxValue;
        var profile = provider == SqlAgentToolType.Sqlite ? SqliteProfile() : null;
        if (max != int.MaxValue) Assert.Throws<SqlCompilationException>(() => Compile(name, max + 1, provider, provider, profile));
        if (min > 0) Assert.Throws<SqlCompilationException>(() => Compile(name, min - 1, provider, provider, profile));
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
        if (SqliteNoMath(name) && name is not "UNIXEPOCH" and not "TIMEDIFF")
        {
            Assert.Contains(name + "(", Compile(name, arity, provider, provider).Sql, StringComparison.OrdinalIgnoreCase);
            return;
        }
        Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, provider));
        var minimum = name == "UNIXEPOCH" ? 38 : name is "TIMEDIFF" or "OCTET_LENGTH" ? 43 : 35;
        Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, provider, SqliteProfile("1", minimum - 1)));
        if (name is "SIGN" or "OCTET_LENGTH" or "UNIXEPOCH" or "TIMEDIFF")
            Assert.Contains(name + "(", Compile(name, arity, provider, provider, SqliteProfile("0")).Sql, StringComparison.OrdinalIgnoreCase);
        else
            Assert.Throws<SqlCompilationException>(() => Compile(name, arity, provider, provider, SqliteProfile("0")));
    }
}
