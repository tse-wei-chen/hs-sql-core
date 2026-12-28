using System.Data.Common;
using System.Text.Json;
using System.Text.RegularExpressions;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.SqlParsing;
using Oracle.ManagedDataAccess.Client;

internal static partial class Followup89
{
    internal static async Task AnalyticFixture(Func<string,Task> setup)
    {
        await setup("CREATE VIEW replay_dim AS SELECT 1 k, 'Leaf' labelval, 7 amount FROM dual");
        await setup("""
            CREATE ATTRIBUTE DIMENSION replay_attr USING replay_dim
            ATTRIBUTES (k, labelval)
            LEVEL leaf_level KEY k MEMBER NAME labelval MEMBER CAPTION labelval MEMBER DESCRIPTION labelval
            ALL MEMBER NAME 'Total'
            """);
        await setup("CREATE HIERARCHY replay_h USING replay_attr (leaf_level)");
        await setup("""
            CREATE ANALYTIC VIEW replay_av USING replay_dim
            DIMENSION BY (replay_attr KEY k REFERENCES k HIERARCHIES (replay_h DEFAULT))
            MEASURES (amt FACT amount AGGREGATE BY SUM)
            """);
    }

    // The previous object table relied on a hidden CLOB and on the optional
    // VALUE cache of the XMLIndex. Keep the original character stream in a
    // named CLOB. Only accept a locator for that very row when the indexed
    // XML serializes to precisely the same stream. Never use an index ID.
    private static async Task<string?[]> ClobFixture(DbConnection db, Func<string,Task> setup)
    {
        var stage = "table";
        try
        {
            await setup("""
                CREATE TABLE replay_clob_docs (doc_no NUMBER, src_text CLOB NOT NULL, doc XMLTYPE)
                TABLESPACE users XMLTYPE COLUMN doc STORE AS CLOB
                """);
            stage = "documents";
            await setup("""
                INSERT INTO replay_clob_docs
                SELECT 1, payload, XMLTYPE(payload)
                FROM (SELECT TO_CLOB('<a>needle</a>') payload FROM dual)
                """);
            await setup("""
                INSERT INTO replay_clob_docs
                SELECT 2, payload, XMLTYPE(payload)
                FROM (SELECT TO_CLOB('<r><padding>') || RPAD('p',3000,'p') || RPAD('p',3000,'p')
                    || '</padding><a>needle</a></r>' payload FROM dual)
                """);
            // A leaf can be cached in VALUE without a locator. Include a
            // non-leaf whose ordered descendant text has the same value.
            await setup("""
                INSERT INTO replay_clob_docs
                SELECT 3, payload, XMLTYPE(payload)
                FROM (SELECT TO_CLOB('<r><a><b>nee</b><c>dle</c></a></r>') payload FROM dual)
                """);
            stage = "index";
            await setup("""
                CREATE INDEX replay_clob_idx ON replay_clob_docs(doc)
                INDEXTYPE IS XDB.XMLINDEX PARAMETERS ('PATH TABLE replay_clob_path')
                """);
            stage = "locator";
            await setup("""
                CREATE VIEW replay_clob_candidates AS
                SELECT d.doc_no, t.object_id table_id, c.internal_column_id column_id,
                       d.rowid doc_rid, p.locator locval,
                       SYS_PATHID_LASTNAME(p.pathid) leaf_name,
                       DBMS_LOB.COMPARE(d.src_text,d.doc.getClobVal()) stream_diff
                FROM replay_clob_path p JOIN replay_clob_docs d ON d.rowid=p.rid
                JOIN user_objects t ON t.object_type='TABLE' AND t.object_name='REPLAY_CLOB_DOCS'
                     AND t.data_object_id=DBMS_ROWID.ROWID_OBJECT(d.rowid)
                JOIN user_tab_cols c ON c.table_name=t.object_name
                     AND c.column_name='SRC_TEXT' AND c.data_type='CLOB'
                """);
            await setup("""
                CREATE VIEW replay_clob_keys AS
                SELECT doc_no, table_id, column_id, doc_rid, locval
                FROM replay_clob_candidates
                WHERE stream_diff=0 AND locval IS NOT NULL AND leaf_name='a'
                """);
            stage = "check";
            await using var check = db.CreateCommand();
            check.CommandText = """
                SELECT (SELECT COUNT(*) FROM replay_clob_path),
                       (SELECT COUNT(*) FROM replay_clob_candidates),
                       (SELECT COUNT(*) FROM replay_clob_candidates WHERE stream_diff=0),
                       (SELECT COUNT(*) FROM replay_clob_candidates WHERE locval IS NOT NULL),
                       (SELECT COUNT(*) FROM replay_clob_keys WHERE doc_no=1),
                       (SELECT COUNT(*) FROM replay_clob_keys WHERE doc_no=2),
                       (SELECT COUNT(*) FROM replay_clob_keys WHERE doc_no=3)
                FROM dual
                """;
            await using var rd = await check.ExecuteReaderAsync();
            if (!await rd.ReadAsync()) throw new InvalidDataException("Missing XMLIndex diagnostics");
            var counts = Enumerable.Range(0,7).Select(i=>Convert.ToInt32(rd.GetValue(i))).ToArray();
            var detail = $"paths={counts[0]} joined={counts[1]} equal={counts[2]} locators={counts[3]} short={counts[4]} long={counts[5]} parent={counts[6]}";
            Console.WriteLine("CLOB "+detail);
            string? Problem(int matches) => matches==1 ? null : "No unique CLOB path: "+detail;
            return counts.Skip(4).Select(Problem).ToArray();
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            var error = e.Message.Split('\n')[0].TrimEnd()+" ("+stage+")";
            return [error,error,error];
        }
    }

