using System.Data.Common;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using FirebirdSql.Data.FirebirdClient;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using MySql.Data.MySqlClient;
using Npgsql;
using Oracle.ManagedDataAccess.Client;


internal static class NativeReplay
{
    private sealed record Fixture(string Sql, string? Expected = null, int? ExpectedRows = null, int? MinimumRows = null,
        string? ExpectedError = null, string? Mode = null);
    public static async Task Run(DbConnection db, SqlAgentToolType dialect, string version)
    {
        var provider = dialect.ToString();
        var fixtures = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, Fixture>>>(
            File.ReadAllText("tools/native-inventory/replay.json"))![provider];
        foreach (var (name, fixture) in fixtures)
        {
            var checks = (fixture.Expected != null ? 1 : 0) + (fixture.ExpectedRows.HasValue ? 1 : 0)
                + (fixture.MinimumRows.HasValue ? 1 : 0)
                + (fixture.ExpectedError != null ? 1 : 0) + (fixture.Mode != null ? 1 : 0);
            if (fixture.Mode != null && (provider != "Oracle" || fixture.Mode is not ("Describe" or "Compare")))
                throw new InvalidDataException($"Unknown comparison mode for {provider}.{name}");
            if (checks != 1 || fixture.ExpectedRows < 0 || fixture.MinimumRows < 1)
                throw new InvalidDataException($"Expected exactly one valid result check for {provider}.{name}");
        }
        var recovery = RecoveryReplay.Cases(provider);
        using var projections = provider == "Oracle"
            ? JsonDocument.Parse(File.ReadAllText("tools/native-inventory/oracle-execution.json"))
            : null;
        var release = Version.Parse(string.Join(".", version.Split(' ')[0].Split("-V").Last().Split('.').Take(2)));
        var results = new List<string>();
        var available = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        async Task Setup(string sql)
        {
            await using var setup = db.CreateCommand();
            setup.CommandText = sql;
            await setup.ExecuteNonQueryAsync();
        }
        if (provider == "Postgres")
        {
            // Two distinct lockers create a real MultiXact. A guessed ID can abort
            // the PostgreSQL backend if no such MultiXact has been allocated.
            await Setup("CREATE TABLE replay_locks (v integer); INSERT INTO replay_locks VALUES (1)");
            await using (var other = new NpgsqlConnection(Environment.GetEnvironmentVariable("INVENTORY_CONNECTION")))
            {
                await other.OpenAsync();
                await using var first = await db.BeginTransactionAsync();
                await using var second = await other.BeginTransactionAsync();
                const string share = "SELECT v FROM replay_locks FOR SHARE";
                await Setup(share);
                await using var lockRow = new NpgsqlCommand(share, other, second);
                await lockRow.ExecuteNonQueryAsync();
                await Setup("CREATE TEMP TABLE replay_multi AS SELECT xmax AS mx FROM replay_locks");
                await first.CommitAsync();
                await second.CommitAsync();
            }
            await Setup("""
                CREATE TEMP VIEW replay_shape AS SELECT polygon '((0,0),(4,0),(0,3))' AS poly;
                CREATE TEMP VIEW replay_oid AS SELECT 'pg_class'::regclass AS rel,
                    'oid'::name AS att, 'pg_class_oid_index'::regclass AS idx;
                CREATE EXTENSION pageinspect;
                CREATE TEMP TABLE replay_text (v text COLLATE "C");
                INSERT INTO replay_text SELECT 'same' FROM generate_series(1,1000);
                CREATE INDEX replay_text_idx ON replay_text(v);
                CREATE PUBLICATION inventory_pub;
                SELECT pg_replication_origin_create('inventory');
                -- Materialize the single status row independently of replay ordering.
                SELECT pg_replication_origin_session_setup('inventory');
                SELECT pg_replication_origin_session_reset();
                CREATE TEMP TABLE hash_parts(i integer) PARTITION BY HASH(i);
                CREATE TYPE pg_temp.mood AS ENUM ('low','high');
                CREATE TYPE pg_temp.item AS (x integer);
                CREATE FUNCTION pg_temp.replay_sql() RETURNS int LANGUAGE sql AS 'SELECT 1';
                CREATE FUNCTION pg_temp.replay_pl() RETURNS int LANGUAGE plpgsql AS 'BEGIN RETURN 1; END';
                CREATE TEMP VIEW replay_routines AS SELECT
                  'pg_catalog.plpgsql_call_handler()'::regprocedure::oid AS handlerid,
                  ARRAY[]::text[] AS emptyopts, 'pg_foreign_server'::regclass::oid AS serverid,
                  'pg_temp.replay_sql()'::regprocedure::oid AS sqlid,
                  'pg_temp.replay_pl()'::regprocedure::oid AS plid,
                  'pg_catalog.int4abs(integer)'::regprocedure::oid AS internalid,
                  'pg_temp.mood'::regtype::oid AS moodid;
                CREATE TEMP TABLE replay_lo AS SELECT lo_from_bytea(0,decode('414243','hex')) AS loid,
                  262144 AS modeval, ROW(7)::pg_temp.item AS recval;
                CREATE TEMP VIEW replay_fd AS SELECT lo_open(loid,modeval) AS fd,
                  1 AS i, 2 AS j, 0 AS zeroid, 1::bigint AS big FROM replay_lo;
                CREATE TEMP SEQUENCE replay_seq;
                SELECT nextval('replay_seq');
                CREATE TEMP TABLE replay_parts(i int) PARTITION BY RANGE(i);
                CREATE TEMP TABLE replay_freq AS SELECT k % 3 AS a, k % 3 AS b FROM generate_series(1,90) AS k;
                CREATE STATISTICS replay_freq_mcv (mcv) ON a,b FROM replay_freq;
                ANALYZE replay_freq;
                CREATE TEMP VIEW replay_mcv AS SELECT d.stxdmcv FROM pg_statistic_ext_data d
                  JOIN pg_statistic_ext s ON s.oid=d.stxoid WHERE s.stxrelid='replay_freq'::regclass;
                CREATE TEMP VIEW replay AS SELECT 1::integer AS i, 2::integer AS j,
                  'low'::pg_temp.mood AS lo, 'high'::pg_temp.mood AS hi,
                  XMLPARSE(DOCUMENT '<root/>') AS xmldoc, 'hash_parts'::regclass AS hashid,
                  ARRAY[1,2] AS nums, '[1,2]'::json AS ja, '[1,2]'::jsonb AS jb,
                  '{"x":1}'::json AS jo, '{"x":1}'::jsonb AS bo,
                  '$[*]'::jsonpath AS jp, '[1,3)'::int4range AS rg, '{[1,3)}'::int4multirange AS mr,
                  '[1,2]'::int4range AS rg2, '{[1,2)}'::int4multirange + '{[2,3)}'::int4multirange AS mr2,
                  '2024-01-02 12:00:00+00'::timestamptz AS stamp,
                  'replay_seq'::regclass AS seqid, 'replay_parts'::regclass AS partid,
                  'pg_class'::regclass::oid AS oidval, 'pg_class'::regclass AS rel,
                  pg_current_snapshot() AS snap, txid_current_snapshot() AS tsnap,
                  pg_backend_pid() AS pid, 'simple'::regdictionary AS dictid,
                  'hello'::tsvector AS vec, ARRAY['A'::"char"] AS weights,
                  'default'::text AS parsername, 1663::oid AS spaceid,
                  'pg_class'::text AS relname, 12::money AS amount, '23 25'::oidvector AS types,
                  '(0,1)'::tid AS tid1, '(0,2)'::tid AS tid2, 'x'::name AS nm,
                  1::bigint AS big, 'r'::"char" AS kindcode, 10::oid AS roleid,
                  'hello'::varchar AS vc, 'hello'::bpchar AS bc, '10'::bit varying AS bits,
                  ARRAY['postgres=r/postgres'::aclitem] AS aclarr, 'postgres=r/postgres'::aclitem AS aclval,
                  true AS yes, NULL::pg_temp.item AS rec,
                  '[{"x":1}]'::json AS jas, '[{"x":1}]'::jsonb AS jbs,
                  ARRAY['pg_catalog','pg_class'] AS objnames, ARRAY[]::text[] AS objargs,
                  ARRAY['fillfactor=80'] AS opts, 0::integer AS zeroid,
                  (SELECT oid FROM pg_database WHERE datname=current_database()) AS dboid,
                  'english'::regconfig AS langid, 'hello'::tsquery AS tsq,
                  'C'::text AS sortname, (SELECT oid FROM pg_collation WHERE collname='C' LIMIT 1) AS collid,
                  (SELECT oid FROM pg_opclass WHERE opcname='int4_ops' AND opcmethod=403 LIMIT 1) AS opid,
                  'english'::regconfig AS cfg, 'pg_class'::regclass AS cls,
                  '1'::xid8 AS xidval, '1'::xid AS oldxid;
                """);
            // Close a WAL range containing heap changes before opening the decoding slot.
            await Setup("CHECKPOINT");
            await Setup("SELECT pg_switch_wal()");
            await Setup("CHECKPOINT");
            await Setup("""
                CREATE TEMP TABLE replay_summary AS
                SELECT tli AS timeline, start_lsn AS firstlsn, end_lsn AS lastlsn
                FROM pg_available_wal_summaries() WITH NO DATA
                """);
            for (var attempt = 0; attempt < 60; attempt++)
            {
                await using var summary = db.CreateCommand();
                summary.CommandText = """
                    INSERT INTO replay_summary
                    SELECT tli, start_lsn, end_lsn FROM pg_available_wal_summaries()
                    WHERE EXISTS (SELECT 1 FROM pg_wal_summary_contents(tli,start_lsn,end_lsn))
                    ORDER BY end_lsn DESC LIMIT 1
                    """;
                if (await summary.ExecuteNonQueryAsync() == 1) break;
                if (attempt == 59) throw new InvalidDataException("No nonempty WAL summary");
                await Task.Delay(500);
            }
            // A temporary slot disappears after the first negative probe. Keep a
            // named slot in the disposable database until both peeks finish.
            // must see the same BEGIN, INSERT and COMMIT without consuming the change.
            await Setup("CREATE TABLE replay_changes (id int)");
            await Setup("SELECT pg_create_logical_replication_slot('replay_slot','test_decoding')");
            await Setup("INSERT INTO replay_changes VALUES (7)");
            // Exercise callback-only routines through their owners. These are separate
            // from compiled scalar call results and never promote a Pending row.
            var callbacks = new List<string>();
            async Task CheckOwner(string names, string query, string expected)
            {
                await using var owner = db.CreateCommand();
                owner.CommandText = query;
                var observed = Convert.ToString(await owner.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
                if (observed != expected) throw new InvalidDataException($"{names}: expected {expected}, got {observed}");
                callbacks.Add(JsonSerializer.Serialize(new {names,query,expected,observed,version}));
                Console.WriteLine($"OWNER {names} {observed}");
            }
            // The oid argument alone cannot supply a call collation. A real text index
            // invokes B-tree support procedure 4 with its index column collation.
            await CheckOwner("btvarstrequalimage", """
                SELECT m.allequalimage FROM bt_metap('replay_text_idx') m
                JOIN pg_index i ON i.indexrelid='replay_text_idx'::regclass
                JOIN pg_opclass c ON c.oid=i.indclass[0]
                JOIN pg_amproc a ON a.amprocfamily=c.opcfamily AND a.amproclefttype=c.opcintype
                  AND a.amprocrighttype=c.opcintype AND a.amprocnum=4
                WHERE a.amproc='btvarstrequalimage(oid)'::regprocedure
                """, "True");
            await CheckOwner("plpgsql_call_handler", """
                SELECT pg_temp.replay_pl() FROM pg_language
                WHERE lanname='plpgsql' AND lanplcallfoid='pg_catalog.plpgsql_call_handler()'::regprocedure
                """, "1");
            await Setup("DO LANGUAGE plpgsql 'BEGIN PERFORM 1; END'");
            await CheckOwner("plpgsql_inline_handler", """
                SELECT p.proname FROM pg_language l JOIN pg_proc p ON p.oid=l.laninline WHERE l.lanname='plpgsql'
                """, "plpgsql_inline_handler");
            await CheckOwner("dsnowball_init dsnowball_lexize", """
                SELECT array_to_string(ts_lexize(d.oid::regdictionary,'running'),',')
                FROM pg_ts_dict d JOIN pg_ts_template t ON d.dicttemplate=t.oid
                JOIN pg_proc i ON i.oid=t.tmplinit JOIN pg_proc x ON x.oid=t.tmpllexize
                WHERE d.dictname='english_stem' AND i.proname='dsnowball_init' AND x.proname='dsnowball_lexize'
                """, "run");
            await CheckOwner("range_intersect_agg_transfn", """
                SELECT range_intersect_agg(v)::text FROM (VALUES ('[1,5)'::int4range),('[3,7)'::int4range)) s(v)
                WHERE EXISTS (SELECT 1 FROM pg_aggregate a JOIN pg_proc p ON p.oid=a.aggtransfn
                  WHERE a.aggfnoid='range_intersect_agg(anyrange)'::regprocedure AND p.proname='range_intersect_agg_transfn')
                """, "[3,5)");
            await CheckOwner("multirange_intersect_agg_transfn", """
                SELECT range_intersect_agg(v)::text FROM (VALUES ('{[1,5)}'::int4multirange),('{[3,7)}'::int4multirange)) s(v)
                WHERE EXISTS (SELECT 1 FROM pg_aggregate a JOIN pg_proc p ON p.oid=a.aggtransfn
                  WHERE a.aggfnoid='range_intersect_agg(anymultirange)'::regprocedure AND p.proname='multirange_intersect_agg_transfn')
                """, "{[3,5)}");
            File.WriteAllLines("artifacts/native-live/Postgres.callbacks.jsonl",callbacks);
        }
        if (provider == "Oracle")
        {
            async Task OracleFixture(string sql)
            {
                try { await Setup(sql); }
                catch (OracleException ex) { Console.WriteLine($"Fixture unavailable: {ex.Message.Split('\n')[0]}"); }
            }
            await OracleFixture("CREATE TYPE replay_item AS OBJECT (item_id NUMBER)");
            await OracleFixture("""
                CREATE VIEW replay_xquery AS SELECT replay_item(7) itemval, CAST(',' AS VARCHAR2(1)) delimiter_val,
                  XMLQUERY('document { <r>hello</r> }' RETURNING CONTENT) docnode,
                  XMLQUERY('("hello","world")' RETURNING CONTENT) wordsval,
                  XMLQUERY('7' RETURNING CONTENT) seven, XMLQUERY('"hello"' RETURNING CONTENT) wordval,
                  XMLTYPE('<r>hello</r>').extract('/r') elem FROM dual
                """);
            await OracleFixture("""
                CREATE VIEW replay_codes AS SELECT SYS_XQPOLYSUB(SYS_XQSTR2CODEP('A'),SYS_XQSTR2CODEP('A')) zeroval, SYS_XQSTR2CODEP('A') aval,
                  SYS_XQSTR2CODEP('B') bval, SYS_XQSTR2CODEP('Q') squareval,
                  SYS_XQSTR2CODEP(' ') spaceval, SYS_XQSTR2CODEP('@') sixtyfour FROM dual
                """);
            await OracleFixture("""
                CREATE VIEW replay_sequences AS SELECT SYS_XQCON2SEQ(elem) node_seq,
                  SYS_XQTOKENIZE('ab,cd',',',NULL) tokens, delimiter_val FROM replay_xquery
                """);
            await OracleFixture("CREATE VIEW replay_nodes AS SELECT t.node_ref FROM replay_xquery r, XMLTABLE('/r' PASSING r.docnode RETURNING SEQUENCE BY REF COLUMNS node_ref XMLTYPE (SEQUENCE) BY REF PATH '.') t");
            await OracleFixture("CREATE DOMAIN replay_positive AS NUMBER CHECK (replay_positive > 0)");
            await OracleFixture("CREATE VIEW replay_dim AS SELECT 1 k, 'Leaf' labelval, 7 amount FROM dual");
            await OracleFixture("""
                CREATE ATTRIBUTE DIMENSION replay_attr USING replay_dim
                ATTRIBUTES (k, labelval)
                LEVEL leaf_level KEY k MEMBER NAME labelval MEMBER CAPTION labelval MEMBER DESCRIPTION labelval
                ALL MEMBER NAME 'Total'
                """);
            await OracleFixture("CREATE HIERARCHY replay_h USING replay_attr (leaf_level)");
            await OracleFixture("""
                CREATE ANALYTIC VIEW replay_av USING replay_dim
                DIMENSION BY (replay_attr KEY k REFERENCES k HIERARCHIES (replay_h DEFAULT))
                MEASURES (amt FACT amount AGGREGATE BY SUM)
                """);
            foreach (var measure in new[] { "hier_caption", "hier_child_count", "hier_depth", "hier_description", "hier_level", "hier_member_name", "hier_member_unique_name", "hier_order", "hier_has_children" })
                await OracleFixture($"""
                    CREATE ANALYTIC VIEW av_{measure} USING replay_dim
                    DIMENSION BY (replay_attr KEY k REFERENCES k HIERARCHIES (replay_h DEFAULT))
                    MEASURES (amt FACT amount AGGREGATE BY SUM, observed AS ({measure}(replay_h)))
                    """);
            await OracleFixture("CREATE VIEW replay_training AS SELECT LEVEL id, LEVEL x, MOD(LEVEL,7) z, LEVEL*2+MOD(LEVEL,3) y FROM dual CONNECT BY LEVEL <= 100");
            await OracleFixture("""
                DECLARE
                  settings DBMS_DATA_MINING.SETTING_LIST;
                BEGIN
                  settings('ALGO_NAME') := 'ALGO_GENERALIZED_LINEAR_MODEL';
                  DBMS_DATA_MINING.CREATE_MODEL2(model_name=>'REPLAY_GLM', mining_function=>'REGRESSION',
                    data_query=>'SELECT id,x,z,y FROM replay_training', case_id_column_name=>'ID',
                    target_column_name=>'Y', set_list=>settings);
                END;
                """);
            await OracleFixture("""
                DECLARE
                  settings DBMS_DATA_MINING.SETTING_LIST;
                BEGIN
                  settings('ALGO_NAME') := 'ALGO_NONNEGATIVE_MATRIX_FACTOR';
                  DBMS_DATA_MINING.CREATE_MODEL2(model_name=>'REPLAY_NMF', mining_function=>'FEATURE_EXTRACTION',
                    data_query=>'SELECT id,x,z FROM replay_training', case_id_column_name=>'ID', set_list=>settings);
                END;
                """);
            await OracleFixture("CREATE TABLE replay_items OF replay_item");
            await OracleFixture("CREATE TABLE replay_pk OF replay_item (PRIMARY KEY (item_id)) OBJECT IDENTIFIER IS PRIMARY KEY");
            await OracleFixture("INSERT INTO replay_pk VALUES (replay_item(7))");
            await OracleFixture("""
                CREATE VIEW replay_patch AS SELECT XMLTYPE('<r>before</r>') source_doc,
                  XMLDIFF(XMLTYPE('<r>before</r>'), XMLTYPE('<r>after</r>')) edits FROM dual
                """);
            await OracleFixture("INSERT INTO replay_items VALUES (replay_item(7))");
            await OracleFixture("CREATE VIEW replay_refs AS SELECT REF(t) itemref, REFTOHEX(REF(t)) refhex, REFTORAW(REF(t)) refraw FROM replay_items t");
            await OracleFixture("CREATE TABLE replay_legacy (legacy_text LONG)");
            await OracleFixture("INSERT INTO replay_legacy VALUES ('migration sample')");
            await OracleFixture("CREATE TABLE replay_migrated (content CLOB)");
            await OracleFixture("CREATE VIEW replay_quantiles AS SELECT APPROX_PERCENTILE_DETAIL(7) detailval FROM dual");
            // One directed edge gives exactly one binding in the graph fixture.
            await OracleFixture("CREATE TABLE replay_vertices (id NUMBER PRIMARY KEY)");
            await OracleFixture("INSERT INTO replay_vertices VALUES (1)");
            await OracleFixture("INSERT INTO replay_vertices VALUES (2)");
            await OracleFixture("CREATE TABLE replay_edges (id NUMBER PRIMARY KEY, src NUMBER REFERENCES replay_vertices(id), dst NUMBER REFERENCES replay_vertices(id))");
            await OracleFixture("INSERT INTO replay_edges VALUES (10,1,2)");
            await OracleFixture("""
                CREATE PROPERTY GRAPH replay_graph
                VERTEX TABLES (replay_vertices KEY (id))
                EDGE TABLES (replay_edges KEY (id)
                  SOURCE KEY (src) REFERENCES replay_vertices (id)
                  DESTINATION KEY (dst) REFERENCES replay_vertices (id))
                """);
            await Setup("CREATE VIEW replay_ids AS SELECT 'OID' AS idtext FROM dual");
            await Setup("CREATE TABLE replay_partition (k NUMBER) PARTITION BY RANGE (k) (PARTITION p1 VALUES LESS THAN (10))");
            await Setup("INSERT INTO replay_partition VALUES (7)");
            await Setup("CREATE VIEW replay_qnames AS SELECT SYS_XQFNQNM('urn:test','v') qnameval FROM dual");
            await Setup("""
                CREATE VIEW replay_inputs AS SELECT 1 ival, 2 jval, 'abc' labelval, 873 charsetval,
                  DATE '2024-01-03' dt, 'LONG' unitval, CAST(NULL AS VARCHAR2(32)) calendarval,
                  USER ownername, 'REPLAY_PARTITION' tabname, HEXTORAW('4142') rawval,
                  TO_BLOB(HEXTORAW('4142')) blobval, BFILENAME('REPLAY_UNUSED','fixture') fileval,
                  XMLTYPE('<r xmlns:p="urn:test"><a>7</a></r>') doc, '/r/a' pathval, 'p' prefixval FROM dual
                """);
            await OracleFixture("CREATE VIEW replay_lobs AS SELECT TO_CLOB('one') firstval, TO_CLOB('two') secondval, TO_BLOB(HEXTORAW('4142')) payload FROM dual");
            await OracleFixture("CREATE TYPE replay_numbers AS TABLE OF NUMBER");
            await OracleFixture("CREATE VIEW replay_sets AS SELECT replay_numbers(1,2,2) collectionval FROM dual");
            await OracleFixture("CREATE VIEW replay_buckets AS SELECT DATE '2024-01-03' dt, INTERVAL '1' DAY bucketwidth FROM dual");
            await OracleFixture("""
                CREATE VIEW replay_dates AS SELECT DATE '2024-01-03' dt, DATE '2024-01-01' startval,
                  DATE '2024-01-04' plusday, DATE '2024-01-10' plusweek, DATE '2024-02-03' plusmonth,
                  DATE '2024-04-03' plusquarter, DATE '2025-01-03' plusyear, DATE '2024-01-31' endmonth,
                  DATE '2024-03-31' endquarter, DATE '2024-12-31' endyear FROM dual
                """);
            await OracleFixture("CREATE VIEW replay_binary AS SELECT TO_VECTOR('[3]',8,BINARY) binvec FROM dual");
            await OracleFixture("CREATE VIEW replay_sort AS SELECT SYS_OP_DESCEND(1) descval, SYS_OP_NUMTORAW(1) numraw FROM dual");
            await OracleFixture("""
                CREATE VIEW replay_transform AS SELECT XMLTYPE('<r>hello</r>') doc,
                  XMLTYPE('<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"><xsl:template match="/"><out><xsl:value-of select="r"/></out></xsl:template></xsl:stylesheet>') styleval FROM dual
                """);
            await OracleFixture("CREATE VIEW replay_spatial AS SELECT MDSYS.SDO_GEOMETRY(3001,NULL,MDSYS.SDO_POINT_TYPE(1,2,3),NULL,NULL) geom FROM dual");
            await OracleFixture("CREATE VIEW replay_sparse AS SELECT TO_VECTOR('[5,[1,3],[2,4]]',5,FLOAT32,SPARSE) sparseval FROM dual");
            await OracleFixture("""
                CREATE VIEW replay_objects AS SELECT XMLTYPE('<r><a>7</a></r>') doc, XMLTYPE('<b>8</b>') nodeval,
                  DATE '2024-01-03' dt, SYSTIMESTAMP tsval, HEXTORAW('FF') rawval,
                  JSON('[1,2]') arr, JSON('[2,3]') arr2, JSON('1') oneval, JSON('2') twoval,
                  JSON('{}') opts, JSON('","') sep, TRUE flagval,
                  TO_VECTOR('[1,0,1]') va, TO_VECTOR('[0,1,1]') vb,
                  SYS.ODCINUMBERLIST(1,2,2) collectionval,
                  (SELECT APPROX_COUNT_DISTINCT_DETAIL(1) FROM dual) approxval,
                  (SELECT BITMAP_CONSTRUCT_AGG(1) FROM dual) bitmapval FROM dual
                """);
        }
        if (provider == "Oracle")
        {
            await OracleContextReplay.Run(db,version);
            await Setup("CREATE INDEX replay_k_idx ON replay_partition(k)");
            await Setup("""
                CREATE VIEW replay_typed AS SELECT p.rowid rid, p.k kval, 0 zeroarg, 1 ival,
                  'int' ice_type, 'abc' labelval, 'AL32UTF8' cs, 32 buflen, 1.0d dblval,
                  USER ownername, 'REPLAY_PK' tabname, 'REPLAY_GLM' modelval,
                  HEXTORAW('4142') rawval, HEXTORAW('0123456789ABCDEF0123456789ABCDEF') etagval,
                  TO_BLOB(HEXTORAW('3C722F3E')) blobval, TO_CLOB('<r/>') xmltext,
                  XMLTYPE('<r><a>7</a></r>') doc, JSON('{"a":7}') jsonval,
                  XMLTYPE('<p:r xmlns:p="urn:test"/>').extract('/*') nsnode,
                  'p' prefixval, 'p:r' qnameval, 'en' langval,
                  TO_TIMESTAMP_TZ('2024-01-03 12:34:56 UTC','YYYY-MM-DD HH24:MI:SS TZR') stampval
                FROM replay_partition p
                """);
            await Setup("""
                CREATE VIEW replay_collections AS SELECT 1 ival, replay_item(7) itemval,
                  SYS.ANYDATA.ConvertNumber(7) anyval, SYS.ODCINUMBERLIST(1,2) listval,
                  MDSYS.SDO_GEOMETRY(2001,NULL,MDSYS.SDO_POINT_TYPE(1,2,NULL),NULL,NULL) geom FROM dual
                """);
            await Setup("""
                CREATE VIEW replay_data AS SELECT 1 ival, CAST('abc' AS VARCHAR2(32)) txt,
                  XMLTYPE('<a>7</a>') leaf, HEXTORAW('4142') rawval,
                  SYS.ANYDATA.ConvertNumber(7) anyval,
                  MDSYS.SDO_GEOMETRY(2001,NULL,MDSYS.SDO_POINT_TYPE(1,2,NULL),NULL,NULL) geom,
                  MDSYS.SDO_DIM_ARRAY(MDSYS.SDO_DIM_ELEMENT('X',0,100,0.01),MDSYS.SDO_DIM_ELEMENT('Y',0,100,0.01)) dims
                FROM dual
                """);
            await Setup("""
                CREATE TABLE replay_physical TABLESPACE users AS SELECT DATE '2024-01-03' dval,
                  CAST('abc' AS VARCHAR2(32)) txt, JSON('{"a":"abc"}') jval FROM dual
                """);
            await Setup("CREATE VIEW replay_predicate AS SELECT aval,65 posval,1 ival,CAST(NULL AS VARCHAR2(1)) emptyval FROM replay_codes");
        }
        if (provider == "Firebird")
        {
            // Only in the disposable inventory database. Never log key material.
            await Setup("CREATE GLOBAL TEMPORARY TABLE replay_keys (priv VARBINARY(2048), pub VARBINARY(1024), msg VARBINARY(16), k VARBINARY(16), nonce VARBINARY(16), digest VARBINARY(32), cipher VARBINARY(256), sig VARBINARY(256), blockval VARBINARY(32)) ON COMMIT PRESERVE ROWS");
            await Setup("INSERT INTO replay_keys(priv,msg,k,nonce) VALUES(RSA_PRIVATE(256), '0123456789abcdef', GEN_UUID(), GEN_UUID())");
            await Setup("UPDATE replay_keys SET pub=RSA_PUBLIC(priv), digest=CRYPT_HASH(msg USING SHA256)");
            await Setup("UPDATE replay_keys SET cipher=RSA_ENCRYPT(msg KEY pub), sig=RSA_SIGN_HASH(digest KEY priv), blockval=ENCRYPT(msg USING AES MODE CBC KEY k IV nonce)");
        }
        if (provider == "Sqlite")
        {
            // These names are absent from the bundled build. Compile for the
            // exact, separately built source revision used by the test shell.
            var optional = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
                File.ReadAllText("tools/native-inventory/sqlite-optional.json"))!;
            var commands = new Dictionary<string, string>();
            foreach (var (name, spec) in optional)
            {
                var profile = new SqlProviderCapabilityProfile(dialect, new Version(3,46,0), null, null,
                    new Dictionary<string,string> { ["NATIVE_" + name.ToUpperInvariant()] = "1" });
                var document = SqlDocument.ParseQuery(spec[0].GetString()!, dialect);
                var command = SqlCoreFacade.CompileQuery(document, dialect,
                    new SqlPlanValidationContext("sqlite-optional"), new SqlExecutionPlanPolicy(), profile);
                if (command.Parameters.Length != 0) throw new InvalidDataException(name);
                commands.Add(name, command.Sql);
            }
            File.WriteAllText("artifacts/native-live/Sqlite.optional-sql.json", JsonSerializer.Serialize(commands));
            await using (var catalog = db.CreateCommand())
            {
                catalog.CommandText = "SELECT name FROM pragma_function_list";
                await using var reader = await catalog.ExecuteReaderAsync();
                while (await reader.ReadAsync()) available.Add(reader.GetString(0));
            }
            foreach (var module in new[] { "fts5", "fts4", "rtree" })
            {
                try
                {
                    await Setup(module == "rtree"
                        ? "CREATE VIRTUAL TABLE boxes USING rtree(id,x1,x2); INSERT INTO boxes VALUES(1,1,2)"
                        : $"CREATE VIRTUAL TABLE docs{module} USING {module}(body); INSERT INTO docs{module} VALUES('hello world')");
                }
                catch (SqliteException e) when (e.Message.Contains("no such module")) { }
            }
        }
        var names = File.ReadLines("docs/native-inventory/assessments.jsonl")
            .Select(line => JsonSerializer.Deserialize<JsonElement>(line))
            .Where(row => row.GetProperty("provider").GetString() == provider)
            .Select(row => row.GetProperty("id").GetString()!["function.".Length..]).ToHashSet();
        if (fixtures.Keys.Except(names).Any()) throw new InvalidDataException("Unknown replay fixture");
        // Allocate the one test OID before read-only replay. No catalog tuple is
        // inserted, but the allocation on this disposable primary is not rollbackable.
        if (provider == "Postgres" && !fixtures.ContainsKey("pg_nextoid"))
            throw new InvalidDataException("Missing disposable OID fixture");
        foreach (var name in names.OrderBy(n => n == "pg_nextoid" ? 0 : 1).ThenBy(n => n))
        {
            string? sql = null, problem = null, executedSql = null, nativeProblem = null;
            var status = "Pending";
            string? targetRejection = null;
            OraclePairReplay.Comparison? comparison = null;
            int rows = 0;
            if (fixtures.TryGetValue(name, out var fixture))
            {
                var originSession = provider == "Postgres" && name == "pg_replication_origin_session_progress";
                if (originSession) await Setup("SELECT pg_replication_origin_session_setup('inventory')");
                try
                {
                    var settings = new Dictionary<string,string> { ["NATIVE_" + name.ToUpperInvariant()] = "1" };
                    if (provider == "Sqlite" && fixture.Sql.Contains("WHERE MATCH("))
                        settings["NATIVE_MATCH"] = "1";
                    if (provider == "Sqlite" && fixture.Sql.Contains("GEOPOLY_AREA(", StringComparison.Ordinal))
                        settings["NATIVE_GEOPOLY_AREA"] = "1";
                    if (provider == "Oracle" && name is ("powermultiset" or "powermultiset_by_cardinality"))
                        settings["NATIVE_CARDINALITY"] = "1";
                    if (provider == "Oracle" && name is ("hextoref" or "rawtoref"))
                        settings[name == "hextoref" ? "NATIVE_REFTOHEX" : "NATIVE_REFTORAW"] = "1";
                    if (provider == "Postgres" && fixture.Sql.Contains("ROW_TO_JSON("))
                        settings["NATIVE_ROW_TO_JSON"] = "1";
                    var profile = new SqlProviderCapabilityProfile(dialect, release, null, null, settings);
                    var document = SqlDocument.ParseQuery(fixture.Sql, dialect);
                    CompiledSqlCommand Compile(SqlProviderCapabilityProfile target) =>
                        SqlCoreFacade.CompileQuery(document, dialect,
                            new SqlPlanValidationContext("native-replay"), new SqlExecutionPlanPolicy(), target);
                    if (recovery.TryGetValue(name, out var plan) && plan.Guard)
                    {
                        // Assert the actual release refuses the unsupported call, then
                        // preserve the old grammar-only projection as a negative control.
                        var entry = SqlCapabilityMatrix.ForProvider(dialect, profile).Capabilities
                            .Single(x => x.Id == "function." + name);
                        if (plan.VerifiedArity is int arity)
                        {
                            if (provider != "Oracle" || entry.Status != SqlCapabilityStatus.Supported ||
                                !entry.Detail.Contains($"argument counts {arity}.", StringComparison.Ordinal))
                                throw new InvalidDataException("Wrong verified arity " + name);
                        }
                        else if (provider == "Oracle" && name.StartsWith("sys_op_key_vector_",StringComparison.Ordinal))
                        {
                            if (entry.Status != SqlCapabilityStatus.Supported || !entry.Detail.Contains("grouped key vector"))
                                throw new InvalidDataException("Missing key vector grammar " + name);
                        }
                        else if (projections != null && projections.RootElement.TryGetProperty(name, out var projection)
                                 && projection.TryGetProperty("verifyQuery", out _))
                        {
                            if (entry.Status != SqlCapabilityStatus.Supported)
                                throw new InvalidDataException("Missing native query grammar " + name);
                        }
                        else if (entry.Status != SqlCapabilityStatus.Rejected)
                            throw new InvalidDataException("Unexpected native capability " + name);
                        try { Compile(profile); }
                        catch (SqlCompilationException ex) { targetRejection = entry.Status == SqlCapabilityStatus.Rejected ? entry.Detail : ex.Message; }
                        if (targetRejection == null) throw new InvalidDataException("Missing target rejection " + name);
                        if (provider == "Sqlite") settings["SQLITE_SOUNDEX"] = "1";
                        profile = new SqlProviderCapabilityProfile(dialect, null, null, null, settings);
                    }
                    var compiled = Compile(profile);
                    sql = compiled.Sql;
                    if (!sql.Contains(name + "(", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Native name missing");
                    if (fixture.Mode != null)
                    {
                        if (compiled.Parameters.Length != 0) throw new InvalidDataException("Unexpected comparison bind");
                        executedSql = sql;
                        comparison = await OraclePairReplay.Run(db, name, fixture.Mode, fixture.Sql, sql);
                        rows = comparison.Compiled.Rows;
                        problem = comparison.Compiled.Error;
                        nativeProblem = comparison.Direct.Error;
                        status = fixture.Mode == "Describe"
                            ? problem == null ? "Described" : "DescribeRejected"
                            : problem == null ? "RowCountChecked" : "ExecutionFailed";
                    }
                    else if (provider == "Postgres" && name.StartsWith("pg_event_trigger_", StringComparison.Ordinal))
                    {
                        // The trigger and test table exist only inside a rolled-back transaction.
                        var observed = await PostgresEventReplay.Run(name, sql);
                        rows = 1;
                        status = observed == fixture.Expected ? "Verified" : "Mismatch";
                        if (status == "Mismatch") problem = $"Expected {fixture.Expected}, observed {observed}";
                    }
                    else
                    {
                        await using var standby = provider == "Postgres" &&
                            name is ("pg_is_wal_replay_paused" or "pg_get_wal_replay_pause_state")
                            ? new NpgsqlConnection(new NpgsqlConnectionStringBuilder(
                                Environment.GetEnvironmentVariable("INVENTORY_CONNECTION")) { Port = 5433 }.ConnectionString)
                            : null;
                        if (standby != null) await standby.OpenAsync();
                        await using var command = (standby ?? db).CreateCommand();
                        // aclitem lacks a binary send function. Read the native text representation.
                        if (command is NpgsqlCommand pg && (name is "acldefault" or "aclexplode" or "makeaclitem"
                            or "aclinsert" or "aclremove" or "shell_in" or "shell_out" or "spg_poly_quad_compress" ||
                            (name.StartsWith("enum_", StringComparison.Ordinal) && name != "enum_send")))
                            pg.AllResultTypesAreUnknown = true;
                        command.CommandTimeout = 10;
                        command.CommandText = sql;
                        if (provider == "Oracle" && name is ("classifier" or "match_number" or "first" or "last" or "prev" or "next" or "sys_connect_by_path" or "cv" or "presentv" or "presentnnv" or "approx_percentile"))
                        {
                            // Only the expression comes from Core. Supply the required Oracle query context.
                            var start = sql.IndexOf(name + "(", StringComparison.OrdinalIgnoreCase);
                            var call = sql[start..(sql.IndexOf(')', start) + 1)];
                            if (name == "sys_connect_by_path")
                                {
                                // Oracle requires a constant separator, supplied by this test harness.
                                call = System.Text.RegularExpressions.Regex.Replace(call, "(?i)\"?sepval\"?", "'/'");
                                command.CommandText = $"SELECT {call} FROM (SELECT 'root' labelval, 1 id FROM dual) START WITH id=1 CONNECT BY PRIOR id=id-1";
                            }
                            else if (name == "approx_percentile")
                                command.CommandText = $"SELECT {call} WITHIN GROUP (ORDER BY v) FROM (SELECT 7 v FROM dual)";
                            else if (name is ("presentv" or "presentnnv"))
                            {
                                call = System.Text.RegularExpressions.Regex.Replace(call, "(?i)\"?cellval\"?", "cellval[1]");
                                command.CommandText = $"SELECT cellval FROM (SELECT 1 keyval, 5 cellval FROM dual) MODEL DIMENSION BY (keyval) MEASURES (cellval) RULES (cellval[1] = {call})";
                            }
                            else if (name == "cv")
                                command.CommandText = $"SELECT val FROM (SELECT 1 keyval, 0 val FROM dual) MODEL DIMENSION BY (keyval) MEASURES (val) RULES (val[1] = {call})";
                            else
                            {
                                var position = name == "next" ? 1 : 2;
                                command.CommandText = $"SELECT observed FROM (SELECT 7 v, 1 pos FROM dual UNION ALL SELECT 9, 2 FROM dual) MATCH_RECOGNIZE (ORDER BY pos MEASURES {call} AS observed ALL ROWS PER MATCH PATTERN (A A) DEFINE A AS v > 0) WHERE pos = {position}";
                            }
                        }
                        // PostgreSQL anonymous records require a column definition list in FROM.
                        // Embed just the compiled call in a fixed lateral test harness.
                        if (provider == "Postgres" && name is ("json_to_record" or "json_to_recordset" or "jsonb_to_record" or "jsonb_to_recordset"))
                        {
                            var start = sql.IndexOf(name + "(", StringComparison.OrdinalIgnoreCase);
                            var end = sql.IndexOf(')', start);
                            var call = sql[start..(end + 1)];
                            command.CommandText = $"SELECT item.x FROM replay CROSS JOIN LATERAL {call} AS item(x integer)";
                        }
                        if (provider == "Oracle" && fixture.Sql.EndsWith(" AS numeric_result FROM replay_codes", StringComparison.Ordinal))
                            command.CommandText = $"SELECT XMLCAST(numeric_result AS NUMBER) FROM ({sql})";
                        if (provider == "Oracle" && name == "json_id")
                            command.CommandText = $"SELECT LENGTH(RAWTOHEX(generated_id))/2 FROM ({sql})";
                        if (provider == "Oracle" && name == "xmlpatch")
                            command.CommandText = $"SELECT XMLCAST(XMLQUERY('/r/text()' PASSING patched RETURNING CONTENT) AS VARCHAR2(32)) FROM ({sql})";
                        foreach (var binding in compiled.Parameters)
                        {
                            var parameter = command.CreateParameter();
                            parameter.ParameterName = binding.Name;
                            parameter.Value = binding.Value ?? DBNull.Value;
                            if (name is ("enum_in" or "shell_in" or "shell_out") && parameter is NpgsqlParameter label)
                                label.NpgsqlDbType = NpgsqlTypes.NpgsqlDbType.Unknown;
                            command.Parameters.Add(parameter);
                        }
                        if (provider == "Oracle" && name == "to_lob")
                        {
                            // Oracle permits LONG conversion only in a migration statement.
                            command.CommandText = "INSERT INTO replay_migrated(content) " + sql;
                            executedSql = command.CommandText;
                            if (await command.ExecuteNonQueryAsync() != 1)
                                throw new InvalidDataException("Expected one migrated LONG");
                            command.CommandText = "SELECT DBMS_LOB.SUBSTR(content, 100, 1) FROM replay_migrated";
                        }
                        executedSql ??= command.CommandText;
                        await using var reader = await command.ExecuteReaderAsync();
                        string? scalar = null;
                        while (await reader.ReadAsync())
                        {
                            rows++;
                            if (fixture.Expected != null && !reader.IsDBNull(0))
                                scalar = reader.GetValue(0) is byte[] bytes ? Convert.ToHexString(bytes) :
                                    Convert.ToString(reader.GetValue(0), System.Globalization.CultureInfo.InvariantCulture);
                        }
                        status = fixture.MinimumRows is int minimum ?
                            (rows >= minimum ? "RowCountChecked" : "Mismatch") :
                            fixture.ExpectedRows is int count ?
                            (rows == count ? "RowCountChecked" : "Mismatch") :
                            rows == 1 && scalar == fixture.Expected ? "Verified" : "Mismatch";
                        if (status == "Mismatch")
                            problem = fixture.Expected != null
                                ? $"Expected {fixture.Expected}, observed {scalar ?? "NULL"} in {rows} row(s)"
                                : $"Expected {fixture.ExpectedRows?.ToString() ?? "at least " + fixture.MinimumRows} row(s), observed {rows}";
                    }
                }
                catch (Exception e)
                {
                    if (fixture.Mode != null) throw;
                    if (e is DbException && executedSql != null && name != "pg_nextoid")
                    {
                        // A known server rejection must also occur with the reviewed literal SQL.
                        // Do not repeat successful calls or retry non-database failures.
                        await using var control = db.CreateCommand();
                        control.CommandText = fixture.Sql;
                        control.CommandTimeout = 10;
                        if (control is NpgsqlCommand pg) pg.AllResultTypesAreUnknown = true;
                        try
                        {
                            await using var direct = await control.ExecuteReaderAsync();
                            while (await direct.ReadAsync()) { }
                        }
                        catch (DbException native)
                        {
                            nativeProblem = native.Message.Replace("\r", "").Replace("\n", " ");
                        }
                    }
                    status = sql == null ? "CompileFailed" : "ExecutionFailed";
                    problem = e.Message.Replace("\r", "").Replace("\n", " ");
                }
                finally
                {
                    if (provider == "Postgres" && name == "pg_nextoid")
                        await Setup("SET default_transaction_read_only = on");
                    if (originSession && db.State == System.Data.ConnectionState.Open)
                        await Setup("SELECT pg_replication_origin_session_reset()");
                }
            }
            else if (provider == "Sqlite" && !available.Contains(name))
            {
                status = "NotInPragma";
                // Confirm registry absence with a real statement in the disposable build.
                var args = name switch
                {
                    "affinity" or "unknown" => "1",
                    "datedebug" => "'2024-01-01'",
                    "expr_compare" or "expr_implies_expr" or "implies_nonnull_row" => "1,2",
                    "fpdecode" => "1.25,1,2",
                    "json_parse" => "'{}'",
                    "sqlite_crypt" => "'fixture',NULL",
                    "sqlite_offset" => "name",
                    _ => throw new InvalidDataException("Unreviewed unavailable name " + name)
                };
                await using var absent = db.CreateCommand();
                executedSql = absent.CommandText = $"SELECT {name}({args}) FROM sqlite_schema LIMIT 1";
                try
                {
                    await absent.ExecuteScalarAsync();
                    throw new InvalidDataException("Unexpectedly callable " + name);
                }
                catch (SqliteException ex) when (ex.SqliteErrorCode == 1 && ex.Message.Contains("no such function: " + name, StringComparison.OrdinalIgnoreCase))
                {
                    nativeProblem = ex.Message;
                    Console.WriteLine($"ABSENT {name} {nativeProblem}");
                }
            }
            if (db.State != System.Data.ConnectionState.Open) throw new InvalidOperationException($"Replay lost the {provider} session at {name}: {problem}");
            results.Add(JsonSerializer.Serialize(new {provider,version,name,status,rows,input=fixture?.Sql,sql,executedSql,nativeProblem,problem,comparison,targetRejection}));
            Console.WriteLine($"REPLAY {name} {status} {rows} {problem}");
        }
        if (provider == "Postgres")
        {
            await Setup("RESET default_transaction_read_only");
            await Setup("SELECT pg_drop_replication_slot('replay_slot')");
        }
        File.WriteAllLines($"artifacts/native-live/{provider}.replay.jsonl", results);
        if (provider == "Oracle")
            await Setup("CREATE SEARCH INDEX replay_json_idx ON replay_physical(jval) FOR JSON");
        await RecoveryReplay.Run(db, dialect, release, recovery);
        if (provider == "Oracle")
        {
            await Setup("CREATE TABLE replay_multi_json (id NUMBER, parts JSON) TABLESPACE users");
            await Setup("INSERT INTO replay_multi_json VALUES (1,JSON('{\"a\":[1,2]}'))");
            await Setup("CREATE MULTIVALUE INDEX replay_mvi ON replay_multi_json d (d.parts.a.numberOnly())");
            // Keep both principal components. The orthonormal transform
            // preserves the distance between the two test inputs (3,4 delta).
            await Setup("""
                DECLARE
                  settings DBMS_DATA_MINING.SETTING_LIST;
                BEGIN
                  settings('ALGO_NAME') := 'ALGO_SINGULAR_VALUE_DECOMP';
                  settings('SVDS_SCORING_MODE') := 'SVDS_SCORING_PCA';
                  DBMS_DATA_MINING.CREATE_MODEL2(model_name=>'REPLAY_PCA', mining_function=>'FEATURE_EXTRACTION',
                    data_query=>'SELECT id,x,z FROM replay_training', case_id_column_name=>'ID', set_list=>settings);
                END;
                """);
            await Setup("CREATE VIEW replay_atom AS SELECT CAST('7' AS CHAR(1)) atomval FROM dual");
            await OracleIndexReplay.Run(db, release);
            await OracleExecution.Run(db);
            await Followup89.NativeQueries(db, release);
            await Setup("""
                CREATE VIEW replay_members AS
                  SELECT replay_h.member_name memberval, replay_h.hier_order sortval
                  FROM replay_av HIERARCHIES(replay_h) WHERE replay_h.level_name='LEAF_LEVEL'
                """);
            await Followup89.ArrayFixture(db);
            await Setup("CREATE VIEW replay_array_rows AS SELECT 1 ord,3 val FROM dual UNION ALL SELECT 3,2 FROM dual UNION ALL SELECT 2,1 FROM dual");
            await Followup89.Arrays(db, release);
            await Setup("CREATE VIEW replay_steps AS SELECT 1 k FROM dual UNION ALL SELECT 4 FROM dual");
            await Setup("CREATE VIEW replay_values AS SELECT 1 k, 7 v FROM dual");
            await Setup("CREATE VIEW replay_rowids AS SELECT rid, DBMS_ROWID.ROWID_OBJECT(rid) expected_id FROM replay_typed");
            await Setup("CREATE VIEW replay_language AS SELECT XMLTYPE('<r xml:lang=\"en\"/>') doc FROM dual");
            await Followup89.NativeValues(db);
            await Followup89.PublicQueries(db, release);
        }
        if (provider is "Oracle" or "Postgres") await Followup89.Native(db,provider,version,results);
    }
}
