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
        command.CommandText <- "PRAGMA main." + name + "(\"" + table.Replace("\"", "\"\"") + "\")"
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

    // Unqualified SQLite names resolve TEMP before main. Do not mint a
    // main-catalog proof if either operand would actually address TEMP.
    let hasTempShadow (connection: DbConnection) target source =
        use command = connection.CreateCommand()
        command.CommandText <-
            """SELECT 1 FROM temp.sqlite_master
               WHERE type IN ('table', 'view')
                 AND (name = @target COLLATE NOCASE OR name = @source COLLATE NOCASE)
               LIMIT 1"""
        let bind name (value: string) =
            let parameter = command.CreateParameter()
            parameter.ParameterName <- name
            parameter.Value <- value
            command.Parameters.Add(parameter) |> ignore
        bind "@target" target
        bind "@source" source
        match command.ExecuteScalar() with
        | null -> false
        | :? DBNull -> false
        | _ -> true

    let schemaVersion connection =
        Convert.ToInt32(scalar connection "PRAGMA main.schema_version")
