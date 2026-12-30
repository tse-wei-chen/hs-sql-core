using System.Data.Common;
using System.Text.Json;
using Oracle.ManagedDataAccess.Client;

internal static partial class Followup89
{
    internal static async Task AnalyticFixture(Func<string,Task> setup, bool pair = false)
    {
        // Leave the one-row controls unchanged. Two distinct members are
        // necessary to obtain non-null lead and lag differences.
        var prefix = pair ? "pair" : "replay";
        var second = pair ? " UNION ALL SELECT 2, 'Second', 14 FROM dual" : "";
        await setup($"CREATE VIEW {prefix}_dim AS SELECT 1 k, 'Leaf' labelval, 7 amount FROM dual{second}");
        await setup($"""
            CREATE ATTRIBUTE DIMENSION {prefix}_attr USING {prefix}_dim
            ATTRIBUTES (k, labelval)
            LEVEL leaf_level KEY k MEMBER NAME labelval MEMBER CAPTION labelval MEMBER DESCRIPTION labelval
            ALL MEMBER NAME 'Total'
            """);
        await setup($"CREATE HIERARCHY {prefix}_h USING {prefix}_attr (leaf_level)");
        await setup($"""
            CREATE ANALYTIC VIEW {prefix}_av USING {prefix}_dim
            DIMENSION BY ({prefix}_attr KEY k REFERENCES k HIERARCHIES ({prefix}_h DEFAULT))
            MEASURES (amt FACT amount AGGREGATE BY SUM)
            """);
    }

    private const string FixtureSource = "127.0.0.1:1521/FREEPDB1";

    internal static bool DisposableOracle(DbConnection db) =>
        Environment.GetEnvironmentVariable("INVENTORY_ORACLE_FIXTURES")=="1" &&
        string.Equals(new OracleConnectionStringBuilder(db.ConnectionString).DataSource,
            FixtureSource,StringComparison.OrdinalIgnoreCase);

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

    // Validate public operators under their own names. None of these
    // statements supplies evidence for an internal implementation function.
    internal static async Task CheckPublicOracle(DbConnection db)
    {
        async Task Setup(string sql)
        {
            await using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
        using var writer = new StreamWriter("artifacts/native-live/Oracle.public-operators.jsonl");
        var version = db.ServerVersion;
        var release = Version.Parse(string.Join(".",version.Split('.').Take(3)));
        foreach (var (operation, sql, expected) in new[] {
            ("rank","SELECT pos FROM (SELECT v,RANK() OVER (ORDER BY v) pos FROM (SELECT 7 v FROM dual UNION ALL SELECT 8 FROM dual)) WHERE v=8","2"),
            ("pivot","SELECT seven FROM (SELECT 7 k,42 v FROM dual) PIVOT (SUM(v) FOR k IN (7 AS seven))","42"),
            ("grouping","SELECT GROUPING(k) FROM (SELECT 7 k FROM dual) GROUP BY ROLLUP(k) HAVING k IS NULL","1"),
            ("xmlquery","SELECT XMLCAST(XMLQUERY('$n/r/a' PASSING XMLTYPE('<r><a>7</a></r>') AS \"n\" RETURNING CONTENT) AS NUMBER) FROM dual","7"),
            ("xmltable","SELECT a FROM XMLTABLE('/r' PASSING XMLTYPE('<r><a>8</a></r>') COLUMNS a NUMBER PATH 'a')","8")
        })
        {
            await using var cmd = db.CreateCommand();
            cmd.CommandText = sql;
            var observation = await Fetch(cmd);
            if (observation.count!=1 || observation.error!=null || observation.value!=expected)
                throw new InvalidDataException(operation+" failed on "+version+" "+observation);
            writer.WriteLine(JsonSerializer.Serialize(new {operation,version,sql,expected,observation}));
        }
        var access = await EndUserFixture(db,Setup);
        await using var session = access.Session ?? throw new InvalidDataException(access.Problem);
        if (version=="23.26.3.0.0")
            await ValueReplay.Run(session,HsSqlCore.Compiler.Enums.SqlAgentToolType.Oracle,version,release,identity:true);
        foreach (var name in new[] { "ora_check_data_privilege", "ora_is_column_authorized" })
        {
            if (!NativeReplay.InScope("Oracle", name)) throw new InvalidDataException(name);
            foreach (string column in new[] { "k","masked" })
            {
                var call = name=="ora_check_data_privilege" ? $"ORA_CHECK_DATA_PRIVILEGE(a,'SELECT',{column})"
                    : $"ORA_IS_COLUMN_AUTHORIZED(a.{column})";
                var sql = $"SELECT {call} FROM replay_app.replay_acl a";
                var expected = column=="k" ? "True" : "False";
                await using var direct = session.CreateCommand();
                direct.CommandText = sql;
                var observation = await Fetch(direct);
                var settings = new Dictionary<string,string> { ["NATIVE_"+name.ToUpperInvariant()]="1", ["ORACLE_DEEP_SEC"]="1" };
                var (rendered, compiled) = await ExecuteCompiled(session,release,name,name,sql,settings,native:true);
                foreach (var result in new[] { observation, compiled })
                    if (result.count!=1 || result.error!=null || result.value!=expected)
                        throw new InvalidDataException(name+" failed on "+version+" "+result);
                writer.WriteLine(JsonSerializer.Serialize(new {name,version,sql,expected,observation,rendered,compiled}));
            }
        }
    }
}
