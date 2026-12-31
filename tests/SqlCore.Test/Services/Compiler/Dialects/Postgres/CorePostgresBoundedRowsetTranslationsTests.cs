using HsSqlCore.Compiler;
using Xunit;

namespace SqlCore.Test.Services.Compiler.Dialects.Postgres;

public sealed class CorePostgresBoundedRowsetTranslationsTests
{
    private static SqlSchemaSnapshot Snapshot(SqlAgentToolType source) =>
        new(source, "rowset-v1",
        [SqlSchemaTable.WithTypes("items", [
            new SqlSchemaColumn("id", SqlSchemaValueKind.Numeric),
            new SqlSchemaColumn("grp", SqlSchemaValueKind.Numeric),
            new SqlSchemaColumn("score", SqlSchemaValueKind.Numeric),
            new SqlSchemaColumn("label", SqlSchemaValueKind.Text)])]);

    private static CompiledSqlCommand Compile(string sql, SqlAgentToolType target, bool typed = true,
        SqlAgentToolType source = SqlAgentToolType.Postgres)
    {
        var context = new SqlPlanValidationContext("bounded-rowset-v1");
        if (typed) context = context.WithSchemaSnapshot(Snapshot(source));
        return SqlCoreFacade.CompileQuery(
            SqlDocument.ParseQuery(sql, source, source == SqlAgentToolType.MySQL
                ? new SqlProviderCapabilityProfile(source, new Version(8, 0, 31)) : null),
            target, context, new SqlExecutionPlanPolicy(0));
    }

