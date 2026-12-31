using System.Text.Json;
using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Capabilities;

public sealed class CoreNativeInventoryFixtureTests
{
    private static readonly HashSet<(SqlAgentToolType,string)> Excluded = ReadScope();

    private static HashSet<(SqlAgentToolType,string)> ReadScope()
    {
        using var stream = typeof(SqlCapabilityMatrix).Assembly.GetManifestResourceStream("HsSqlCore.Compiler.NativeScope.tsv")!;
        using var reader = new StreamReader(stream);
        reader.ReadLine();
        var result = new HashSet<(SqlAgentToolType,string)>();
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split('\t');
            if (fields[1] is "Internal" or "Unimplemented")
                foreach (var name in fields[3].Split(' '))
                    result.Add((Enum.Parse<SqlAgentToolType>(fields[0]), name.ToUpperInvariant()));
        }
        return result;
    }

    [Theory]
    [InlineData(SqlAgentToolType.Oracle, "SYS_OP_RANKM(k)")]
    [InlineData(SqlAgentToolType.Oracle, "sys_op_pivot(k)")]
    [InlineData(SqlAgentToolType.Oracle, "SYS_OP_GROUPING(k,1,1,k)")]
    [InlineData(SqlAgentToolType.Oracle, "SYS_XQRYVARGET()")]
    [InlineData(SqlAgentToolType.Oracle, "SYS_XMLLOCATOR_GETSVAL(a,b,c,d)")]
    [InlineData(SqlAgentToolType.Oracle, "SYS.SYS_XQRYVARGET()")]
    [InlineData(SqlAgentToolType.Oracle, "ABS(\"SYS_OP_RANKM\"(k))")]
    [InlineData(SqlAgentToolType.Postgres, "pg_catalog.int8inc_any(k,k)")]
    [InlineData(SqlAgentToolType.Postgres, "\"int8inc_any\"(k,k)")]
    public void ImplementationNamesCannotBypassThePolicy(SqlAgentToolType provider, string expression)
    {
        foreach (var version in new Version?[] { null, new(23,26,3), new(26,0) })
        {
            var flags = Excluded.Where(item => item.Item1==provider).ToDictionary(item => "NATIVE_"+item.Item2,_ => "1");
            var profile = new SqlProviderCapabilityProfile(provider,version,null,null,flags);
            var doc = SqlDocument.ParseQuery("SELECT "+expression+" FROM samples",provider,profile);
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(doc,provider,
                new SqlPlanValidationContext("scope"),new SqlExecutionPlanPolicy(),profile));
        }
    }

    [Theory]
    [InlineData("DATE_ADD", "DAY")]
    [InlineData("DATE_SUB", "YEAR_MONTH")]
    [InlineData("DATE_ADD", "SECOND_MICROSECOND")]
    public void MySqlDateIntervalKeepsUnitAndBindsOperands(string name, string unit)
    {
        const SqlAgentToolType mysql = SqlAgentToolType.MySQL;
        var expression = $"{name}('2026-01-31', INTERVAL '1' {unit.ToLowerInvariant()})";
        var command = Compile(expression, mysql, mysql);
        Assert.Contains(name + "(", command.Sql);
        Assert.Contains(", INTERVAL ", command.Sql);
        Assert.Contains(" " + unit + ")", command.Sql);
        Assert.Equal(2, command.Parameters.Length);
        Assert.DoesNotContain("2026-01-31", command.Sql);
        Assert.Throws<SqlCompilationException>(() => Compile(expression, mysql, SqlAgentToolType.Postgres));
    }

    [Theory]
    [InlineData("DATE_ADD(v, 1)")]
    [InlineData("DATE_SUB(v, INTERVAL 1)")]
    [InlineData("DATE_ADD(v, INTERVAL 1 DD)")]
    [InlineData("DATE_SUB(v, INTERVAL 1 'DAY')")]
    [InlineData("DATE_ADD(v, INTERVAL 1 DAY, v)")]
    public void MySqlIntervalRejectsInvalidSyntax(string expression) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery($"SELECT {expression}", SqlAgentToolType.MySQL));

    [Fact]
    public void MySqlLengthCountsBytes()
    {
        const SqlAgentToolType mysql = SqlAgentToolType.MySQL;
        Assert.Contains("OCTET_LENGTH(", Compile("LENGTH(v)", mysql, mysql).Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Compile("LENGTH(v)", mysql, SqlAgentToolType.Postgres));
    }

    [Theory]
    [InlineData("AES_ENCRYPT(v, 'fixture')")]
    [InlineData("AES_DECRYPT(v, 'fixture')")]
    [InlineData("ANY_VALUE(v)")]
    [InlineData("ROLES_GRAPHML()")]
    [InlineData("VALIDATE_PASSWORD_STRENGTH('fixture')")]
    [InlineData("CONNECTION_ID()")]
    [InlineData("SYSDATE()")]
    [InlineData("IS_FREE_LOCK('test')")]
    [InlineData("IS_USED_LOCK('test')")]
    [InlineData("RANDOM_BYTES(16)")]
    [InlineData("CURDATE()")]
    [InlineData("CURRENT_ROLE()")]
    [InlineData("FOUND_ROWS()")]
    [InlineData("ICU_VERSION()")]
    [InlineData("SESSION_USER()")]
    [InlineData("SYSTEM_USER()")]
    [InlineData("UUID()")]
    [InlineData("UUID_SHORT()")]
    [InlineData("VERSION()")]
    [InlineData("CURTIME()")]
    [InlineData("ISNULL(NULL)")]
    [InlineData("STATEMENT_DIGEST('SELECT 1')")]
    [InlineData("STATEMENT_DIGEST_TEXT('SELECT 1')")]
    [InlineData("LAST_INSERT_ID()")]
    [InlineData("PS_CURRENT_THREAD_ID()")]
    [InlineData("PS_THREAD_ID(CONNECTION_ID())")]
    public void MySqlNativeInformationAndScalarCalls(string expression)
    {
        const SqlAgentToolType mysql = SqlAgentToolType.MySQL;
        Assert.Contains(expression.Split('(')[0] + "(", Compile(expression, mysql, mysql).Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Compile(expression, mysql, SqlAgentToolType.Sqlite));
    }

    [Theory]
    [InlineData("AES_ENCRYPT(v)")]
    [InlineData("AES_DECRYPT(v,v,v,v,v,v,v)")]
    [InlineData("ANY_VALUE(v,v)")]
    [InlineData("ANY_VALUE(DISTINCT v)")]
    [InlineData("ROLES_GRAPHML(v)")]
    [InlineData("VALIDATE_PASSWORD_STRENGTH()")]
    [InlineData("LAST_INSERT_ID(1)")]
    [InlineData("SYSDATE(1)")]
    [InlineData("PS_THREAD_ID()")]
    [InlineData("ISNULL(v, v)")]
    [InlineData("UUID(1)")]
    public void MySqlRejectsUnmodeledOverloads(string expression) =>
        Assert.Throws<SqlCompilationException>(() => Compile(expression, SqlAgentToolType.MySQL, SqlAgentToolType.MySQL));

    [Fact]
    public void MySqlUnquoteRequiresIndependentProfiles()
    {
        const SqlAgentToolType mysql = SqlAgentToolType.MySQL;
        CompiledSqlCommand Run(SqlProviderCapabilityProfile? source, SqlProviderCapabilityProfile? target,
            string args = "v") =>
            SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery($"SELECT JSON_UNQUOTE({args}) FROM samples", mysql, source),
                mysql, new SqlPlanValidationContext("unquote"), new SqlExecutionPlanPolicy(), target);
        var profile = new SqlProviderCapabilityProfile(mysql, new Version(5, 7, 13));
        var old = new SqlProviderCapabilityProfile(mysql, new Version(5, 7, 12));
        Assert.Contains("JSON_UNQUOTE(", Run(profile, profile).Sql);
        Assert.Single(Run(profile, profile, "'\"abc\"'").Parameters);
        Assert.Throws<SqlCompilationException>(() => Run(null, profile));
        Assert.Throws<SqlCompilationException>(() => Run(profile, null));
        Assert.Throws<SqlCompilationException>(() => Run(old, profile));
        Assert.Throws<SqlCompilationException>(() => Run(profile, old));
        Assert.Throws<SqlCompilationException>(() => Run(profile, profile, ""));
        Assert.Throws<SqlCompilationException>(() => Run(profile, profile, "v,v"));
    }

    private static readonly SqlAgentToolType[] Providers = Enum.GetValues<SqlAgentToolType>();
    private static SqlProviderCapabilityProfile Profile(SqlAgentToolType provider) => new(provider,
        provider switch
        {
            SqlAgentToolType.Postgres => new Version(17, 0),
            SqlAgentToolType.MySQL => new Version(8, 4),
            SqlAgentToolType.Firebird => new Version(5, 0),
            SqlAgentToolType.MsSqlServer => new Version(16, 0),
            SqlAgentToolType.Oracle => new Version(26, 0),
            SqlAgentToolType.Sqlite => new Version(3, 50, 3),
            _ => throw new ArgumentOutOfRangeException(nameof(provider))
        }, null, null, provider == SqlAgentToolType.Sqlite
            ? new Dictionary<string, string> { ["SQLITE_ENABLE_MATH_FUNCTIONS"] = "1", ["SQLITE_ENABLE_FTS5"] = "1" }
            : null);

    [Fact]
    public void OraclePrepareTimeSyntaxPreservesOnlyReviewedKeywords()
    {
        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        Assert.Contains("USERENV('SESSIONID')", Compile("USERENV('sessionid')", oracle, oracle).Sql);
        Assert.Throws<SqlCompilationException>(() => Compile("USERENV(v)", oracle, oracle));
        Assert.Throws<SqlCompilationException>(() => Compile("USERENV('INVALID')", oracle, oracle));
        var command = Compile("CASE WHEN LNNVL(v = 2) THEN 1 ELSE 0 END", oracle, oracle);
        Assert.Contains("LNNVL(", command.Sql);
        Assert.DoesNotContain("LNNVL((", command.Sql);
        Assert.Equal(3, command.Parameters.Length);
    }

    [Theory]
    [InlineData("BIN_SHL_ROT")]
    [InlineData("BIN_SHR_ROT")]
    public void FirebirdRejectsRotationsAbsentFromServerGrammar(string name) =>
        Assert.Throws<SqlCompilationException>(() => Compile($"{name}(v, 1)", SqlAgentToolType.Firebird, SqlAgentToolType.Firebird));

    [Theory]
    [InlineData(SqlAgentToolType.Postgres)]
    [InlineData(SqlAgentToolType.Oracle)]
    public void OrderedSetRequiresOneWithinGroupKey(SqlAgentToolType provider)
    {
        var sql = Compile("PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v DESC)", provider, provider);
        Assert.Contains("WITHIN GROUP (ORDER BY", sql.Sql);
        Assert.Contains("DESC", sql.Sql);
        Assert.Single(sql.Parameters);
        foreach (var invalid in new[] { "PERCENTILE_CONT(0.5)", "PERCENTILE_DISC(0.5 ORDER BY v)",
                     "PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY v, v)" })
            Assert.Throws<SqlCompilationException>(() => Compile(invalid, provider, provider));
    }

    [Fact]
    public void LikelihoodOnlyEmitsBoundedDecimalProbability()
    {
        const SqlAgentToolType sqlite = SqlAgentToolType.Sqlite;
        var command = Compile("LIKELIHOOD('value', 0.25)", sqlite, sqlite);
        Assert.Single(command.Parameters);
        Assert.Contains(", 0.25)", command.Sql);
        foreach (var invalid in new[] { "v", "1.01", "-0.5", "'0.25'" })
            Assert.Throws<SqlCompilationException>(() => Compile($"LIKELIHOOD(v, {invalid})", sqlite, sqlite));
    }

    [Theory]
    [InlineData(SqlAgentToolType.Oracle, "SESSIONTIMEZONE")]
    [InlineData(SqlAgentToolType.Postgres, "SYSTEM_USER")]
    [InlineData(SqlAgentToolType.Postgres, "SESSION_USER")]
    [InlineData(SqlAgentToolType.Postgres, "CURRENT_USER")]
    public void BareValuesRejectParentheses(SqlAgentToolType provider, string name)
    {
        Assert.Contains("SELECT " + name + " FROM", Compile(name, provider, provider).Sql);
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery("SELECT " + name + "()", provider));
    }

    [Theory]
    [InlineData("RSA_ENCRYPT", "v KEY k", " KEY ")]
    [InlineData("RSA_DECRYPT", "v KEY k", " KEY ")]
    [InlineData("RSA_SIGN_HASH", "v KEY k", " KEY ")]
    [InlineData("RSA_VERIFY_HASH", "v SIGNATURE sig KEY k", " SIGNATURE ")]
    [InlineData("ENCRYPT", "v USING AES MODE CBC KEY k IV nonce", " USING AES MODE CBC KEY ")]
    [InlineData("DECRYPT", "v USING AES MODE CBC KEY k IV nonce", " IV ")]
    public void FirebirdNativeKeywordArguments(string name, string args, string clause)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Firebird;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(5, 0), null, null,
            new Dictionary<string, string> { ["NATIVE_" + name] = "1" });
        var document = SqlDocument.ParseQuery($"SELECT {name}({args}) FROM samples", provider);
        var result = SqlCoreFacade.CompileQuery(document, provider,
            new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), profile);
        Assert.Contains(clause, result.Sql);
        Assert.Contains(" KEY ", result.Sql);
    }

    [Theory]
    [InlineData("RSA_ENCRYPT(v USING k)")]
    [InlineData("RSA_VERIFY_HASH(v KEY k)")]
    [InlineData("ENCRYPT(v USING AES MODE CBC KEY k)")]
    [InlineData("DECRYPT(v USING bogus MODE CBC KEY k IV nonce)")]
    public void FirebirdRejectsMalformedNativeClauses(string expression) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery($"SELECT {expression} FROM samples", SqlAgentToolType.Firebird));

    [Theory]
    [InlineData("JSON_VALUE")]
    [InlineData("JSON_QUERY")]
    [InlineData("JSON_EXISTS")]
    public void OracleBindsDocumentAndKeepsLiteralPath(string name)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(23, 0), null, null,
            new Dictionary<string, string> { ["NATIVE_" + name] = "1" });
        var document = SqlDocument.ParseQuery($"SELECT {name}('[]', '$[0]') FROM dual", provider);
        var result = SqlCoreFacade.CompileQuery(document, provider,
            new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), profile);
        Assert.Contains("'$[0]'", result.Sql);
        Assert.DoesNotContain("'[]'", result.Sql);
        Assert.Single(result.Parameters);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "XMLEXISTS", "'/r' PASSING payload", " PASSING ")]
    [InlineData(SqlAgentToolType.Oracle, "TIME_BUCKET", "dt, bucketwidth, dt, 'START'", ", START)")]
    [InlineData(SqlAgentToolType.Oracle, "TIME_BUCKET", "dt, bucketwidth, dt, 'END'", ", END)")]
    public void NativeKeywordRendering(SqlAgentToolType provider, string name, string arguments, string expected)
    {
        var profile = new SqlProviderCapabilityProfile(provider, new Version(26, 0), null, null,
            new Dictionary<string, string> { ["NATIVE_" + name] = "1" });
        var input = SqlDocument.ParseQuery($"SELECT {name}({arguments}) FROM samples", provider);
        if (Excluded.Contains((provider,name)))
        {
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(input,provider,
                new SqlPlanValidationContext("inventory"),new SqlExecutionPlanPolicy(),profile));
            return;
        }
        var result = SqlCoreFacade.CompileQuery(input, provider, new SqlPlanValidationContext("inventory"),
            new SqlExecutionPlanPolicy(), profile);
        Assert.Contains(expected, result.Sql);
    }

    [Theory]
    [InlineData("SYS_XQ_ATOMCNVCHK", "'7',2,1", "('7', 2, 1)", 0)]
    [InlineData("SYS_XQ_ATOMCNVCHK", "'3',2,1", "('3', 2, 1)", 0)]
    [InlineData("SYS_OP_CSCONV", "'document','al32utf8','we8mswin1252'", ", 'AL32UTF8', 'WE8MSWIN1252')", 1)]
    [InlineData("XMLCAST", "'7' AS NUMBER", " AS NUMBER)", 1)]
    [InlineData("XMLCAST", "'hello' AS VARCHAR2(4000)", " AS VARCHAR2(4000))", 1)]
    [InlineData("XMLQUERY", "'/r/a' PASSING 'document' RETURNING CONTENT", "'/r/a' PASSING ", 1)]
    [InlineData("XMLQUERYVAL", "'/r/a' PASSING 'document' RETURNING CONTENT", "'/r/a' PASSING ", 1)]
    [InlineData("SYS_XQEXTRACT", "'document','/r/a'", ", '/r/a')", 1)]
    [InlineData("SYS_XQEXTRREF", "'document','/r/a'", ", '/r/a')", 1)]
    [InlineData("SYS_PXQEXTRACT", "'document','/r/a'", ", '/r/a')", 1)]
    [InlineData("SYS_XMLTRANSLATE", "'document','/r/a'", ", '/r/a')", 1)]
    [InlineData("SYS_XMLEXNSURI", "'document','/r/a'", ", '/r/a')", 1)]
    [InlineData("XMLQUERY", "'1 + 2'", "'1 + 2' RETURNING CONTENT)", 0)]
    [InlineData("XMLQUERY", "'''abc''' RETURNING CONTENT", "'''abc''' RETURNING CONTENT)", 0)]
    [InlineData("VALIDATE_CONVERSION", "'123' AS NUMBER", " AS NUMBER)", 1)]
    [InlineData("PHONIC_ENCODE", "DOUBLE_METAPHONE, 'smith'", "(DOUBLE_METAPHONE, ", 1)]
    [InlineData("FUZZY_MATCH", "LEVENSHTEIN, 'abc', 'def'", "(LEVENSHTEIN, ", 2)]
    public void OracleNativeKeywordsKeepDataBound(string name, string args, string expected, int count)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(23, 0), null, null,
            new Dictionary<string,string> { ["NATIVE_" + name] = "1" });
        var input = SqlDocument.ParseQuery($"SELECT {name}({args}) FROM dual", provider);
        if (Excluded.Contains((provider,name)))
        {
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(input,provider,
                new SqlPlanValidationContext("inventory"),new SqlExecutionPlanPolicy(),profile));
            return;
        }
        var command = SqlCoreFacade.CompileQuery(input, provider, new SqlPlanValidationContext("inventory"),
            new SqlExecutionPlanPolicy(), profile);
        Assert.Contains(expected, command.Sql);
        Assert.Equal(count, command.Parameters.Length);
    }

    [Theory]
    [InlineData("XMLSERIALIZE(CONTENT doc AS VARCHAR2(0) NO INDENT)")]
    [InlineData("XMLSERIALIZE(CONTENT doc AS VARCHAR2(4001) NO INDENT)")]
    [InlineData("XMLSERIALIZE(CONTENT doc AS VARCHAR2(n) NO INDENT)")]
    [InlineData("XMLSERIALIZE(CONTENT doc AS VARCHAR2(5) INDENT)")]
    [InlineData("XMLSERIALIZE(doc,5)")]
    [InlineData("XMLCAST(doc AS VARCHAR2(0))")]
    [InlineData("XMLCAST(doc AS VARCHAR2(4001))")]
    [InlineData("XMLCAST(doc AS VARCHAR2(n))")]
    [InlineData("XMLCAST(doc AS unknown_type)")]
    [InlineData("XMLQUERY('/r' PASSING doc)")]
    [InlineData("XMLQUERY('/r' PASSING doc RETURNING NUMBER)")]
    [InlineData("XMLQUERYVAL('/r' PASSING doc)")]
    [InlineData("XMLQUERYVAL('/r',doc)")]
    [InlineData("XMLQUERYVAL('/r' PASSING doc RETURNING NUMBER)")]
    public void OracleRejectsMalformedXmlGrammar(string expr) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery("SELECT " + expr + " FROM samples", SqlAgentToolType.Oracle));

    [Theory]
    [InlineData("SYS_OP_CSCONV(v,'AL32UTF8',charset_column)")]
    [InlineData("SYS_OP_CSCONV(v,'AL32UTF8','not-a-character-set')")]
    [InlineData("SYS_OP_KEY_VECTOR_SUCCEEDED(1,1)")]
    [InlineData("SYS_OP_KEY_VECTOR_CREATE(1) JOIN KEYS (k) GROUPING KEYS (k)")]
    [InlineData("SYS_OP_KEY_VECTOR_USE(1) INNER JOIN KEYS (k)")]
    [InlineData("SYS_OPTXICMP(a,b,0)")]
    [InlineData("SYS_OPTXICMP(a,b,1)")]
    [InlineData("SYS_XMLCONV(v,3,8,0,0,flag)")]
    [InlineData("SYS_XMLCONV(v,3,8,0,0,182)")]
    [InlineData("JSON_TEXTCONTAINS2(v,pathval,'term')")]
    [InlineData("JSON_TEXTCONTAINS2(v,pathval,'term',1)")]
    [InlineData("JSON_TEXTCONTAINS2(v,'$.a','term',labelval)")]
    [InlineData("SYS_XQ_ATOMCNVCHK(v,2,flag)")]
    [InlineData("SYS_XQ_ATOMCNVCHK(v,2,1)")]
    [InlineData("SYS_XQ_ATOMCNVCHK('12',2,1)")]
    [InlineData("SYS_XQ_ATOMCNVCHK('a',2,1)")]
    [InlineData("SYS_XQ_ATOMCNVCHK('''',2,1)")]
    [InlineData("SYS_XQ_ATOMCNVCHK(v,3,1)")]
    [InlineData("SYS_XQ_ATOMCNVCHK(v,2,0)")]
    [InlineData("SYS_OP_COUNTCHG(rid,0)")]
    [InlineData("XMLQUERY(path_column PASSING doc RETURNING CONTENT)")]
    [InlineData("XMLCAST(doc,'VARCHAR2(10) EXTRA')")]
    [InlineData("SYS_XQEXTRREF(doc,path_column)")]
    [InlineData("XMLQUERYVAL(path_column PASSING doc RETURNING CONTENT)")]
    public void OracleRejectsUnverifiedSyntaxOperands(string expr)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(23,26), null, null,
            new Dictionary<string,string> { ["NATIVE_" + expr.Split('(')[0]] = "1" });
        var input = SqlDocument.ParseQuery($"SELECT {expr} FROM samples", provider);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(input, provider,
            new SqlPlanValidationContext("native"),new SqlExecutionPlanPolicy(), profile));
    }

    [Fact]
    public void OracleJsonPredicatesKeepDataBoundAndOnlyInlineThePath()
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(23,26));
        CompiledSqlCommand CompilePredicate(string sql) =>
            SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql,provider,profile),provider,
                new SqlPlanValidationContext("oracle-predicate"),new SqlExecutionPlanPolicy(),profile);
        var query = CompilePredicate("SELECT v FROM samples WHERE 'bad' IS NOT JSON STRICT AND JSON_TEXTCONTAINS(v,'$.a','needle')");
        Assert.Contains("IS JSON STRICT", query.Sql);
        Assert.Contains("NOT", query.Sql);
        Assert.Contains("'$.a'", query.Sql);
        Assert.DoesNotContain("needle", query.Sql);
        Assert.DoesNotContain("bad", query.Sql);
        Assert.Equal(2, query.Parameters.Length);
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery("SELECT v FROM samples WHERE v IS JSON LAX",provider));
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery("SELECT IS_JSON_STRICT(v) FROM samples",provider));
        Assert.Throws<SqlCompilationException>(() => CompilePredicate("SELECT v FROM samples WHERE JSON_TEXTCONTAINS(v,pathval,'text')"));
        Assert.Throws<SqlCompilationException>(() => CompilePredicate("SELECT ROLLUP(v) FROM samples"));
        Assert.Throws<SqlCompilationException>(() => CompilePredicate("SELECT COUNT(*) FROM samples GROUP BY ROLLUP(v,k)"));
    }

    [Theory]
    [InlineData("ORA_IS_COLUMN_AUTHORIZED(t.k)", "ORA_IS_COLUMN_AUTHORIZED(\"T\".\"K\")")]
    [InlineData("ORA_IS_COLUMN_AUTHORIZED(k,'SELECT')", "ORA_IS_COLUMN_AUTHORIZED(\"K\", 'SELECT')")]
    [InlineData("ORA_CHECK_DATA_PRIVILEGE(t,'SELECT')", "ORA_CHECK_DATA_PRIVILEGE(\"T\", 'SELECT')")]
    [InlineData("ORA_CHECK_DATA_PRIVILEGE(t,'SELECT',k)", "ORA_CHECK_DATA_PRIVILEGE(\"T\", 'SELECT', \"K\")")]
    [InlineData("SYS_GET_ACLIDS(t)", "SYS_GET_ACLIDS(\"T\")")]
    [InlineData("SYS_GET_ACLIDS(t,'SELECT')", "SYS_GET_ACLIDS(\"T\", 'SELECT')")]
    [InlineData("SYS_GET_COL_ACLIDS(t,masked)", "SYS_GET_COL_ACLIDS(\"T\", \"MASKED\")")]
    [InlineData("SYS_GET_COL_ACLIDS(t,t.masked)", "SYS_GET_COL_ACLIDS(\"T\", \"T\".\"MASKED\")")]
    public void OracleDeepSecRequiresExplicitVersionAndAuthorization(string expression, string sql)
    {
        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        var settings = new Dictionary<string,string> { ["NATIVE_" + expression.Split('(')[0]] = "1" };
        CompiledSqlCommand Compile(Version v)
        {
            var profile = new SqlProviderCapabilityProfile(oracle,v,null,null,settings);
            return SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery($"SELECT {expression} FROM samples t",oracle,profile),
                oracle,new SqlPlanValidationContext("access"),new SqlExecutionPlanPolicy(),profile);
        }
        Assert.Throws<SqlCompilationException>(() => Compile(new Version(23,26,3)));
        settings["ORACLE_DEEP_SEC"]="1";
        Assert.Throws<SqlCompilationException>(() => Compile(new Version(23,26,1)));
        if (Excluded.Contains((oracle,expression.Split('(')[0])))
        {
            Assert.Throws<SqlCompilationException>(() => Compile(new Version(23,26,3)));
            return;
        }
        var query=Compile(new Version(23,26,3));
        Assert.Contains(sql,query.Sql);
        Assert.Empty(query.Parameters);
    }

    [Theory]
    [InlineData("ORA_IS_COLUMN_AUTHORIZED(t.k+1)")]
    [InlineData("ORA_IS_COLUMN_AUTHORIZED(k,priv)")]
    [InlineData("ORA_IS_COLUMN_AUTHORIZED(k,'DELETE')")]
    [InlineData("ORA_CHECK_DATA_PRIVILEGE('t','SELECT')")]
    [InlineData("ORA_CHECK_DATA_PRIVILEGE(t,'SELECT','k')")]
    [InlineData("SYS_GET_ACLIDS('t')")]
    [InlineData("SYS_GET_ACLIDS(t,priv)")]
    [InlineData("SYS_GET_ACLIDS(t,'UPDATE')")]
    [InlineData("SYS_GET_COL_ACLIDS(t,'masked')")]
    [InlineData("SYS_GET_COL_ACLIDS(t,k+1)")]
    [InlineData("SYS_GET_COL_ACLIDS(t,'SELECT',k)")]
    public void OracleDeepSecRejectsExpressionsAndNonSelectPrivileges(string expression)
    {
        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(oracle,new Version(23,26,3),null,null,
            new Dictionary<string,string> { ["NATIVE_" + expression.Split('(')[0]]="1", ["ORACLE_DEEP_SEC"]="1" });
        var input=SqlDocument.ParseQuery($"SELECT {expression} FROM samples t",oracle,profile);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(input,oracle,
            new SqlPlanValidationContext("access"),new SqlExecutionPlanPolicy(),profile));
    }

    [Fact]
    public void OraclePrivateTextSearchCannotBeOptedIn()
    {
        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(oracle,new Version(23,26),null,null,
            new Dictionary<string,string> { ["NATIVE_JSON_TEXTCONTAINS2"]="1" });
        var input = "SELECT COUNT(*) FROM replay_physical p WHERE JSON_TEXTCONTAINS2(p.jval,'$.a','abc')=1";
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,oracle,profile),
            oracle,new SqlPlanValidationContext("native-text"),new SqlExecutionPlanPolicy(),profile));
    }

    public static IEnumerable<object[]> NativeOracleStatements()
    {
        using var resource = typeof(CoreNativeInventoryFixtureTests).Assembly
            .GetManifestResourceStream("SqlCore.Test.NativeInventory.oracle-execution.json")!;
        using var cases = JsonDocument.Parse(resource);
        foreach (var item in cases.RootElement.EnumerateObject())
            if (item.Value.TryGetProperty("verifyQuery",out var enable))
                yield return [item.Value.GetProperty("sql").GetString()!,
                    enable.EnumerateArray().Select(v => v.GetString()!).ToArray()];
    }

    [Theory]
    [MemberData(nameof(NativeOracleStatements))]
    public void NativeOracleStatementsRequireEveryNamedOperation(string input, string[] enable)
    {
        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        CompiledSqlCommand Run(IEnumerable<string> functions)
        {
            var settings = functions.ToDictionary(n => "NATIVE_"+n,_ => "1");
            var profile = new SqlProviderCapabilityProfile(oracle,new Version(23,26),null,null,settings);
            return SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,oracle,profile),oracle,
                new SqlPlanValidationContext("oracle-grammar"),new SqlExecutionPlanPolicy(),profile);
        }
        if (enable.Any(fn => Excluded.Contains((oracle,fn))))
        {
            Assert.Throws<SqlCompilationException>(() => Run(enable));
            return;
        }
        var cmd = Run(enable);
        foreach (var fn in enable)
        {
            Assert.Contains(fn+"(", cmd.Sql);
            Assert.Throws<SqlCompilationException>(() => Run(enable.Where(f => f != fn)));
        }
        Assert.DoesNotContain("CORE_INVENTORY_",cmd.Sql);
        Assert.DoesNotContain("missingword",cmd.Sql);
        Assert.DoesNotContain("2024-02-29",cmd.Sql);
        foreach (var token in new[] { "(STRICT)", " JOIN KEYS ", " GROUPING KEYS ", " LOAD KEYS ", " LOAD (0 NUMBER)" })
            if (input.Contains(token)) Assert.Contains(token,cmd.Sql);
    }

    [Theory]
    [InlineData("JSON_COMPARE(a,b,(LOOSE))")]
    [InlineData("JSON_CHECK(v,,)")]
    [InlineData("SYS_OP_KEY_VECTOR_CREATE(1,k,k)")]
    [InlineData("SYS_OP_KEY_VECTOR_CREATE(1) JOIN KEYS (k)")]
    [InlineData("SYS_OP_KEY_VECTOR_USE(1) JOIN KEYS (k)")]
    [InlineData("SYS_OP_KEY_VECTOR_PAYLOAD(1) JOIN KEYS (k) LOAD (1 NUMBER)")]
    [InlineData("SYS_OP_KEY_VECTOR_PAYLOAD(1) JOIN KEYS (k) LOAD (0 OTHER)")]
    public void InvalidOracleOptionsAreRejectedAtParseTime(string expression) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery("SELECT "+expression+" FROM samples",SqlAgentToolType.Oracle));

    public static IEnumerable<object[]> OraclePublicQueries()
    {
        using var resource = typeof(CoreNativeInventoryFixtureTests).Assembly
            .GetManifestResourceStream("SqlCore.Test.NativeInventory.oracle-public.json")!;
        using var doc = JsonDocument.Parse(resource);
        foreach (var item in doc.RootElement.EnumerateObject())
            yield return [item.Name, item.Value.GetProperty("input").GetString()!,
                item.Value.GetProperty("enable").EnumerateArray().Select(fn => fn.GetString()!).ToArray()];
    }

    [Theory]
    [MemberData(nameof(OraclePublicQueries))]
    public void OraclePublicQueryCompilesWithoutTheUnavailableFunction(string name, string input, string[] enable)
    {
        const SqlAgentToolType oracle = SqlAgentToolType.Oracle;
        var settings = enable.ToDictionary(fn => "NATIVE_"+fn, _ => "1");
        var profile = new SqlProviderCapabilityProfile(oracle,new Version(23,26),null,null,settings);
        // Two historical workarounds themselves invoked private helpers.
        if (enable.Any(fn => Excluded.Contains((oracle,fn))))
        {
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(
                SqlDocument.ParseQuery(input,oracle,profile),oracle,
                new SqlPlanValidationContext("oracle-public"),new SqlExecutionPlanPolicy(),profile));
            return;
        }
        var command = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,oracle,profile),oracle,
            new SqlPlanValidationContext("oracle-public"),new SqlExecutionPlanPolicy(),profile);
        Assert.DoesNotContain(name+"(",command.Sql,StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CORE_INVENTORY_",command.Sql);
        foreach (var fn in enable) Assert.Contains(fn+"(",command.Sql);
    }

    public static IEnumerable<object[]> InventoryProbes()
    {
        using var stream = typeof(CoreNativeInventoryFixtureTests).Assembly
            .GetManifestResourceStream("SqlCore.Test.NativeInventory.assessments.jsonl")!;
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            using var row = JsonDocument.Parse(line);
            var root = row.RootElement;
            var provider = Enum.Parse<SqlAgentToolType>(root.GetProperty("provider").GetString()!);
            var name = root.GetProperty("id").GetString()!["function.".Length..].ToUpperInvariant();
            foreach (var probe in root.GetProperty("probes").EnumerateArray())
            {
                var sql = probe.GetProperty("sql").GetString()!;
                // Historical scalar probes predate the analytic contract.
                if (provider == SqlAgentToolType.Oracle && name == "RATIO_TO_REPORT")
                    sql = "SELECT RATIO_TO_REPORT(v) OVER (PARTITION BY k) FROM samples";
                yield return new object[] { provider, name, sql };
            }
        }
    }

    [Theory]
    [MemberData(nameof(InventoryProbes))]
    public void InventoryProbeRequiresExplicitTargetSupport(SqlAgentToolType provider, string name, string sql)
    {
        var document = SqlDocument.ParseQuery(sql, provider);
        CompiledSqlCommand CompileWith(SqlAgentToolType target, string setting) =>
            SqlCoreFacade.CompileQuery(document, target, new SqlPlanValidationContext("inventory"),
                new SqlExecutionPlanPolicy(), new SqlProviderCapabilityProfile(target, new Version(26, 0),
                    null, null, target == SqlAgentToolType.Sqlite && name == "SOUNDEX"
                        ? new Dictionary<string, string> { [setting] = "1", ["SQLITE_SOUNDEX"] = "1" }
                        : new Dictionary<string, string> { [setting] = "1" }));

        var key = "NATIVE_" + name;
        Assert.Throws<SqlCompilationException>(() => CompileWith(provider, "NATIVE_UNRELATED"));
        Assert.Throws<SqlCompilationException>(() => CompileWith(SqlAgentToolType.MsSqlServer, key));
        if (Excluded.Contains((provider,name)) || (provider==SqlAgentToolType.Oracle && name=="HIER_HAS_CHILDREN"))
        {
            Assert.Throws<SqlCompilationException>(() => CompileWith(provider, key));
            return;
        }
        var command = CompileWith(provider, key);
        Assert.Contains(name + "(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("CORE_INVENTORY_", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Oracle, "SYS_OP_COUNTCHG(rid, 1)", "SYS_OP_COUNTCHG", 23, 26)]
    [InlineData(SqlAgentToolType.Oracle, "VECTOR_ORIGIN(3, FLOAT32)", "VECTOR_ORIGIN", 23, 26)]
    [InlineData(SqlAgentToolType.Oracle, "SYS_XMLI_LOC_ISTEXT(locval, pathval)", "SYS_XMLI_LOC_ISTEXT", 23, 26)]
    [InlineData(SqlAgentToolType.Oracle, "AV_AGGREGATE(amt)", "AV_AGGREGATE", 23, 26)]
    public void OracleReviewedOverloadsKeepGrammarTokens(SqlAgentToolType provider, string expression,
        string name, int major, int minor)
    {
        var profile = new SqlProviderCapabilityProfile(provider, new Version(major,minor), null, null,
            new Dictionary<string,string> { ["NATIVE_" + name] = "1" });
        var input = SqlDocument.ParseQuery($"SELECT {expression} FROM samples", provider);
        if (Excluded.Contains((provider,name)))
        {
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(input,provider,
                new SqlPlanValidationContext("inventory"),new SqlExecutionPlanPolicy(),profile));
            return;
        }
        var result = SqlCoreFacade.CompileQuery(input, provider, new SqlPlanValidationContext("native"),
            new SqlExecutionPlanPolicy(), profile);
        Assert.Contains(expression.ToUpperInvariant(),result.Sql.Replace("\"","").ToUpperInvariant());
        Assert.Empty(result.Parameters);
        Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, provider));
    }

    [Theory]
    [InlineData("v, FLOAT32")]
    [InlineData("0, FLOAT32")]
    [InlineData("65536, FLOAT32")]
    [InlineData("3, 'FLOAT32'")]
    [InlineData("3, bogus")]
    [InlineData("3, s.FLOAT64")]
    [InlineData("3, \"FLOAT32\"")]
    public void OracleRejectsInvalidOriginSyntax(string args)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(23,26), null, null,
            new Dictionary<string,string> { ["NATIVE_VECTOR_ORIGIN"] = "1" });
        var input = SqlDocument.ParseQuery($"SELECT VECTOR_ORIGIN({args}) FROM samples s", provider);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(input, provider,
            new SqlPlanValidationContext("native"),new SqlExecutionPlanPolicy(), profile));
    }

    public static IEnumerable<object[]> RejectedReleaseInputs()
    {
        var assembly = typeof(CoreNativeInventoryFixtureTests).Assembly;
        using var plans = JsonDocument.Parse(assembly.GetManifestResourceStream("SqlCore.Test.NativeInventory.recovery.json")!);
        using var fixtures = JsonDocument.Parse(assembly.GetManifestResourceStream("SqlCore.Test.NativeInventory.replay.json")!);
        foreach (var engine in plans.RootElement.EnumerateObject())
        {
            var provider = Enum.Parse<SqlAgentToolType>(engine.Name);
            foreach (var item in engine.Value.EnumerateObject())
            {
                if (item.Value.TryGetProperty("Guard",out var guard) && guard.GetBoolean())
                    yield return [provider,item.Name,fixtures.RootElement.GetProperty(engine.Name)
                        .GetProperty(item.Name).GetProperty("Sql").GetString()!,
                        item.Value.TryGetProperty("VerifiedArity", out var arity) ? arity.GetInt32() : 0];
            }
        }
    }

    [Theory]
    [MemberData(nameof(RejectedReleaseInputs))]
    public void ObservedReleaseRejectsInvalidScalarEvenWithOptIn(SqlAgentToolType provider,string name,string sql,int verifiedArity)
    {
        var version = provider == SqlAgentToolType.Oracle ? new Version(23,26,3) : Profile(provider).ServerVersion!;
        var settings = new Dictionary<string,string> { ["NATIVE_"+name.ToUpperInvariant()]="1" };
        var profile = new SqlProviderCapabilityProfile(provider,version,null,null,settings);
        var entry = Assert.Single(SqlCapabilityMatrix.ForProvider(provider,profile).Capabilities,
            c => c.Id == "function."+name);
        if (Excluded.Contains((provider,name.ToUpperInvariant())))
        {
            Assert.Equal(SqlCapabilityStatus.Rejected,entry.Status);
            Assert.Contains(name,entry.Detail,StringComparison.OrdinalIgnoreCase);
            var rejected = SqlDocument.ParseQuery(sql,provider);
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(rejected,provider,
                new SqlPlanValidationContext("inventory"),new SqlExecutionPlanPolicy(),profile));
            return;
        }
        bool keyVector = provider == SqlAgentToolType.Oracle && name.StartsWith("sys_op_key_vector_",StringComparison.Ordinal);
        bool nativeQuery = provider == SqlAgentToolType.Oracle &&
            NativeOracleStatements().Any(args => ((string[])args[1]).Contains(name.ToUpperInvariant()));
        Assert.Equal(verifiedArity > 0 || nativeQuery ? SqlCapabilityStatus.Supported : SqlCapabilityStatus.Rejected,entry.Status);
        if (keyVector) Assert.Contains("grouped key vector",entry.Detail);
        Assert.Contains(name,entry.Detail,StringComparison.OrdinalIgnoreCase);
        if (verifiedArity > 0)
        {
            Assert.Equal(SqlAgentToolType.Oracle,provider);
            Assert.Contains($"argument counts {verifiedArity}.",entry.Detail);
            var expression = name.ToUpperInvariant()+"("+string.Join(",",Enumerable.Range(1,verifiedArity).Select(i=>"c"+i))+")";
            var valid = SqlDocument.ParseQuery($"SELECT {expression} FROM samples",provider);
            var command = SqlCoreFacade.CompileQuery(valid,provider,new SqlPlanValidationContext("native"),
                new SqlExecutionPlanPolicy(),profile);
            Assert.Contains(expression.ToUpperInvariant(),command.Sql.Replace("\"","").Replace(", ",",").ToUpperInvariant());
            Assert.Throws<SqlCompilationException>(() => Compile(expression,provider,provider));
        }
        var document = SqlDocument.ParseQuery(sql,provider);
        CompiledSqlCommand Run(SqlProviderCapabilityProfile target) => SqlCoreFacade.CompileQuery(document, provider,
            new SqlPlanValidationContext("native"), new SqlExecutionPlanPolicy(), target);
        var rejection = Assert.Throws<SqlCompilationException>(() => Run(profile));
        if (verifiedArity > 0) Assert.Contains("no verified Oracle 23.26 signature for this argument count",rejection.Message);
        if (name == "soundex" || name.StartsWith("ora_dst_",StringComparison.Ordinal))
        {
            settings[name == "soundex" ? "SQLITE_SOUNDEX" : "ORACLE_DST_PREPARE"] = "1";
            if (name == "ora_dst_convert")
            {
                Assert.Throws<SqlCompilationException>(() => Run(new SqlProviderCapabilityProfile(provider,version,null,null,settings)));
                settings.Remove("ORACLE_DST_PREPARE");
                settings["ORACLE_DST_UPGRADE"] = "1";
            }
            Assert.Contains(name+"(",Run(new SqlProviderCapabilityProfile(provider,version,null,null,settings)).Sql,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    public static IEnumerable<object[]> ReviewedReplayInputs()
    {
        using var stream = typeof(CoreNativeInventoryFixtureTests).Assembly
            .GetManifestResourceStream("SqlCore.Test.NativeInventory.replay.json")!;
        using var fixtures = JsonDocument.Parse(stream);
        foreach (var engine in fixtures.RootElement.EnumerateObject())
        {
            var provider = Enum.Parse<SqlAgentToolType>(engine.Name);
            foreach (var item in engine.Value.EnumerateObject())
            {
                if (item.Value.TryGetProperty("Mode", out _) || item.Value.TryGetProperty("ExpectedError", out _) ||
                    item.Name is "pg_nextoid" or "pg_wal_summary_contents" or "spg_poly_quad_compress" or
                        "sqlite_log" or "geopoly_debug" or "ora_partition_validation" or "json_id")
                    yield return [provider, item.Name.ToUpperInvariant(), item.Value.GetProperty("Sql").GetString()!];
            }
        }
    }

    [Theory]
    [MemberData(nameof(ReviewedReplayInputs))]
    public void ReviewedReplayRequiresTheNamedOptIn(SqlAgentToolType provider, string name, string sql) =>
        InventoryProbeRequiresExplicitTargetSupport(provider, name, sql);

    [Theory]
    [InlineData(SqlAgentToolType.Oracle, "SYS_XMLCONTAINS", 2)]
    [InlineData(SqlAgentToolType.Oracle, "SYS_MKXMLATTR", 3)]
    [InlineData(SqlAgentToolType.Oracle, "SYS_OP_XPTHATG", 3)]
    [InlineData(SqlAgentToolType.Oracle, "ORA_CHECK_ACL", 2)]
    [InlineData(SqlAgentToolType.Oracle, "JSON_PROJECTPATHS", 2)]
    [InlineData(SqlAgentToolType.Oracle, "SYS_EXTRACT_PK_COL_FROM_OID", 3)]
    [InlineData(SqlAgentToolType.Oracle, "SYS_OP_MAKEOID", 2)]
    [InlineData(SqlAgentToolType.Postgres, "RANDOM_NORMAL", 0)]
    [InlineData(SqlAgentToolType.Postgres, "RANDOM_NORMAL", 1)]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_PATH_QUERY", 2)]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_PATH_QUERY", 3)]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_PATH_QUERY_TZ", 2)]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_PATH_QUERY_TZ", 3)]
    [InlineData(SqlAgentToolType.Postgres, "JSON_POPULATE_RECORD", 2)]
    [InlineData(SqlAgentToolType.Postgres, "JSON_POPULATE_RECORDSET", 2)]
    [InlineData(SqlAgentToolType.Sqlite, "HIGHLIGHT", 4)]
    [InlineData(SqlAgentToolType.Sqlite, "SNIPPET", 4)]
    [InlineData(SqlAgentToolType.Sqlite, "SNIPPET", 5)]
    [InlineData(SqlAgentToolType.Sqlite, "SNIPPET", 6)]
    [InlineData(SqlAgentToolType.Oracle, "APPENDCHILDXML", 3)]
    [InlineData(SqlAgentToolType.Oracle, "APPENDCHILDXML", 4)]
    [InlineData(SqlAgentToolType.Oracle, "DELETEXML", 2)]
    [InlineData(SqlAgentToolType.Oracle, "DELETEXML", 3)]
    [InlineData(SqlAgentToolType.Oracle, "EXISTSNODE", 2)]
    [InlineData(SqlAgentToolType.Oracle, "EXISTSNODE", 3)]
    [InlineData(SqlAgentToolType.Oracle, "EXTRACTVALUE", 2)]
    [InlineData(SqlAgentToolType.Oracle, "EXTRACTVALUE", 3)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTCHILDXML", 4)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTCHILDXML", 5)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTCHILDXMLAFTER", 4)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTCHILDXMLAFTER", 5)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTCHILDXMLBEFORE", 4)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTCHILDXMLBEFORE", 5)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTXMLAFTER", 3)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTXMLAFTER", 4)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTXMLBEFORE", 3)]
    [InlineData(SqlAgentToolType.Oracle, "INSERTXMLBEFORE", 4)]
    [InlineData(SqlAgentToolType.Oracle, "UPDATEXML", 3)]
    [InlineData(SqlAgentToolType.Oracle, "UPDATEXML", 4)]
    [InlineData(SqlAgentToolType.Oracle, "XMLTRANSFORM", 2)]
    [InlineData(SqlAgentToolType.Oracle, "XMLPATCH", 2)]
    [InlineData(SqlAgentToolType.Postgres, "PG_LOGICAL_SLOT_PEEK_CHANGES", 3)]
    [InlineData(SqlAgentToolType.Postgres, "PG_LOGICAL_SLOT_PEEK_BINARY_CHANGES", 3)]
    [InlineData(SqlAgentToolType.Oracle, "XMLTRANSFORMBLOB", 2)]
    [InlineData(SqlAgentToolType.Oracle, "EXTRACTCLOBXML", 2)]
    [InlineData(SqlAgentToolType.Oracle, "CORR_K", 2)]
    [InlineData(SqlAgentToolType.Oracle, "CORR_S", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_CROSSTAB", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_KS_TEST", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_ONE_WAY_ANOVA", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_T_TEST_ONE", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_T_TEST_PAIRED", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_WSR_TEST", 2)]
    [InlineData(SqlAgentToolType.Oracle, "XMLISVALID", 1)]
    [InlineData(SqlAgentToolType.Oracle, "XMLISVALID", 2)]
    [InlineData(SqlAgentToolType.Oracle, "JSON_EXISTS", 2)]
    [InlineData(SqlAgentToolType.Oracle, "JSON_QUERY", 2)]
    [InlineData(SqlAgentToolType.Oracle, "JSON_VALUE", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_BINOMIAL_TEST", 3)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_F_TEST", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_F_TEST", 3)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_MW_TEST", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_MW_TEST", 3)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_T_TEST_INDEP", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_T_TEST_INDEP", 3)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_T_TEST_INDEPU", 2)]
    [InlineData(SqlAgentToolType.Oracle, "STATS_T_TEST_INDEPU", 3)]
    public void InventoryAdditionalCallShapes(SqlAgentToolType provider, string name, int count)
    {
        var args = string.Join(", ", Enumerable.Repeat("v", count));
        InventoryProbeRequiresExplicitTargetSupport(provider, name, $"SELECT {name}({args}) FROM samples");
    }

    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "CURRENT_SETTING", "v, v, v")]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_PATH_QUERY", "v")]
    [InlineData(SqlAgentToolType.Oracle, "JSON_VALUE", "v")]
    [InlineData(SqlAgentToolType.Sqlite, "HIGHLIGHT", "v, v, v, v, v")]
    [InlineData(SqlAgentToolType.Firebird, "RSA_PUBLIC", "v, v")]
    public void InventorySettingDoesNotAuthorizeOtherArities(SqlAgentToolType provider, string name, string args)
    {
        var profile = new SqlProviderCapabilityProfile(provider, new Version(26, 0), null, null,
            new Dictionary<string, string> { ["NATIVE_" + name] = "1" });
        var document = SqlDocument.ParseQuery($"SELECT {name}({args}) FROM samples", provider);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(document, provider,
            new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), profile));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" OVER (ORDER BY k)")]
    [InlineData(" OVER (PARTITION BY k ORDER BY v ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW)")]
    public void OracleRatioRequiresPartitionOnlyWindow(string suffix)
    {
        const SqlAgentToolType provider = SqlAgentToolType.Oracle;
        var profile = new SqlProviderCapabilityProfile(provider, new Version(23, 0), null, null,
            new Dictionary<string, string> { ["NATIVE_RATIO_TO_REPORT"] = "1" });
        var document = SqlDocument.ParseQuery($"SELECT RATIO_TO_REPORT(v){suffix} FROM samples", provider);
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(document, provider,
            new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), profile));
    }

    public static IEnumerable<object[]> TranslatedForms()
    {
        using var stream = typeof(CoreNativeInventoryFixtureTests).Assembly
            .GetManifestResourceStream("SqlCore.Test.NativeInventory.translated.json")!;
        using var forms = JsonDocument.Parse(stream);
        foreach (var provider in forms.RootElement.EnumerateObject())
            foreach (var entry in provider.Value.EnumerateObject())
                yield return [Enum.Parse<SqlAgentToolType>(provider.Name), entry.Value[0].GetString()!];
    }

    [Theory]
    [MemberData(nameof(TranslatedForms))]
    public void LiveInventoryInputsCompileOffline(SqlAgentToolType provider, string sql)
    {
        var profile = Profile(provider);
        var command = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(sql, provider, profile), provider,
            new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), profile);
        Assert.False(string.IsNullOrWhiteSpace(command.Sql));
    }

    [Theory]
    [InlineData("FIRST_DAY(OF DAY FROM v)")]
    [InlineData("LAST_DAY(v)")]
    [InlineData("HASH(v USING SHA256)")]
    [InlineData("CRYPT_HASH(v USING CRC32)")]
    [InlineData("CRYPT_HASH(v USING 'SHA256')")]
    public void InvalidFirebirdKeywordsAreRejected(string expression) =>
        Assert.Throws<SqlParseException>(() => SqlDocument.ParseQuery($"SELECT {expression} FROM samples", SqlAgentToolType.Firebird));

    [Theory]
    [InlineData("FORMAT('%s', v)", 38)]
    [InlineData("STRING_AGG(v, ',')", 44)]
    public void SqliteVersionedSourceForms(string expression, int minor)
    {
        const SqlAgentToolType sqlite = SqlAgentToolType.Sqlite;
        CompiledSqlCommand Run(int version) => SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery($"SELECT {expression} FROM samples", sqlite,
                new SqlProviderCapabilityProfile(sqlite, new Version(3, version))),
            sqlite, new SqlPlanValidationContext("inventory"), new SqlExecutionPlanPolicy(), Profile(sqlite));
        Assert.Throws<SqlCompilationException>(() => Run(minor - 1));
        Assert.Contains(minor == 38 ? "FORMAT(" : "GROUP_CONCAT(", Run(minor).Sql);
    }

    [Theory]
    [InlineData(SqlAgentToolType.Firebird, "FIRST_DAY(OF MONTH FROM v)")]
    [InlineData(SqlAgentToolType.Firebird, "CRYPT_HASH(v USING SHA256)")]
    [InlineData(SqlAgentToolType.Oracle, "SYS_GUID()")]
    [InlineData(SqlAgentToolType.Postgres, "PG_BACKEND_PID()")]
    [InlineData(SqlAgentToolType.Postgres, "FORMAT('%s', v)")]
    [InlineData(SqlAgentToolType.Sqlite, "SQLITE_VERSION()")]
    public void NativeFormsRejectForeignTargets(SqlAgentToolType provider, string expression) =>
        Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, SqlAgentToolType.MsSqlServer));

    public static IEnumerable<object[]> Fixtures()
    {
        var assembly = typeof(CoreNativeInventoryFixtureTests).Assembly;
        foreach (var provider in Providers)
        {
            var resource = $"SqlCore.Test.NativeInventory.{provider}.json";
            using var stream = assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Missing resource {resource}");
            using var json = JsonDocument.Parse(stream);
            foreach (var entry in json.RootElement.EnumerateObject())
                yield return [provider, entry.Name, entry.Value[0].GetString()!];
        }
    }

    private static CompiledSqlCommand Compile(string expression, SqlAgentToolType source, SqlAgentToolType target) =>
        SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery($"SELECT {expression} FROM samples", source), target,
            new SqlPlanValidationContext("native-inventory"), new SqlExecutionPlanPolicy(), Profile(target));

    [Theory]
    [MemberData(nameof(Fixtures))]
    public void InventoryFunctionsCompileForTheirProvider(SqlAgentToolType provider, string name, string args)
    {
        var expression = $"{name}({args})";
        Assert.False(string.IsNullOrWhiteSpace(Compile(expression, provider, provider).Sql));
        foreach (var target in Providers.Where(target => target != provider))
        {
            if (provider == SqlAgentToolType.MySQL && name == "STR_TO_DATE"
                && target is SqlAgentToolType.Firebird or SqlAgentToolType.MsSqlServer or SqlAgentToolType.Sqlite)
            {
                var sql = Compile(expression, provider, target).Sql;
                Assert.Contains(target switch
                {
                    SqlAgentToolType.Firebird => " AS DATE)",
                    SqlAgentToolType.MsSqlServer => "CONVERT(date,",
                    _ => "DATE("
                }, sql, StringComparison.OrdinalIgnoreCase);
                Assert.Throws<SqlCompilationException>(() =>
                    Compile("STR_TO_DATE('15/01/2024', '%d/%m/%Y')", provider, target));
            }
            else if (provider == SqlAgentToolType.Sqlite && name == "STRFTIME" && target == SqlAgentToolType.Firebird)
            {
                Assert.Contains("EXTRACT(YEAR", Compile(expression, provider, target).Sql, StringComparison.OrdinalIgnoreCase);
                Assert.Throws<SqlCompilationException>(() => Compile("STRFTIME('%Y-%m-%d', 'now')", provider, target));
            }
            else if (provider == SqlAgentToolType.MsSqlServer && name == "JSON_MODIFY"
                && target is SqlAgentToolType.Oracle or SqlAgentToolType.Firebird)
            {
                var command = Compile(expression, provider, target);
                Assert.DoesNotContain("JSON_MODIFY", command.Sql, StringComparison.OrdinalIgnoreCase);
                Assert.Equal(1, command.Parameters.Length);
                Assert.Throws<SqlCompilationException>(() => Compile("JSON_MODIFY('{}', '$.a[0]', 2)", provider, target));
            }
            else Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, target));
        }
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL, "JSON_INSERT('{}', '$.x', 1, '$.y')")]
    [InlineData(SqlAgentToolType.Sqlite, "JSON_OBJECT('x')")]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_BUILD_OBJECT('x', 1, 'y')")]
    [InlineData(SqlAgentToolType.Sqlite, "JSON_REPLACE('{}', '$.x')")]
    public void RejectsIncompletePairs(SqlAgentToolType provider, string expression) =>
        Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, provider));

    [Theory]
    [InlineData(SqlAgentToolType.Sqlite, "JSONB_OBJECT('a')")]
    [InlineData(SqlAgentToolType.Sqlite, "JSONB_SET(v, '$.a', 1, '$.b')")]
    [InlineData(SqlAgentToolType.Postgres, "JSONB_SET(v, v)")]
    [InlineData(SqlAgentToolType.Oracle, "CONCAT(v, v, v)")]
    [InlineData(SqlAgentToolType.MsSqlServer, "CONCAT_WS(v, v)")]
    [InlineData(SqlAgentToolType.MySQL, "GREATEST(v)")]
    [InlineData(SqlAgentToolType.MySQL, "UNHEX(v, v)")]
    [InlineData(SqlAgentToolType.Oracle, "FROM_TZ(v)")]
    [InlineData(SqlAgentToolType.Oracle, "CHARTOROWID(v,v)")]
    [InlineData(SqlAgentToolType.Oracle, "NLS_COLLATION_NAME(v,v,v)")]
    [InlineData(SqlAgentToolType.Postgres, "XPATH(v)")]
    [InlineData(SqlAgentToolType.Postgres, "SHA256(v,v)")]
    [InlineData(SqlAgentToolType.Postgres, "QUERYTREE()")]
    [InlineData(SqlAgentToolType.Postgres, "JSON_OBJECT()")]
    [InlineData(SqlAgentToolType.Postgres, "JSON_OBJECT(v,v,v)")]
    [InlineData(SqlAgentToolType.Postgres, "BOUND_BOX(v)")]
    [InlineData(SqlAgentToolType.Postgres, "TO_TIMESTAMP(v,v,v)")]
    [InlineData(SqlAgentToolType.Postgres, "TO_NUMBER(v)")]
    [InlineData(SqlAgentToolType.Postgres, "TO_CHAR(v,v,v)")]
    [InlineData(SqlAgentToolType.Postgres, "CONVERT(v,v)")]
    [InlineData(SqlAgentToolType.Oracle, "CONVERT(v)")]
    [InlineData(SqlAgentToolType.MySQL, "JSON_OBJECT(v)")]
    [InlineData(SqlAgentToolType.Sqlite, "LIKE(v)")]
    [InlineData(SqlAgentToolType.Sqlite, "LIKE(v, v, v, v)")]
    [InlineData(SqlAgentToolType.Postgres, "BITAND(v)")]
    [InlineData(SqlAgentToolType.Postgres, "ARRAY_FILL(v)")]
    [InlineData(SqlAgentToolType.Postgres, "PG_VISIBLE_IN_SNAPSHOT(v)")]
    [InlineData(SqlAgentToolType.Oracle, "TO_TIMESTAMP_TZ(v,v,v,v)")]
    public void RejectsInvalidNativeShape(SqlAgentToolType provider, string expression) =>
        Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, provider));

    [Theory]
    [InlineData(SqlAgentToolType.Postgres, "BOOL_AND", "v > 0")]
    [InlineData(SqlAgentToolType.Postgres, "BOOL_OR", "v > 0")]
    [InlineData(SqlAgentToolType.Postgres, "EVERY", "v > 0")]
    [InlineData(SqlAgentToolType.Postgres, "ARRAY_AGG", "v")]
    [InlineData(SqlAgentToolType.Oracle, "BIT_AND_AGG", "v")]
    [InlineData(SqlAgentToolType.Oracle, "BIT_OR_AGG", "v")]
    [InlineData(SqlAgentToolType.Oracle, "BIT_XOR_AGG", "v")]
    [InlineData(SqlAgentToolType.Oracle, "MEDIAN", "v")]
    [InlineData(SqlAgentToolType.MySQL, "STD", "v")]
    [InlineData(SqlAgentToolType.Sqlite, "TOTAL", "v")]
    [InlineData(SqlAgentToolType.Postgres, "RANGE_AGG", "v")]
    [InlineData(SqlAgentToolType.Postgres, "RANGE_INTERSECT_AGG", "v")]
    [InlineData(SqlAgentToolType.Postgres, "ANY_VALUE", "v")]
    [InlineData(SqlAgentToolType.Oracle, "ANY_VALUE", "v")]
    [InlineData(SqlAgentToolType.Oracle, "STATS_MODE", "v")]
    [InlineData(SqlAgentToolType.Oracle, "APPROX_MEDIAN", "v")]
    [InlineData(SqlAgentToolType.MySQL, "ST_COLLECT", "v")]
    public void NativeAggregateRequiresPlainArgument(SqlAgentToolType provider, string name, string arg)
    {
        Assert.Contains(name + "(", Compile($"{name}({arg})", provider, provider).Sql, StringComparison.OrdinalIgnoreCase);
        foreach (var expr in new[] { $"{name}()", $"{name}(v, v)", $"{name}(DISTINCT v)", $"{name}(v) OVER ()" })
            Assert.Throws<SqlCompilationException>(() => Compile(expr, provider, provider));
    }

    [Theory]
    [InlineData("SHA224", 11)]
    [InlineData("SHA256", 11)]
    [InlineData("SHA384", 11)]
    [InlineData("SHA512", 11)]
    [InlineData("PG_SNAPSHOT_XMIN", 13)]
    [InlineData("PG_SNAPSHOT_XMAX", 13)]
    [InlineData("PG_BASETYPE", 17)]
    [InlineData("UUID_EXTRACT_VERSION", 17)]
    [InlineData("UUID_EXTRACT_TIMESTAMP", 17)]
    [InlineData("ANY_VALUE", 16)]
    [InlineData("RANGE_AGG", 14)]
    [InlineData("RANGE_INTERSECT_AGG", 14)]
    [InlineData("BIT_COUNT", 14)]
    [InlineData("MULTIRANGE", 14)]
    public void PostgresVersionBoundary(string name, int minimum)
    {
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        var parsed = SqlDocument.ParseQuery($"SELECT {name}(v) FROM samples", pg);
        CompiledSqlCommand At(int major) => SqlCoreFacade.CompileQuery(parsed, pg,
            new SqlPlanValidationContext("native-inventory"), new SqlExecutionPlanPolicy(),
            new SqlProviderCapabilityProfile(pg, new Version(major, 0)));
        Assert.Throws<SqlCompilationException>(() => At(minimum - 1));
        Assert.Contains(name + "(", At(minimum).Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SqliteLikeFunctionAndInfixPredicateRemainDistinct()
    {
        const SqlAgentToolType sqlite = SqlAgentToolType.Sqlite;
        var document = SqlDocument.ParseQuery(
            "SELECT LIKE('ab%', name), LIKE('ab!%', name, '!') FROM samples WHERE name LIKE 'ab%'", sqlite);
        var command = SqlCoreFacade.CompileQuery(document, sqlite, new SqlPlanValidationContext("native-inventory"),
            new SqlExecutionPlanPolicy(), Profile(sqlite));
        Assert.Contains("LIKE(", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(" LIKE ", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("NUMERIC(v)")]
    [InlineData("TIMESTAMP(v)")]
    [InlineData("INTERVAL(v)")]
    [InlineData("BIT(v, 4)")]
    [InlineData("CHAR(v)")]
    public void PostgresKeywordCallsUseTheCatalog(string expression)
    {
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        var sql = Compile(expression, pg, pg).Sql;
        Assert.Contains("pg_catalog." + expression.Split('(')[0] + "(", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PostgresIntervalLiteralKeepsItsLiteralSyntax()
    {
        const SqlAgentToolType pg = SqlAgentToolType.Postgres;
        Assert.DoesNotContain("pg_catalog.interval(", Compile("INTERVAL '1 day'", pg, pg).Sql,
            StringComparison.OrdinalIgnoreCase);
    }

    public static IEnumerable<object[]> RegressionAggregates()
    {
        foreach (var name in "CORR COVAR_POP COVAR_SAMP REGR_AVGX REGR_AVGY REGR_COUNT REGR_INTERCEPT REGR_R2 REGR_SLOPE REGR_SXX REGR_SXY REGR_SYY".Split(' '))
            foreach (var provider in new[] { SqlAgentToolType.Postgres, SqlAgentToolType.Oracle, SqlAgentToolType.Firebird })
                yield return [name, provider];
    }

    [Theory]
    [MemberData(nameof(RegressionAggregates))]
    public void RegressionAggregatesAreNativeOnlyAndRequireTwoPlainArguments(string name, SqlAgentToolType provider)
    {
        Assert.Contains(name + "(", Compile($"{name}(a, b)", provider, provider).Sql, StringComparison.OrdinalIgnoreCase);
        foreach (var expression in new[] { $"{name}(a)", $"{name}(a, b, c)", $"{name}(DISTINCT a, b)", $"{name}(a, b) OVER ()" })
            Assert.Throws<SqlCompilationException>(() => Compile(expression, provider, provider));
        foreach (var target in Providers.Where(target => target != provider))
            Assert.Throws<SqlCompilationException>(() => Compile($"{name}(a, b)", provider, target));
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(255, true)]
    [InlineData(2, false)]
    [InlineData(256, false)]
    public void OracleDecodeAcceptsSearchResultPairsAndOptionalDefault(int count, bool accepted)
    {
        var oracle = SqlAgentToolType.Oracle;
        var expression = "DECODE(" + string.Join(", ", Enumerable.Repeat("value", count)) + ")";
        if (accepted)
            Assert.Contains("DECODE(", Compile(expression, oracle, oracle).Sql, StringComparison.OrdinalIgnoreCase);
        else
            Assert.Throws<SqlCompilationException>(() => Compile(expression, oracle, oracle));
        Assert.Throws<SqlCompilationException>(() => Compile(expression, oracle, SqlAgentToolType.Postgres));
    }

    [Theory]
    [InlineData("ERF", 1, true)]
    [InlineData("ERFC", 1, true)]
    [InlineData("TO_BIN", 1, true)]
    [InlineData("TO_OCT", 1, true)]
    [InlineData("UNICODE_ASSIGNED", 1, true)]
    [InlineData("STARTS_WITH", 2, false)]
    [InlineData("PG_SIZE_BYTES", 1, false)]
    [InlineData("PG_SIZE_PRETTY", 1, false)]
    [InlineData("XML_IS_WELL_FORMED", 1, false)]
    [InlineData("XML_IS_WELL_FORMED_DOCUMENT", 1, false)]
    [InlineData("XML_IS_WELL_FORMED_CONTENT", 1, false)]
    [InlineData("ENCODE", 2, false)]
    [InlineData("DECODE", 2, false)]
    [InlineData("GET_BYTE", 2, false)]
    [InlineData("SET_BYTE", 3, false)]
    [InlineData("GET_BIT", 2, false)]
    [InlineData("SET_BIT", 3, false)]
    public void PostgresNativeScalarArityAndVersion(string name, int arity, bool requires17)
    {
        var pg = SqlAgentToolType.Postgres;
        string Expression(int count) => name + "(" + string.Join(", ", Enumerable.Repeat("value", count)) + ")";
        Assert.Contains(name + "(", Compile(Expression(arity), pg, pg).Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Compile(Expression(arity + 1), pg, pg));
        if (requires17)
        {
            var parsed = SqlDocument.ParseQuery($"SELECT {Expression(arity)} FROM samples", pg);
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(parsed, pg,
                new SqlPlanValidationContext("native-inventory"), new SqlExecutionPlanPolicy(),
                new SqlProviderCapabilityProfile(pg, new Version(16, 0))));
        }
        foreach (var target in Providers.Where(p => p != pg))
            Assert.Throws<SqlCompilationException>(() => Compile(Expression(arity), pg, target));
    }

    [Theory]
    [InlineData("BIT_AND", SqlAgentToolType.Postgres)]
    [InlineData("BIT_OR", SqlAgentToolType.Postgres)]
    [InlineData("BIT_XOR", SqlAgentToolType.Postgres)]
    [InlineData("BIT_AND", SqlAgentToolType.MySQL)]
    [InlineData("BIT_OR", SqlAgentToolType.MySQL)]
    [InlineData("BIT_XOR", SqlAgentToolType.MySQL)]
    public void BitAggregatesAreNativeUnary(string name, SqlAgentToolType provider)
    {
        Assert.Contains(name + "(", Compile($"{name}(value)", provider, provider).Sql, StringComparison.OrdinalIgnoreCase);
        foreach (var invalid in new[] { $"{name}()", $"{name}(a, b)", $"{name}(DISTINCT value)", $"{name}(value) OVER ()" })
            Assert.Throws<SqlCompilationException>(() => Compile(invalid, provider, provider));
        foreach (var target in Providers.Where(p => p != provider))
            Assert.Throws<SqlCompilationException>(() => Compile($"{name}(value)", provider, target));
        if (name == "BIT_XOR" && provider == SqlAgentToolType.Postgres)
        {
            var parsed = SqlDocument.ParseQuery("SELECT BIT_XOR(value) FROM samples", provider);
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileQuery(parsed, provider,
                new SqlPlanValidationContext("native-inventory"), new SqlExecutionPlanPolicy(),
                new SqlProviderCapabilityProfile(provider, new Version(13, 0))));
            Assert.Contains("BIT_XOR(", SqlCoreFacade.CompileQuery(parsed, provider,
                new SqlPlanValidationContext("native-inventory"), new SqlExecutionPlanPolicy(),
                new SqlProviderCapabilityProfile(provider, new Version(14, 0))).Sql, StringComparison.OrdinalIgnoreCase);
        }
    }
}