    internal static async Task NativeForms(DbConnection db, bool secondRelease)
    {
        async Task Setup(string sql)
        {
            await using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
        if (secondRelease) await AnalyticFixture(Setup);
        await Setup("CREATE TABLE replay_access (k NUMBER PRIMARY KEY, txt VARCHAR2(8), lob_text CLOB) TABLESPACE users");
        await Setup("INSERT INTO replay_access VALUES (7,'7','two')");
        await Setup("""
            CREATE VIEW replay_scalar AS SELECT k, txt,
              JSON('[1,2]') nums, JSON('[2,3]') tailval, JSON('[1,1,2]') dups,
              JSON('[1,null,2]') nully, JSON('[[1,2],[3]]') nestedval, JSON('[["k",7]]') kvpairs,
              JSON('2') two_json, JSON('3') three_json, JSON('7') seven_json,
              JSON('{"k":7,"keys":[7]}') doc_json, XMLTYPE('<r><a>7</a></r>') xdoc,
              XMLTYPE('<r xml:lang="en">seven</r>') langdoc FROM replay_access
            """);
        // Use persisted native JSON, including the numeric scalars. Views
        // over JSON literals can be folded before the row source is read.
        await Setup("""
            CREATE TABLE replay_packed (
              k NUMBER, n1 NUMBER, n2 NUMBER, n3 NUMBER, n4 NUMBER,
              nums JSON, tailval JSON, dups JSON, nully JSON, nestedval JSON,
              kvpairs JSON, two_json JSON, three_json JSON
            ) TABLESPACE users
            """);
        await Setup("""
            INSERT INTO replay_packed
            SELECT k, 1, 2, 3, 4, nums, tailval, dups, nully, nestedval, kvpairs, two_json, three_json
            FROM replay_scalar
            """);
        string? storedProblem = null;
        try
        {
            // Materialize the actual varrays before calling SYS_OP_ADT2BIN.
            // A transient ODCINUMBERLIST constructor previously fetched NULL.
            await Setup("CREATE TYPE replay_octets AS VARRAY(4) OF RAW(32)");
            await Setup("""
                CREATE TABLE replay_stored (
                    k NUMBER PRIMARY KEY, num_list SYS.ODCINUMBERLIST,
                    text_list SYS.ODCIVARCHAR2LIST, octets replay_octets, doc XMLTYPE
                ) TABLESPACE users XMLTYPE COLUMN doc STORE AS BINARY XML
                """);
            await Setup("""
                INSERT INTO replay_stored VALUES (
                    1, SYS.ODCINUMBERLIST(7), SYS.ODCIVARCHAR2LIST('row-seven'),
                    replay_octets(HEXTORAW('726F772D736576656E')), XMLTYPE('<r><a>7</a></r>'))
                """);
            await Setup("""
                INSERT INTO replay_stored VALUES (
                    2, SYS.ODCINUMBERLIST(8), SYS.ODCIVARCHAR2LIST('row-eight'),
                    replay_octets(HEXTORAW('726F772D6569676874')), XMLTYPE('<r><a>8</a></r>'))
                """);
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            storedProblem = e.Message.Split('\n')[0].TrimEnd();
            Console.WriteLine("Stored collections unavailable: "+storedProblem);
        }
        // Materialize both levels so the grouping bitmap cannot fold into
        // a constant at parse time. Each level has exactly one input row.
        await Setup("""
            CREATE TABLE replay_group_bits TABLESPACE users AS
            SELECT k, GROUPING_ID(k) group_bits, GROUPING(k) level_bit
            FROM replay_access GROUP BY ROLLUP(k)
            """);
        var clobProblem = await ClobFixture(db,Setup);
        var version = db.ServerVersion;
        var release = Version.Parse(string.Join(".",version.Split('.').Take(3)));
        using var forms = JsonDocument.Parse(File.ReadAllText("tools/native-inventory/oracle-native-forms.json"));
        using var writer = new StreamWriter("artifacts/native-live/Oracle.forms.jsonl");
        foreach (var entry in forms.RootElement.EnumerateArray())
        {
            string name = entry.GetProperty("name").GetString()!;
            string sql = entry.GetProperty("sql").GetString()!;
            if (!Regex.IsMatch(name, @"\A[a-z][a-z0-9_$]+\z") ||
                !sql.StartsWith("SELECT "+name.ToUpperInvariant()+"(",StringComparison.Ordinal) ||
                !sql.Contains(") FROM replay_",StringComparison.Ordinal) ||
                Regex.IsMatch(sql, @"(?i);|--|/\*|\b(?:INSERT|UPDATE|DELETE|MERGE|EXECUTE|UNION|NEXTVAL|INTO|OVER|PIVOT|WITHIN)\b") ||
                name=="sys_xmllocator_getsval" && !Regex.IsMatch(sql,
                    @"\ASELECT SYS_XMLLOCATOR_GETSVAL\(table_id,column_id,doc_rid,locval\) FROM replay_clob_keys WHERE doc_no=[123]\z"))
                throw new InvalidDataException("Unexpected native SQL for "+name);
            string? fixtureError = name=="sys_xmllocator_getsval"
                ? clobProblem[sql[^1]-'1']
                : sql.Contains(" FROM replay_stored ",StringComparison.Ordinal) ? storedProblem : null;
            if (fixtureError!=null)
            {
                writer.WriteLine(JsonSerializer.Serialize(new {name,version,sql,fixtureError}));
                continue;
            }
            await using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            Result observation;
            try
            {
                observation = await Fetch(cmd,readBinary:true);
            }
            catch (Exception e) when (e is NotSupportedException or InvalidCastException)
            {
                observation = new Result(0,null,"Driver: "+e.GetType().Name,null);
            }
            object? compiled = null;
            if (entry.TryGetProperty("compile",out var verify) && verify.GetBoolean())
            {
                var settings = new Dictionary<string,string> {
                    ["ORACLE_DEEP_SEC"]="1", ["NATIVE_"+name.ToUpperInvariant()]="1" };
                try
                {
                    var (rendered, fetched) = await ExecuteCompiled(db,release,name,name,sql,settings,native:true);
                    compiled = new {sql=rendered, observation=fetched};
                }
                catch (Exception e) when (e is SqlCompilationException or SqlParseException)
                {
                    // Preserve the other queries. Comparison fails on missing compiled SQL.
                    compiled = new {problem=e.Message};
                }
            }
            writer.WriteLine(JsonSerializer.Serialize(new {name,version,sql,mode="fetch",observation,compiled}));
            if (db.State != System.Data.ConnectionState.Open)
                throw new InvalidDataException("Lost connection at "+name);
        }
    }
}