    [Theory]
    [InlineData(SqlAgentToolType.Firebird)]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.Sqlite)]
    public void NumericSetAllPairingPreservesDuplicatesAndNulls(SqlAgentToolType target)
    {
        foreach (var source in new[] { SqlAgentToolType.Postgres, SqlAgentToolType.MySQL })
        foreach (var op in new[] { "EXCEPT ALL", "INTERSECT ALL" })
        {
            var command = Compile($"SELECT grp, score FROM items {op} SELECT grp, score FROM items WHERE id IN (1, 2)", target, source: source);
            Assert.Contains("ROW_NUMBER()", command.Sql, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("IS NULL", command.Sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(op, command.Sql, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData("SELECT label FROM items EXCEPT ALL SELECT label FROM items", true)]
    [InlineData("SELECT score FROM items INTERSECT ALL SELECT score FROM items", false)]
    [InlineData("SELECT grp FROM items INTERSECT ALL SELECT score FROM items", true)]
    [InlineData("SELECT score FROM items EXCEPT ALL SELECT score FROM items ORDER BY score", true)]
    public void UnprovedSetAllRemainsRejected(string sql, bool typed) =>
        Assert.Throws<SqlCompilationException>(() => Compile(sql, SqlAgentToolType.Sqlite, typed));

    [Theory]
    [InlineData(SqlAgentToolType.Firebird)]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.MySQL)]
    [InlineData(SqlAgentToolType.Oracle)]
    [InlineData(SqlAgentToolType.Sqlite)]
    public void NumericDistinctOnPreservesVisibleProjectionAndOrder(SqlAgentToolType target)
    {
        var command = Compile("SELECT DISTINCT ON (grp) grp, score, id FROM items ORDER BY grp, score DESC NULLS LAST, id", target);
        Assert.Contains("ROW_NUMBER()", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PARTITION BY", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("DISTINCT ON", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("SELECT DISTINCT ON (grp) grp, score FROM items ORDER BY grp", true)]
    [InlineData("SELECT DISTINCT ON (label) label, id FROM items ORDER BY label, id", true)]
    [InlineData("SELECT DISTINCT ON (grp) grp, id FROM items ORDER BY grp, id", false)]
    public void UnprovedDistinctOnRemainsRejected(string sql, bool typed) =>
        Assert.Throws<SqlCompilationException>(() => Compile(sql, SqlAgentToolType.Sqlite, typed));

    [Theory]
    [InlineData(SqlAgentToolType.Firebird)]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    [InlineData(SqlAgentToolType.MySQL)]
    [InlineData(SqlAgentToolType.Oracle)]
    [InlineData(SqlAgentToolType.Sqlite)]
    public void CivilYearPartsUseTargetDateArithmetic(SqlAgentToolType target)
    {
        var command = Compile("SELECT EXTRACT(CENTURY FROM DATE '2001-01-01') AS result_value FROM items", target);
        Assert.DoesNotContain("CENTURY", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(target == SqlAgentToolType.Sqlite ? "STRFTIME" : "YEAR", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("JOIN (SELECT id AS right_id, grp AS common_key FROM items) b USING (common_key)")]
    [InlineData("NATURAL LEFT JOIN (SELECT id AS right_id, grp AS common_key FROM items) b")]
    public void NamedJoinsWithNoMergedProjectionLowerToOn(string join)
    {
        var command = Compile("SELECT a.left_id, b.right_id FROM (SELECT id AS left_id, grp AS common_key FROM items) a " + join,
            SqlAgentToolType.MsSqlServer);
        Assert.Contains(" ON ", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" USING ", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NATURAL ", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MergedJoinColumnRemainsFailClosed()
    {
        Assert.Throws<SqlCompilationException>(() =>
            Compile("SELECT common_key FROM (SELECT grp AS common_key FROM items) a JOIN (SELECT grp AS common_key FROM items) b USING (common_key)",
                SqlAgentToolType.MsSqlServer));
    }
    [Theory]
    [InlineData("UNBOUNDED PRECEDING AND CURRENT ROW", "MAX(CASE")]
    [InlineData("1 PRECEDING AND 1 FOLLOWING", "_nth_member")]
    public void NthValueCarriesHiddenColumns(string bounds, string expected)
    {
        var command = Compile($"SELECT id, NTH_VALUE(score,2) OVER (PARTITION BY grp ORDER BY id, score ROWS BETWEEN {bounds}) AS result_value FROM items ORDER BY id",
            SqlAgentToolType.MsSqlServer);
        Assert.Contains(expected, command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NTH_VALUE", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" RANGE BETWEEN CURRENT ROW AND CURRENT ROW")]
    [InlineData(" RANGE BETWEEN CURRENT ROW AND UNBOUNDED FOLLOWING")]
    public void NthValueUsesFirstPeerRank(string frame)
    {
        var sql = Compile($"SELECT id, NTH_VALUE(score,2) OVER (PARTITION BY grp ORDER BY score{frame}) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer).Sql;
        Assert.Contains("RANK()", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NTH_VALUE", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OffsetWithTiesSkipsRowsAndKeepsTheLastPeerGroup()
    {
        const string tail = " FROM items ORDER BY score DESC NULLS LAST OFFSET 1 ROWS FETCH NEXT 2 ROWS WITH TIES";
        var sql = Compile("SELECT score" + tail, SqlAgentToolType.MsSqlServer).Sql;
        Assert.Contains("ROW_NUMBER()", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RANK()", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("OFFSET", sql, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<SqlCompilationException>(() => Compile("SELECT id, score" + tail, SqlAgentToolType.MsSqlServer));
    }

    [Fact]
    public void FullPartitionNthValueLowersToRankAndSingleValueWindow()
    {
        var command = Compile("SELECT id, grp, score, NTH_VALUE(score,2) OVER (PARTITION BY grp ORDER BY id, score ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING) AS result_value FROM items ORDER BY id",
            SqlAgentToolType.MsSqlServer);
        Assert.Contains("ROW_NUMBER()", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("MAX(CASE", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NTH_VALUE", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ORDER BY id ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING")]
    [InlineData("ORDER BY id ROWS BETWEEN 1 PRECEDING AND 1 FOLLOWING")]
    public void UnprovedNthFrameOrTieValueRemainsRejected(string window) =>
        Assert.Throws<SqlCompilationException>(() => Compile(
            $"SELECT id, grp, score, NTH_VALUE(score,2) OVER (PARTITION BY grp {window}) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer));

    [Theory]
    [InlineData("GROUPS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW", "RANGE")]
    [InlineData("GROUPS BETWEEN CURRENT ROW AND CURRENT ROW", "RANGE")]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING EXCLUDE CURRENT ROW", " - ")]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING EXCLUDE NO OTHERS", "ROWS")]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND UNBOUNDED FOLLOWING EXCLUDE TIES", " + ")]
    [InlineData("RANGE BETWEEN CURRENT ROW AND UNBOUNDED FOLLOWING EXCLUDE GROUP", " - ")]
    [InlineData("GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW EXCLUDE TIES", " + ")]
    [InlineData("GROUPS BETWEEN 1 PRECEDING AND 1 FOLLOWING EXCLUDE GROUP", "DENSE_RANK")]
    public void ProvenCountPeerFrameLowers(string frame, string targetFragment)
    {
        var command = Compile($"SELECT id, COUNT(*) OVER (ORDER BY score NULLS LAST {frame}) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer);
        Assert.Contains(targetFragment, command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GROUPS", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("EXCLUDE", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW EXCLUDE CURRENT ROW")]
    [InlineData("ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW EXCLUDE TIES")]
    [InlineData("ROWS BETWEEN CURRENT ROW AND UNBOUNDED FOLLOWING EXCLUDE GROUP")]
    public void UnprovedPeerFrameRemainsRejected(string frame) =>
        Assert.Throws<SqlCompilationException>(() => Compile(
            $"SELECT COUNT(*) OVER (ORDER BY score {frame}) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer));

    [Theory]
    [InlineData("COUNT(*)", "GROUPS BETWEEN 1 PRECEDING AND CURRENT ROW")]
    [InlineData("COUNT(score)", "GROUPS BETWEEN 1 FOLLOWING AND 2 FOLLOWING")]
    [InlineData("MAX(id)", "GROUPS BETWEEN UNBOUNDED PRECEDING AND 1 FOLLOWING")]
    public void SqlServerCountsPeerGroupsByRankDistance(string aggregate, string frame)
    {
        var command = Compile($"SELECT {aggregate} OVER (PARTITION BY score ORDER BY grp {frame}) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer);
        Assert.Contains("DENSE_RANK()", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IS NULL", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GROUPS BETWEEN", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("RANGE BETWEEN", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(SqlAgentToolType.MySQL)]
    [InlineData(SqlAgentToolType.Firebird)]
    [InlineData(SqlAgentToolType.MsSqlServer)]
    public void GroupExclusionTrimsEndpointsAndSkipsInteriorPeers(SqlAgentToolType target)
    {
        const string prefix = "SELECT id, MIN(score) OVER (PARTITION BY grp ORDER BY score GROUPS BETWEEN ";
        const string suffix = " EXCLUDE GROUP) AS result_value FROM items";
        var sql = Compile(prefix + "2 PRECEDING AND 1 PRECEDING" + suffix, target).Sql;
        Assert.Contains("DENSE_RANK", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("EXCLUDE", sql, StringComparison.OrdinalIgnoreCase);
        var trimmed = Compile(prefix + "1 PRECEDING AND CURRENT ROW" + suffix, target).Sql;
        Assert.DoesNotContain("EXCLUDE", trimmed, StringComparison.OrdinalIgnoreCase);
        var interior = Compile(prefix + "1 PRECEDING AND 1 FOLLOWING" + suffix, target).Sql;
        Assert.Contains("DENSE_RANK", interior, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("EXCLUDE", interior, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GROUPS BETWEEN", interior, StringComparison.OrdinalIgnoreCase);
        var ties = Compile(prefix + "1 PRECEDING AND 1 FOLLOWING EXCLUDE TIES) AS result_value FROM items", target).Sql;
        Assert.Contains("CASE", ties, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("EXCLUDE", ties, StringComparison.OrdinalIgnoreCase);
        var current = Compile(prefix + "1 PRECEDING AND 1 FOLLOWING EXCLUDE CURRENT ROW) AS result_value FROM items", target).Sql;
        Assert.Contains("ROW_NUMBER()", current, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("DENSE_RANK()", current, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("EXCLUDE", current, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MySqlGroupStartBeforePartitionUsesSignedRank()
    {
        var command = Compile("SELECT id, grp, score, MIN(score) OVER (PARTITION BY grp ORDER BY score " +
            "GROUPS BETWEEN 2 PRECEDING AND 1 PRECEDING) AS result_value FROM items",
            SqlAgentToolType.MySQL);
        Assert.Contains("CAST(DENSE_RANK()", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(" AS SIGNED)", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RANGE BETWEEN 2 PRECEDING AND 1 PRECEDING", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FullNumericJoinUsesBagUnionAndNullAntiMatch()
    {
        var command = Compile("SELECT a.id AS left_id, b.id AS right_id FROM items a FULL OUTER JOIN items b ON a.score = b.score",
            SqlAgentToolType.MySQL);
        Assert.Contains("LEFT JOIN", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("RIGHT JOIN", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("UNION ALL", command.Sql, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("IS NULL", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("a.label = b.label")]
    [InlineData("a.score > b.score")]
    public void UnprovedFullJoinRemainsRejected(string predicate) =>
        Assert.Throws<SqlCompilationException>(() => Compile(
            $"SELECT a.id AS left_id, b.id AS right_id FROM items a FULL OUTER JOIN items b ON {predicate}",
            SqlAgentToolType.MySQL));

    [Theory]
    [InlineData("0 PRECEDING AND CURRENT ROW")]
    [InlineData("0 PRECEDING AND 0 FOLLOWING")]
    public void ZeroRangeOffsetPreservesPeerBoundary(string frame)
    {
        var command = Compile($"SELECT id, COUNT(*) OVER (ORDER BY score RANGE BETWEEN {frame}) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer);
        Assert.Contains("RANGE BETWEEN CURRENT ROW AND CURRENT ROW", command.Sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NonzeroRangeOffsetRemainsRejected() =>
        Assert.Throws<SqlCompilationException>(() => Compile(
            "SELECT COUNT(*) OVER (ORDER BY score RANGE BETWEEN 1 PRECEDING AND CURRENT ROW) AS result_value FROM items",
            SqlAgentToolType.MsSqlServer));
}
