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
        string[]? expected = null, bool required = false);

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
            ("Oracle","identity") => name=="ora_end_user_context" &&
                sql is "SELECT ORA_END_USER_CONTEXT.USERNAME FROM dual" or "SELECT ORA_END_USER_CONTEXT.USERNAME FROM \"DUAL\"",
            ("Oracle","pattern") =>
                (Starts("SELECT observed FROM replay_pattern MATCH_RECOGNIZE ") ||
                 Starts("SELECT \"OBSERVED\" FROM \"REPLAY_PATTERN\" MATCH_RECOGNIZE ")) &&
                sql.Contains(" MEASURES "+call,StringComparison.Ordinal),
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
        if (input.Contains("WHERE MATCH(")) settings["NATIVE_MATCH"]="1";
        if (name=="xmlcast") settings["NATIVE_XMLQUERY"]="1";
        if (name=="ora_check_acl") settings["NATIVE_TO_ACLID"]="1";
        if (check is "measure" or "view") settings["ORACLE_ANALYTIC_VIEW"]="1";
        if (check=="rank")
        {
            settings["NATIVE_APPROX_RANK"]="1";
            settings[name=="approx_count" ? "NATIVE_APPROX_COUNT" : "NATIVE_APPROX_SUM"]="1";
        }
        if (check=="identity") settings["ORACLE_DEEP_SEC"]="1";
        if (check=="model") settings["ORACLE_MINING_MODEL"]="1";
        if (check=="dst") settings["ORACLE_DST_PREPARE"]="1";
        var profile = new SqlProviderCapabilityProfile(dialect,release,null,null,settings);
        var plan = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,dialect,profile),dialect,
            new SqlPlanValidationContext("inventory-value"),new SqlExecutionPlanPolicy(),profile);
        if (!HasProjection(dialect.ToString(),name,check,plan.Sql))
            throw new InvalidDataException("Expected a native projection for "+name);
        return plan;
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
                Console.WriteLine(JsonSerializer.Serialize(new {provider=dialect.ToString(),name,input,sql=command.Sql}));
            }
            catch (Exception ex) { Console.Error.WriteLine(name+" "+ex.Message); errors++; }
        }
        if (errors!=0) throw new InvalidDataException($"Failed to compile {errors} native probes");
    }

    // Use native PostgreSQL text output (including for anonymous records) and
    // materialize the actual contents of Oracle XML/LOB values before closing
    // the reader. Never accept a driver's type name as a value.
    private static string? ReadValue(DbDataReader reader)
    {
        if (reader.IsDBNull(0)) return null;
        if (reader is OracleDataReader oracle)
        {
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
                    using (var file=oracle.GetOracleBFile(0)) return file.DirectoryName+"/"+file.FileName;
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

    private static async Task<List<string?>> Fetch(DbCommand command)
    {
        if (command is NpgsqlCommand pg) pg.AllResultTypesAreUnknown=true;
        command.CommandTimeout=20;
        var values=new List<string?>();
        await using var reader=await command.ExecuteReaderAsync();
        if (reader.FieldCount!=1) throw new InvalidDataException("Expected one projected expression");
        while (await reader.ReadAsync())
        {
            if (values.Count>=5000) throw new InvalidDataException("Unexpected inventory result size");
            values.Add(ReadValue(reader));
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

    internal static async Task Run(DbConnection db, SqlAgentToolType dialect, string version, Version release,
        bool dst=false, bool identity=false)
    {
        var provider=dialect.ToString();
        var path=$"artifacts/native-live/{provider}."+(dst?"dst-values":identity?"identity-values":"values")+".jsonl";
        using var writer=new StreamWriter(path);
        foreach (var (name,probe,sqlInput) in Queries(provider))
        {
            if (dst!=(probe.check=="dst") || identity!=(probe.check=="identity")) continue;
            var input=sqlInput;
            var control=probe.control ?? input;
            string? sql=null,executedSql=null,error=null;
            List<string?>? actual=null,reference=null;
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
                var plan=Compile(dialect,release,name,input,probe.check);
                sql=plan.Sql;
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
                if (origin) await Scalar(db,"SELECT pg_replication_origin_session_setup('inventory')");
                if (probe.check=="event")
                {
                    (reference,actual)=await PostgresEventReplay.Values(name,control,sql);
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
                    reference=await Fetch(literal);
                    if (name=="lo_open") await CheckDescriptor(db,reference);

                    if (probe.check=="seed") await Scalar(db,"SELECT setseed(0.125)");
                    actual=await Fetch(compiled);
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
                if (probe.check=="roundtrip") error=ex.GetType().Name;
            }
            finally
            {
                if (origin) await Scalar(db,"SELECT pg_replication_origin_session_reset()");
            }
            writer.WriteLine(JsonSerializer.Serialize(new {provider,version,name,input,control,sql,executedSql,
                actual,reference,error}));
            Console.WriteLine($"VALUE {provider} {name} {actual?.Count} {error}");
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
