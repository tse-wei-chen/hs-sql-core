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

    // XMLIndex locators must belong to the very same row and storage column.
    // The XMLType column of the binary fixture is not a CLOB. Ask the
    // dictionary for the single physical CLOB and use the path table's RID.
    private static async Task<string?> ClobFixture(DbConnection db, Func<string,Task> setup)
    {
        try
        {
            await setup("CREATE TABLE replay_clob_docs OF XMLTYPE TABLESPACE users XMLTYPE STORE AS CLOB");
            await setup("INSERT INTO replay_clob_docs VALUES (XMLTYPE('<r><a>needle</a></r>'))");
            await setup("""
                CREATE INDEX replay_clob_idx ON replay_clob_docs(OBJECT_VALUE)
                INDEXTYPE IS XDB.XMLINDEX PARAMETERS ('PATH TABLE replay_clob_path')
                """);
            await setup("""
                CREATE VIEW replay_clob_keys AS
                SELECT t.object_id table_id, c.internal_column_id column_id, d.rowid doc_rid, p.locator locval
                FROM replay_clob_path p JOIN replay_clob_docs d ON d.rowid=p.rid
                JOIN user_objects t ON t.object_type='TABLE' AND t.object_name='REPLAY_CLOB_DOCS'
                JOIN user_tab_cols c ON c.table_name=t.object_name AND c.data_type='CLOB'
                WHERE p.value='needle' AND SYS_PATHID_LASTNAME(p.pathid)='a' AND p.locator IS NOT NULL
                """);
            await using var check = db.CreateCommand();
            check.CommandText = "SELECT COUNT(*) FROM replay_clob_keys";
            return Convert.ToInt32(await check.ExecuteScalarAsync()) == 1 ? null : "No unique CLOB path";
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            return e.Message.Split('\n')[0].TrimEnd();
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
                name=="sys_xmllocator_getsval" && sql!="SELECT SYS_XMLLOCATOR_GETSVAL(table_id,column_id,doc_rid,locval) FROM replay_clob_keys")
                throw new InvalidDataException("Unexpected native SQL for "+name);
            string? fixtureError = name=="sys_xmllocator_getsval" ? clobProblem : null;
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
