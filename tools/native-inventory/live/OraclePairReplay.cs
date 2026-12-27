using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using Oracle.ManagedDataAccess.Client;

// Oracle's metadata includes internal operators and grammar tokens. Test a reviewed
// call shape against its literal SQL control. An identical rejection is evidence
// of a server restriction on that shape, never evidence of successful execution.
internal static class OraclePairReplay
{
    internal sealed record Observation(int Rows, string? Type, string? Error);
    internal sealed record Comparison(string Mode, Observation Direct, Observation Compiled);

    public static async Task<Comparison> Run(DbConnection db, string name, string mode, string input, string sql)
    {
        // DBMS_SQL.PARSE executes DDL immediately. Accept only one pure projection
        // with simple column operands and no binds, literals or nested calls.
        var shape = Regex.Match(input, @"\ASELECT ([A-Z][A-Z0-9_$]*)\((?:[a-z][a-z0-9_]*(?:,[a-z][a-z0-9_]*)*)?\) FROM (replay_[a-z_]+)\z");
        if (!shape.Success || shape.Groups[1].Value != name.ToUpperInvariant() ||
            !Regex.IsMatch(sql, @"\A[A-Za-z0-9_$"" (),]+\z") ||
            !sql.Replace("\"", "").Replace(", ", ",").Equals(input, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Unexpected Oracle comparison shape for {name}: {sql}");

        var direct = await Observe(db, input, mode);
        var compiled = await Observe(db, sql, mode);
        Console.WriteLine($"PAIR {name} {mode} direct={direct} compiled={compiled}");
        return new Comparison(mode, direct, compiled);
    }

    // Model names, path expressions and grammar literals cannot be bound.
    // Only these reviewed, fixed projections may be described without fetching.
    public static Task<Observation> DescribeLiteral(DbConnection db, string name, string sql)
    {
        if ((name, sql) is not (
            ("sys_checkacl", "SELECT SYS_CHECKACL(rawval,rawval,NULL) FROM replay_data") or
            ("sys_ctx_contains2", "SELECT SYS_CTX_CONTAINS2(blobval,'$',rawval) FROM replay_typed") or
            ("sys_op_cycled_seq", "SELECT SYS_OP_CYCLED_SEQ(1) FROM replay_typed") or
            ("sys_op_oidvalue", "SELECT SYS_OP_OIDVALUE(replay_pk,MAKE_REF(replay_pk,7),1) FROM replay_pk t")))
            throw new InvalidDataException(name);
        return Observe(db, sql, "Describe");
    }

    // Parse only the fixed, reviewed follow-up projections. Do not allow
    // procedural blocks or arbitrary input to reach DBMS_SQL.PARSE.
    public static Task<Observation> DescribeFollowup(DbConnection db, string sql)
    {
        if (!Regex.IsMatch(sql, @"\ASELECT CASE WHEN [A-Z0-9_$]+\([a-zA-Z0-9_.,' $\[\]*]*\) IS NOT NULL THEN 1 ELSE 0 END FROM (replay_[a-z_]+|dual)( [a-z])?\z"))
            throw new InvalidDataException(sql);
        return Observe(db,sql,"Describe");
    }

    private static async Task<Observation> Observe(DbConnection db, string sql, string mode)
    {
        await using var command = (OracleCommand)db.CreateCommand();
        command.CommandTimeout = 10;
        var rows = 0;
        try
        {
            if (mode == "Describe")
            {
                // No execute or fetch for stateful operations, file access, or
                // implementation-only datatypes without a safe SQL value.
                command.CommandText = """
                    DECLARE
                      c INTEGER := DBMS_SQL.OPEN_CURSOR;
                      n INTEGER;
                      cols DBMS_SQL.DESC_TAB2;
                    BEGIN
                      DBMS_SQL.PARSE(c, :query_text, DBMS_SQL.NATIVE);
                      DBMS_SQL.DESCRIBE_COLUMNS2(c, n, cols);
                      IF n <> 1 THEN RAISE_APPLICATION_ERROR(-20001,'Expected one column'); END IF;
                      :result_type := TO_CHAR(cols(1).col_type);
                      DBMS_SQL.CLOSE_CURSOR(c);
                    EXCEPTION WHEN OTHERS THEN
                      IF DBMS_SQL.IS_OPEN(c) THEN DBMS_SQL.CLOSE_CURSOR(c); END IF;
                      RAISE;
                    END;
                    """;
                command.Parameters.Add("query_text", OracleDbType.Varchar2).Value = sql;
                var result = command.Parameters.Add("result_type", OracleDbType.Varchar2);
                result.Size = 32;
                result.Direction = ParameterDirection.Output;
                await command.ExecuteNonQueryAsync();
                return new(0, result.Value.ToString(), null);
            }

            command.CommandText = sql;
            await using var reader = await command.ExecuteReaderAsync();
            if (reader.FieldCount != 1) throw new InvalidDataException(sql);
            var type = reader.GetDataTypeName(0);
            while (await reader.ReadAsync()) rows++;
            return new(rows, type, null);
        }
        catch (OracleException e)
        {
            return new(rows, null, e.Message.Split('\n')[0].TrimEnd());
        }
    }
}
