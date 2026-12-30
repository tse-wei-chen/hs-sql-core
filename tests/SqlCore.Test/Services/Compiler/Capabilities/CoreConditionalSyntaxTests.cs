using HsSqlCore.Compiler;
using Xunit;
using static HsSqlCore.Compiler.Enums.SqlAgentToolType;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreConditionalSyntaxTests
{
    private static CompiledSqlCommand Compile(string sql, SqlAgentToolType dialect,
        string flags, SqlAgentToolType? target = null, int minor = 26)
    {
        var settings = flags.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToDictionary(x => x, _ => "1");
        var profile = new SqlProviderCapabilityProfile(dialect,
            dialect == Oracle ? new Version(23,minor) : new Version(17,12), null, null, settings);
        return SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, dialect, profile), target ?? dialect,
            new SqlPlanValidationContext("native-clauses"), new SqlExecutionPlanPolicy(), target == null ? profile : null);
    }

    [Theory]
    [InlineData("JSON_TO_RECORD", "JSON")]
    [InlineData("JSONB_TO_RECORD", "JSONB")]
    [InlineData("JSON_TO_RECORDSET", "JSON")]
    [InlineData("JSONB_TO_RECORDSET", "JSONB")]
    public void RecordSourcesPreserveColumnsAndBindJson(string function, string type)
    {
        var sql = $"SELECT r.x FROM {function}(CAST('{{\"x\":7}}' AS {type})) AS r(x INTEGER, y TEXT, z BOOLEAN)";
        var result = Compile(sql, Postgres, "NATIVE_"+function);
        Assert.Equal($"SELECT \"r\".\"x\" FROM {function}(CAST(@p0 AS {type})) AS \"r\"(\"x\" INTEGER, \"y\" TEXT, \"z\" BOOLEAN)", result.Sql);
        Assert.Equal("{\"x\":7}", Assert.Single(result.Parameters).Value);
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Postgres, ""));
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Postgres, "NATIVE_"+function, MySQL));
    }

    [Theory]
    [InlineData("x INTEGER, X TEXT")]
    [InlineData("x custom_type")]
    [InlineData("x")]
    public void UnreviewedRecordShapesFailClosed(string columns) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(
            $"SELECT r.x FROM JSON_TO_RECORD(CAST('{{}}' AS JSON)) AS r({columns})", Postgres));

    [Theory]
    [InlineData("PREDICTION", "model1 USING x, y", "\"MODEL1\" USING \"X\", \"Y\"")]
    [InlineData("FEATURE_COMPARE", "m USING x,y AND USING a,b", "\"M\" USING \"X\", \"Y\" AND USING \"A\", \"B\"")]
    public void MiningCallsRequireModelContract(string name, string args, string expected)
    {
        var sql = $"SELECT {name}({args}) FROM samples";
        var flags = "NATIVE_"+name+" ORACLE_MINING_MODEL";
        Assert.Equal($"SELECT {name}({expected}) FROM \"SAMPLES\"", Compile(sql, Oracle, flags).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, "NATIVE_"+name));
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, flags, minor:25));
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, flags, Postgres));
    }

    [Theory]
    [InlineData("PREDICTION(m,x,y)")]
    [InlineData("PREDICTION(m USING x,1)")]
    [InlineData("FEATURE_COMPARE(m USING x,y)")]
    [InlineData("JSON_TRANSFORM(doc, SET pathval = 1)")]
    [InlineData("JSON_TRANSFORM(doc, '$.x', 1)")]
    [InlineData("APPROX_PERCENTILE(0.5,v)")]
    public void ClauseSyntaxCannotBeInferredFromCommaArguments(string expression) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery($"SELECT {expression} FROM samples", Oracle));

    [Fact]
    public void JsonPathsRemainQuotedAndValuesBound()
    {
        var result = Compile("SELECT JSON_TRANSFORM(doc,SET '$.x' = 7) FROM samples", Oracle, "NATIVE_JSON_TRANSFORM");
        Assert.Contains("JSON_TRANSFORM(\"DOC\", SET '$.x' = :p0)", result.Sql);
        Assert.Single(result.Parameters);
    }

    [Theory]
    [InlineData("MAKE_REF", "items,7")]
    [InlineData("DATAOBJ_TO_PARTITION", "parts,1")]
    public void NativeOracleIdentifierAndBoundKey(string name, string args)
    {
        var query = $"SELECT {name}({args}) FROM dual";
        Assert.Single(Compile(query, Oracle, "NATIVE_"+name).Parameters);
        Assert.Throws<SqlCompilationException>(() => Compile(query, Oracle, ""));
    }

    [Fact]
    public void AnalyticMeasuresRequireTheirOwnHierarchy()
    {
        const string query = "SELECT value1 FROM ANALYTIC VIEW (USING av HIERARCHIES (h) ADD MEASURES (value1 AS (HIER_COUNT(HIER_MEMBER_SET(CURRENT MEMBER) WITHIN HIERARCHY h))))";
        const string flags = "NATIVE_HIER_COUNT ORACLE_ANALYTIC_VIEW";
        Assert.Contains("HIER_COUNT(HIER_MEMBER_SET(CURRENT MEMBER) WITHIN HIERARCHY \"H\")", Compile(query, Oracle, flags).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(query, Oracle, "NATIVE_HIER_COUNT"));
        Assert.Throws<SqlCompilationException>(() => Compile(query, Oracle, flags, Sqlite));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(query.Replace("HIERARCHY h", "HIERARCHY other"), Oracle));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(query.Replace("HIER_COUNT", "SYS_OP_PIVOT"), Oracle));
        Assert.Throws<SqlCompilationException>(() => Compile("SELECT HIER_COUNT(h) FROM samples", Oracle, flags));
    }

    [Fact]
    public void EndUserIdentityRequiresTheAttributeAndDeepSecProfile()
    {
        const string sql = "SELECT ORA_END_USER_CONTEXT.USERNAME FROM dual";
        const string flags = "NATIVE_ORA_END_USER_CONTEXT ORACLE_DEEP_SEC";
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, flags));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery("SELECT ORA_END_USER_CONTEXT('USERNAME') FROM dual", Oracle));
        var profile = new SqlProviderCapabilityProfile(Oracle, new Version(23,26,3), null, null,
            flags.Split(' ').ToDictionary(x => x, _ => "1"));
        var command = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, Oracle, profile), Oracle,
            new SqlPlanValidationContext("deep-sec"), new SqlExecutionPlanPolicy(), profile);
        Assert.Equal("SELECT ORA_END_USER_CONTEXT.USERNAME FROM \"DUAL\"", command.Sql);
    }

    [Fact]
    public void PatternVariablesMustMatchTheirDefinition()
    {
        const string sql = "SELECT observed FROM samples MATCH_RECOGNIZE (ORDER BY pos MEASURES NEXT(v) AS observed ALL ROWS PER MATCH PATTERN (A A) DEFINE A AS v > 0)";
        var result = Compile(sql, Oracle, "NATIVE_NEXT");
        Assert.Contains("NEXT(\"V\") AS \"OBSERVED\"", result.Sql);
        Assert.Single(result.Parameters);
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, ""));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(sql.Replace("DEFINE A", "DEFINE B"), Oracle));
    }
}
