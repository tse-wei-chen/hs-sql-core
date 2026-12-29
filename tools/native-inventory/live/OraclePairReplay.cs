using System.Data.Common;
using System.Text.RegularExpressions;
using Oracle.ManagedDataAccess.Client;

// Check the same public expression on both paths. Row counts and provider
// type names are regression diagnostics only, never native value evidence.
internal static class OraclePairReplay
{
    internal sealed record Observation(int Rows, string? Type, string? Error);
    internal sealed record Comparison(string Mode, Observation Direct, Observation Compiled);

    public static async Task<Comparison> Run(DbConnection db, string name, string mode, string input, string sql)
    {
        if (mode != "Compare" || !NativeReplay.InScope("Oracle",name))
            throw new InvalidDataException(name);
        var shape = Regex.Match(input, @"\ASELECT ([A-Z][A-Z0-9_$]*)\((?:[a-z][a-z0-9_]*(?:,[a-z][a-z0-9_]*)*)?\) FROM (replay_[a-z_]+)\z");
        if (!shape.Success || shape.Groups[1].Value != name.ToUpperInvariant() ||
            !Regex.IsMatch(sql, @"\A[A-Za-z0-9_$"" (),]+\z") ||
            !sql.Replace("\"", "").Replace(", ", ",").Equals(input, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Unexpected Oracle comparison shape for {name}: {sql}");

        var direct = await Observe(db, input);
        var compiled = await Observe(db, sql);
        Console.WriteLine($"PAIR {name} {mode} direct={direct} compiled={compiled}");
        return new Comparison(mode, direct, compiled);
    }

    private static async Task<Observation> Observe(DbConnection db, string sql)
    {
        await using var command = (OracleCommand)db.CreateCommand();
        command.CommandTimeout = 10;
        var rows = 0;
        try
        {
            command.CommandText = sql;
            await using var reader = await command.ExecuteReaderAsync();
            if (reader.FieldCount != 1) throw new InvalidDataException(sql);
            var type = reader.GetDataTypeName(0);
            while (await reader.ReadAsync()) rows++;
            return new(rows, type, null);
        }
        catch (OracleException e) when (e.Number is not (600 or 7445 or 3113 or 3114 or 1013))
        {
            return new(rows, null, e.Message.Split('\n')[0].TrimEnd());
        }
    }
}
