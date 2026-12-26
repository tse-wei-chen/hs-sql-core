using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Oracle.ManagedDataAccess.Client;

internal static class OracleContextReplay
{
    // These full statements exercise server grammar separately from scalar compilation.
    public static async Task Run(DbConnection db, string version)
    {
        var required = new HashSet<string> { "xmlcast", "json_transform", "qualify", "collate", "columns", "make_ref", "approx_sum", "approx_count", "approx_rank", "cluster_id", "cluster_probability", "cluster_set", "cluster_distance", "cluster_details", "feature_id", "feature_value", "feature_set", "feature_details", "prediction", "prediction_probability", "prediction_details", "prediction_set", "prediction_cost", "prediction_bounds" };
        var evidence = new List<string>();
        var cases = new (string Name, string Sql, string Expected)[]
        {
            ("xmlcast", "SELECT XMLCAST(XMLQUERY('7' RETURNING CONTENT) AS NUMBER) FROM dual", "7"),
            ("json_transform", "SELECT JSON_VALUE(JSON_TRANSFORM('{}', SET '$.x' = 7),'$.x') FROM dual", "7"),
            ("qualify", "SELECT v FROM (SELECT 1 v FROM dual UNION ALL SELECT 2 FROM dual) QUALIFY ROW_NUMBER() OVER (ORDER BY v) = 1", "1"),
            ("collate", "SELECT CASE WHEN 'a' COLLATE BINARY_CI = 'A' THEN 1 ELSE 0 END FROM dual", "1"),
            ("columns", "SELECT v FROM JSON_TABLE('[1]', '$[*]' COLUMNS (v NUMBER PATH '$'))", "1"),
            ("make_ref", "SELECT CASE WHEN MAKE_REF(replay_pk,7) = REF(t) THEN 1 ELSE 0 END FROM replay_pk t", "1"),
            ("csconvert", "SELECT CSCONVERT('abc', 'NCHAR_CS') FROM dual", "abc"),
            ("approx_sum", "SELECT totalval FROM (SELECT APPROX_SUM(v) totalval, APPROX_RANK(PARTITION BY grp ORDER BY APPROX_SUM(v) DESC) rnk FROM (SELECT 1 v, 1 grp, 1 k FROM dual) GROUP BY grp,k HAVING APPROX_RANK(PARTITION BY grp ORDER BY APPROX_SUM(v) DESC) <= 1) WHERE rnk <= 1", "1"),
            ("approx_count", "SELECT totalval FROM (SELECT APPROX_COUNT(v) totalval, APPROX_RANK(PARTITION BY grp ORDER BY APPROX_COUNT(v) DESC) rnk FROM (SELECT 1 v, 1 grp, 1 k FROM dual) GROUP BY grp,k HAVING APPROX_RANK(PARTITION BY grp ORDER BY APPROX_COUNT(v) DESC) <= 1) WHERE rnk <= 1", "1"),
            ("approx_rank", "SELECT rnk FROM (SELECT APPROX_SUM(v) totalval, APPROX_RANK(PARTITION BY grp ORDER BY APPROX_SUM(v) DESC) rnk FROM (SELECT 1 v, 1 grp, 1 k FROM dual) GROUP BY grp,k HAVING APPROX_RANK(PARTITION BY grp ORDER BY APPROX_SUM(v) DESC) <= 1) WHERE rnk <= 1", "1"),
            ("cluster_id", "SELECT COUNT(*) FROM (SELECT CLUSTER_ID(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("cluster_probability", "SELECT COUNT(*) FROM (SELECT CLUSTER_PROBABILITY(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("cluster_set", "SELECT COUNT(*) FROM (SELECT CLUSTER_SET(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("cluster_distance", "SELECT COUNT(*) FROM (SELECT CLUSTER_DISTANCE(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("cluster_details", "SELECT COUNT(*) FROM (SELECT CLUSTER_DETAILS(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("feature_id", "SELECT COUNT(*) FROM (SELECT FEATURE_ID(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("feature_value", "SELECT COUNT(*) FROM (SELECT FEATURE_VALUE(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("feature_set", "SELECT COUNT(*) FROM (SELECT FEATURE_SET(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("feature_details", "SELECT COUNT(*) FROM (SELECT FEATURE_DETAILS(INTO 2 USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("prediction", "SELECT COUNT(*) FROM (SELECT PREDICTION(FOR cls USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("prediction_probability", "SELECT COUNT(*) FROM (SELECT PREDICTION_PROBABILITY(FOR cls USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("prediction_details", "SELECT COUNT(*) FROM (SELECT PREDICTION_DETAILS(FOR cls USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("prediction_set", "SELECT COUNT(*) FROM (SELECT PREDICTION_SET(FOR cls USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("prediction_cost", "SELECT COUNT(*) FROM (SELECT PREDICTION_COST(FOR cls COST ('A','B') VALUES ((0,1),(1,0)) USING x,z) OVER () resultval FROM (SELECT LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y, CASE WHEN LEVEL < 51 THEN 'A' ELSE 'B' END cls FROM dual CONNECT BY LEVEL <= 100)) WHERE resultval IS NOT NULL", "100"),
            ("prediction_bounds", "SELECT COUNT(*) FROM replay_training WHERE PREDICTION_BOUNDS(replay_glm,0.95 USING x,z).LOWER IS NOT NULL", "100"),
            ("domain_check", "SELECT CASE WHEN DOMAIN_CHECK(replay_positive,7) THEN 1 ELSE 0 END FROM dual", "1"),
            ("domain_check_type", "SELECT CASE WHEN DOMAIN_CHECK_TYPE(replay_positive,7) THEN 1 ELSE 0 END FROM dual", "1"),
            ("hier_caption", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_CAPTION(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_child_count", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_CHILD_COUNT(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_depth", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_DEPTH(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_description", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_DESCRIPTION(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_level", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_LEVEL(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_member_name", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_MEMBER_NAME(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_member_unique_name", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_MEMBER_UNIQUE_NAME(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_order", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_ORDER(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_has_children", "SELECT COUNT(*) FROM replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_HAS_CHILDREN(replay_h))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
        };
        foreach (var (name, sql, expected) in cases)
        {
            await using var command = db.CreateCommand();
            command.CommandTimeout = 30;
            command.CommandText = sql;
            string? observed = null, problem = null;
            try
            {
                await using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                    observed = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture);
                if (await reader.ReadAsync()) throw new InvalidDataException(name + " returned extra rows");
            }
            catch (OracleException ex) { problem = ex.Message.Split('\n')[0]; }
            var status = problem != null ? "Rejected" : observed == expected ? "Verified" : "Mismatch";
            Console.WriteLine($"CONTEXT {name} {status} {observed} {problem}");
            if (status == "Verified") required.Remove(name);
            evidence.Add(JsonSerializer.Serialize(new {version,name,sql,expected,observed,status,problem}));
        }
        File.WriteAllLines("artifacts/native-live/Oracle.context.jsonl", evidence);
        if (required.Count != 0) throw new InvalidDataException("Lost native context evidence: " + string.Join(", ",required));
    }
}
