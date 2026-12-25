using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CorePositionalStringFunctionTests
{
    private static CompiledSqlCommand Compile(string expression, SqlAgentToolType source,
        SqlAgentToolType? target = null, bool restrictTables = false)
    {
        var document = SqlDocument.ParseQuery($"SELECT {expression} FROM samples", source);
        var validation = restrictTables
            ? new SqlPlanValidationContext("strings", new HashSet<string> { "samples" })
            : new SqlPlanValidationContext("strings");
        return SqlCoreFacade.CompileQuery(document, target ?? source, validation,
            new SqlExecutionPlanPolicy(), TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "STRPOS(")]
    [InlineData(SqlAgentToolType.MySQL, "LOCATE(")]
    [InlineData(SqlAgentToolType.Firebird, "POSITION(")]
    public void PositionSeparatesScalarOperandsAndBindsNestedValues(SqlAgentToolType source, string spelling)
    {
        var command = Compile("position(LOWER('needle') IN LOWER(v))", source);
        Assert.Contains(spelling, command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("'needle'", command.Sql, StringComparison.Ordinal);
        Assert.Equal("needle", Assert.Single(command.Parameters).Value);
        var pg = Compile("POSITION(needle IN haystack)", source, SqlAgentToolType.Postgres);
        Assert.Contains("STRPOS(\"haystack\", \"needle\")", pg.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PositionUsesTheCanonicalOrderForEveryTarget()
    {
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        const string expression = "POSITION(needle IN haystack)";
        Assert.Contains("CHARINDEX([needle], [haystack])", Compile(expression, pg, SqlAgentToolType.MsSqlServer).Sql);
        Assert.Contains("INSTR(\"haystack\", \"needle\")", Compile(expression, pg, SqlAgentToolType.Sqlite).Sql);
        Assert.Contains("INSTR(\"HAYSTACK\", \"NEEDLE\")", Compile(expression, pg, SqlAgentToolType.Oracle).Sql);
        Assert.Contains("pg_catalog.STRPOS", Compile(expression, pg, restrictTables: true).Sql,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FirebirdStartPositionCannotBeDroppedDuringTranslation()
    {
        const SqlAgentToolType fb = SqlAgentToolType.Firebird;
        const string expression = "POSITION(needle, haystack, start_at)";
        Assert.Equal(Compile("POSITION(needle IN haystack)", fb).Sql,
            Compile("POSITION(needle, haystack)", fb).Sql);
        Assert.Contains("POSITION(\"NEEDLE\", \"HAYSTACK\", \"START_AT\")", Compile(expression, fb).Sql);
        foreach (var target in Enum.GetValues<SqlAgentToolType>().Where(p => p != fb))
            Assert.Throws<SqlCompilationException>(() => Compile(expression, fb, target));
    }

    [Theory]
    [InlineData(SqlAgentToolType.Oracle, "SUBSTR(v, -2)", "SUBSTR(")]
    [InlineData(SqlAgentToolType.MySQL, "SUBSTR(v FROM 2 FOR 1)", "SUBSTR(")]
    [InlineData(SqlAgentToolType.MySQL, "SUBSTRING(v, 2)", "SUBSTRING(")]
    [InlineData(SqlAgentToolType.Postgres, "SUBSTRING(v FROM 2)", " AS INTEGER)")]
    [InlineData(SqlAgentToolType.Postgres, "SUBSTR(v, 2, 3)", " AS INTEGER)")]
    [InlineData(SqlAgentToolType.Postgres, "OVERLAY(v PLACING 'x' FROM 2)", " PLACING ")]
    [InlineData(SqlAgentToolType.Firebird, "OVERLAY(v PLACING 'x' FROM 2 FOR 1)", " FOR ")]
    [InlineData(SqlAgentToolType.Firebird, "SUBSTRING(v FROM 2 FOR 1)", " FOR ")]
    public void NativeStringSyntaxBindsLiterals(SqlAgentToolType source, string expression, string expected)
    {
        var command = Compile(expression, source);
        Assert.Contains(expected, command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(command.Parameters);
        Assert.DoesNotContain("'x'", command.Sql, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, "POSITION('x', v)")]
    [InlineData(SqlAgentToolType.Postgres, "POSITION(v, 'x')")]
    [InlineData(SqlAgentToolType.Postgres, "POSITION('x' IN v, 1)")]
    [InlineData(SqlAgentToolType.Postgres, "POSITION(* IN v)")]
    [InlineData(SqlAgentToolType.Firebird, "POSITION('x', v, 2, 3)")]
    [InlineData(SqlAgentToolType.Firebird, "POSITION('x' IN v, 2)")]
    [InlineData(SqlAgentToolType.Oracle, "POSITION('x' IN v)")]
    [InlineData(SqlAgentToolType.MsSqlServer, "POSITION('x' IN v)")]
    [InlineData(SqlAgentToolType.Sqlite, "POSITION('x' IN v)")]
    [InlineData(SqlAgentToolType.Postgres, "SUBSTR(v FROM 2)")]
    [InlineData(SqlAgentToolType.Postgres, "SUBSTR(v, 2, 3, 4)")]
    [InlineData(SqlAgentToolType.Oracle, "SUBSTR(v FROM 2 FOR 3)")]
    [InlineData(SqlAgentToolType.Oracle, "SUBSTRING(v, 2)")]
    [InlineData(SqlAgentToolType.Sqlite, "SUBSTRING(v FROM 1 FOR 3)")]
    [InlineData(SqlAgentToolType.Firebird, "SUBSTRING(v, 2, 3)")]
    [InlineData(SqlAgentToolType.MySQL, "OVERLAY(v PLACING 'x' FROM 2)")]
    [InlineData(SqlAgentToolType.Postgres, "OVERLAY(v PLACING 'x' FOR 2)")]
    public void InvalidGrammarRejectedAtSource(SqlAgentToolType provider, string expression)
    {
        var error = Assert.Throws<SqlParseException>(() =>
            SqlDocument.ParseQuery($"SELECT {expression} FROM samples", provider));
        Assert.NotNull(error.Diagnostic?.Span);
    }

    [Fact]
    public void QualifiedNamesRemainOpaqueAndSqlServerRequiresLength()
    {
        Assert.Contains("CUSTOM.POSITION(", Compile("custom.position('x', v)", SqlAgentToolType.Postgres).Sql,
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"POSITION\"(", Compile("\"POSITION\"('x', v)", SqlAgentToolType.Postgres).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile("SUBSTRING(v, 2)", SqlAgentToolType.MsSqlServer));
    }

    [Fact]
    public void PositionNeedleParsingUsesTheStackSafeBoundaryScheduler()
    {
        var nested = string.Concat(Enumerable.Repeat("POSITION(", 250)) + "v" +
            string.Concat(Enumerable.Repeat(" IN v)", 250));
        Assert.NotNull(SqlDocument.ParseQuery($"SELECT {nested} FROM samples", SqlAgentToolType.Postgres));
    }
}
