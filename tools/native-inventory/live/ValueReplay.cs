using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.SqlParsing;
using Npgsql;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

// A second, independent pass. A row-count or context check is still required
// where present, but cannot stand in for the values returned by these commands.
internal static class ValueReplay
{
    private sealed record Spec(string? input = null, string? control = null, string? check = null,
        string[]? expected = null, bool required = false, string? compiled = null);

    private static readonly Dictionary<string, Dictionary<string, Spec>> Cases =
        JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, Spec>>>(
            File.ReadAllText("tools/native-inventory/value-cases.json"))!;

    private static IEnumerable<(string Name, Spec Probe, string Input)> Queries(string provider)
    {
        using var original = JsonDocument.Parse(File.ReadAllText("tools/native-inventory/replay.json"));
        foreach (var (name, probe) in Cases[provider])
        {
            if (!NativeReplay.InScope(provider,name)) throw new InvalidDataException(name);
            var input = probe.input ?? original.RootElement.GetProperty(provider)
                .GetProperty(name).GetProperty("Sql").GetString()!;
            foreach (var sql in new[] {input,probe.control ?? input})
                if (!HasProjection(provider,name,probe.check,sql))
                    throw new InvalidDataException(name);
            yield return (name,probe,input);
        }
    }

    // Only the native clause shapes below can put the tested operation
    // outside the leading scalar call. Reject unexpected commands up front.
    private static bool HasProjection(string provider, string name, string? check, string sql)
    {
        if (sql.Contains(';') || sql.Contains("--") || sql.Contains("/*")) return false;
        var call=name.ToUpperInvariant()+"(";
        bool Starts(string prefix) => sql.StartsWith(prefix,StringComparison.Ordinal);
        return (provider,check) switch
        {
            ("Sqlite","clause") => name=="match" && sql.Contains("MATCH(") &&
                (Starts("SELECT body FROM replay_match WHERE ") || Starts("SELECT \"body\" FROM \"replay_match\" WHERE ")),
            ("Oracle","clause") => name switch
            {
                "collate" => sql.Contains(" COLLATE BINARY_CI"),
                "submultiset" => sql.Contains(" SUBMULTISET OF "),
                "columns" => sql.Contains(" FROM JSON_TABLE(") && sql.Contains(" COLUMNS ("),
                "binding_count" => sql.Contains(" FROM GRAPH_TABLE (") && sql.Contains(" COLUMNS (BINDING_COUNT("),
                "qualify" => sql.Contains(" QUALIFY ROW_NUMBER() OVER (ORDER BY "),
                "cv" or "presentv" or "presentnnv" or "previous" =>
                    sql.Contains(" MODEL DIMENSION BY (") && sql.Contains(call),
                "cluster_set" or "feature_set" or "prediction_set" or "powermultiset" or "powermultiset_by_cardinality" =>
                    sql.Contains(" CROSS JOIN TABLE("+call),
                "prediction_bounds" => Starts("SELECT "+call) && sql.Contains(").LOWER ") && sql.Contains(").UPPER "),
                "sdo_geom_mbr" => Starts("SELECT "+call) && sql.Contains(").GET_WKT() FROM "),
                "sys_dburigen" => Starts("SELECT "+call) && sql.Contains(").GETURL() FROM "),
                "sys_connect_by_path" => Starts("SELECT "+call) && sql.Contains(" CONNECT BY PRIOR "),
                _ => false
            },
            ("Firebird","roundtrip") when name=="encrypt" =>
                sql.Replace("\"","").Replace(" ","").ToUpperInvariant()==
                    "INSERTINTOREPLAY_ENCRYPTED(BLOCKVAL)SELECTENCRYPT(MSGUSINGAESMODECBCKEYKIVNONCE)FROMREPLAY_KEYS",
            ("Oracle","migration") => name=="to_lob" &&
                sql.Replace("\"","").Replace(" ","").ToUpperInvariant()==
                    "INSERTINTOREPLAY_LOB_CHECK(CONTENT)SELECTTO_LOB(LEGACY_TEXT)FROMREPLAY_LEGACY",
            ("Oracle","identity") => name=="ora_end_user_context" &&
                sql is "SELECT ORA_END_USER_CONTEXT.USERNAME FROM dual" or "SELECT ORA_END_USER_CONTEXT.USERNAME FROM \"DUAL\"",
            ("Oracle","pattern") =>
                (Starts("SELECT observed FROM replay_pattern MATCH_RECOGNIZE ") ||
                 Starts("SELECT \"OBSERVED\" FROM \"REPLAY_PATTERN\" MATCH_RECOGNIZE ")) &&
                sql.Contains(" MEASURES "+call,StringComparison.Ordinal),
            ("Oracle","parents") => name=="hier_has_children" &&
                (Starts("SELECT observed FROM ANALYTIC VIEW (USING ") ||
                 Starts("SELECT \"OBSERVED\" FROM ANALYTIC VIEW (USING ")) &&
                sql.Contains("AS (CASE WHEN "+call+"CURRENT MEMBER WITHIN HIERARCHY "),
            ("Oracle","measure") =>
                (Starts("SELECT observed FROM ANALYTIC VIEW (USING ") &&
                 sql.Contains("ADD MEASURES (observed AS ("+call,StringComparison.Ordinal)) ||
                (Starts("SELECT \"OBSERVED\" FROM ANALYTIC VIEW (USING ") &&
                 sql.Contains("ADD MEASURES (\"OBSERVED\" AS ("+call,StringComparison.Ordinal)),
            ("Postgres","record") => Starts("SELECT r.x FROM "+call+"CAST(") ||
                Starts("SELECT \"r\".\"x\" FROM "+call+"CAST("),
            ("Postgres",_) when name is "time" or "varchar" =>
                Starts("SELECT pg_catalog."+call) || Starts("SELECT "+call),
            _ => Starts("SELECT "+call)
        };
    }

