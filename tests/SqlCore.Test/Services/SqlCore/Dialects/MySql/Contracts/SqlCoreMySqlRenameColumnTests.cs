using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Script;
using Xunit;

namespace SqlCore.Test.Services.SqlCore.Dialects.MySql.Contracts;

public sealed class SqlCoreMySqlRenameColumnTests
{
    private const string Setup = "CREATE TABLE orders(id INT NOT NULL, note VARCHAR(32));" +
        "CREATE INDEX ix_orders_note ON orders(id, note);";
    private const string Rename = "ALTER TABLE orders RENAME COLUMN note TO details;";
    private static readonly SqlProviderCapabilityProfile Current = Profile(new Version(8, 0, 11), "0");

    [Fact]
    public void NativeRenamePreservesImmutableColumnAndIndexLineage()
    {
        var report = Analyze(Setup + Rename, Current);
        Assert.Empty(report.Diagnostics);
        Assert.All(report.Statements, s => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, s.Status));
        var step = report.Statements[2];
        Assert.Equal(SqlCatalogOperation.RenameColumn, Assert.Single(step.Changes).Operation);
        var before = Assert.Single(step.CatalogBefore.Tables);
        var after = Assert.Single(step.CatalogAfter.Tables);
        Assert.Equal(new[] { "id", "note" }, before.Columns.Select(c => c.Name));
        Assert.Equal(new[] { "id", "details" }, after.Columns.Select(c => c.Name));
        Assert.Equal(before.Columns[1].TypeName, after.Columns[1].TypeName);
        Assert.Equal(before.Columns[1].Nullable, after.Columns[1].Nullable);
        Assert.Equal(new[] { "id", "note" }, Assert.Single(before.Indexes).Columns);
        Assert.Equal(new[] { "id", "details" }, Assert.Single(after.Indexes).Columns);
        Assert.True(report.FinalCatalog.IsClosedWorld);
    }

    [Fact]
    public void UnknownVersionOrIdentifierModeCannotAuthorizeRename()
    {
        foreach (var profile in new SqlProviderCapabilityProfile?[]
        {
            null, Profile(new Version(5, 7), "0"),
            Profile(new Version(8, 0, 10), "0"),
            Profile(new Version(8, 4), null), Profile(new Version(8, 4), "1")
        })
        {
            var step = Analyze(Setup + Rename, profile).Statements.Last();
            Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, step.Status);
            Assert.DoesNotContain(step.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
        }
    }

    [Theory]
    [InlineData("ALTER TABLE orders RENAME COLUMN missing TO details;")]
    [InlineData("ALTER TABLE orders RENAME COLUMN note TO ID;")]
    [InlineData("ALTER TABLE orders RENAME COLUMN note TO Details;")]
    [InlineData("ALTER TABLE orders CHANGE COLUMN note details VARCHAR(32);")]
    public void UnprovenOrDifferentRenameFormsCannotPublishKnownDelta(string sql)
    {
        var step = Analyze(Setup + sql, Current).Statements.Last();
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, step.Status);
        Assert.DoesNotContain(step.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void OpenWorldAndConstraintDependenciesRemainDenied()
    {
        var unknown = SqlCoreFacade.AnalyzeScript(Rename, SqlAgentToolType.MySQL,
            SqlCatalogState.Unknown(), Current, TestContext.Current.CancellationToken);
        Assert.False(unknown.FinalCatalog.IsClosedWorld);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, Assert.Single(unknown.Statements).Status);

        var constrained = Analyze("CREATE TABLE orders(id INT NOT NULL, note VARCHAR(32), " +
            "CONSTRAINT uq_note UNIQUE(note));" + Rename, Current);
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, constrained.Statements[0].Status);
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, constrained.Statements[1].Status);
        Assert.DoesNotContain(constrained.Statements[1].Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    [Fact]
    public void RemovedForeignKeyDoesNotProveResidualPhysicalIndexLineage()
    {
        const string sql =
            "CREATE TABLE parent(id INT NOT NULL PRIMARY KEY);" +
            "CREATE TABLE child(pid INT, note INT, " +
            "CONSTRAINT fk_child FOREIGN KEY(pid) REFERENCES parent(id));" +
            "ALTER TABLE child DROP FOREIGN KEY fk_child;" +
            "ALTER TABLE child RENAME COLUMN pid TO parent_id;";
        var report = Analyze(sql, Current);
        Assert.All(report.Statements.Take(3),
            step => Assert.Equal(SqlStatementAnalysisStatus.Analyzed, step.Status));
        var before = report.Statements[2].CatalogAfter.Tables.Single(t => t.Name == "child");
        Assert.Empty(before.Constraints);
        Assert.True(report.Statements[2].CatalogAfter.IsClosedWorld);
        var rename = report.Statements[3];
        Assert.NotEqual(SqlStatementAnalysisStatus.Analyzed, rename.Status);
        Assert.DoesNotContain(rename.Changes, c => c.Certainty == SqlCatalogKnowledge.Known);
    }

    private static SqlProviderCapabilityProfile Profile(Version version, string? mode)
    {
        var settings = new Dictionary<string, string>();
        if (mode is not null) settings["LOWER_CASE_TABLE_NAMES"] = mode;
        return new(SqlAgentToolType.MySQL, version, new HashSet<string>(), settings);
    }

    private static SqlScriptAnalysisResult Analyze(string sql, SqlProviderCapabilityProfile? profile) =>
        SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.MySQL,
            SqlCatalogState.KnownEmpty(), profile, TestContext.Current.CancellationToken);
}
