using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using Oracle.ManagedDataAccess.Client;

internal static class OracleContextReplay
{
    // These full statements exercise server grammar separately from scalar compilation.
    public static async Task Run(DbConnection db, string version)
    {
        var required = new HashSet<string> { "sys_xqfndatim", "json_id", "av_aggregate", "feature_compare", "hier_count",
            "hier_has_children", "hier_position", "ora_dm_partition_name", "sys_op_convert", "sys_xqfnpredtruth",
            "hextoref", "sys_xqdurdiv", "sys_xq_nrng", "xmlexists2", "xmlcast", "json_transform", "qualify", "collate", "columns", "make_ref", "csconvert", "approx_sum", "approx_count", "approx_rank", "cluster_id", "cluster_probability", "cluster_set", "cluster_distance", "cluster_details", "feature_id", "feature_value", "feature_set", "feature_details", "prediction", "prediction_probability", "prediction_details", "prediction_set", "prediction_cost", "prediction_bounds", "domain_check", "domain_check_type", "hier_caption", "hier_child_count", "hier_depth", "hier_description", "hier_level", "hier_member_name", "hier_member_unique_name", "hier_order", "share_of", "lag_diff", "lag_diff_percent", "lead_diff", "lead_diff_percent", "average_rank", "sys_dburigen", "sys_fnmatches", "sys_fnreplace", "sys_op_vecbit", "sys_op_distinct", "sys_xqformatnum", "sys_xqresvuri", "sys_xqllnmfrmqnm", "sys_xqnspfrmqnm", "object2xml", "lob_value", "oson", "sys_jsonconvscalar", "sys_cons_any_scalar", "sys_get_any_scalar" };
        var evidence = new List<string>();
        var cases = new (string Name, string Sql, string Expected)[]
        {
            ("binding_count", "SELECT cnt FROM GRAPH_TABLE (replay_graph MATCH (a) (-[e]->(b)){1,2} COLUMNS (BINDING_COUNT(b) AS cnt))", "1"),
            ("previous", "SELECT val FROM (SELECT 1 k, 0 val FROM dual) MODEL DIMENSION BY (k) MEASURES (val) RULES ITERATE (5) UNTIL (PREVIOUS(val[1]) = 2) (val[1] = val[1] + 1)", "3"),
            ("currentv", "SELECT val FROM (SELECT 1 k, 0 val FROM dual) MODEL DIMENSION BY (k) MEASURES (val) RULES (val[1] = CURRENTV(k))", "1"),
            ("calendar_since", "SELECT CASE WHEN CALENDAR_SINCE(SYSDATE-2,'LONG') LIKE '2 days%' THEN 1 ELSE 0 END FROM dual", "1"),
            ("vector_origin", "SELECT VECTOR_NORM(VECTOR_ORIGIN(3,FLOAT32)) FROM dual", "0"),
            ("ora_ibg_bucket", "SELECT ORA_IBG_BUCKET(1,7,'int') FROM dual", "0"),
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
            ("hier_caption", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_caption(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_child_count", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_child_count(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_depth", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_depth(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_description", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_description(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_level", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_level(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_member_name", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_member_name(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_member_unique_name", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_member_unique_name(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_order", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (hier_order(CURRENT MEMBER WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("hier_has_children", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (CASE WHEN HIER_HAS_CHILDREN(CURRENT MEMBER WITHIN HIERARCHY replay_h) THEN 1 ELSE 0 END))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed=0", "1"),
            ("hier_column", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_COLUMN(CURRENT MEMBER WITHIN HIERARCHY replay_h, k)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed=1", "1"),
            ("hier_position", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_POSITION(CURRENT MEMBER IN HIER_MEMBER_SET(CURRENT MEMBER) WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed=1", "1"),
            ("hier_count", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_COUNT(HIER_MEMBER_SET(CURRENT MEMBER) WITHIN HIERARCHY replay_h)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed=1", "1"),
            ("hier_listagg", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_LISTAGG(amt[HIER_MEMBER_SET(CURRENT MEMBER) WITHIN HIERARCHY replay_h], ',')))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("share_of", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (SHARE_OF(amt HIERARCHY replay_h PARENT)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("lag_diff", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (lag_diff(amt) OVER (HIERARCHY replay_h OFFSET 1)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NULL", "1"),
            ("lag_diff_percent", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (lag_diff_percent(amt) OVER (HIERARCHY replay_h OFFSET 1)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NULL", "1"),
            ("lead_diff", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (lead_diff(amt) OVER (HIERARCHY replay_h OFFSET 1)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NULL", "1"),
            ("lead_diff_percent", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (lead_diff_percent(amt) OVER (HIERARCHY replay_h OFFSET 1)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NULL", "1"),
            ("average_rank", "SELECT COUNT(*) FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (AVERAGE_RANK() OVER (HIERARCHY replay_h ORDER BY amt DESC)))) WHERE replay_h.level_name='LEAF_LEVEL' AND observed IS NOT NULL", "1"),
            ("av_aggregate", "SELECT AV_AGGREGATE(amt) FROM replay_av FACT ROWS", "7"),
            ("ora_dm_partition_name", "SELECT COUNT(*) FROM replay_training WHERE ORA_DM_PARTITION_NAME(replay_glm USING x,z) IS NULL AND PREDICTION(replay_glm USING x,z) IS NOT NULL", "100"),
            ("feature_compare", "SELECT COUNT(*) FROM replay_training WHERE ABS(FEATURE_COMPARE(replay_nmf USING x,z AND USING x,z)) < 0.000001", "100"),
            ("sys_dburigen", "SELECT CASE WHEN SYS_DBURIGEN(t.item_id) IS NOT NULL THEN 1 ELSE 0 END FROM replay_pk t", "1"),
            ("sys_fnmatches", "SELECT CASE WHEN SYS_FNMATCHES('abc','a.*') THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_fnreplace", "SELECT SYS_FNREPLACE('abc','a','x') FROM dual", "xbc"),
            ("sys_op_adt2bin", "SELECT CASE WHEN SYS_OP_ADT2BIN(itemval) IS NOT NULL THEN 1 ELSE 0 END FROM replay_xquery", "1"),
            ("sys_op_vecbit", "SELECT SYS_OP_VECBIT(HEXTORAW('FF'),1) FROM dual", "1"),
            ("sys_op_distinct", "SELECT CASE WHEN SYS_OP_DISTINCT(1,2) THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_op_csconv", "SELECT SYS_OP_CSCONV('abc',873,873) FROM dual", "abc"),
            ("sys_op_convert", "SELECT SYS_OP_CONVERT('abc','AL32UTF8','AL32UTF8') FROM dual", "abc"),
            ("sys_op_part_id", "SELECT CASE WHEN SYS_OP_PART_ID(ROWID) IS NOT NULL THEN 1 ELSE 0 END FROM replay_items", "1"),
            ("sys_op_oidvalue", "SELECT CASE WHEN SYS_OP_OIDVALUE(replay_pk,1,0) IS NOT NULL THEN 1 ELSE 0 END FROM replay_pk t", "1"),
            ("sys_xmlinstr", "SELECT SYS_XMLINSTR(doc,'/r/a') FROM replay_objects", "1"),
            ("sys_xmlcontains", "SELECT CASE WHEN SYS_XMLCONTAINS(doc,'/r/a') THEN 1 ELSE 0 END FROM replay_objects", "1"),
            ("sys_xqindxof", "SELECT XMLCAST(SYS_XQINDXOF(tokens,XMLQUERY('\"ab\"' RETURNING CONTENT),NULL) AS NUMBER) FROM replay_sequences", "1"),
            ("sys_xqformatnum", "SELECT SYS_XQFORMATNUM(aval,'00') FROM replay_codes", "65"),
            ("sys_xqresvuri", "SELECT SYS_XQRESVURI('a','https://example.invalid/') FROM dual", "https://example.invalid/a"),
            ("sys_xqllnmfrmqnm", "SELECT SYS_XQLLNMFRMQNM(SYS_XQFNQNM('urn:test','v')) FROM dual", "v"),
            ("sys_xqnspfrmqnm", "SELECT SYS_XQNSPFRMQNM(SYS_XQFNQNM('urn:test','v')) FROM dual", "urn:test"),
            ("sys_xqnsp4pfx", "SELECT SYS_XQNSP4PFX('p',XMLTYPE('<p:r xmlns:p=\"urn:test\"/>')) FROM dual", "urn:test"),
            ("sys_xqrslvqnm", "SELECT CASE WHEN SYS_XQRSLVQNM('p:r',XMLTYPE('<p:r xmlns:p=\"urn:test\"/>')) IS NOT NULL THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_xqfnpredtruth", "SELECT CASE WHEN SYS_XQFNPREDTRUTH(aval,65) THEN 1 ELSE 0 END FROM replay_codes", "1"),
            ("sys_xqdurdiv", "SELECT SYS_XQDURDIV(INTERVAL '2' DAY, INTERVAL '1' DAY) FROM dual", "2"),
            ("sys_xqfndatim", "SELECT CASE WHEN SYS_XQFNDATIM(TIMESTAMP '2024-01-01 00:00:00 +00:00',TIMESTAMP '2024-01-01 12:00:00 +00:00') IS NOT NULL THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_xqdfltcolation", "SELECT CASE WHEN SYS_XQDFLTCOLATION() IS NOT NULL THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_xqlang", "SELECT CASE WHEN SYS_XQLANG(XMLTYPE('<r xml:lang=\"en\"/>')) THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_xq_nrng", "SELECT CASE WHEN SYS_XQ_NRNG(1,2) IS NOT NULL THEN 1 ELSE 0 END FROM dual", "1"),
            ("object2xml", "SELECT CASE WHEN OBJECT2XML(itemval) IS NOT NULL THEN 1 ELSE 0 END FROM replay_xquery", "1"),
            ("xmlqueryval", "SELECT XMLCAST(XMLQUERYVAL(seven RETURNING CONTENT) AS NUMBER) FROM replay_xquery", "7"),
            ("xmlexists2", "SELECT CASE WHEN XMLEXISTS2('/r/a' PASSING doc) THEN 1 ELSE 0 END FROM replay_objects", "1"),
            ("lob_value", "SELECT DBMS_LOB.SUBSTR(LOB_VALUE(firstval),3,1) FROM replay_lobs", "one"),
            ("json_check", "SELECT CASE WHEN JSON_CHECK(arr) THEN 1 ELSE 0 END FROM replay_objects", "1"),
            ("json_cast", "SELECT JSON_CAST(oneval, NUMBER) FROM replay_objects", "1"),
            ("oson", "SELECT CASE WHEN OSON(arr) IS NOT NULL THEN 1 ELSE 0 END FROM replay_objects", "1"),
            ("sys_jsonconvscalar", "SELECT CASE WHEN SYS_JSONCONVSCALAR(oneval) IS NOT NULL THEN 1 ELSE 0 END FROM replay_objects", "1"),
            ("sys_dom_compare", "SELECT SYS_DOM_COMPARE(doc,doc) FROM replay_objects", "0"),
            ("sys_cons_any_scalar", "SELECT CASE WHEN SYS_CONS_ANY_SCALAR(7) IS NOT NULL THEN 1 ELSE 0 END FROM dual", "1"),
            ("sys_get_any_scalar", "SELECT SYS_GET_ANY_SCALAR(SYS_CONS_ANY_SCALAR(7)) FROM dual", "7"),
            ("sys_xqbaseuri", "SELECT CASE WHEN SYS_XQBASEURI(node_seq) IS NULL THEN 1 ELSE 0 END FROM replay_sequences", "1"),
            ("sys_xqdocuri", "SELECT CASE WHEN SYS_XQDOCURI(node_seq) IS NULL THEN 1 ELSE 0 END FROM replay_sequences", "1"),
            ("sys_xqfnroot", "SELECT CASE WHEN SYS_XQFNROOT(node_seq) IS NOT NULL THEN 1 ELSE 0 END FROM replay_sequences", "1"),
            ("sys_xqmknoderef", "SELECT CASE WHEN SYS_XQMKNODEREF(elem,1) IS NOT NULL THEN 1 ELSE 0 END FROM replay_xquery", "1"),
            ("json_id", "SELECT CASE WHEN LENGTH(RAWTOHEX(JSON_ID('OID')))=24 AND LENGTH(RAWTOHEX(JSON_ID('UUID')))=32 THEN 1 ELSE 0 END FROM dual", "1"),
            ("hextoref", "SELECT COUNT(*) FROM replay_items t JOIN replay_refs r ON REF(t) = HEXTOREF(r.refhex) WHERE t.item_id=7", "1"),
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
