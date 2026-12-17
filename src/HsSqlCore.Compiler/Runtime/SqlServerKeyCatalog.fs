namespace HsSqlAgent.SqlCore.Runtime

open System
open System.Data.Common
open System.Security.Cryptography
open System.Text

/// Physical SQL Server catalog access. No observation here can construct
/// an assurance: the private semantic proof remains in its original contract.
module internal SqlServerKeyCatalog =
    let command (connection: DbConnection) (tx: DbTransaction | null) sql =
        let command = connection.CreateCommand()
        command.Transaction <- tx
        command.CommandText <- sql
        command

    let bind (command: DbCommand) name (value: obj | null) =
        let parameter = command.CreateParameter()
        parameter.ParameterName <- name
        parameter.Value <- value
        command.Parameters.Add(parameter) |> ignore

    let pinTable connection tx (schema: string) (table: string) =
        use lockCommand =
            command connection tx (
                "SELECT TOP (1) 1 FROM [" + schema + "].[" + table + "] WITH (TABLOCK, HOLDLOCK)")
        lockCommand.ExecuteScalar() |> ignore

    let databaseIdentity connection tx =
        // Local database and object IDs can be reused by another instance.
        // Require an actual physical database GUID and server identity.
        use databaseCommand =
            command connection tx (
                """SELECT DB_ID(), DB_NAME(),
                          CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')),
                          database_guid
                   FROM sys.database_recovery_status WHERE database_id = DB_ID()""")
        use identity = databaseCommand.ExecuteReader()
        if not (identity.Read()) || identity.IsDBNull(0)
           || identity.IsDBNull(1) || identity.IsDBNull(2)
           || identity.IsDBNull(3) then
            invalidOp "SQL Server physical database identity is not visible."
        let databaseId = Convert.ToInt32(identity.GetValue(0), Globalization.CultureInfo.InvariantCulture)
        let databaseName = identity.GetString(1)
        let serverInstanceName = identity.GetString(2)
        let databaseGuid = identity.GetGuid(3)
        if databaseId <= 0 || String.IsNullOrWhiteSpace(databaseName)
           || String.IsNullOrWhiteSpace(serverInstanceName)
           || databaseGuid = Guid.Empty || identity.Read() then
            invalidOp "SQL Server physical database identity is absent or ambiguous."
        databaseId, databaseName, serverInstanceName, databaseGuid

    let metadata (connection: DbConnection) (tx: DbTransaction | null)
                 (tableName: string) (schema: string) (table: string) (digest: IncrementalHash) =
        use tableCommand =
            command connection tx (
                """SELECT t.object_id, s.name, t.name
                   FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
                   WHERE s.name = @schema AND t.name = @table""")
        bind tableCommand "@schema" schema
        bind tableCommand "@table" table
        let objectId =
            use reader = tableCommand.ExecuteReader()
            if not (reader.Read()) then
                invalidOp ("SQL Server physical table is absent: " + tableName)
            let id = reader.GetInt32(0)
            if not (StringComparer.Ordinal.Equals(reader.GetString(1), schema))
               || not (StringComparer.Ordinal.Equals(reader.GetString(2), table))
               || reader.Read() then
                invalidOp "SQL Server live table identity is ambiguous under database collation."
            id

        // Hash every physical column and index property needed to detect
        // a stale index/layout between preview and the commit transaction.
        // A single-key metadata proof cannot be reused after DDL drift.
        let append (value: string) =
            let bytes = Encoding.UTF8.GetBytes value
            digest.AppendData(BitConverter.GetBytes(bytes.Length))
            digest.AppendData(bytes)
        let scan sql =
            use cmd = command connection tx sql
            bind cmd "@objectId" (box objectId)
            use reader = cmd.ExecuteReader()
            while reader.Read() do
                append "row"
                for i = 0 to reader.FieldCount - 1 do
                    let value =
                        if reader.IsDBNull i then "null"
                        else
                            let item = reader.GetValue(i)
                            let text = Convert.ToString(item, Globalization.CultureInfo.InvariantCulture)
                            "v:" + (match text with null -> "" | text -> text)
                    append value
        append tableName
        append (string objectId)
        scan """SELECT c.column_id, c.name, typ.name, c.max_length,
                        c.precision, c.scale, c.is_nullable, c.is_computed,
                        c.collation_name
                 FROM sys.columns c
                 JOIN sys.types typ ON typ.user_type_id = c.user_type_id
                 WHERE c.object_id = @objectId ORDER BY c.column_id"""
        append "indexes"
        scan """SELECT i.index_id, i.name, i.is_unique, i.is_disabled,
                        i.is_hypothetical, i.has_filter, i.filter_definition,
                        i.type, ic.index_column_id, ic.key_ordinal,
                        ic.is_included_column, c.name
                 FROM sys.indexes i
                 LEFT JOIN sys.index_columns ic
                   ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                 LEFT JOIN sys.columns c
                   ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                 WHERE i.object_id = @objectId
                 ORDER BY i.index_id, ic.index_column_id"""
        objectId

    // Transport-only observations; no row is itself a semantic proof.
    type KeyColumn =
        { Name: string
          PhysicalType: string
          Precision: byte
          Scale: byte
          MaxLength: int16
          Collation: string
          Computed: bool
          Nullable: bool }

    type UniqueIndexKey =
        { IndexId: int
          IndexName: string
          Ordinal: int
          Column: KeyColumn
          Builtin: bool }

    let targetColumn connection tx targetId (key: string) =
        use typeCommand = command connection tx (
            """SELECT c.name, typ.name, c.precision, c.scale,
                              c.max_length, c.collation_name,
                              c.is_computed, c.is_nullable
                       FROM sys.columns c JOIN sys.types typ
                         ON typ.user_type_id = c.user_type_id
                       WHERE c.object_id = @objectId AND c.name = @key
                         AND typ.is_user_defined = 0
                         AND typ.user_type_id = typ.system_type_id""")
        bind typeCommand "@objectId" (box targetId)
        bind typeCommand "@key" key
        use reader = typeCommand.ExecuteReader()
        if not (reader.Read()) then invalidOp "SQL Server physical target key missing."
        let column =
            { Name = reader.GetString(0)
              PhysicalType = reader.GetString(1)
              Precision = reader.GetByte(2)
              Scale = reader.GetByte(3)
              MaxLength = reader.GetInt16(4)
              Collation = if reader.IsDBNull(5) then "" else reader.GetString(5)
              Computed = reader.GetBoolean(6)
              Nullable = reader.GetBoolean(7) }
        if reader.Read() then
            invalidOp "SQL Server target key is not an exact noncomputed physical operand."
        column

    let uniqueIndexKeys connection tx sourceId =
        use indexCommand = command connection tx (
            """SELECT i.index_id, i.name, ic.key_ordinal, c.name,
                          typ.name, c.precision, c.scale,
                          c.max_length, c.collation_name,
                          c.is_nullable, c.is_computed, typ.is_user_defined,
                          typ.user_type_id, typ.system_type_id
                   FROM sys.indexes i
                   JOIN sys.index_columns ic
                     ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                   JOIN sys.columns c ON c.object_id = ic.object_id
                     AND c.column_id = ic.column_id
                   JOIN sys.types typ ON typ.user_type_id = c.user_type_id
                   WHERE i.object_id = @objectId
                     AND i.is_unique = 1 AND i.is_disabled = 0
                     AND i.is_hypothetical = 0 AND i.has_filter = 0
                     AND i.type IN (1, 2) AND ic.key_ordinal > 0
                   ORDER BY i.index_id, ic.key_ordinal""")
        bind indexCommand "@objectId" (box sourceId)
        // Keep EVERY physical key ordinal, including unsupported aliases.
        // Dropping a row could make UNIQUE(a,b) appear to prove UNIQUE(a).
        use indexes = indexCommand.ExecuteReader()
        [| while indexes.Read() do
               yield
                   { IndexId = indexes.GetInt32(0)
                     IndexName = indexes.GetString(1)
                     Ordinal = Convert.ToInt32(indexes.GetValue(2))
                     Column =
                         { Name = indexes.GetString(3)
                           PhysicalType = indexes.GetString(4)
                           Precision = indexes.GetByte(5)
                           Scale = indexes.GetByte(6)
                           MaxLength = indexes.GetInt16(7)
                           Collation = if indexes.IsDBNull(8) then "" else indexes.GetString(8)
                           Nullable = indexes.GetBoolean(9)
                           Computed = indexes.GetBoolean(10) }
                     Builtin = not (indexes.GetBoolean(11))
                               && indexes.GetInt32(12) = int (indexes.GetByte(13)) } |]

    let sessionOptions connection tx =
        use ansiCommand = command connection tx "SELECT @@OPTIONS"
        Convert.ToInt32(ansiCommand.ExecuteScalar(), Globalization.CultureInfo.InvariantCulture)
