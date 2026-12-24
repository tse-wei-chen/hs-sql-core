using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.ParsingAndBinding;

public sealed class CoreSourceLexicalContractTests
{
    [Fact]
    public void Compile_MySqlDashDashWithoutSeparator_RemainsArithmetic()
    {
        var command = CompileQuery("SELECT 1--2 AS value", SqlAgentToolType.MySQL);

        Assert.Equal(2, command.Parameters.Length);
        Assert.Contains(command.Parameters, parameter => Convert.ToInt64(parameter.Value) == 1L);
        Assert.Contains(command.Parameters, parameter => Convert.ToInt64(parameter.Value) == -2L);
        Assert.Contains("-", command.Sql, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SELECT 1 -- comment\n")]
    [InlineData("SELECT 1 # comment\n")]
    public void Compile_MySqlDeclaredLineComments_RemainComments(string sql)
    {
        var command = CompileQuery(sql, SqlAgentToolType.MySQL);

        var parameter = Assert.Single(command.Parameters);
        Assert.Equal(1L, Convert.ToInt64(parameter.Value));
    }

    [Theory]
    [InlineData("SELECT E'line\\nnext'", "line\nnext")]
    [InlineData("SELECT $$O'Brien$$", "O'Brien")]
    [InlineData("sElEcT $標籤_1$a; $tag$ 'b'$標籤_1$", "a; $tag$ 'b'")]
    [InlineData("select 'a''b''''c'", "a'b''c")]
    [InlineData("Select N''", "")]
    public void Parse_PostgresDeclaredStringForms_PreserveDecodedValue(string sql, string expected)
    {
        var parsed = SqlDocument.ParseQuery(sql, SqlAgentToolType.Postgres);
        var select = Assert.IsType<S.Statement.QueryStatement>(parsed.Syntax).Item;
        var literal = Assert.IsType<S.Expr.Literal>(Assert.Single(select.Head.Projection).Expression.Unwrapped);

        Assert.Equal(expected, Assert.IsType<S.ScalarValue.Text>(literal.Item).Item);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "\"A\"\"B\"", "A\"B")]
    [InlineData(SqlAgentToolType.MySQL, "`A``B`", "A`B")]
    [InlineData(SqlAgentToolType.MsSqlServer, "[A]]B]", "A]B")]
    public void Parse_DoubledDelimitersAtScanBoundary_PreserveContentAndAlias(
        SqlAgentToolType provider, string alias, string decoded)
    {
        const string prefix = "sElEcT '";
        var text = new string('x', 4095 - prefix.Length);
        var sql = prefix + text + "''tail' aS " + alias;
        var query = SqlDocument.ParseQuery(sql, provider);
        var select = Assert.IsType<S.Statement.QueryStatement>(query.Syntax).Item;
        var item = Assert.Single(select.Head.Projection);
        var literal = Assert.IsType<S.Expr.Literal>(item.Expression.Unwrapped);
        Assert.Equal(text + "'tail", Assert.IsType<S.ScalarValue.Text>(literal.Item).Item);
        Assert.Equal(decoded, item.Alias!.Value.Value);
        Assert.True(item.Alias.Value.WasQuoted);
        Assert.Equal(sql.Length, select.Span.End);
    }

    [Fact]
    public void Parse_KeywordLookalikesAndUnicodeIdentifiers_KeepTheirSpelling()
    {
        var query = SqlDocument.ParseQuery(
            "sElEcT SeLectX, SeLecZ, 訂單Id, _From, current_timestampX fRoM t",
            SqlAgentToolType.Postgres);
        var select = Assert.IsType<S.Statement.QueryStatement>(query.Syntax).Item;
        Assert.Equal(["SeLectX", "SeLecZ", "訂單Id", "_From", "current_timestampX"],
            select.Head.Projection.Select(item =>
                Assert.IsType<S.Expr.Column>(item.Expression.Unwrapped).Item.Parts[0].Value));
    }

    [Fact]
    public void Parse_OracleQString_PreservesDecodedValue()
    {
        var parsed = SqlDocument.ParseQuery(
            "SELECT q'[O'Brien]'",
            SqlAgentToolType.Oracle);
        var select = Assert.IsType<S.Statement.QueryStatement>(parsed.Syntax).Item;
        var literal = Assert.IsType<S.Expr.Literal>(Assert.Single(select.Head.Projection).Expression.Unwrapped);

        Assert.Equal("O'Brien", Assert.IsType<S.ScalarValue.Text>(literal.Item).Item);
    }

    [Fact]
    public void Parse_SqlServerTempTable_PreservesHashPrefixedIdentifier()
    {
        var parsed = SqlDocument.ParseQuery(
            "SELECT id FROM #temp",
            SqlAgentToolType.MsSqlServer);
        var facts = SqlCoreInspection.GetQueryFacts(parsed);

        Assert.Contains(
            facts.ReferencedTables,
            table => string.Equals(table, "#temp", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "SELECT 1 # comment")]
    [InlineData(SqlAgentToolType.MySQL, "SELECT $$value$$")]
    [InlineData(SqlAgentToolType.MsSqlServer, "SELECT q'[value]'")]
    public void Parse_ProviderSpecificLexicalForms_AreRejectedByOtherDialects(
        SqlAgentToolType provider,
        string sql)
    {
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(sql, provider));
    }

    [Fact]
    public void Parse_UnterminatedPostgresDollarQuote_FailsClosed()
    {
        var error = Assert.Throws<SqlParseException>(() =>
            SqlDocument.ParseQuery(
                "SELECT $tag$unterminated",
                SqlAgentToolType.Postgres));

        Assert.Contains("dollar-quoted", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("span", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static CompiledSqlCommand CompileQuery(string sql, SqlAgentToolType provider) =>
        SqlCoreFacade.CompileQuery(
            sql,
            provider,
            provider,
            new SqlPlanValidationContext("source-lexical-contract-v2"),
            new SqlExecutionPlanPolicy());
}
