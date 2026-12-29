using System.Data.Common;
using System.Text.Json;
using HsSqlCore.Compiler;
using HsSqlCore.Compiler.Catalog;
using HsSqlCore.Compiler.Core.Compilation;
using HsSqlCore.Compiler.Core.Pipeline;
using HsSqlCore.Compiler.Ddl;
using HsSqlCore.Compiler.Enums;
using HsSqlCore.Compiler.Models;
using HsSqlCore.Compiler.Script;
using HsSqlCore.Compiler.SqlParsing;

// Run only on the disposable inventory services. Never accept a caller's table name.
internal static class GrammarReplay
{
    public static async Task Run(DbConnection db, SqlAgentToolType dialect)
    {
        var provider = dialect.ToString();
        var evidence = new List<string>();
        var table = "fixture" + Guid.NewGuid().ToString("N")[..12];
        var schema = provider switch {
            "Postgres" => "public", "MsSqlServer" => "dbo", "Oracle" => "system",
            "MySQL" => "db" + table, _ => ""
        };
        var qualified = schema.Length == 0 ? table : schema + "." + table;
        void Record(string id, string input, string sql, string observed, string status = "Verified")
        {
            evidence.Add(JsonSerializer.Serialize(new {provider,version=db.ServerVersion,id,input,sql,observed,status}));
            Console.WriteLine($"GRAMMAR {provider} {id} {status} {observed}");
        }
        async Task Exec(string sql, DbTransaction? tx = null)
        {
            await using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = sql;
            await cmd.ExecuteNonQueryAsync();
        }
        async Task CheckCount(int count, DbTransaction? tx = null, int? sum = null)
        {
            await using var cmd = db.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = $"SELECT COUNT(*), SUM(v) FROM {qualified}";
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync() || Convert.ToInt32(reader.GetValue(0)) != count ||
                (sum.HasValue && Convert.ToInt32(reader.GetValue(1)) != sum.Value))
                throw new InvalidDataException($"Unexpected contents of {qualified}, expected count={count}, sum={sum}");
        }
        async Task Query(string id, string input, int[] expected)
        {
            var compiled = SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input, dialect), dialect,
                new SqlPlanValidationContext("grammar-replay"), new SqlExecutionPlanPolicy(), null);
            if (compiled.Parameters.Length != 0) throw new InvalidDataException(compiled.Sql);
            await using var cmd = db.CreateCommand();
            cmd.CommandText = compiled.Sql;
            await using var reader = await cmd.ExecuteReaderAsync();
            var values = new List<int>();
            while (await reader.ReadAsync())
            {
                if (id == "select.pivot")
                {
                    if (reader.FieldCount != 2) throw new InvalidDataException(compiled.Sql);
                    values.Add(Convert.ToInt32(reader.GetValue(0)));
                    values.Add(Convert.ToInt32(reader.GetValue(1)));
                }
                else if (id == "select.unpivot")
                {
                    // Oracle and SQL Server expose the name/value columns in opposite orders.
                    var key = reader.GetString(reader.GetOrdinal("k")).ToUpperInvariant();
                    var value = Convert.ToInt32(reader.GetValue(reader.GetOrdinal("v")));
                    if ((key,value) is not (("A",7) or ("B",9))) throw new InvalidDataException(compiled.Sql);
                    values.Add(value);
                }
                else values.Add(Convert.ToInt32(reader.GetValue(0)));
            }
            if (id == "select.tablesample" && provider == "Oracle")
            {
                // SAMPLE only accepts percentages below 100. Zero rows is a legal sample.
                if (values.Count > 1 || values.Any(x=>x != 7)) throw new InvalidDataException(compiled.Sql);
            }
            else if (id == "select.pivot" ? !values.SequenceEqual(expected) : !values.Order().SequenceEqual(expected)) throw new InvalidDataException(compiled.Sql);
            Record(id,input,compiled.Sql,"values=[" + string.Join(",",values) + "]");
        }
        if (provider == "MySQL")
        {
            await Exec($"CREATE DATABASE {schema}");
            db.ChangeDatabase(schema);
        }
        await Exec($"CREATE TABLE {qualified} (v INTEGER)");
        await Exec($"INSERT INTO {qualified} VALUES (7)");
        await CheckCount(1);

        if (provider is "MySQL" or "Oracle" or "Firebird")
        {
            const string save = "SAVEPOINT point1", rollback = "ROLLBACK TO SAVEPOINT point1";
            var start = provider switch { "MySQL" => "START TRANSACTION; ", "Firebird" => "SET TRANSACTION; ", _ => "" };
            var script = start + save + "; " + rollback + "; COMMIT";
            var report = SqlCoreFacade.AnalyzeScript(script, dialect, SqlCatalogState.KnownEmpty());
            var ops = report.Statements.Select(s=>s.TransactionProvenance.ControlOperation).ToArray();
            if (report.Diagnostics.Count != 0 || !ops.Contains(SqlTransactionControlOperation.Savepoint)
                || !ops.Contains(SqlTransactionControlOperation.RollbackToSavepoint))
                throw new InvalidDataException(script);
            await using var tx = await db.BeginTransactionAsync();
            await Exec($"INSERT INTO {qualified} VALUES (6)",tx);
            await Exec(save,tx);
            await Exec($"INSERT INTO {qualified} VALUES (8)",tx);
            await CheckCount(3,tx,21);
            await Exec(rollback,tx);
            await CheckCount(2,tx,13);
            await Exec($"DELETE FROM {qualified} WHERE v = 6",tx);
            await tx.CommitAsync();
            await CheckCount(1,sum:7);
            Record("transaction.savepoint",script,save+"; "+rollback,"rows=1,3,2,1 sums=7,21,13,7");
        }
        if (provider == "MySQL")
        {
            var input = $"SELECT * FROM {table} TABLESAMPLE SYSTEM (10)";
            try
            {
                SqlCoreFacade.CompileQuery(SqlDocument.ParseQuery(input,dialect),dialect,
                    new SqlPlanValidationContext("grammar-replay"),new SqlExecutionPlanPolicy(),null);
                throw new InvalidDataException("Unattested MySQL sampling was accepted");
            }
            catch (SqlParseException ex) when (ex.Message.Contains("HEATWAVE",StringComparison.OrdinalIgnoreCase))
            {
                // Negative engine control only. Do not claim a HeatWave profile for InnoDB.
                await using var raw = db.CreateCommand();
                raw.CommandText = input;
                try
                {
                    await using var reader = await raw.ExecuteReaderAsync();
                    while (await reader.ReadAsync()) { }
                    Record("select.tablesample",input,input,"raw SQL accepted, HeatWave not attested","EnvironmentBlocked");
                }
                catch (MySql.Data.MySqlClient.MySqlException engine) when (engine.Number == 3889)
                {
                    Record("select.tablesample",input,input,$"InnoDB error {engine.Number}: {engine.Message}","EnvironmentBlocked");
                }
            }
        }
        else if (provider != "Firebird")
        {
            var sample = provider switch { "Oracle" => "SAMPLE (90)", "MsSqlServer" => "TABLESAMPLE (100 PERCENT)",
                _ => "TABLESAMPLE SYSTEM (100)" };
            await Query("select.tablesample",$"SELECT * FROM {table} {sample}",[7]);
        }
        if (provider is "MsSqlServer" or "Oracle")
        {
            await Exec($"CREATE TABLE {table}p (k INTEGER, v INTEGER)");
            await Exec($"INSERT INTO {table}p VALUES (1, 7)");
            await Exec($"INSERT INTO {table}p VALUES (2, 9)");
            var keys = provider == "MsSqlServer" ? "[1],[2]" : "1,2";
            await Query("select.pivot",$"SELECT * FROM {table}p PIVOT (SUM(v) FOR k IN ({keys})) p",[7,9]);
            await Exec($"CREATE TABLE {table}u (a INTEGER, b INTEGER)");
            await Exec($"INSERT INTO {table}u VALUES (7,9)");
            await Query("select.unpivot",$"SELECT * FROM {table}u UNPIVOT (v FOR k IN (a,b)) u",[7,9]);
        }
        if (provider != "Firebird")
        {
            var input = $"TRUNCATE TABLE {qualified}";
            var plan = SqlCoreFacade.CompileDdl(input,new DdlCompilationOptions(dialect,dialect));
            var identity = provider switch {
                "MySQL" => $"`{schema}`.`{table}`",
                "MsSqlServer" => $"[{schema}].[{table}]",
                "Oracle" => $"\"{schema.ToUpperInvariant()}\".\"{table.ToUpperInvariant()}\"",
                _ => $"\"{schema}\".\"{table}\""
            };
            if (plan.Command.Sql != "TRUNCATE TABLE " + identity || plan.AuthorizesExecution ||
                !plan.RequiresLiveValidation || plan.Risk != DdlExecutionRisk.Destructive)
                throw new InvalidDataException("Unexpected truncation plan");
            await CheckCount(1);
            await Exec(plan.Command.Sql);
            await CheckCount(0);
            Record("ddl.truncate_table",input,plan.Command.Sql,"rows=1,0");
        }
        File.WriteAllLines($"artifacts/native-live/{provider}.grammar.jsonl",evidence);
    }
}
