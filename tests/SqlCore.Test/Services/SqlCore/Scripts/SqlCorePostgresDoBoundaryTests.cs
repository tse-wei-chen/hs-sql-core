using HsSqlAgent.SqlCore;
using HsSqlAgent.SqlCore.Catalog;
using HsSqlAgent.SqlCore.Enums;
using HsSqlAgent.SqlCore.Script;
using Xunit;

namespace SqlAgent.Test.Services;

public sealed class SqlCorePostgresDoBoundaryTests
{
    [Theory]
    [InlineData("DO $$BEGIN PERFORM 1; PERFORM 2; END$$")]
    [InlineData("DO LANGUAGE plpgsql $body$BEGIN PERFORM 1; END$body$")]
    [InlineData("DO $body$BEGIN PERFORM 1; END$body$ LANGUAGE plpgsql")]
    public void QuotedDoBodyRemainsOpaqueButFollowingQueryIsIndependent(string body)
    {
        var sql = body + "; SELECT 3;";
        var report = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Postgres,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);

        Assert.Equal(2, report.Statements.Count);
        var opaque = report.Statements[0];
        Assert.Equal(body, opaque.Syntax.Text);
        Assert.Equal(SqlScriptStatementKind.Procedural, opaque.Kind);
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, opaque.Status);
        Assert.Equal(SqlEffectCoverage.Unknown, opaque.EffectCoverage);
        Assert.True(opaque.Effects.HasFlag(SqlEffectKind.UnknownEffects));
        Assert.Empty(opaque.ProceduralIntents);
        Assert.Empty(report.ProceduralDefinitions);
        Assert.Equal(SqlScriptParseStatus.Parsed, report.Statements[1].Syntax.Status);
        Assert.Equal("SELECT 3", report.Statements[1].Syntax.Text);
        Assert.False(report.FinalCatalog.IsClosedWorld);
        foreach (var statement in report.Statements)
            Assert.Equal(statement.Syntax.Text, sql.Substring(statement.Syntax.Span.Start, statement.Syntax.Span.Length));
    }

    [Theory]
    [InlineData("DO BEGIN SELECT 1; SELECT 2; END; SELECT 3")]
    [InlineData("DO $$BEGIN PERFORM 1; END$$ UNKNOWN; SELECT 3")]
    public void UnprovenDoShapeKeepsConservativeOpaqueRemainder(string sql)
    {
        var report = SqlCoreFacade.AnalyzeScript(sql, SqlAgentToolType.Postgres,
            SqlCatalogState.KnownEmpty(), TestContext.Current.CancellationToken);
        var statement = Assert.Single(report.Statements);
        Assert.Equal(SqlStatementAnalysisStatus.Unsupported, statement.Status);
        Assert.Equal(SqlEffectCoverage.Unknown, statement.EffectCoverage);
        Assert.Equal(sql, statement.Syntax.Text);
        Assert.False(report.FinalCatalog.IsClosedWorld);
    }
}
