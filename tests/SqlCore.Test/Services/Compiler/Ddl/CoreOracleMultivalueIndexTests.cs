using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Ddl;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Ddl;

public sealed class CoreOracleMultivalueIndexTests
{
    private const SqlAgentToolType Oracle = SqlAgentToolType.Oracle;
    private const string Ddl = """
        CREATE MULTIVALUE INDEX ix_lines ON orders (
            JSON_MKMVI(JSON_TABLE(payload, '$' COLUMNS (
                NESTED PATH '$.LineItems[*]' COLUMNS (
                    itemkey ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
                )
            )))
        )
        """;

    private static DdlCompilationOptions Options(int minor = 26, string optIn = "1")
    {
        var profile = new SqlProviderCapabilityProfile(Oracle, new Version(23, minor), null, null,
            new Dictionary<string,string> { ["NATIVE_JSON_MKMVI"] = optIn });
        return new(Oracle, Oracle, profile, profile);
    }

    [Fact]
    public void OracleMultivalueIndexKeepsTheNativeExpressionAndJsonCase()
    {
        var plan = SqlCoreFacade.CompileDdl(Ddl, Options());
        Assert.Equal("""
            CREATE MULTIVALUE INDEX "IX_LINES" ON "ORDERS" (JSON_MKMVI(JSON_TABLE("PAYLOAD", '$' COLUMNS (NESTED PATH '$.LineItems[*]' COLUMNS ("ITEMKEY" ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH)))))
            """, plan.Command.Sql);
        var change = Assert.Single(plan.Changes);
        Assert.Equal("PAYLOAD", Assert.Single(change.Columns));
        Assert.Equal("IX_LINES", change.IndexName);
        Assert.Equal(DdlSchemaOperation.CreateIndex, change.Operation);
        Assert.Equal(DdlPrecondition.RequireTableAndColumnsPresentAndIndexAbsent, change.Precondition);
        Assert.Equal(DdlTransactionBehavior.ImplicitCommit, plan.TransactionBehavior);
        Assert.Equal(DdlExecutionRisk.PotentialLock, plan.Risk);
        Assert.True(plan.RequiresLiveValidation);
        Assert.False(plan.AuthorizesExecution);
        Assert.Empty(plan.Command.Parameters);
        Assert.Equal(plan.PlanFingerprint, SqlCoreFacade.CompileDdl(plan.Command.Sql, Options()).PlanFingerprint);
        Assert.NotEqual(plan.PlanFingerprint, SqlCoreFacade.CompileDdl(Ddl.Replace("LineItems", "lineItems"), Options()).PlanFingerprint);
    }

    [Fact]
    public void NativeMultivalueIndexRequiresAnExplicitlyEnabledOracleTarget()
    {
        foreach (var options in new[] { new DdlCompilationOptions(Oracle, Oracle), Options(25),
            Options(optIn: "0"), new DdlCompilationOptions(Oracle, SqlAgentToolType.Postgres),
            new DdlCompilationOptions(SqlAgentToolType.Postgres, SqlAgentToolType.Postgres) })
            Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileDdl(Ddl, options));
    }

    [Theory]
    [InlineData("JSON_MKMVI", "JSON_ARRAY")]
    [InlineData("JSON_TABLE", "JSON_QUERY")]
    [InlineData("LineItems", "a.b")]
    [InlineData("LineItems", "a' OR 'b")]
    [InlineData("[*]", "[0]")]
    [InlineData("payload,", "payload || other_col,")]
    [InlineData("ANY ORA_RAWCOMPARE", "VARCHAR2(12)")]
    [InlineData("ERROR ON ERROR", "NULL ON ERROR")]
    [InlineData("NULL ON MISMATCH", "NULL ON MISMATCH, extra_key NUMBER")]
    [InlineData("ON orders", "ON other_schema.orders")]
    public void OnlyTheReviewedGrammarCanProduceAPlan(string fragment, string replacement)
    {
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileDdl(Ddl.Replace(fragment, replacement), Options()));
    }

    [Fact]
    public void AJsonExpressionDoesNotCreateAnOrdinaryPhysicalCatalogKey()
    {
        var catalog = SqlCoreFacade.AnalyzeScript("CREATE TABLE orders (payload VARCHAR2(100))",
            Oracle, SqlCatalogState.KnownEmpty()).FinalCatalog;
        var preview = SqlCoreFacade.PreviewDdl(Ddl, Options(), catalog);
        Assert.Equal(DdlPreviewPreconditionStatus.Unverified, preview.PreconditionStatus);
        Assert.Empty(preview.ExpectedAfter.Indexes);
        Assert.Contains(preview.Warnings, text => text.Contains("multivalue JSON"));
        Assert.Throws<SqlCompilationException>(() => SqlCoreFacade.CompileDdl(Ddl + "; DROP TABLE orders", Options()));
    }
}
