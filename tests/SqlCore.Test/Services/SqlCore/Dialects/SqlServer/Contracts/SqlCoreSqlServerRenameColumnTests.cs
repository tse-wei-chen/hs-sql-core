using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Dialects.SqlServer.Contracts;

public sealed class SqlCoreSqlServerRenameColumnTests
{
    private const string Setup = "CREATE TABLE dbo.orders(id INT NOT NULL, note NVARCHAR(32));" +
        "CREATE INDEX ix_orders_note ON dbo.orders(id, note);";
    private const string Rename = "EXEC sys.sp_rename N'dbo.orders.note', N'details', N'COLUMN';";
    private static readonly SqlProviderCapabilityProfile Current = Profile("Latin1_General_100_CI_AS");

    [Theory]
    [InlineData("EXEC sys.sp_rename N'dbo.orders.note', N'details', N'COLUMN';")]
    [InlineData("EXECUTE sys.sp_rename 'dbo.orders.note', 'details', 'COLUMN';")]
    public void ExactSystemProcedurePreservesTypedColumnAndIndexLineage(string rename)
    {
        var report = Analyze(Setup + rename, Current);
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        var step = report.Statements[2];
        Assert.Equal(SqlScriptStatementKind.Schema, step.Syntax.Kind);
        Assert.Equal(SqlCatalogOperation.RenameColumn, Assert.Single(step.Changes).Operation);
        var before = Assert.Single(step.CatalogBefore.Tables);
        var after = Assert.Single(step.CatalogAfter.Tables);
        Assert.Equal(new[] { "ID", "NOTE" }, before.Columns.Select(c => c.Name));
        Assert.Equal(new[] { "ID", "DETAILS" }, after.Columns.Select(c => c.Name));
        Assert.Equal(before.Columns[1].TypeName, after.Columns[1].TypeName);
        Assert.Equal(before.Columns[1].Nullable, after.Columns[1].Nullable);
        Assert.Equal(new[] { "ID", "NOTE" }, Assert.Single(before.Indexes).Columns);
        Assert.Equal(new[] { "ID", "DETAILS" }, Assert.Single(after.Indexes).Columns);
        Assert.True(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnknownOrUnprovenCollationCannotPublishKnownRename()
    {
        foreach (var profile in new SqlProviderCapabilityProfile?[]
        {
            null, Profile(null), Profile("Latin1_General_100_CS_AS")
        })
        {
            var step = Analyze(Setup + Rename, profile).Statements.Last();
            Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, step.Status);
            Assert.DoesNotContain(step.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }
    }

    [Theory]
    [InlineData("EXEC dbo.sp_rename N'dbo.orders.note', N'details', N'COLUMN';")]
    [InlineData("EXEC sys.sp_rename N'dbo.orders.note', N'details', N'OBJECT';")]
    [InlineData("EXEC sys.sp_rename N'orders.note', N'details', N'COLUMN';")]
    [InlineData("EXEC sys.sp_rename N'dbo.orders.note', N'details', N'COLUMN', N'extra';")]
    [InlineData("EXEC(N'ALTER TABLE dbo.orders DROP COLUMN note');")]
    public void OtherProcedureOrDynamicFormsDoNotGainKnownSchemaProof(string sql)
    {
        var step = Analyze(Setup + sql, Current).Statements.Last();
        Assert.DoesNotContain(step.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        Assert.False(step.CatalogAfter.IsClosedWorld);
    }

    [Fact]
    public void UnboundArgumentRemainsALexicalRejection()
    {
        var error = Assert.Throws<HsSqlCore.Compiler.SqlParsing.SqlParseException>(() =>
            Analyze(Setup + "EXEC sys.sp_rename @objname, N'details', N'COLUMN';", Current));
        Assert.Contains("Unbound SQL parameter", error.Message);
    }

    [Fact]
    public void InvalidNamesAndUnprovenDependenciesFailClosed()
    {
        foreach (var rename in new[]
        {
            "EXEC sys.sp_rename N'dbo.orders.missing', N'details', N'COLUMN';",
            "EXEC sys.sp_rename N'dbo.orders.note', N'ID', N'COLUMN';",
            "EXEC sys.sp_rename N'dbo.orders.note', N'" + new string('a', 129) + "', N'COLUMN';"
        })
        {
            var step = Analyze(Setup + rename, Current).Statements.Last();
            Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, step.Status);
            Assert.DoesNotContain(step.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }
        var constrained = Analyze("CREATE TABLE dbo.orders(id INT NOT NULL, note INT UNIQUE);" + Rename, Current);
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, constrained.Statements[0].Status);
        Assert.DoesNotContain(constrained.Statements[1].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        var unknown = SqlCoreFacade.AnalyzeScript(Rename, SqlAgentToolType.MsSqlServer,
            SqlCatalogState.Unknown(), Current, TestContext.Current.CancellationToken);
        Assert.False(unknown.FinalCatalog.IsClosedWorld);
        Assert.DoesNotContain(Assert.Single(unknown.Statements).Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    private static SqlProviderCapabilityProfile Profile(string? collation)
    {
        var settings = new Dictionary<string, string>();
        if (collation is not null) settings["CATALOG_COLLATION"] = collation;
        return new(SqlAgentToolType.MsSqlServer, new Version(16, 0), new HashSet<string>(), settings);
    }

    private static SqlScriptAnalysisResult Analyze(string sql, SqlProviderCapabilityProfile? profile) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.MsSqlServer,
            SqlCatalogState.KnownEmpty(), profile, TestContext.Current.CancellationToken);
}
