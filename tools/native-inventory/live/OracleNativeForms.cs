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
            // Do not create or query the two-child parent. Run 52328952987
            // lost the target session and hit ORA-00600 on the second release.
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
            // Query only the joined, validated view. A separate diagnostic
            // COUNT on the XMLIndex path table raises ORA-30967, preventing
            // even valid documents from reaching the scalar projection.
            stage = "check";
            await using var check = db.CreateCommand();
            check.CommandText = "SELECT doc_no FROM replay_clob_keys";
            await using var rd = await check.ExecuteReaderAsync();
            var counts = new int[2];
            while (await rd.ReadAsync())
            {
                var docNo = Convert.ToInt32(rd.GetValue(0));
                if (docNo is < 1 or > 2)
                    throw new InvalidDataException("Unknown indexed document");
                counts[docNo-1]++;
            }
            var detail = $"short={counts[0]} long={counts[1]}";
            Console.WriteLine("CLOB "+detail);
            string? Problem(int matches) => matches==1 ? null : "No unique CLOB path: "+detail;
            return counts.Select(Problem).ToArray();
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            var error = e.Message.Split('\n')[0].TrimEnd()+" ("+stage+")";
            return [error,error];
        }
    }

    private const string FixtureSource = "127.0.0.1:1521/FREEPDB1";

    private static bool DisposableOracle(DbConnection db) =>
        Environment.GetEnvironmentVariable("INVENTORY_ORACLE_FIXTURES")=="1" &&
        string.Equals(new OracleConnectionStringBuilder(db.ConnectionString).DataSource,
            FixtureSource,StringComparison.OrdinalIgnoreCase);

    // A heap ROWID previously raised ORA-01410. Use two external tables
    // over identical data and independently read their distinct object IDs.
    private static async Task<(Dictionary<string,string> Ids,string? Problem)> ExternalFixture(
        DbConnection db, Func<string,Task> setup)
    {
        var ids = new Dictionary<string,string>();
        if (!DisposableOracle(db)) return (ids,"Disposable Oracle fixture disabled");
        try
        {
            await setup("CREATE DIRECTORY replay_xt_files AS '/tmp/replay_xt'");
            foreach (string table in new[] { "replay_xt_one", "replay_xt_two" })
            {
                await setup($"""
                    CREATE TABLE {table} (k NUMBER)
                    ORGANIZATION EXTERNAL (
                      TYPE ORACLE_LOADER DEFAULT DIRECTORY replay_xt_files
                      ACCESS PARAMETERS (
                        RECORDS DELIMITED BY NEWLINE
                        NOBADFILE NODISCARDFILE NOLOGFILE
                        FIELDS TERMINATED BY ',' (k CHAR(1))
                      )
                      LOCATION ('row.csv')
                    )
                    """);
                await using var check = db.CreateCommand();
                check.CommandText = $"""
                    SELECT o.object_id FROM user_objects o
                    JOIN user_external_tables x ON x.table_name=o.object_name
                    WHERE o.object_type='TABLE' AND o.object_name='{table.ToUpperInvariant()}'
                    AND (SELECT k FROM {table})=7
                    """;
                var id = Convert.ToInt64(await check.ExecuteScalarAsync());
                if (id<=0 || ids.ContainsValue(id.ToString()))
                    throw new InvalidDataException("Missing or duplicate external table ID");
                ids.Add(table,id.ToString());
            }
            return (ids,null);
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            return (ids,$"ORA-{e.Number:D5}: external table setup");
        }
    }

    // A normal schema login does not establish an end-user security context.
    // Provision only inside the disposable Oracle Free CI containers. Neither
    // the application schema nor the data role has general table privileges.
    private static async Task<(OracleConnection? Session,string? Problem)> EndUserFixture(
        DbConnection admin, Func<string,Task> setup)
    {
        if (!DisposableOracle(admin))
            return (null,"Disposable Oracle fixture disabled");

        string stage = "schema";
        OracleConnection? session = null;
        try
        {
            await setup("CREATE USER replay_app NO AUTHENTICATION DEFAULT TABLESPACE users QUOTA 2M ON users");
            foreach (var table in new[] { "replay_acl", "replay_acl_two" })
            {
                await setup($"CREATE TABLE replay_app.{table} (k NUMBER, masked NUMBER) TABLESPACE users");
                await setup($"INSERT INTO replay_app.{table} VALUES (7,70)");
                await setup($"INSERT INTO replay_app.{table} VALUES (8,80)");
            }
            stage = "data role";
            await setup("CREATE DATA ROLE replay_read_data");
            await setup("CREATE ROLE replay_login");
            await setup("GRANT CREATE SESSION TO replay_login");
            await setup("GRANT replay_login TO replay_read_data");
            stage = "end user";
            var password = "Ax9_"+Guid.NewGuid().ToString("N")[..20];
            await setup($"CREATE END USER replay_reader IDENTIFIED BY \"{password}\"");
            await setup("GRANT DATA ROLE replay_read_data TO replay_reader");
            stage = "data grant";
            await setup("""
                CREATE DATA GRANT replay_app.replay_visible
                AS SELECT (ALL COLUMNS EXCEPT masked)
                ON replay_app.replay_acl WHERE k=7 TO replay_read_data
                """);
            await setup("""
                CREATE DATA GRANT replay_app.replay_visible_two
                AS SELECT (ALL COLUMNS EXCEPT masked)
                ON replay_app.replay_acl_two WHERE k=8 TO replay_read_data
                """);
            stage = "login";
            var options = new OracleConnectionStringBuilder {
                DataSource=FixtureSource, UserID="REPLAY_READER", Password=password, Pooling=false, ConnectionTimeout=10
            };
            session = new OracleConnection(options.ConnectionString);
            await session.OpenAsync();
            stage = "end-user context";
            await using var identity = session.CreateCommand();
            identity.CommandText = "SELECT ORA_END_USER_CONTEXT.username FROM dual";
            var user = Convert.ToString(await identity.ExecuteScalarAsync());
            if (user?.Trim('"')!="REPLAY_READER")
                throw new InvalidDataException("Unexpected Deep Sec end user");
            stage = "visible rows";
            foreach (var (table,key) in new[] { ("replay_acl",7), ("replay_acl_two",8) })
            {
                await using var visible = session.CreateCommand();
                visible.CommandText = $"SELECT k, masked FROM replay_app.{table}";
                await using var rows = await visible.ExecuteReaderAsync();
                if (!await rows.ReadAsync() || Convert.ToInt32(rows.GetValue(0))!=key ||
                    !rows.IsDBNull(1) || await rows.ReadAsync())
                    throw new InvalidDataException("Deep Sec fixture did not limit rows and columns");
            }
            return (session,null);
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            session?.Dispose();
            // Capture the setup stage and code only. Never log connection details.
            return (null,$"ORA-{e.Number:D5}: Deep Sec setup ({stage})");
        }
        catch
        {
            session?.Dispose();
            throw;
        }
    }

    // Resolve both grant IDs as the administrator before the reader invokes
    // either function. Never derive the expected bytes from the tested calls.
    private static async Task<(Dictionary<string,string> Ids,string? Problem)> GrantIds(DbConnection admin)
    {
        var ids = new Dictionary<string,string>();
        try
        {
            await using var grants = admin.CreateCommand();
            grants.CommandText = """
                SELECT object_name, RAWTOHEX(TO_ACLID(owner||'.'||grant_name))
                FROM dba_data_grants
                WHERE owner='REPLAY_APP' AND object_owner=owner AND grantee='REPLAY_READ_DATA'
                  AND privilege='SELECT' AND column_name='K'
                  AND ((object_name='REPLAY_ACL' AND grant_name='REPLAY_VISIBLE')
                    OR (object_name='REPLAY_ACL_TWO' AND grant_name='REPLAY_VISIBLE_TWO'))
                """;
            await using var rows = await grants.ExecuteReaderAsync();
            while (await rows.ReadAsync())
            {
                string id = rows.GetString(1);
                if (!Regex.IsMatch(id,@"\A[0-9A-F]{16}\z") || id=="0000000000000000" || ids.ContainsValue(id))
                    throw new InvalidDataException("Missing or duplicate data grant ID");
                ids.Add(rows.GetString(0).ToLowerInvariant(),id);
            }
            if (ids.Count!=2) throw new InvalidDataException("Expected two distinct data grants");
            return (ids,null);
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            return (ids,$"ORA-{e.Number:D5}: Deep Sec setup (grant ids)");
        }
    }

    // No outer expression may change the result of an analytic measure.
    private static bool IsMeasure(string name, string sql, string? measure)
    {
        // HIER_COLUMN in ADD MEASURES raised ORA-00600 in run 52338954462.
        // Reject it before dispatch even if a stale manifest is supplied.
        if (name!="hier_listagg" || measure is not (
            "HIER_LISTAGG(amt[replay_h])" or "HIER_LISTAGG(amt[replay_h], ',')"
            or "HIER_LISTAGG(amt[replay_h = CURRENT MEMBER])"
            or "HIER_LISTAGG(amt[replay_h = HIER_MEMBER_SET(CURRENT MEMBER)])"))
            return false;
        return measure.StartsWith(name.ToUpperInvariant()+"(",StringComparison.Ordinal)
            && sql=="SELECT observed FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) "+
                $"ADD MEASURES (observed AS ({measure}))) WHERE replay_h.level_name='LEAF_LEVEL'";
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
              k JSON, n1 JSON, n2 JSON, n4 JSON,
              nums JSON, tailval JSON, dups JSON, nully JSON, nestedval JSON,
              kvpairs JSON, two_json JSON, three_json JSON
            ) TABLESPACE users
            """);
        await Setup("""
            INSERT INTO replay_packed
            SELECT seven_json, JSON('1'), two_json, JSON('4'), nums, tailval, dups, nully, nestedval, kvpairs, two_json, three_json
            FROM replay_scalar
            """);
        string? storedProblem = null;
        try
        {
            // Materialize the actual varrays before calling SYS_OP_ADT2BIN.
            // A transient ODCINUMBERLIST constructor previously fetched NULL.
            await Setup("CREATE TYPE replay_octets AS VARRAY(4) OF RAW(32)");
            await Setup("CREATE TYPE replay_raw_item AS OBJECT (payload RAW(32))");
            await Setup("""
                CREATE TABLE replay_stored (
                    k NUMBER PRIMARY KEY, num_list SYS.ODCINUMBERLIST,
                    text_list SYS.ODCIVARCHAR2LIST, octets replay_octets, item replay_raw_item, doc XMLTYPE
                ) TABLESPACE users XMLTYPE COLUMN doc STORE AS BINARY XML
                """);
            await Setup("""
                INSERT INTO replay_stored VALUES (
                    1, SYS.ODCINUMBERLIST(7), SYS.ODCIVARCHAR2LIST('row-seven'),
                    replay_octets(HEXTORAW('726F772D736576656E')),
                    replay_raw_item(HEXTORAW('726F772D736576656E')), XMLTYPE('<r><a>7</a></r>'))
                """);
            await Setup("""
                INSERT INTO replay_stored VALUES (
                    2, SYS.ODCINUMBERLIST(8), SYS.ODCIVARCHAR2LIST('row-eight'),
                    replay_octets(HEXTORAW('726F772D6569676874')),
                    replay_raw_item(HEXTORAW('726F772D6569676874')), XMLTYPE('<r><a>8</a></r>'))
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
        var external = await ExternalFixture(db,Setup);
        var access = await EndUserFixture(db,Setup);
        await using var readerSession = access.Session;
        (Dictionary<string,string> Ids,string? Problem) grants = readerSession==null
            ? (new(),access.Problem) : await GrantIds(db);
        var version = db.ServerVersion;
        var release = Version.Parse(string.Join(".",version.Split('.').Take(3)));
        using var forms = JsonDocument.Parse(File.ReadAllText("tools/native-inventory/oracle-native-forms.json"));
        using var writer = new StreamWriter("artifacts/native-live/Oracle.forms.jsonl");
        // The job stops before artifact upload on a lost session. Preserve
        // completed observations in the log without changing the verdict.
        void Record(object data)
        {
            string line = JsonSerializer.Serialize(data);
            writer.WriteLine(line);
            Console.WriteLine("NATIVE FORM "+line);
        }
        foreach (var entry in forms.RootElement.EnumerateArray())
        {
            string name = entry.GetProperty("name").GetString()!;
            string sql = entry.GetProperty("sql").GetString()!;
            // The eight-argument node-reference projection lost the 23.26.3
            // session during a local fetch. Keep only the reviewed probe.
            if (name=="sys_xqmknoderef" &&
                sql!="SELECT SYS_XQMKNODEREF(xdoc,'/r/a',1,1,1,1) FROM replay_scalar")
                throw new InvalidDataException("Unreviewed XML node reference");
            var projection = entry.TryGetProperty("measure",out var measure)
                ? IsMeasure(name,sql,measure.GetString())
                : sql.StartsWith("SELECT "+name.ToUpperInvariant()+"(",StringComparison.Ordinal)
                    && sql.Contains(") FROM replay_",StringComparison.Ordinal);
            if (!projection || !Regex.IsMatch(name, @"\A[a-z][a-z0-9_$]+\z") ||
                Regex.IsMatch(sql, @"(?i);|--|/\*|\b(?:INSERT|UPDATE|DELETE|MERGE|EXECUTE|UNION|NEXTVAL|INTO|OVER|PIVOT|WITHIN)\b") ||
                name=="sys_xmllocator_getsval" && !Regex.IsMatch(sql,
                    @"\ASELECT SYS_XMLLOCATOR_GETSVAL\(table_id,column_id,doc_rid,locval\) FROM replay_clob_keys WHERE doc_no=[12]\z"))
                throw new InvalidDataException("Unexpected native SQL for "+name);
            string? xt = entry.TryGetProperty("externalTable",out var table) ? table.GetString() : null;
            if (xt!=null && (xt is not ("replay_xt_one" or "replay_xt_two") ||
                sql!=$"SELECT SYS_OP_XTROWIDTOOBJ(a.rowid) FROM {xt} a"))
                throw new InvalidDataException("Unexpected external table query");
            string? acl = entry.TryGetProperty("grantTable",out var grantTable) ? grantTable.GetString() : null;
            if (acl!=null && (acl is not ("replay_acl" or "replay_acl_two") ||
                !sql.EndsWith($" FROM replay_app.{acl} a",StringComparison.Ordinal) ||
                name is not ("sys_get_aclids" or "sys_get_col_aclids")))
                throw new InvalidDataException("Unexpected ACL query");
            bool endUser = acl!=null || sql.EndsWith(" FROM replay_app.replay_acl a",StringComparison.Ordinal);
            string? fixtureError = xt!=null ? external.Problem : acl!=null ? grants.Problem
                : endUser ? access.Problem : name=="sys_xmllocator_getsval"
                ? clobProblem[sql[^1]-'1']
                : sql.Contains(" FROM replay_stored ",StringComparison.Ordinal) ? storedProblem : null;
            if (fixtureError!=null)
            {
                Record(new {name,version,sql,fixtureError});
                continue;
            }
            var session = endUser ? readerSession ?? throw new InvalidDataException("No end-user session") : db;
            await using var cmd = session.CreateCommand();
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
                    ["NATIVE_"+name.ToUpperInvariant()]="1" };
                if (endUser || name is "ora_is_column_authorized" or "ora_check_data_privilege")
                    settings["ORACLE_DEEP_SEC"]="1";
                try
                {
                    var (rendered, fetched) = await ExecuteCompiled(session,release,name,name,sql,settings,
                        native:true,readBinary:true);
                    compiled = new {sql=rendered, observation=fetched};
                }
                catch (Exception e) when (e is SqlCompilationException or SqlParseException)
                {
                    // Preserve the other queries. Comparison fails on missing compiled SQL.
                    compiled = new {problem=e.Message};
                }
            }
            if (xt!=null)
                Record(new {name,version,sql,mode="fetch",observation,compiled,objectId=external.Ids[xt]});
            else if (acl!=null)
                Record(new {name,version,sql,mode="fetch",observation,compiled,grantId=grants.Ids[acl]});
            else
                Record(new {name,version,sql,mode="fetch",observation,compiled});
            if (session.State != System.Data.ConnectionState.Open)
                throw new InvalidDataException("Lost connection at "+name);
        }
    }
}