    private static CompiledSqlCommand Compile(SqlAgentToolType dialect, Version release,
        string name, string input, string? check)
    {
        var settings = new Dictionary<string,string> { ["NATIVE_"+name.ToUpperInvariant()]="1" };
        if (dialect==SqlAgentToolType.Sqlite && check=="build")
            settings[name=="soundex" ? "SQLITE_SOUNDEX" : "SQLITE_ENABLE_OFFSET_SQL_FUNC"]="1";
        if (input.Contains("WHERE MATCH(")) settings["NATIVE_MATCH"]="1";
        if (name=="xmlcast") settings["NATIVE_XMLQUERY"]="1";
        if (name=="ora_check_acl") settings["NATIVE_TO_ACLID"]="1";
        if (check is "measure" or "view" or "parents") settings["ORACLE_ANALYTIC_VIEW"]="1";
        if (check=="rank")
        {
            settings["NATIVE_APPROX_RANK"]="1";
            settings[name=="approx_count" ? "NATIVE_APPROX_COUNT" : "NATIVE_APPROX_SUM"]="1";
        }
        if (check=="identity") settings["ORACLE_DEEP_SEC"]="1";
        if (check=="model" || name is "cluster_set" or "feature_set" or "prediction_set" or "prediction_bounds")
            settings["ORACLE_MINING_MODEL"]="1";
        if (check=="upgrade") settings["ORACLE_DST_UPGRADE"]="1";
        if (check=="dst") settings["ORACLE_DST_PREPARE"]="1";
        var profile = new SqlProviderCapabilityProfile(dialect,release,null,null,settings);
        var context=new SqlPlanValidationContext("inventory-value");
        var plan = check=="migration" || (dialect==SqlAgentToolType.Firebird && name=="encrypt")
            ? SqlCoreFacade.CompileDml(SqlDocument.ParseDml(input,dialect,profile),dialect,context,null,profile,null)
            : SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,dialect,profile),dialect,
                context,new SqlExecutionPlanPolicy(),profile);
        if (!HasProjection(dialect.ToString(),name,check,plan.Sql))
            throw new InvalidDataException("Expected a native projection for "+name);
        return plan;
    }

    // Use identical disk fixtures in separate processes. Only the primary
    // client can supply bundled results, including any missing functions.
    internal static async Task SqliteBuild(bool bundled)
    {
        var path=Path.Combine(Path.GetTempPath(),"inventory-"+Guid.NewGuid().ToString("N")+".db");
        try
        {
            var options=new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource=path, Pooling=false };
            await using var db=new Microsoft.Data.Sqlite.SqliteConnection(options.ConnectionString);
            await db.OpenAsync();
            var version=db.ServerVersion;
            var source=await Scalar(db,"SELECT sqlite_source_id()");
            var profile=bundled ? "bundled" : "options";
            await using var setup=db.CreateCommand();
            setup.CommandText="""
                PRAGMA page_size=4096;
                CREATE TABLE samples(k INTEGER PRIMARY KEY,v TEXT);
                INSERT INTO samples VALUES(1,'Robert'),(2,'Ashcraft');
                """;
            await setup.ExecuteNonQueryAsync();
            var data=await File.ReadAllBytesAsync(path);
            var messages=new List<string>();
            foreach (var (name,probe,input) in Queries("Sqlite").Where(q=>q.Probe.check=="build"))
            {
                var flag=name=="soundex" ? "SOUNDEX" : "ENABLE_OFFSET_SQL_FUNC";
                var enabled=Equals(await Scalar(db,"SELECT sqlite_compileoption_used('"+flag+"')"),1L);
                if (!bundled && !enabled) throw new InvalidDataException("Missing native SQLite option "+flag);
                var plan=Compile(SqlAgentToolType.Sqlite,Version.Parse(version),name,input,"build");
                if (plan.Sql!=probe.compiled || plan.Parameters.Length!=0) throw new InvalidDataException(name);
                await using var compiled=db.CreateCommand();
                compiled.CommandText=plan.Sql;
                await using var literal=db.CreateCommand();
                literal.CommandText=input;
                List<string?> actual,reference;
                try
                {
                    actual=await Fetch(compiled);
                    reference=await Fetch(literal);
                }
                catch (Microsoft.Data.Sqlite.SqliteException ex) when (bundled && !enabled &&
                    ex.SqliteErrorCode==1 && ex.Message.Contains("no such function: "+name,StringComparison.OrdinalIgnoreCase))
                {
                    messages.Add(JsonSerializer.Serialize(new {provider="Sqlite",version,source,profile,enabled,
                        name,input,control=input,sql=plan.Sql,executedSql=compiled.CommandText,error=ex.Message}));
                    continue;
                }
                if (!enabled || actual.Count!=2 || !actual.SequenceEqual(reference)) throw new InvalidDataException(name);
                if (name=="sqlite_offset")
                {
                    // Require an on-disk record header and the exact UTF-8
                    // payload at each returned offset, not just a positive ID.
                    for (var i=0;i<2;i++)
                    {
                        var offset=int.Parse(actual[i]!,CultureInfo.InvariantCulture);
                        var text=System.Text.Encoding.UTF8.GetBytes(i==0 ? "Robert" : "Ashcraft");
                        if (data[offset]!=3 || data[offset+1]!=0 || data[offset+2]!=13+2*text.Length ||
                            !data.AsSpan(offset+3,text.Length).SequenceEqual(text)) throw new InvalidDataException(name);
                    }
                }
                else if (!actual.SequenceEqual(new[] {"R163","A226"})) throw new InvalidDataException(name);
                messages.Add(JsonSerializer.Serialize(new {provider="Sqlite",version,source,profile,enabled,
                    name,input,control=input,sql=plan.Sql,executedSql=compiled.CommandText,actual,reference}));
            }
            var output=bundled ? "Sqlite.bundled-values.jsonl" : "Sqlite.build-values.jsonl";
            File.WriteAllLines(Path.Combine("artifacts/native-live",output),messages);
        }
        finally { File.Delete(path); }
    }

    internal static void CheckCompilation()
    {
        int errors=0;
        foreach (var (dialect,version) in new[] {
            (SqlAgentToolType.Postgres,new Version(17,12)), (SqlAgentToolType.Oracle,new Version(23,26,3)),
            (SqlAgentToolType.Sqlite,new Version(3,50)), (SqlAgentToolType.Firebird,new Version(5,0)) })
        foreach (var (name,probe,input) in Queries(dialect.ToString()))
        {
            try
            {
                var command = Compile(dialect,version,name,input,probe.check);
                if (probe.compiled!=null && probe.compiled!=command.Sql)
                    throw new InvalidDataException("Unreviewed statement for "+name);
                Console.WriteLine(JsonSerializer.Serialize(new {provider=dialect.ToString(),name,input,sql=command.Sql}));
            }
            catch (Exception ex) { Console.Error.WriteLine(name+" "+ex.Message); errors++; }
        }
        if (errors!=0) throw new InvalidDataException($"Failed to compile {errors} native probes");
    }

    // Use native PostgreSQL text output (including for anonymous records) and
    // materialize the actual contents of Oracle XML/LOB values before closing
    // the reader. Never accept a driver's type name as a value.
    private static string? ReadValue(DbDataReader reader,bool timestamp)
    {
        if (reader.IsDBNull(0)) return null;
        if (reader is OracleDataReader oracle)
        {
            if (timestamp)
            {
                var stamp=oracle.GetOracleTimeStampTZ(0);
                return new DateTimeOffset(DateTime.SpecifyKind(stamp.Value,DateTimeKind.Unspecified),
                    stamp.GetTimeZoneOffset()).ToString("yyyy-MM-dd HH:mm:ss zzz",CultureInfo.InvariantCulture);
            }
            switch (oracle.GetDataTypeName(0).ToUpperInvariant())
            {
                case "XMLTYPE": case "SYS.XMLTYPE":
                    using (var xml=oracle.GetOracleXmlType(0)) return xml.Value;
                case "NUMBER": case "DECIMAL": return oracle.GetOracleDecimal(0).ToString();
                case "CLOB": case "NCLOB":
                    using (var text=oracle.GetOracleClob(0)) return text.Value;
                case "BLOB":
                    using (var blob=oracle.GetOracleBlob(0)) return Bytes(blob.Value);
                case "BFILE":
                    using (var file=oracle.GetOracleBFile(0))
                    {
                        file.OpenFile();
                        try { return Bytes(file.Value); }
                        finally { file.CloseFile(); }
                    }
                case "REF": return oracle.GetOracleRef(0).Value;
                case "VECTOR": case "VECTOR_FLOAT32": case "VECTOR_FLOAT64":
                    return JsonSerializer.Serialize(oracle.GetOracleVector(0).Value);
            }
        }
        return reader.GetValue(0) switch
        {
            string s => s,
            ReplayItem item => item.Id?.ToString(CultureInfo.InvariantCulture),
            OracleDecimal number => number.ToString(),
            OracleString text => text.Value,
            OracleVector vector => JsonSerializer.Serialize(vector.Value),
            OracleRef reference => reference.Value,
            byte[] bytes => Bytes(bytes),
            bool b => b.ToString(),
            DateTime date => date.ToString("O",CultureInfo.InvariantCulture),
            DateTimeOffset date => date.ToString("O",CultureInfo.InvariantCulture),
            float[] v => JsonSerializer.Serialize(v),
            double[] v => JsonSerializer.Serialize(v),
            int[] v => JsonSerializer.Serialize(v),
            decimal[] v => JsonSerializer.Serialize(v),
            IFormattable f when f is double or float or int or long or short or decimal or byte
                => f.ToString(null,CultureInfo.InvariantCulture),
            _ => throw new NotSupportedException(reader.GetDataTypeName(0))
        };
    }

    private static string Bytes(byte[] value) => value.Length<=512
        ? Convert.ToHexString(value)
        : "sha256:"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(value));

    private static async Task<List<string?>> Fetch(DbCommand command,bool timestamp=false)
    {
        if (command is NpgsqlCommand pg) pg.AllResultTypesAreUnknown=true;
        command.CommandTimeout=20;
        var values=new List<string?>();
        await using var reader=await command.ExecuteReaderAsync();
        if (reader.FieldCount!=1) throw new InvalidDataException("Expected one projected expression");
        while (await reader.ReadAsync())
        {
            if (values.Count>=5000) throw new InvalidDataException("Unexpected inventory result size");
            values.Add(ReadValue(reader,timestamp));
        }
        return values;
    }

    private static async Task<object?> Scalar(DbConnection db,string statement)
    {
        await using var command=db.CreateCommand();
        command.CommandText=statement;
        command.CommandTimeout=15;
        return await command.ExecuteScalarAsync();
    }

    // Read-only. Only the workflow can open the upgrade window, inside
    // the throwaway DST container after the prepare tests have completed.
    internal static async Task UpgradeWindow()
    {
        var config=new OracleConnectionStringBuilder(Environment.GetEnvironmentVariable("INVENTORY_DST_CONNECTION"));
        if (Environment.GetEnvironmentVariable("INVENTORY_DISPOSABLE_DST")!="1" ||
            config.DataSource!="127.0.0.1:1522/FREEPDB1" || config.Pooling)
            throw new InvalidOperationException("Expected disposable DST fixture");
        await using var db=new OracleConnection(config.ConnectionString);
        await db.OpenAsync();
        if (db.ServerVersion!="23.26.0.0.0") throw new InvalidDataException(db.ServerVersion);
        await Run(db,SqlAgentToolType.Oracle,db.ServerVersion,new Version(23,26),upgrade:true);
    }

    internal static async Task Run(DbConnection db, SqlAgentToolType dialect, string version, Version release,
        bool dst=false, bool identity=false, bool upgrade=false)
    {
        var provider=dialect.ToString();
        var path=$"artifacts/native-live/{provider}."+(upgrade?"upgrade-values":dst?"dst-values":identity?"identity-values":"values")+".jsonl";
        using var writer=new StreamWriter(path);
        foreach (var (name,probe,sqlInput) in Queries(provider))
        {
            if (probe.check=="build") continue;
            if (upgrade!=(probe.check=="upgrade") || dst!=(probe.check=="dst") || identity!=(probe.check=="identity")) continue;
            var input=sqlInput;
            var control=probe.control ?? input;
            string? sql=null,executedSql=null,error=null;
            List<string?>? actual=null,reference=null,chunkMap=null;
            bool origin=name=="pg_replication_origin_session_progress";
            try
            {
                if (probe.check=="partition")
                {
                    var id=Convert.ToInt64(await Scalar(db,
                        "SELECT data_object_id FROM user_objects WHERE object_name='REPLAY_PARTITION' AND subobject_name='P1' AND object_type='TABLE PARTITION'"));
                    if (id<=0) throw new InvalidDataException("Missing partition");
                    input=control=input.Replace(",1)",","+id.ToString(CultureInfo.InvariantCulture)+")");
                }
                if (upgrade && !Equals(await Scalar(db,
                    "SELECT property_value FROM database_properties WHERE property_name='DST_UPGRADE_STATE'"),"UPGRADE"))
                    throw new InvalidDataException("No active time zone upgrade window");
                var plan=Compile(dialect,release,name,input,probe.check);
                sql=plan.Sql;
                if (probe.compiled!=null && probe.compiled!=sql)
                    throw new InvalidDataException("Unreviewed statement for "+name);
                await using var compiled=db.CreateCommand();
                compiled.CommandText=sql;
                compiled.CommandTimeout=20;
                foreach (var bind in plan.Parameters)
                {
                    var param=compiled.CreateParameter();
                    param.ParameterName=bind.Name;
                    param.Value=bind.Value ?? DBNull.Value;
                    compiled.Parameters.Add(param);
                }
                if (probe.check=="shard")
                {
                    // Never create a mock root table or call the operator on
                    // an ordinary instance. These keys and their expected chunk
                    // numbers must be supplied from the real shard catalog.
                    if (!Equals(await Scalar(db,
                        "SELECT sharded FROM all_tables WHERE owner='REPLAY_SHARDS' AND table_name='REPLAY_SHARD_ROOT'"),"Y"))
                        throw new InvalidDataException("Requires a mapped REPLAY_SHARDS.REPLAY_SHARD_ROOT on a real shard");
                    await using var mapping=db.CreateCommand();
                    mapping.CommandText="SELECT expected_chunk FROM replay_shards.replay_shard_root ORDER BY k";
                    chunkMap=await Fetch(mapping);
                }
                if (origin) await Scalar(db,"SELECT pg_replication_origin_session_setup('inventory')");
                if (probe.check=="event")
                {
                    (reference,actual)=await PostgresEventReplay.Values(name,control,sql);
                }
                else if (probe.check=="migration")
                {
                    await using var literal=db.CreateCommand();
                    literal.CommandText=control;
                    reference=await Migration(db,literal);
                    actual=await Migration(db,compiled);
                }
                else if (probe.check=="tokenizer")
                {
                    (reference,actual)=await Tokenizer(db,compiled,control);
                }
                else if (name=="vector_random" && dialect==SqlAgentToolType.Oracle)
                {
                    // Exercise two independent sessions and seed intervals. The
                    // value must repeat within, but change between, statements.
                    if (!Followup89.DisposableOracle(db)) throw new InvalidDataException("Disposable session required");
                    await using var other=new OracleConnection(Environment.GetEnvironmentVariable("INVENTORY_CONNECTION"));
                    await other.OpenAsync();
                    if (!Followup89.DisposableOracle(other) || other.ServerVersion!=db.ServerVersion)
                        throw new InvalidDataException("Unexpected vector fixture");
                    await using var literal=other.CreateCommand();
                    literal.CommandText=control;
                    reference=await Fetch(literal);
                    await Task.Delay(TimeSpan.FromSeconds(1.2));
                    actual=await Fetch(compiled);
                }
                else if (probe.check=="ras")
                {
                    (reference,actual)=await ApplicationSession(db,compiled,control);
                }
                else if (probe.check=="roundtrip")
                {
                    actual=await FirebirdValues.Verify(db,compiled,name);
                    reference=[name=="rsa_sign_hash" ? "True" : "0123456789abcdef"];
                }
                else
                {
                    await using var tx = dialect==SqlAgentToolType.Postgres
                        ? await db.BeginTransactionAsync(IsolationLevel.RepeatableRead) : null;
                    await using var literal=db.CreateCommand();
                    literal.CommandText=control;
                    if (probe.check=="seed") await Scalar(db,"SELECT setseed(0.125)");
                    reference=await Fetch(literal,upgrade);
                    if (name=="lo_open") await CheckDescriptor(db,reference);

                    if (probe.check=="seed") await Scalar(db,"SELECT setseed(0.125)");
                    actual=await Fetch(compiled,upgrade);
                    if (name=="lo_open") await CheckDescriptor(db,actual);
                    if (probe.check=="snapshot" && actual.Count==1 && actual[0]!=null)
                        await VerifySnapshot(db,actual[0]!);
                    if (tx!=null) await tx.RollbackAsync();
                }
                executedSql=compiled.CommandText;
            }
            catch (Exception ex) when (ex is (DbException or NotSupportedException or InvalidCastException
                    or OverflowException or InvalidDataException or ArgumentException or InvalidOperationException)
                && ex is not OracleException {Number:600 or 7445 or 3113 or 3114 or 1013}
                && db.State==ConnectionState.Open)
            {
                error = ex is DbException e ? e.Message.Split('\n')[0] : ex.GetType().Name+": "+ex.Message.Split('\n')[0];
                if (probe.check=="ras" && ex is OracleException ras)
                    error="Application session ORA-"+ras.Number.ToString("D5",CultureInfo.InvariantCulture);
                if (probe.check=="roundtrip")
                    error=ex is InvalidDataException ? ex.Message : ex.GetType().Name;
            }
            finally
            {
                if (origin) await Scalar(db,"SELECT pg_replication_origin_session_reset()");
            }
            writer.WriteLine(JsonSerializer.Serialize(new {provider,version,name,input,control,sql,executedSql,
                actual,reference,chunkMap,error}));
            Console.WriteLine($"VALUE {provider} {name} {actual?.Count} {error}");
        }
    }

    // TO_LOB requires INSERT ... SELECT. Compile the whole mutation and
    // read back the CLOB inside a transaction on a session-local target.
    private static async Task<List<string?>> Migration(DbConnection db, DbCommand insert)
    {
        if (!Followup89.DisposableOracle(db)) throw new InvalidDataException("Disposable session required");
        await using var transaction=await db.BeginTransactionAsync();
        try
        {
            insert.Transaction=transaction;
            if (await insert.ExecuteNonQueryAsync()!=1) throw new InvalidDataException("Expected one migrated LONG");
            await using var read=db.CreateCommand();
            read.Transaction=transaction;
            read.CommandText="SELECT content FROM replay_lob_check";
            return await Fetch(read);
        }
        finally { await transaction.RollbackAsync(); }
    }

    // Compare the returned module bytes on one connection. Never publish
    // pointers, register a tokenizer, or dereference the result. A fresh HMAC
    // key makes the proof values unlinkable between processes and runs.
    private static async Task<(List<string?>,List<string?>)> Tokenizer(
        DbConnection db, DbCommand compiled, string control)
    {
        using var hmac=new System.Security.Cryptography.HMACSHA256();
        string Fingerprint(object? value)
        {
            if (value is not byte[] data || data.Length!=IntPtr.Size || data.All(b=>b==0))
                throw new InvalidDataException("Missing tokenizer module");
            try { return Convert.ToHexString(hmac.ComputeHash(data)); }
            finally { Array.Clear(data); }
        }
        // The bundled SQLite deliberately returns NULL for a literal name.
        // Prepare an independent one-argument lookup for both controls.
        await using var lookup=db.CreateCommand();
        lookup.CommandText=control;
        var module=lookup.CreateParameter();
        module.ParameterName="@module";
        lookup.Parameters.Add(module);
        async Task<string> Read(string name)
        {
            module.Value=name;
            return Fingerprint(await lookup.ExecuteScalarAsync());
        }
        var simple=await Read("simple");
        var porter=await Read("porter");
        var result=Fingerprint(await compiled.ExecuteScalarAsync());
        if (simple==porter || simple!=await Read("simple"))
            throw new InvalidDataException("Tokenizer module comparison failed");
        return ([simple],[result]);
    }

    private static async Task<(List<string?>,List<string?>)> ApplicationSession(
        DbConnection db, DbCommand compiled, string control)
    {
        if (!Followup89.DisposableOracle(db)) throw new InvalidDataException("Disposable session required");
        // Isolate the application identity from every other fixture, even if
        // session cleanup fails. Never use a pooled login for this connection.
        var password="Ax9_"+Guid.NewGuid().ToString("N")[..20];
        await Scalar(db,"CREATE USER replay_xs_schema NO AUTHENTICATION");
        await Scalar(db,"BEGIN SYS.XS_PRINCIPAL.CREATE_USER('REPLAY_XS','REPLAY_XS_SCHEMA'); END;");
        await Scalar(db,$"CREATE USER replay_xs_pool IDENTIFIED BY \"{password}\"");
        await Scalar(db,"GRANT CREATE SESSION, XS_SESSION_ADMIN TO replay_xs_pool");
        var options=new OracleConnectionStringBuilder {
            DataSource=new OracleConnectionStringBuilder(db.ConnectionString).DataSource,
            UserID="REPLAY_XS_POOL", Password=password, Pooling=false, ConnectionTimeout=10
        };
        await using var session=new OracleConnection(options.ConnectionString);
        await session.OpenAsync();
        if (!Followup89.DisposableOracle(session)) throw new InvalidDataException("Unexpected fixture source");
        await using var create=session.CreateCommand();
        create.CommandText="BEGIN SYS.DBMS_XS_SESSIONS.CREATE_SESSION('REPLAY_XS',:sid); END;";
        var output=create.Parameters.Add("sid",OracleDbType.Raw,16);
        output.Direction=ParameterDirection.Output;
        await create.ExecuteNonQueryAsync();
        var sid=output.Value is OracleBinary binary ? binary.Value : (byte[])output.Value;
        async Task WithSession(string sql)
        {
            await using var command=session.CreateCommand();
            command.CommandText=sql;
            command.Parameters.Add("sid",OracleDbType.Raw,16).Value=sid;
            await command.ExecuteNonQueryAsync();
        }
        try
        {
            await WithSession("BEGIN SYS.DBMS_XS_SESSIONS.ATTACH_SESSION(:sid,NULL); END;");
            try
            {
                compiled.Connection=session;
                await using var literal=session.CreateCommand();
                literal.CommandText=control;
                return (await Fetch(literal),await Fetch(compiled));
            }
            finally { await Scalar(session,"BEGIN SYS.DBMS_XS_SESSIONS.DETACH_SESSION; END;"); }
        }
        finally
        {
            try { await WithSession("BEGIN SYS.DBMS_XS_SESSIONS.DESTROY_SESSION(:sid); END;"); }
            finally { Array.Clear(sid); }
        }
    }

    private static async Task CheckDescriptor(DbConnection db,List<string?> values)
    {
        int fd=int.Parse(values.Single()!,CultureInfo.InvariantCulture);
        if (fd<0 || await Scalar(db,$"SELECT loread({fd},3)") is not byte[] bytes ||
            !bytes.SequenceEqual("ABC"u8.ToArray()) || !Equals(await Scalar(db,$"SELECT lo_close({fd})"),0))
            throw new InvalidDataException("Large object descriptor did not read the fixture");
    }

    private static async Task VerifySnapshot(DbConnection source,string id)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[0-9A-F]+-[0-9A-F]+-[0-9]+\z"))
            throw new InvalidDataException("Unexpected snapshot ID");
        await using var target=new NpgsqlConnection(Environment.GetEnvironmentVariable("INVENTORY_CONNECTION"));
        await target.OpenAsync();
        await using var tx=await target.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await Scalar(target,"SET TRANSACTION SNAPSHOT '"+id+"'");
        const string query="SELECT pg_current_snapshot()::text";
        if (!Equals(await Scalar(target,query),await Scalar(source,query))) throw new InvalidDataException("Snapshot mismatch");
        await tx.RollbackAsync();
    }
}
