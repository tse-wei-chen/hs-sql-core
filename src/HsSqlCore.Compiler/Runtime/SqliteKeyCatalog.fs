namespace HsSqlAgent.SqlCore.Runtime

open System
open System.Data.Common

/// SQLite physical catalog reads. These values are observations only; the
/// public live assurance contract remains responsible for validating their
/// semantic meaning and minting the private proof.
module internal SqliteKeyCatalog =
    let private scalar (connection: DbConnection) sql =
        use command = connection.CreateCommand()
        command.CommandText <- sql
        command.ExecuteScalar()

    let private pragma (connection: DbConnection) name (table: string) =
        let command = connection.CreateCommand()
        // The assurance contract accepts only simple ASCII identifiers.
        // Quote independently so the catalog transport cannot interpolate SQL.
        command.CommandText <- "PRAGMA " + name + "(\"" + table.Replace("\"", "\"\"") + "\")"
        command

    let serverVersion connection =
        Convert.ToString(scalar connection "SELECT sqlite_version()")

    let primaryKeyColumns connection table =
        use columns = pragma connection "table_info" table
        use reader = columns.ExecuteReader()
        [| while reader.Read() do
               let ordinal = Convert.ToInt32(reader.GetValue(5))
               if ordinal > 0 then
                   yield (ordinal, reader.GetString(1), reader.GetString(2)) |]

    let hasPrimaryKeyIndex connection table =
        use indexes = pragma connection "index_list" table
        use reader = indexes.ExecuteReader()
        let mutable found = false
        while not found && reader.Read() do
            found <- String.Equals(reader.GetString(3), "pk", StringComparison.OrdinalIgnoreCase)
        found

    let schemaVersion connection =
        Convert.ToInt32(scalar connection "PRAGMA schema_version")
