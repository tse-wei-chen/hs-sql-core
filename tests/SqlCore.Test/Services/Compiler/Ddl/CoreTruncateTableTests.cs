using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Ddl;
using HsSqlCore.Compiler.Script;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Ddl;

public sealed class CoreTruncateTableTests
{
    private const string Truncate = "TRUNCATE TABLE app.Samples";
    private const SqlAgentToolType Pg = SqlAgentToolType.Postgres;

    [Theory]
    [InlineData(Pg, "\"app\".\"samples\"", false)]
    [InlineData(SqlAgentToolType.MySQL, "`app`.`Samples`", true)]
    [InlineData(SqlAgentToolType.MsSqlServer, "[app].[Samples]", false)]
    [InlineData(SqlAgentToolType.Oracle, "\"APP\".\"SAMPLES\"", true)]
    public void QualifiedNativePlanRetainsDestructiveRiskAndPhysicalChecks(
        SqlAgentToolType provider, string identity, bool implicitCommit)
    {
        var options = new DdlCompilationOptions(provider, provider);
        var plan = SqlCoreFacade.CompileDdl(Truncate + ";", options);
        Assert.Equal("TRUNCATE TABLE " + identity, plan.Command.Sql);
        Assert.Empty(plan.Command.Parameters);
        var change = Assert.Single(plan.Changes);
        Assert.Equal(DdlSchemaOperation.TruncateTable, change.Operation);
        Assert.Equal(DdlPrecondition.RequireTablePresentAndTruncatable, change.Precondition);
        Assert.Equal(2, change.ObjectIdentity.Required().Parts.Count);
        Assert.Equal(DdlExecutionRisk.Destructive, plan.Risk);
        Assert.True(plan.Impact.MayLoseData);
        Assert.True(plan.Impact.MayLockSchema);
        Assert.True(plan.RequiresLiveValidation);
        Assert.False(plan.AuthorizesExecution);
        Assert.Equal(implicitCommit ? DdlTransactionBehavior.ImplicitCommit : DdlTransactionBehavior.Unknown,
            plan.TransactionBehavior);
        Assert.Equal(plan.PlanFingerprint, SqlCoreFacade.CompileDdl(Truncate, options).PlanFingerprint);
        Assert.NotEqual(plan.PlanFingerprint,
            SqlCoreFacade.CompileDdl("TRUNCATE TABLE app.OtherTable", options).PlanFingerprint);

        var type = provider == SqlAgentToolType.MsSqlServer ? "INT" : "INTEGER";
        var report = SqlCoreFacade.AnalyzeScript($"CREATE TABLE app.Samples(id {type}); {Truncate}",
            provider, SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
        Assert.Empty(report.Diagnostics);
        var statement = report.Statements[1];
        Assert.Equal(SqlStatementAnalysisStatus.Analyzed, statement.Status);
        Assert.True(statement.Effects.HasFlag(SqlEffectKind.WriteData));
        Assert.False(statement.Effects.HasFlag(SqlEffectKind.ChangeSchema));
        Assert.Equal(implicitCommit, statement.Effects.HasFlag(SqlEffectKind.ChangeTransaction));
        Assert.Equal(SqlCatalogOperation.TruncateTable, Assert.Single(statement.Changes).Operation);
        var write = Assert.Single(statement.DetailedEffects, e => e.Kind == SqlEffectKind.WriteData);
        Assert.Equal(SqlStatementEffectOperation.TruncateTable, write.Operation);
        Assert.Equal(Assert.Single(report.FinalCatalog.Tables).QualifiedName.Required().Key,
            write.ObjectIdentity.Required().Key);
        Assert.Equal(SqlScriptDependencyKind.MutationTarget, Assert.Single(report.Dependencies).Kind);
        Assert.Equal(SqlStatementEffectOperation.TruncateTable, Assert.Single(report.StaticDependencyEdges).SuccessorOperation);
        var preview = SqlCoreFacade.PreviewDdl(Truncate, options, report.FinalCatalog);
        Assert.Equal(DdlObjectPresence.Present, preview.ExpectedAfter.Presence);
        Assert.Single(preview.ExpectedAfter.Columns);
        Assert.Equal(DdlPreviewPreconditionStatus.Unverified, preview.PreconditionStatus);
        Assert.Contains(preview.Warnings, message => message.Contains("data loss", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TruncationKeepsDefinitionsAndNeverInfersSuccessfulRollback()
    {
        var report = SqlCoreFacade.AnalyzeScript(
            $"CREATE TABLE app.Samples(id INTEGER); CREATE INDEX ix ON app.Samples(id); BEGIN; {Truncate}; ROLLBACK; SELECT id FROM app.Samples",
            Pg, SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
        Assert.Empty(report.Diagnostics);
        var statement = report.Statements[3];
        Assert.Equal(SqlTransactionRollbackScope.Unproven, statement.TransactionProvenance.RollbackScope);
        Assert.False(statement.TransactionProvenance.IsServerRollbackProven);
        Assert.Equal(SqlCatalogBindingStatus.Verified, report.Statements[5].NameBinding);
        Assert.Contains(report.CompositionFindings, finding =>
            finding.Kind == SqlScriptCompositionConcern.ReadWriteComposition);
        var preview = SqlCoreFacade.PreviewDdl(Truncate, new DdlCompilationOptions(Pg, Pg), report.FinalCatalog);
        Assert.Single(preview.ExpectedAfter.Indexes);
        Assert.Single(preview.ExpectedAfter.Columns);
        Assert.False(preview.AuthorizesExecution);
    }

    [Theory]
    [InlineData("")]
    [InlineData("CREATE TABLE app.Samples(id INTEGER, CONSTRAINT pk PRIMARY KEY(id));" +
                "CREATE TABLE app.child(pid INTEGER, CONSTRAINT fk FOREIGN KEY(pid) REFERENCES app.Samples(id));")]
    [InlineData("CREATE TABLE app.raw_data(id INTEGER); CREATE VIEW app.Samples AS SELECT id FROM app.raw_data;")]
    public void MissingTableViewOrIncomingForeignKeyContradictsPrecondition(string setup)
    {
        var report = SqlCoreFacade.AnalyzeScript(setup + Truncate, Pg, SqlCatalogState.KnownEmpty(),
            TestContext.Current.CancellationToken);
        Assert.Equal(SqlStatementAnalysisStatus.Invalid, report.Statements[^1].Status);
        Assert.Equal("SQL_SCHEMA_SEMANTIC_INVALID", Assert.Single(report.Diagnostics).Code);
        var preview = SqlCoreFacade.PreviewDdl(Truncate, new DdlCompilationOptions(Pg, Pg), report.FinalCatalog);
        Assert.Equal(DdlPreviewPreconditionStatus.ContradictedByCallerCatalog, preview.PreconditionStatus);
    }

    [Fact]
    public void UnknownCatalogPreservesTheWriteWithoutInventingIdentityOrRows()
    {
        const string quoted = "TRUNCATE TABLE \"App\".\"MiXeD\"";
        var report = SqlCoreFacade.AnalyzeScript(quoted, Pg, SqlCatalogState.Unknown(),
            TestContext.Current.CancellationToken);
        Assert.Equal(SqlStatementAnalysisStatus.PartiallyAnalyzed, Assert.Single(report.Statements).Status);
        var effect = Assert.Single(report.DetailedEffects);
        Assert.Equal(SqlEffectKind.WriteData, effect.Kind);
        Assert.Equal(SqlCatalogKnowledge.Unknown, effect.Certainty);
        Assert.Null(effect.ObjectIdentity);
        Assert.Empty(report.StaticDependencyEdges);
        var preview = SqlCoreFacade.PreviewDdl(quoted, new DdlCompilationOptions(Pg, Pg));
        Assert.Equal(quoted, preview.Plan.Command.Sql);
        Assert.Equal(DdlObjectPresence.Unknown, preview.ExpectedAfter.Presence);
        Assert.Null(preview.Plan.Impact.EstimatedAffectedRows);
    }

    [Fact]
    public void UnsafeSpellingUnsupportedDialectAndDestructiveBatchRemainClosed()
    {
        var options = new DdlCompilationOptions(Pg, Pg);
        foreach (var sql in new[]
        {
            "TRUNCATE TABLE samples", "TRUNCATE TABLE \"app.samples\"", "TRUNCATE app.samples",
            Truncate + " RESTART IDENTITY", Truncate + " CASCADE", Truncate + ", app.other",
            Truncate + "; SELECT 1", "TRUNCATE TABLE app.samples.other",
            "TRUNCATE TABLE app." + new string('x', 64)
        })
            Assert.False(SqlCoreFacade.TryCompileDdl(sql, options).Success, sql);
        foreach (var provider in new[] { SqlAgentToolType.Firebird, SqlAgentToolType.Sqlite })
            Assert.False(SqlCoreFacade.TryCompileDdl(Truncate, new DdlCompilationOptions(provider, provider)).Success);
        Assert.False(SqlCoreFacade.TryCompileDdl(Truncate, new DdlCompilationOptions(Pg, SqlAgentToolType.MySQL)).Success);
        Assert.False(SqlCoreFacade.TryCompileDdlBatch("CREATE TABLE app.Samples(id INTEGER);" + Truncate, options).Success);
    }
}
