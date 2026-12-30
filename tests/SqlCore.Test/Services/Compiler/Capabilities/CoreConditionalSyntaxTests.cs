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

    [Theory]
    [InlineData("SELECT v FROM t QUALIFY ROW_NUMBER() OVER (ORDER BY v) = 2", "QUALIFY", "QUALIFY ROW_NUMBER() OVER (ORDER BY \"V\") = :p0")]
    [InlineData("SELECT p.v FROM JSON_TABLE('[7]', '$[*]' COLUMNS (v NUMBER PATH '$')) p", "COLUMNS", "JSON_TABLE(:p0, '$[*]' COLUMNS")]
    [InlineData("SELECT p.cnt FROM GRAPH_TABLE (g MATCH (a) (-[e]->(b)){1,3} COLUMNS (BINDING_COUNT(b) AS cnt)) p", "BINDING_COUNT", "BINDING_COUNT(\"B\")")]
    [InlineData("SELECT t.column_value FROM s CROSS JOIN TABLE(POWERMULTISET(s.v)) t", "POWERMULTISET", "TABLE(POWERMULTISET(\"S\".\"V\"))")]
    [InlineData("SELECT v FROM t MODEL DIMENSION BY (k) MEASURES (v) RULES (v[2] = CV(k))", "CV", "RULES (\"V\"[2] = CV(\"K\"))")]
    [InlineData("SELECT SYS_CONNECT_BY_PATH(label,'/') FROM nodes START WITH id = 1 CONNECT BY PRIOR id = parentid", "SYS_CONNECT_BY_PATH", "START WITH \"ID\" = :p0 CONNECT BY PRIOR \"ID\" = \"PARENTID\"")]
    [InlineData("SELECT lhs SUBMULTISET OF rhs FROM bags", "SUBMULTISET", "\"LHS\" SUBMULTISET OF \"RHS\"")]
    [InlineData("SELECT v FROM t WHERE v COLLATE BINARY_CI = 'a'", "COLLATE", "\"V\" COLLATE BINARY_CI")]
    [InlineData("SELECT SDO_GEOM_MBR(geom).GET_WKT() FROM t", "SDO_GEOM_MBR", "SDO_GEOM_MBR(\"GEOM\").GET_WKT()")]
    [InlineData("SELECT SYS_DBURIGEN(t.id).GETURL() FROM t", "SYS_DBURIGEN", "SYS_DBURIGEN(\"T\".\"ID\").GETURL()")]
    public void OracleClausesRequireNativeTargetAndReviewedRelease(string sql, string name, string expected)
    {
        string flag = "NATIVE_" + name;
        Assert.Contains(expected, Compile(sql, Oracle, flag).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, ""));
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, flag, minor:25));
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, flag, Postgres));
    }

    [Theory]
    [InlineData("SELECT t.prediction FROM s CROSS JOIN TABLE(PREDICTION_SET(m USING x,z)) t", "PREDICTION_SET")]
    [InlineData("SELECT PREDICTION_BOUNDS(m USING x,z).UPPER FROM s", "PREDICTION_BOUNDS")]
    public void ModelOutputsNeedTheMiningProfile(string sql, string name)
    {
        var flag = "NATIVE_" + name;
        Assert.Contains(name + "(\"M\" USING \"X\", \"Z\")", Compile(sql, Oracle, flag+" ORACLE_MINING_MODEL").Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, flag));
        Assert.Throws<SqlCompilationException>(() => Compile(sql, Oracle, "ORACLE_MINING_MODEL"));
    }

    [Theory]
    [InlineData("VECTOR_RANDOM")]
    [InlineData("VECTOR_RANDOM_PER_ROW")]
    public void VectorDimensionsAreBoundedGrammarLiterals(string name)
    {
        var plan = Compile($"SELECT {name}(3) FROM t", Oracle, "NATIVE_"+name);
        Assert.Empty(plan.Parameters);
        Assert.Contains(name+"(3)",plan.Sql);
        foreach (var bad in new[] {"0","65536","'3'","v"})
            Assert.Throws<SqlCompilationException>(() => Compile($"SELECT {name}({bad}) FROM t", Oracle, "NATIVE_"+name));
    }

    [Theory]
    [InlineData("SELECT v FROM t MODEL DIMENSION BY (k) MEASURES (v) RULES (v[1] = CV(wrong))")]
    [InlineData("SELECT v FROM t MODEL DIMENSION BY (k) MEASURES (v) RULES (v[1] = PRESENTV(v[2],4,5))")]
    [InlineData("SELECT v FROM t QUALIFY ROW_NUMBER() OVER (ORDER BY v) = 0")]
    [InlineData("SELECT v COLLATE arbitrary FROM t")]
    [InlineData("SELECT SYS_DBURIGEN(t.id).OTHER() FROM t")]
    [InlineData("SELECT t.v FROM TABLE(SYS_OP_PIVOT(v)) t")]
    [InlineData("SELECT t.v FROM TABLE(POWERMULTISET_BY_CARDINALITY(v,0)) t")]
    [InlineData("SELECT p.cnt FROM GRAPH_TABLE (g MATCH (a) (-[e]->(b)){1,2} COLUMNS (BINDING_COUNT(a) AS cnt)) p")]
    public void UnsupportedClauseShapesAreRejected(string sql) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(sql,Oracle));

    [Fact]
    public void MiningCostUsesTheStoredMatrix()
    {
        const string flags = "NATIVE_PREDICTION_COST ORACLE_MINING_MODEL";
        const string query = "SELECT PREDICTION_COST(m COST MODEL USING x,z) FROM s";
        Assert.Equal("SELECT PREDICTION_COST(\"M\" COST MODEL USING \"X\", \"Z\") FROM \"S\"", Compile(query,Oracle,flags).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(query,Oracle,"NATIVE_PREDICTION_COST"));
        Assert.Throws<SqlCompilationException>(() => Compile(query.Replace(" COST MODEL",""),Oracle,flags));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(query.Replace("COST MODEL","COST x"),Oracle));
    }

    [Fact]
    public void OracleQualifyFollowsJoinsAndFilters()
    {
        const string query = "SELECT a.v FROM t a JOIN u b ON a.id = b.id WHERE b.v > 1 QUALIFY ROW_NUMBER() OVER (ORDER BY a.v) = 2";
        var result = Compile(query,Oracle,"NATIVE_QUALIFY");
        Assert.Contains("WHERE (\"B\".\"V\" > :p0) QUALIFY ROW_NUMBER() OVER (ORDER BY \"A\".\"V\") = :p1",result.Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(query,Oracle,""));
    }

    [Fact]
    public void HierarchyBooleanCannotBeUsedAsABareCall()
    {
        const string flags = "NATIVE_HIER_HAS_CHILDREN ORACLE_ANALYTIC_VIEW";
        const string query = "SELECT v FROM ANALYTIC VIEW (USING av HIERARCHIES (h) ADD MEASURES (v AS (CASE WHEN HIER_HAS_CHILDREN(CURRENT MEMBER WITHIN HIERARCHY h) THEN amt ELSE 0 END)))";
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery(
            query.Replace("CASE WHEN ", "").Replace(" THEN amt ELSE 0 END", ""), Oracle));
        Assert.Contains("HIER_HAS_CHILDREN(CURRENT MEMBER WITHIN HIERARCHY \"H\")", Compile(query,Oracle,flags).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile("SELECT HIER_HAS_CHILDREN(h) FROM av",Oracle,flags));
        Assert.Throws<SqlCompilationException>(() => Compile(query,Oracle,"NATIVE_HIER_HAS_CHILDREN"));
    }
}
