namespace HsSqlAgent.SqlCore.Models

open System
open HsSqlAgent.SqlCore.Enums

// Published host/management DTOs retained for ABI and source compatibility.
// These are not inputs to the SQL semantic compiler. The host owns their use.
type BuildDbConnectionModelBase() =
    member val Host: string | null = null with get, set
    member val Port: string | null = null with get, set
    member val Username: string | null = null with get, set
    member val Password: string | null = null with get, set
    member val Database: string | null = null with get, set
    member val ExtraSettings: string | null = null with get, set

type BuildDbConnectionModel() =
    inherit BuildDbConnectionModelBase()
    member val Provider = String.Empty with get, set

type ColumnInfo() =
    let mutable name = String.Empty
    member _.Name with get() = name and set value = name <- value
    member _.Column with get() = name and set value = name <- value
    member val Type = String.Empty with get, set
    member val Description = String.Empty with get, set
    member val IsPrimaryKey = false with get, set
    member val PrimaryKeyOrdinal = Nullable<int>() with get, set
    new(name: string, typeName: string, isPrimaryKey: bool, primaryKeyOrdinal: Nullable<int>) as this =
        ColumnInfo()
        then
            this.Name <- name
            this.Type <- typeName
            this.IsPrimaryKey <- isPrimaryKey
            this.PrimaryKeyOrdinal <- primaryKeyOrdinal
    new(name: string, typeName: string) = ColumnInfo(name, typeName, false, Nullable())
    new(name: string, typeName: string, isPrimaryKey: bool) = ColumnInfo(name, typeName, isPrimaryKey, Nullable())

type SqlExecutionPolicy() =
    member val QueryMaxRows = 0 with get, set
    member val QueryTimeoutSeconds = 30 with get, set
    member val RequireWhereForUpdate = false with get, set
    member val RequireWhereForDelete = false with get, set
    member val AllowFullTableUpdate = false with get, set
    member val AllowFullTableDelete = false with get, set
    member val DmlMaxAffectedRows = 0 with get, set

type TestDbConnectionBase() =
    member val SqlProvider = Nullable<SqlAgentToolType>() with get, set
    member val Host: string | null = null with get, set
    member val Port: string | null = null with get, set
    member val Username: string | null = null with get, set
    member val Password: string | null = null with get, set
    member val Database: string | null = null with get, set
    member val ExtraSettings: string | null = null with get, set

type TestDbConnectionRequest() =
    inherit TestDbConnectionBase()
    member val DbSettingMode = 0 with get, set
    member val DbManagementId = Nullable<int>() with get, set

type TestDbConnectionVM() =
    member val IsSuccess = false with get, set
    member val ErrorMessage: string | null = null with get, set

namespace HsSqlAgent.SqlCore.Core.Pipeline

open System
open System.Collections.Generic
open System.Data.Common
open System.Threading
open System.Threading.Tasks
open HsSqlAgent.SqlCore.Core.Compilation

// Legacy host execution contract. The compiler emits commands; it does not
// implement this interface or execute them.
[<Sealed>]
type QueryExecutionResult(
    rows: IReadOnlyList<IReadOnlyDictionary<string, obj | null>>,
    rowCount: int,
    duration: TimeSpan,
    diagnostics: IReadOnlyList<string>) =
    member _.Rows = rows
    member _.RowCount = rowCount
    member _.Duration = duration
    member _.Diagnostics = diagnostics


type ISqlCommandExecutor =
    abstract ExecuteQueryAsync:
        CompiledSqlCommand *
        DbConnection *
        int *
        CancellationToken -> Task<QueryExecutionResult>
