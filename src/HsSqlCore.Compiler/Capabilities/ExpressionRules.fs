namespace HsSqlCore.Compiler.Models

open System
open System.Collections.Generic
open System.Collections.Immutable
open System.Globalization
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Core.Compilation

module internal SqlMathCapabilityRules =
    let unary = [ "ACOS"; "ASIN"; "ATAN"; "COS"; "EXP"; "FLOOR"; "SIN"; "SQRT"; "TAN" ]
    let targetError (name: string) provider (profile: SqlProviderCapabilityProfile | null) : string | null =
        if provider <> SqlAgentToolType.Sqlite then null
        else
            match profile with
            | p when CapabilityProfile.profileAtLeast provider p (Version(3,35))
                     && (nonNull p).GetSessionSetting("SQLITE_ENABLE_MATH_FUNCTIONS") = "1" -> null
            | _ -> "SQL capability 'function." + name.ToLowerInvariant()
                   + "' requires SQLite 3.35+ and SQLITE_ENABLE_MATH_FUNCTIONS=1 in the target profile."

module internal NativeFunctionRules =
    open type SqlAgentToolType

    let firebirdDateParts = set [ "YEAR"; "QUARTER"; "MONTH"; "WEEK" ]
    let firebirdHashAlgorithms = function
        | "HASH" -> Set.singleton "CRC32"
        | "CRYPT_HASH" -> set [ "MD5"; "SHA1"; "SHA256"; "SHA512"; "SHA3_224"; "SHA3_256"; "SHA3_384"; "SHA3_512" ]
        | _ -> Set.empty

    let mysqlIntervalUnits =
        set [ "MICROSECOND"; "SECOND"; "MINUTE"; "HOUR"; "DAY"; "WEEK"; "MONTH"; "QUARTER"; "YEAR"
              "SECOND_MICROSECOND"; "MINUTE_MICROSECOND"; "MINUTE_SECOND"; "HOUR_MICROSECOND"
              "HOUR_SECOND"; "HOUR_MINUTE"; "DAY_MICROSECOND"; "DAY_SECOND"; "DAY_MINUTE"; "DAY_HOUR"; "YEAR_MONTH" ]

    let private aggregates =
        [ "STDDEV_POP STDDEV_SAMP VAR_POP VAR_SAMP", 1, [ Postgres; Oracle; MySQL; Firebird ]
          "STDDEV VARIANCE", 1, [ Postgres; Oracle; MySQL ]
          "MEDIAN BIT_AND_AGG BIT_OR_AGG BIT_XOR_AGG", 1, [ Oracle ]
          "STD", 1, [ MySQL ]
          "JSON_AGG JSONB_AGG JSON_AGG_STRICT JSONB_AGG_STRICT", 1, [ Postgres ]
          "JSON_OBJECT_AGG JSON_OBJECT_AGG_STRICT JSON_OBJECT_AGG_UNIQUE JSON_OBJECT_AGG_UNIQUE_STRICT JSONB_OBJECT_AGG JSONB_OBJECT_AGG_STRICT JSONB_OBJECT_AGG_UNIQUE JSONB_OBJECT_AGG_UNIQUE_STRICT", 2, [ Postgres ]
          "JSON_GROUP_ARRAY JSONB_GROUP_ARRAY", 1, [ Sqlite ]
          "JSON_GROUP_OBJECT JSONB_GROUP_OBJECT", 2, [ Sqlite ]
          "JSON_ARRAYAGG", 1, [ MySQL; Oracle ]
          "JSON_OBJECTAGG", 2, [ MySQL ]
          "APPROX_COUNT_DISTINCT", 1, [ Oracle ]
          "RANGE_AGG RANGE_INTERSECT_AGG", 1, [ Postgres ]
          "PERCENTILE_CONT PERCENTILE_DISC", 1, [ Postgres; Oracle ]
          "MODE", 0, [ Postgres ]
          "ANY_VALUE", 1, [ Postgres; Oracle ]
          "SKEWNESS_POP SKEWNESS_SAMP KURTOSIS_POP KURTOSIS_SAMP STATS_MODE APPROX_MEDIAN", 1, [ Oracle ]
          "ST_COLLECT", 1, [ MySQL ]
          "XMLAGG", 1, [ Postgres ]
          "TOTAL", 1, [ Sqlite ]
          "BOOL_AND BOOL_OR EVERY ARRAY_AGG", 1, [ Postgres ]
          "BIT_AND BIT_OR BIT_XOR", 1, [ Postgres; MySQL ]
          "STDEV STDEVP VAR VARP", 1, [ MsSqlServer ]
          "CORR COVAR_POP COVAR_SAMP REGR_AVGX REGR_AVGY REGR_COUNT REGR_INTERCEPT REGR_R2 REGR_SLOPE REGR_SXX REGR_SXY REGR_SYY", 2, [ Postgres; Oracle; Firebird ] ]
        |> List.collect (fun (names, count, providers) -> [ for name in names.Split(' ') -> name, (count, providers) ])
        |> dict

    let isOrderedSet = function
        | "PERCENTILE_CONT" | "PERCENTILE_DISC" | "MODE" -> true
        | _ -> false

    let isAggregate name = aggregates.ContainsKey name

    let contracts =
        let all = [ Postgres; Firebird; MySQL; Oracle; MsSqlServer; Sqlite ]
        let except p = all |> List.except [p]
        let text = [ Postgres; Firebird; MySQL; Oracle ]
        [ for names, lo, hi, providers in
              [ "SIGN", 1, 1, all
                "POWER", 2, 2, all
                "ATAN2 MOD", 2, 2, except MsSqlServer
                "LN", 1, 1, except MsSqlServer
                "PI", 0, 0, except Oracle
                "LOG10", 1, 1, except Oracle
                "DEGREES RADIANS", 1, 1, [ Postgres; MySQL; MsSqlServer; Sqlite ]
                "COSH SINH TANH", 1, 1, [ Postgres; Firebird; Sqlite; Oracle ]
                "ACOSH ASINH ATANH", 1, 1, [ Postgres; Firebird; Sqlite ]
                "LPAD RPAD", 2, 3, text
                "LOG", 1, 2, all
                "TRUNC", 1, 2, [ Postgres; Firebird; Oracle; Sqlite ]
                "POW", 2, 2, [ Postgres; MySQL; Sqlite ]
                "LOG2", 1, 1, [ MySQL; Sqlite ]
                "ASCII", 1, 1, [ Postgres; MySQL; Oracle; MsSqlServer ]
                "CHR INITCAP", 1, 1, [ Postgres; Oracle ]
                "TRANSLATE", 3, 3, [ Postgres; Oracle; MsSqlServer ]
                "BIT_LENGTH", 1, 1, [ Postgres; Firebird; MySQL ]
                "OCTET_LENGTH", 1, 1, [ Postgres; Firebird; MySQL; Sqlite ]
                "MD5", 1, 1, [ Postgres; MySQL ]
                "HEX", 1, 1, [ MySQL; Sqlite ]
                "UNICODE", 1, 1, [ MsSqlServer; Sqlite ]
                "SOUNDEX", 1, 1, [ Oracle; MySQL; MsSqlServer ]
                "SPACE", 1, 1, [ MySQL; MsSqlServer ]
                "DATALENGTH", 1, 1, [ MsSqlServer ]
                "LEFT RIGHT", 2, 2, [ Postgres; Firebird; MySQL; MsSqlServer ]
                "ASCII_CHAR ASCII_VAL BIN_NOT", 1, 1, [ Firebird ]
                "BIN_AND BIN_OR BIN_XOR", 2, Int32.MaxValue, [ Firebird ]
                "BIN_SHL BIN_SHR", 2, 2, [ Firebird ]
                "MAXVALUE MINVALUE", 1, Int32.MaxValue, [ Firebird ]
                "ACOSD ASIND ATAND COSD COTD SIND TAND CBRT SCALE MIN_SCALE TRIM_SCALE", 1, 1, [ Postgres ]
                "QUOTE_IDENT QUOTE_LITERAL QUOTE_NULLABLE", 1, 1, [ Postgres ]
                "ATAN2D", 2, 2, [ Postgres ]
                "WIDTH_BUCKET", 4, 4, [ Postgres; Oracle ]
                "BTRIM", 1, 2, [ Postgres ]
                "SPLIT_PART", 3, 3, [ Postgres ]
                "BIN OCT ORD CRC32 LCASE UCASE TO_BASE64", 1, 1, [ MySQL ]
                "DAYOFMONTH DAYOFWEEK DAYOFYEAR WEEKDAY WEEKOFYEAR", 1, 1, [ MySQL ]
                "CONV SUBSTRING_INDEX", 3, 3, [ MySQL ]
                "CONNECTION_ID CURDATE CURRENT_ROLE FOUND_ROWS ICU_VERSION UUID_SHORT", 0, 0, [ MySQL ]
                "AES_ENCRYPT AES_DECRYPT", 2, 6, [ MySQL ]
                "VALIDATE_PASSWORD_STRENGTH", 1, 1, [ MySQL ]
                "ROLES_GRAPHML", 0, 0, [ MySQL ]
                "PG_STAT_GET_NUMSCANS PG_STAT_GET_LASTSCAN PG_STAT_GET_TUPLES_RETURNED PG_STAT_GET_TUPLES_FETCHED", 1, 1, [ Postgres ]
                "PG_STAT_GET_TUPLES_INSERTED PG_STAT_GET_TUPLES_UPDATED PG_STAT_GET_TUPLES_DELETED PG_STAT_GET_TUPLES_HOT_UPDATED", 1, 1, [ Postgres ]
                "PG_STAT_GET_TUPLES_NEWPAGE_UPDATED PG_STAT_GET_LIVE_TUPLES PG_STAT_GET_DEAD_TUPLES PG_STAT_GET_MOD_SINCE_ANALYZE", 1, 1, [ Postgres ]
                "PG_STAT_GET_INS_SINCE_VACUUM PG_STAT_GET_BLOCKS_FETCHED PG_STAT_GET_BLOCKS_HIT PG_STAT_GET_LAST_VACUUM_TIME", 1, 1, [ Postgres ]
                "PG_STAT_GET_LAST_AUTOVACUUM_TIME PG_STAT_GET_LAST_ANALYZE_TIME PG_STAT_GET_LAST_AUTOANALYZE_TIME PG_STAT_GET_VACUUM_COUNT", 1, 1, [ Postgres ]
                "PG_STAT_GET_AUTOVACUUM_COUNT PG_STAT_GET_ANALYZE_COUNT PG_STAT_GET_AUTOANALYZE_COUNT PG_STAT_GET_DB_NUMBACKENDS", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_XACT_COMMIT PG_STAT_GET_DB_XACT_ROLLBACK PG_STAT_GET_DB_BLOCKS_FETCHED PG_STAT_GET_DB_BLOCKS_HIT", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_TUPLES_RETURNED PG_STAT_GET_DB_TUPLES_FETCHED PG_STAT_GET_DB_TUPLES_INSERTED PG_STAT_GET_DB_TUPLES_UPDATED", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_TUPLES_DELETED PG_STAT_GET_DB_CONFLICT_TABLESPACE PG_STAT_GET_DB_CONFLICT_LOCK PG_STAT_GET_DB_CONFLICT_SNAPSHOT", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_CONFLICT_LOGICALSLOT PG_STAT_GET_DB_CONFLICT_BUFFERPIN PG_STAT_GET_DB_CONFLICT_STARTUP_DEADLOCK PG_STAT_GET_DB_CONFLICT_ALL", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_DEADLOCKS PG_STAT_GET_DB_CHECKSUM_FAILURES PG_STAT_GET_DB_CHECKSUM_LAST_FAILURE PG_STAT_GET_DB_STAT_RESET_TIME", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_TEMP_FILES PG_STAT_GET_DB_TEMP_BYTES PG_STAT_GET_DB_BLK_READ_TIME PG_STAT_GET_DB_BLK_WRITE_TIME", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_SESSION_TIME PG_STAT_GET_DB_ACTIVE_TIME PG_STAT_GET_DB_IDLE_IN_TRANSACTION_TIME PG_STAT_GET_DB_SESSIONS", 1, 1, [ Postgres ]
                "PG_STAT_GET_DB_SESSIONS_ABANDONED PG_STAT_GET_DB_SESSIONS_FATAL PG_STAT_GET_DB_SESSIONS_KILLED PG_STAT_GET_FUNCTION_CALLS", 1, 1, [ Postgres ]
                "PG_STAT_GET_FUNCTION_TOTAL_TIME PG_STAT_GET_FUNCTION_SELF_TIME PG_STAT_GET_XACT_NUMSCANS PG_STAT_GET_XACT_TUPLES_RETURNED", 1, 1, [ Postgres ]
                "PG_STAT_GET_XACT_TUPLES_FETCHED PG_STAT_GET_XACT_TUPLES_INSERTED PG_STAT_GET_XACT_TUPLES_UPDATED PG_STAT_GET_XACT_TUPLES_DELETED", 1, 1, [ Postgres ]
                "PG_STAT_GET_XACT_TUPLES_HOT_UPDATED PG_STAT_GET_XACT_TUPLES_NEWPAGE_UPDATED PG_STAT_GET_XACT_BLOCKS_FETCHED PG_STAT_GET_XACT_BLOCKS_HIT", 1, 1, [ Postgres ]
                "PG_STAT_GET_XACT_FUNCTION_CALLS PG_STAT_GET_XACT_FUNCTION_TOTAL_TIME PG_STAT_GET_XACT_FUNCTION_SELF_TIME PG_GET_FUNCTION_ARGUMENTS", 1, 1, [ Postgres ]
                "PG_GET_FUNCTION_IDENTITY_ARGUMENTS PG_GET_FUNCTION_RESULT PG_GET_FUNCTIONDEF PG_OPCLASS_IS_VISIBLE", 1, 1, [ Postgres ]
                "PG_OPFAMILY_IS_VISIBLE PG_CONVERSION_IS_VISIBLE PG_STATISTICS_OBJ_IS_VISIBLE PG_TS_PARSER_IS_VISIBLE", 1, 1, [ Postgres ]
                "PG_TS_TEMPLATE_IS_VISIBLE PG_DATABASE_COLLATION_ACTUAL_VERSION PG_COLLATION_ACTUAL_VERSION PG_GET_STATISTICSOBJDEF", 1, 1, [ Postgres ]
                "PG_GET_STATISTICSOBJDEF_COLUMNS PG_GET_STATISTICSOBJDEF_EXPRESSIONS PG_TABLE_SIZE PG_TOTAL_RELATION_SIZE", 1, 1, [ Postgres ]
                "PG_INDEXES_SIZE PG_RELATION_FILENODE PG_RELATION_IS_PUBLISHABLE PG_RELATION_FILEPATH", 1, 1, [ Postgres ]
                "PG_GET_PARTITION_CONSTRAINTDEF PG_GET_PARTKEYDEF PG_PARTITION_ROOT PG_BLOCKING_PIDS", 1, 1, [ Postgres ]
                "PG_SAFE_SNAPSHOT_BLOCKING_PIDS PG_STAT_GET_BACKEND_PID PG_STAT_GET_BACKEND_DBID PG_STAT_GET_BACKEND_USERID", 1, 1, [ Postgres ]
                "PG_STAT_GET_BACKEND_WAIT_EVENT PG_STAT_GET_BACKEND_WAIT_EVENT_TYPE PG_STAT_GET_BACKEND_ACTIVITY_START PG_STAT_GET_BACKEND_XACT_START", 1, 1, [ Postgres ]
                "PG_STAT_GET_BACKEND_START PG_STAT_GET_BACKEND_CLIENT_PORT CURRENT_SCHEMAS PG_DATABASE_SIZE", 1, 1, [ Postgres ]
                "PG_TABLESPACE_SIZE PG_GET_USERBYID PG_WALFILE_NAME ROW_SECURITY_ACTIVE", 1, 1, [ Postgres ]
                "TO_REGPROC TO_REGROLE TO_REGTYPEMOD PG_SETTINGS_GET_FLAGS", 1, 1, [ Postgres ]
                "PG_GET_FUNCTION_SQLBODY PG_COLUMN_COMPRESSION PG_COLUMN_TOAST_CHUNK_ID TO_REGOPER", 1, 1, [ Postgres ]
                "PG_IS_OTHER_TEMP_SCHEMA PG_GET_REPLICA_IDENTITY_INDEX", 1, 1, [ Postgres ]
                "PG_STAT_GET_CHECKPOINTER_NUM_TIMED PG_STAT_GET_CHECKPOINTER_NUM_REQUESTED PG_STAT_GET_CHECKPOINTER_RESTARTPOINTS_TIMED PG_STAT_GET_CHECKPOINTER_RESTARTPOINTS_REQUESTED", 0, 0, [ Postgres ]
                "PG_STAT_GET_CHECKPOINTER_RESTARTPOINTS_PERFORMED PG_STAT_GET_CHECKPOINTER_BUFFERS_WRITTEN PG_STAT_GET_BGWRITER_BUF_WRITTEN_CLEAN PG_STAT_GET_BGWRITER_MAXWRITTEN_CLEAN", 0, 0, [ Postgres ]
                "PG_STAT_GET_CHECKPOINTER_WRITE_TIME PG_STAT_GET_CHECKPOINTER_SYNC_TIME PG_STAT_GET_BUF_ALLOC CLOCK_TIMESTAMP", 0, 0, [ Postgres ]
                "CURRENT_DATABASE CURRENT_SCHEMA GEN_RANDOM_UUID GET_CURRENT_TS_CONFIG", 0, 0, [ Postgres ]
                "GETDATABASEENCODING PG_BACKEND_PID PG_CLIENT_ENCODING PG_CONF_LOAD_TIME", 0, 0, [ Postgres ]
                "PG_CURRENT_SNAPSHOT PG_CURRENT_WAL_FLUSH_LSN PG_CURRENT_WAL_INSERT_LSN PG_CURRENT_WAL_LSN", 0, 0, [ Postgres ]
                "PG_IS_IN_RECOVERY PG_JIT_AVAILABLE PG_MY_TEMP_SCHEMA PG_NOTIFICATION_QUEUE_USAGE", 0, 0, [ Postgres ]
                "PG_POSTMASTER_START_TIME PG_TRIGGER_DEPTH STATEMENT_TIMESTAMP TIMEOFDAY", 0, 0, [ Postgres ]
                "TRANSACTION_TIMESTAMP TXID_CURRENT_SNAPSHOT UNICODE_VERSION PG_LAST_WAL_RECEIVE_LSN", 0, 0, [ Postgres ]
                "PG_LAST_WAL_REPLAY_LSN PG_LAST_XACT_REPLAY_TIMESTAMP PG_STAT_GET_SNAPSHOT_TIMESTAMP", 0, 0, [ Postgres ]
                "PG_RELATION_SIZE SIMILAR_TO_ESCAPE OBJ_DESCRIPTION", 1, 2, [ Postgres ]
                "PG_INPUT_IS_VALID PG_INPUT_ERROR_INFO PG_RELATION_IS_UPDATABLE PG_INDEX_HAS_PROPERTY", 2, 2, [ Postgres ]
                "PG_INDEXAM_HAS_PROPERTY PG_WAL_LSN_DIFF TIMEZONE LIKE_ESCAPE", 2, 2, [ Postgres ]
                "NOTLIKE PG_GET_SERIAL_SEQUENCE PG_GET_FUNCTION_ARG_DEFAULT COL_DESCRIPTION", 2, 2, [ Postgres ]
                "SHOBJ_DESCRIPTION", 2, 2, [ Postgres ]
                "PG_COLUMN_IS_UPDATABLE PG_INDEX_COLUMN_HAS_PROPERTY PG_DESCRIBE_OBJECT", 3, 3, [ Postgres ]
                "HAS_TABLE_PRIVILEGE HAS_ANY_COLUMN_PRIVILEGE HAS_SCHEMA_PRIVILEGE HAS_FUNCTION_PRIVILEGE", 2, 3, [ Postgres ]
                "HAS_DATABASE_PRIVILEGE HAS_LANGUAGE_PRIVILEGE HAS_TYPE_PRIVILEGE HAS_TABLESPACE_PRIVILEGE", 2, 3, [ Postgres ]
                "HAS_PARAMETER_PRIVILEGE HAS_SERVER_PRIVILEGE HAS_FOREIGN_DATA_WRAPPER_PRIVILEGE HAS_SEQUENCE_PRIVILEGE", 2, 3, [ Postgres ]
                "PG_HAS_ROLE", 2, 3, [ Postgres ]
                "HAS_COLUMN_PRIVILEGE", 3, 4, [ Postgres ]
                "CHANGES TOTAL_CHANGES LAST_INSERT_ROWID SQLITE_VERSION", 0, 0, [ Sqlite ]
                "SQLITE_SOURCE_ID", 0, 0, [ Sqlite ]
                "SQLITE_COMPILEOPTION_GET", 1, 1, [ Sqlite ]
                "GEN_UUID", 0, 0, [ Firebird ]
                "BLOB_APPEND", 2, Int32.MaxValue, [ Firebird ]
                "RDB$ROLE_IN_USE", 1, 1, [ Firebird ]
                "MAKE_DBKEY", 2, 4, [ Firebird ]
                "EMPTY_BLOB EMPTY_CLOB SYS_GUID GROUP_ID", 0, 0, [ Oracle ]
                "SYS_CONTEXT", 2, 3, [ Oracle ]
                "USERENV LNNVL XMLCDATA GROUPING", 1, 1, [ Oracle ]
                "CON_NAME_TO_ID CON_ID_TO_CON_NAME CON_ID_TO_DBID CON_ID_TO_GUID", 1, 1, [ Oracle ]
                "CON_ID_TO_UID CON_DBID_TO_ID CON_GUID_TO_ID CON_UID_TO_ID", 1, 1, [ Oracle ]
                "COLLATION", 1, 1, [ Oracle ]
                "STANDARD_HASH", 1, 2, [ Oracle ]
                "ORA_HASH", 1, 3, [ Oracle ]
                "XMLCONCAT", 1, Int32.MaxValue, [ Oracle ]
                "GROUPING_ID", 1, 63, [ Oracle ]
                "SESSION_USER SYSTEM_USER", 0, 0, [ MySQL; Postgres ]
                "CURRENT_USER", 0, 0, [ Postgres ]
                "PG_CURRENT_XACT_ID_IF_ASSIGNED TXID_CURRENT_IF_ASSIGNED", 0, 0, [ Postgres ]
                "PG_GET_CONSTRAINTDEF PG_GET_RULEDEF PG_GET_TRIGGERDEF PG_GET_VIEWDEF", 1, 2, [ Postgres ]
                "PG_GET_EXPR", 2, 3, [ Postgres ]
                "PG_FILENODE_RELATION PG_INDEXAM_PROGRESS_PHASENAME", 2, 2, [ Postgres ]
                "PG_WALFILE_NAME_OFFSET", 1, 1, [ Postgres ]
                "PG_STAT_GET_BGWRITER_STAT_RESET_TIME PG_STAT_GET_CHECKPOINTER_STAT_RESET_TIME", 0, 0, [ Postgres ]
                "PG_GET_INDEXDEF", 1, 3, [ Postgres ]
                "SESSIONTIMEZONE", 0, 0, [ Oracle ]
                "LIKELIHOOD", 2, 2, [ Sqlite ]
                "FTS5_SOURCE_ID", 0, 0, [ Sqlite ]
                "VERSION", 0, 0, [ MySQL; Postgres ]
                "UUID", 0, 0, [ MySQL; Oracle ]
                "XMLCOMMENT", 1, 1, [ Postgres; Oracle ]
                "FIRST_DAY", 2, 2, [ Firebird ]
                "CRYPT_HASH", 2, 2, [ Firebird ]
                "HASH", 1, 2, [ Firebird ]
                "CURTIME", 0, 0, [ MySQL ]
                "ISNULL STATEMENT_DIGEST STATEMENT_DIGEST_TEXT", 1, 1, [ MySQL ]
                "LAST_INSERT_ID", 0, 0, [ MySQL ]
                "PS_CURRENT_THREAD_ID", 0, 0, [ MySQL ]
                "PS_THREAD_ID", 1, 1, [ MySQL ]
                "JSON_UNQUOTE", 1, 1, [ MySQL ]
                "IS_FREE_LOCK IS_USED_LOCK RANDOM_BYTES", 1, 1, [ MySQL ]
                "MID", 2, 3, [ MySQL ]
                "SUBSTR", 2, 3, [ Postgres; MySQL; Sqlite; Oracle ]
                "SUBSTRING", 2, 3, except Oracle
                "OVERLAY", 3, 4, [ Postgres; Firebird ]
                "STRCMP FIND_IN_SET", 2, 2, [ MySQL ]
                "ELT FIELD", 2, Int32.MaxValue, [ MySQL ]
                "QUOTE", 1, 1, [ MySQL; Sqlite ]
                "ASCIISTR LENGTHB LENGTHC LENGTH2 LENGTH4 NCHR COMPOSE", 1, 1, [ Oracle ]
                "INSTRB INSTRC INSTR2 INSTR4", 2, 4, [ Oracle ]
                "SUBSTRB SUBSTRC SUBSTR2 SUBSTR4", 2, 3, [ Oracle ]
                "BITAND", 2, 2, [ Oracle; Postgres ]
                "NVL2", 3, 3, [ Oracle ]
                "NCHAR ISNUMERIC ISDATE SQUARE", 1, 1, [ MsSqlServer ]
                "PATINDEX DIFFERENCE ATN2", 2, 2, [ MsSqlServer ]
                "STUFF", 4, 4, [ MsSqlServer ]
                "QUOTENAME", 1, 2, [ MsSqlServer ]
                "CHAR", 1, 127, [ Sqlite; MsSqlServer; Postgres ]
                "TYPEOF LIKELY UNLIKELY", 1, 1, [ Sqlite ]
                "GLOB", 2, 2, [ Sqlite ]
                "TIMEDIFF", 2, 2, [ Sqlite; MySQL ]
                "PRINTF JULIANDAY TIME DATETIME UNIXEPOCH", 1, 127, [ Sqlite ]
                "STRFTIME", 2, 127, [ Sqlite ]
                "DIV GCD LCM", 2, 2, [ Postgres ]
                "FACTORIAL TO_HEX", 1, 1, [ Postgres ]
                "NUM_NONNULLS NUM_NULLS", 1, 100, [ Postgres ]
                "STRING_TO_ARRAY ARRAY_POSITION ARRAY_TO_STRING", 2, 3, [ Postgres ]
                "ARRAY_LENGTH ARRAY_LOWER ARRAY_UPPER ARRAY_APPEND ARRAY_PREPEND ARRAY_CAT ARRAY_REMOVE ARRAY_POSITIONS", 2, 2, [ Postgres ]
                "ARRAY_DIMS ARRAY_NDIMS CARDINALITY", 1, 1, [ Postgres ]
                "ARRAY_REPLACE", 3, 3, [ Postgres ]
                "ARRAY_TO_JSON", 1, 2, [ Postgres ]
                "JSON_BUILD_ARRAY JSONB_BUILD_ARRAY JSON_BUILD_OBJECT JSONB_BUILD_OBJECT", 0, 100, [ Postgres ]
                "TO_JSON TO_JSONB JSONB_ARRAY_LENGTH JSON_TYPEOF JSONB_TYPEOF JSON_STRIP_NULLS JSONB_STRIP_NULLS", 1, 1, [ Postgres ]
                "JSON_EXTRACT_PATH_TEXT JSONB_EXTRACT_PATH_TEXT", 2, 100, [ Postgres ]
                "REGEXP_COUNT", 2, 4, [ Postgres; Oracle ]
                "REGEXP_INSTR", 2, 7, [ Postgres; Oracle; MySQL ]
                "REGEXP_REPLACE", 3, 6, [ Postgres; Oracle; MySQL ]
                "REGEXP_SUBSTR", 2, 6, [ Postgres; Oracle; MySQL ]
                "BIT_COUNT", 1, 1, [ MySQL; MsSqlServer; Postgres ]
                "INET_ATON INET_NTOA IS_IPV4 IS_IPV6", 1, 1, [ MySQL ]
                "IS_UUID", 1, 1, [ MySQL; Oracle ]
                "EXPORT_SET", 3, 5, [ MySQL ]
                "JSON_ARRAY", 0, 127, [ Sqlite; MySQL; Oracle ]
                "JSON_OBJECT", 0, 127, [ Sqlite; MySQL; Postgres ]
                "JSON_ARRAY_LENGTH", 1, 2, [ Sqlite; Postgres ]
                "JSON_QUOTE JSON_VALID", 1, 1, [ Sqlite; MySQL ]
                "JSON_TYPE JSON_PRETTY", 1, 2, [ Sqlite; MySQL ]
                "JSON_REMOVE", 2, 127, [ Sqlite; MySQL ]
                "JSON_INSERT JSON_REPLACE", 3, 127, [ Sqlite; MySQL ]
                "JSON_ARRAY_APPEND JSON_ARRAY_INSERT", 3, Int32.MaxValue, [ MySQL ]
                "JSON_CONTAINS", 2, 3, [ MySQL ]
                "JSON_CONTAINS_PATH", 3, Int32.MaxValue, [ MySQL ]
                "JSON_DEPTH JSON_STORAGE_FREE", 1, 1, [ MySQL ]
                "JSON_KEYS JSON_LENGTH", 1, 2, [ MySQL ]
                "JSON_OVERLAPS", 2, 2, [ MySQL ]
                "JSON_MERGE JSON_MERGE_PATCH JSON_MERGE_PRESERVE", 2, Int32.MaxValue, [ MySQL ]
                "JSON", 1, 1, [ Sqlite; Oracle ]
                "JSON_ERROR_POSITION UNISTR_QUOTE", 1, 1, [ Sqlite ]
                "UNISTR", 1, 1, [ Sqlite; Postgres; Oracle ]
                "JSON_PATCH", 2, 2, [ Sqlite ]
                "IIF", 3, 3, [ Sqlite ]
                "ERF ERFC TO_BIN TO_OCT UNICODE_ASSIGNED PG_SIZE_BYTES PG_SIZE_PRETTY", 1, 1, [ Postgres ]
                "XML_IS_WELL_FORMED XML_IS_WELL_FORMED_DOCUMENT XML_IS_WELL_FORMED_CONTENT", 1, 1, [ Postgres ]
                "STARTS_WITH ENCODE GET_BYTE", 2, 2, [ Postgres ]
                "DECODE", 2, 255, [ Postgres; Oracle ]
                "SET_BYTE", 3, 3, [ Postgres ]
                "GET_BIT", 2, 2, [ Postgres; MsSqlServer ]
                "JSON_VALUE STRING_ESCAPE LEFT_SHIFT RIGHT_SHIFT", 2, 2, [ MsSqlServer ]
                "JSON_QUERY", 1, 2, [ MsSqlServer ]
                "JSON_MODIFY", 3, 3, [ MsSqlServer ]
                "ISJSON", 1, 1, [ MsSqlServer ]
                "SET_BIT", 2, 3, [ Postgres; MsSqlServer ]
                "BASE64_ENCODE HEX_ENCODE UNICODE_CHAR UNICODE_VAL", 1, 1, [ Firebird ]
                "BIN_TO_NUM", 1, 63, [ Oracle ]
                "NANVL", 2, 2, [ Oracle ]
                "TO_BINARY_DOUBLE TO_BINARY_FLOAT", 1, 3, [ Oracle ]
                "TO_NUMBER TO_CHAR", 1, 3, [ Oracle; Postgres ]
                "DECOMPOSE", 1, 1, [ Oracle ]
                "CONCAT", 1, Int32.MaxValue, [ Oracle; MySQL; Postgres; Sqlite; MsSqlServer ]
                "CONCAT_WS", 2, Int32.MaxValue, [ MySQL; Postgres; Sqlite; MsSqlServer ]
                "GREATEST LEAST", 1, Int32.MaxValue, [ Oracle; MySQL; Postgres ]
                "JSON_EXTRACT_PATH JSONB_EXTRACT_PATH", 2, 100, [ Postgres ]
                "REGEXP_SPLIT_TO_ARRAY", 2, 3, [ Postgres ]
                "JSONB_PRETTY", 1, 1, [ Postgres ]
                "JSONB_SET JSONB_INSERT", 3, 127, [ Postgres; Sqlite ]
                "JSONB_OBJECT", 0, 126, [ Postgres; Sqlite ]
                "ZEROBLOB JSONB", 1, 1, [ Sqlite ]
                "JSONB_ARRAY", 0, 127, [ Sqlite ]
                "JSONB_EXTRACT", 2, 127, [ Sqlite ]
                "JSONB_PATCH", 2, 2, [ Sqlite ]
                "JSONB_REMOVE", 1, 127, [ Sqlite ]
                "JSONB_REPLACE", 3, 127, [ Sqlite ]
                "UNHEX", 1, 2, [ MySQL; Sqlite ]
                "FROM_BASE64 INET6_ATON INET6_NTOA IS_IPV4_COMPAT IS_IPV4_MAPPED", 1, 1, [ MySQL ]
                "BIN_TO_UUID UUID_TO_BIN YEARWEEK", 1, 2, [ MySQL ]
                "MAKE_SET", 2, Int32.MaxValue, [ MySQL ]
                "PERIOD_ADD PERIOD_DIFF JSON_SCHEMA_VALID", 2, 2, [ MySQL ]
                "TIME_TO_SEC TO_DAYS TO_SECONDS", 1, 1, [ MySQL ]
                "JSON_SEARCH", 3, Int32.MaxValue, [ MySQL ]
                "HEX_DECODE BASE64_DECODE CHAR_TO_UUID UUID_TO_CHAR", 1, 1, [ Firebird ]
                "ST_GEOMCOLLFROMTEXT ST_GEOMCOLLFROMWKB ST_GEOMETRYCOLLECTIONFROMTEXT ST_GEOMETRYCOLLECTIONFROMWKB ST_GEOMETRYFROMTEXT ST_GEOMETRYFROMWKB ST_GEOMFROMGEOJSON ST_GEOMFROMTEXT ST_GEOMFROMWKB ST_LINEFROMTEXT ST_LINEFROMWKB ST_LINESTRINGFROMTEXT ST_LINESTRINGFROMWKB ST_MLINEFROMTEXT ST_MLINEFROMWKB ST_MPOINTFROMTEXT ST_MPOINTFROMWKB ST_MPOLYFROMTEXT ST_MPOLYFROMWKB ST_MULTILINESTRINGFROMTEXT ST_MULTILINESTRINGFROMWKB ST_MULTIPOINTFROMTEXT ST_MULTIPOINTFROMWKB ST_MULTIPOLYGONFROMTEXT ST_MULTIPOLYGONFROMWKB ST_POINTFROMTEXT ST_POINTFROMWKB ST_POLYFROMTEXT ST_POLYFROMWKB ST_POLYGONFROMTEXT ST_POLYGONFROMWKB", 1, 3, [ MySQL ]
                "ST_ASBINARY ST_ASTEXT ST_ASWKB ST_ASWKT ST_LENGTH ST_SRID ST_X ST_Y", 1, 2, [ MySQL ]
                "ST_AREA ST_CENTROID ST_CONVEXHULL ST_DIMENSION ST_ENDPOINT ST_ENVELOPE ST_EXTERIORRING ST_GEOMETRYTYPE ST_ISCLOSED ST_ISEMPTY ST_ISSIMPLE ST_ISVALID ST_NUMGEOMETRIES ST_NUMINTERIORRING ST_NUMINTERIORRINGS ST_NUMPOINTS ST_STARTPOINT ST_SWAPXY ST_VALIDATE", 1, 1, [ MySQL ]
                "ST_DISTANCE ST_DISTANCE_SPHERE ST_FRECHETDISTANCE ST_HAUSDORFFDISTANCE", 2, 3, [ MySQL ]
                "MBRCONTAINS MBRCOVEREDBY MBRCOVERS MBRDISJOINT MBREQUALS MBRINTERSECTS MBROVERLAPS MBRTOUCHES MBRWITHIN ST_CONTAINS ST_CROSSES ST_DIFFERENCE ST_DISJOINT ST_EQUALS ST_GEOMETRYN ST_INTERIORRINGN ST_INTERSECTION ST_INTERSECTS ST_LINEINTERPOLATEPOINT ST_LINEINTERPOLATEPOINTS ST_MAKEENVELOPE ST_OVERLAPS ST_POINTATDISTANCE ST_POINTN ST_SIMPLIFY ST_SYMDIFFERENCE ST_TOUCHES ST_UNION ST_WITHIN", 2, 2, [ MySQL ]
                "ST_BUFFER", 2, 5, [ MySQL ]
                "ADDTIME SUBTIME MAKEDATE ADDDATE SUBDATE", 2, 2, [ MySQL ]
                "MAKETIME", 3, 3, [ MySQL ]
                "FROM_DAYS SEC_TO_TIME", 1, 1, [ MySQL ]
                "LAST_DAY", 1, 2, [ Oracle; MySQL; Firebird ]
                "ADD_MONTHS MONTHS_BETWEEN REMAINDER", 2, 2, [ Oracle ]
                "HEXTORAW RAWTOHEX", 1, 1, [ Oracle ]
                "ROUND_TIES_TO_EVEN", 1, 2, [ Oracle ]
                "IF", 3, 3, [ Sqlite ]
                "DAYNAME MONTHNAME COERCIBILITY FORMAT_BYTES FORMAT_PICO_TIME SHA SHA1", 1, 1, [ MySQL ]
                "GTID_SUBSET GTID_SUBTRACT TIME_FORMAT STR_TO_DATE SHA2", 2, 2, [ MySQL ]
                "FROM_UNIXTIME", 1, 2, [ MySQL ]
                "NLS_INITCAP NLS_UPPER NLS_LOWER", 1, 2, [ Oracle ]
                "NLS_CHARSET_ID NLS_CHARSET_NAME VSIZE RAWTONHEX TO_SINGLE_BYTE", 1, 1, [ Oracle ]
                "BITOR BITXOR", 2, 2, [ Oracle; Postgres ]
                "POINT BOX CIRCLE LSEG POLYGON ISHORIZONTAL ISVERTICAL", 1, 2, [ Postgres ]
                "LINE SLOPE ISPARALLEL ISPERP", 2, 2, [ Postgres ]
                "AREA WIDTH HEIGHT DIAMETER RADIUS NPOINTS CENTER DIAGONAL ISEMPTY LOWER_INC UPPER_INC LOWER_INF UPPER_INF", 1, 1, [ Postgres ]
                "INT4RANGE INT8RANGE NUMRANGE", 2, 3, [ Postgres ]
                "RANGE_MERGE TO_TSVECTOR PLAINTO_TSQUERY", 1, 2, [ Postgres ]
                "TSVECTOR_TO_ARRAY ARRAY_TO_TSVECTOR STRIP NUMNODE", 1, 1, [ Postgres ]
                "TS_DELETE", 2, 2, [ Postgres ]
                "ABBREV HOST FAMILY MASKLEN BROADCAST HOSTMASK NETMASK NETWORK MACADDR8_SET7BIT", 1, 1, [ Postgres ]
                "INET_MERGE INET_SAME_FAMILY SET_MASKLEN", 2, 2, [ Postgres ]
                "JSONB_PATH_EXISTS JSONB_PATH_MATCH JSONB_PATH_QUERY_ARRAY JSONB_PATH_QUERY_FIRST", 2, 4, [ Postgres ]
                "JSONB_PATH_EXISTS_TZ JSONB_PATH_MATCH_TZ JSONB_PATH_QUERY_ARRAY_TZ JSONB_PATH_QUERY_FIRST_TZ", 2, 4, [ Postgres ]
                "ISFINITE JUSTIFY_DAYS JUSTIFY_HOURS JUSTIFY_INTERVAL PG_COLUMN_SIZE PG_CHAR_TO_ENCODING PG_ENCODING_TO_CHAR PG_ENCODING_MAX_LENGTH", 1, 1, [ Postgres ]
                "MAKE_DATE MAKE_TIME DATE_BIN", 3, 3, [ Postgres ]
                "MAKE_TIMESTAMP", 6, 6, [ Postgres ]
                "MAKE_TIMESTAMPTZ", 6, 7, [ Postgres ]
                "MAKE_INTERVAL", 0, 7, [ Postgres ]
                "AGE PHRASETO_TSQUERY WEBSEARCH_TO_TSQUERY TO_TSQUERY", 1, 2, [ Postgres ]
                "DATE_ADD DATE_SUBTRACT DATE_TRUNC DATERANGE TSRANGE TSTZRANGE JSON_TO_TSVECTOR JSONB_TO_TSVECTOR", 2, 3, [ Postgres ]
                "CONVERT_FROM CONVERT_TO", 2, 2, [ Postgres ]
                "CONVERT", 2, 3, [ Postgres; Oracle ]
                "INT4MULTIRANGE INT8MULTIRANGE NUMMULTIRANGE DATEMULTIRANGE TSMULTIRANGE TSTZMULTIRANGE", 0, 100, [ Postgres ]
                "ARRAY_SHUFFLE PATH ISOPEN ISCLOSED", 1, 1, [ Postgres ]
                "ARRAY_SAMPLE", 2, 2, [ Postgres ]
                "SUBTYPE", 1, 1, [ Sqlite ]
                "COMPRESS UNCOMPRESS UNCOMPRESSED_LENGTH ST_LATFROMGEOHASH ST_LONGFROMGEOHASH JSON_STORAGE_SIZE", 1, 1, [ MySQL ]
                "ST_POINTFROMGEOHASH ST_TRANSFORM", 2, 2, [ MySQL ]
                "CONVERT_TZ", 3, 3, [ MySQL ]
                "ST_LATITUDE ST_LONGITUDE", 1, 2, [ MySQL ]
                "ST_GEOHASH", 2, 3, [ MySQL ]
                "UUID_TO_RAW RAW_TO_UUID VECTOR_DIMENSION_COUNT VECTOR_DIMENSION_FORMAT VECTOR_NORM", 1, 1, [ Oracle ]
                "VECTOR", 1, 1, [ Oracle ]
                "L1_DISTANCE L2_DISTANCE INNER_PRODUCT COSINE_DISTANCE VECTOR_DISTANCE", 2, 2, [ Oracle ]
                "NORMALIZE_DECFLOAT", 1, 1, [ Firebird ]
                "COMPARE_DECFLOAT QUANTIZE", 2, 2, [ Firebird ]
                "BOUND_BOX INT2LARGER INT2SMALLER INT4LARGER INT4SMALLER INT8LARGER INT8SMALLER FLOAT4LARGER FLOAT4SMALLER FLOAT8LARGER FLOAT8SMALLER NUMERIC_LARGER NUMERIC_SMALLER OIDLARGER OIDSMALLER TEXT_LARGER TEXT_SMALLER BPCHAR_LARGER BPCHAR_SMALLER DATE_LARGER DATE_SMALLER TIMESTAMP_LARGER TIMESTAMP_SMALLER TIMESTAMPTZ_LARGER TIMESTAMPTZ_SMALLER TIME_LARGER TIME_SMALLER ARRAY_LARGER ARRAY_SMALLER NETWORK_LARGER NETWORK_SMALLER INTERVAL_LARGER INTERVAL_SMALLER INT4RANGE_SUBDIFF INT8RANGE_SUBDIFF NUMRANGE_SUBDIFF DATERANGE_SUBDIFF TSRANGE_SUBDIFF TSTZRANGE_SUBDIFF NUMERIC_DIV_TRUNC NUMERIC_LOG", 2, 2, [ Postgres ]
                "XPATH XPATH_EXISTS", 2, 3, [ Postgres ]
                "QUERYTREE SHA224 SHA256 SHA384 SHA512", 1, 1, [ Postgres ]
                "CHARTOROWID ROWIDTOCHAR ROWIDTONCHAR NLS_COLLATION_ID", 1, 1, [ Oracle ]
                "NLS_COLLATION_NAME NLSSORT", 1, 2, [ Oracle ]
                "FROM_TZ", 2, 2, [ Oracle ]
                "INT4INC INT8INC INT8DEC NUMERIC_INC NUMERIC_EXP NUMERIC_LN NUMERIC_SQRT DEXP DLOG1 DLOG10 DROUND DTRUNC TEXTLEN INT4RANGE_CANONICAL INT8RANGE_CANONICAL DATERANGE_CANONICAL UUID_EXTRACT_VERSION UUID_EXTRACT_TIMESTAMP PCLOSE POPEN MULTIRANGE", 1, 1, [ Postgres ]
                "TSQUERY_PHRASE", 2, 3, [ Postgres ]
                "TS_RANK TS_RANK_CD TS_HEADLINE", 2, 4, [ Postgres ]
                "TO_ASCII", 1, 2, [ Postgres ]
                "TO_TIMESTAMP", 1, 3, [ Postgres; Oracle ]
                "TO_MULTI_BYTE TO_DSINTERVAL TO_YMINTERVAL TZ_OFFSET BITMAP_BIT_POSITION BITMAP_BUCKET_NUMBER JSON_SCALAR", 1, 1, [ Oracle ]
                "NEXT_DAY NUMTODSINTERVAL NUMTOYMINTERVAL NLS_CHARSET_DECL_LEN JSON_MERGEPATCH", 2, 2, [ Oracle ]
                "TO_NCHAR", 1, 3, [ Oracle ]
                "DUMP", 1, 4, [ Oracle ]
                "NEW_TIME", 3, 3, [ Oracle ]
                "JSON_SCHEMA_VALIDATION_REPORT EXTRACTVALUE", 2, 2, [ MySQL ]
                "UPDATEXML", 3, 3, [ MySQL ]
                "ST_ASGEOJSON", 1, 3, [ MySQL ]
                "UNIX_TIMESTAMP", 1, 1, [ MySQL ]
                "TOTALORDER", 2, 2, [ Firebird ]
                "SQLITE_COMPILEOPTION_USED", 1, 1, [ Sqlite ]
                "BOOL INT2 INT4 INT8 FLOAT4 FLOAT8 OID TEXT NAME MONEY CIDR MACADDR MACADDR8 XID PG_LSN PG_SNAPSHOT_XMIN PG_SNAPSHOT_XMAX TXID_SNAPSHOT_XMIN TXID_SNAPSHOT_XMAX XMLTEXT XML PG_TYPEOF PG_BASETYPE TO_REGTYPE PG_TYPE_IS_VISIBLE PG_TABLE_IS_VISIBLE PG_FUNCTION_IS_VISIBLE PG_OPERATOR_IS_VISIBLE PG_COLLATION_IS_VISIBLE PG_TS_CONFIG_IS_VISIBLE PG_TS_DICT_IS_VISIBLE TO_REGCLASS TO_REGNAMESPACE TO_REGPROCEDURE TO_REGOPERATOR TO_REGCOLLATION", 1, 1, [ Postgres ]
                "INTERVAL NUMERIC TIMESTAMP TIMESTAMPTZ IS_NORMALIZED NORMALIZE", 1, 2, [ Postgres ]
                "CASHLARGER CASHSMALLER XID8_LARGER XID8_SMALLER PG_LSN_LARGER PG_LSN_SMALLER PG_VISIBLE_IN_SNAPSHOT TXID_VISIBLE_IN_SNAPSHOT JSONB_PATH_EXISTS_OPR JSONB_PATH_MATCH_OPR FORMAT_TYPE TIMETZ_LARGER TIMETZ_SMALLER", 2, 2, [ Postgres ]
                "ARRAY_FILL SETWEIGHT BIT", 2, 3, [ Postgres ]
                "PG_COLLATION_FOR", 1, 1, [ Postgres ]
                "OVERLAPS", 4, 4, [ Postgres ]
                "TO_TIMESTAMP_TZ", 1, 3, [ Oracle ]
                "SYS_EXTRACT_UTC TO_UTC_TIMESTAMP_TZ TO_CLOB TO_NCLOB TO_BLOB TO_BOOLEAN JSON_SERIALIZE VECTOR_SERIALIZE", 1, 1, [ Oracle ]
                "JSON_EQUAL", 2, 2, [ Oracle ]
                "ST_GEOMCOLLFROMTXT", 1, 3, [ MySQL ]
                "ST_BUFFER_STRATEGY", 1, 2, [ MySQL ]
                "NAME_CONST", 2, 2, [ MySQL ]
                "RANDOMBLOB", 1, 1, [ Sqlite ]
                "LIKE", 2, 3, [ Sqlite ]
                "REGEXP_MATCH", 2, 3, [ Postgres ]
                "TRIM_ARRAY", 2, 2, [ Postgres ]
                "PARSE_IDENT", 1, 2, [ Postgres ]
                "JSONB_SET_LAX", 3, 5, [ Postgres ]
                "REVERSE", 1, 1, [ Postgres; Firebird; MySQL; MsSqlServer; Oracle ]
                "COT", 1, 1, [ Postgres; Firebird; MySQL; MsSqlServer ] ] do
              for name in names.Split(' ') -> name, (lo, hi, providers)
          for KeyValue(name, (count, providers)) in aggregates -> name, (count, count, providers) ]
        |> dict

    let arity name provider =
        let lo, hi, _ = contracts[name]
        match name, provider with
        | "LAST_DAY", SqlAgentToolType.Firebird -> 2, 2
        | "LAST_DAY", _ -> 1, 1
        | "SUBSTRING", SqlAgentToolType.MsSqlServer -> 3, 3
        | ("LPAD" | "RPAD"), SqlAgentToolType.MySQL -> 3, 3
        | "LOG", (SqlAgentToolType.Oracle | SqlAgentToolType.Firebird) -> 2, 2
        | "REGEXP_INSTR", SqlAgentToolType.MySQL -> 2, 6
        | "REGEXP_SUBSTR", SqlAgentToolType.MySQL -> 2, 5
        | ("TO_NUMBER" | "TO_CHAR"), SqlAgentToolType.Postgres -> 2, 2
        | "TO_TIMESTAMP", SqlAgentToolType.Postgres -> 1, 2
        | "CONVERT", SqlAgentToolType.Postgres -> 3, 3
        | "JSON_OBJECT", SqlAgentToolType.Postgres -> 1, 2
        | "JSON_ARRAY_LENGTH", SqlAgentToolType.Postgres -> 1, 1
        | ("JSON_TYPE" | "JSON_PRETTY"), SqlAgentToolType.MySQL -> 1, 1
        | ("JSON_ARRAY" | "JSON_OBJECT" | "JSON_INSERT" | "JSON_REPLACE" | "JSON_REMOVE"), SqlAgentToolType.MySQL -> lo, Int32.MaxValue
        | "DECODE", SqlAgentToolType.Oracle -> 3, 255
        | "DECODE", SqlAgentToolType.Postgres -> 2, 2
        | "CONCAT", SqlAgentToolType.Oracle -> 2, 2
        | "CONCAT", SqlAgentToolType.MsSqlServer -> 2, 254
        | "CONCAT_WS", SqlAgentToolType.MsSqlServer -> 3, 254
        | ("CONCAT" | "CONCAT_WS"), SqlAgentToolType.Sqlite -> lo, 127
        | ("CONCAT" | "CONCAT_WS" | "GREATEST" | "LEAST"), SqlAgentToolType.Postgres -> lo, 100
        | ("GREATEST" | "LEAST"), SqlAgentToolType.MySQL -> 2, hi
        | "UNHEX", SqlAgentToolType.MySQL -> 1, 1
        | ("JSONB_SET" | "JSONB_INSERT"), SqlAgentToolType.Postgres -> 3, 4
        | "JSONB_OBJECT", SqlAgentToolType.Postgres -> 1, 2
        | "SET_BIT", SqlAgentToolType.Postgres -> 3, 3
        | "CHAR", (SqlAgentToolType.MsSqlServer | SqlAgentToolType.Postgres) -> 1, 1
        | "TRUNC", SqlAgentToolType.Sqlite -> 1, 1
        | _ -> lo, hi

    let validPairs name provider count =
        match name with
        | "PG_GET_INDEXDEF" -> count = 1 || count = 3
        | "JSON_OBJECT" when provider = Postgres -> true
        | "JSONB_OBJECT" when provider = Sqlite -> count % 2 = 0
        | "JSONB_INSERT" | "JSONB_REPLACE" | "JSONB_SET" when provider = Sqlite -> count % 2 = 1
        | "JSON_OBJECT" | "JSON_BUILD_OBJECT" | "JSONB_BUILD_OBJECT" -> count % 2 = 0
        | "JSON_INSERT" | "JSON_REPLACE" | "JSON_ARRAY_APPEND" | "JSON_ARRAY_INSERT" -> count % 2 = 1
        | _ -> true

    let targetError (name: string) provider profile : string | null =
        let _, _, providers = contracts[name]
        let reason () = "SQL capability 'function." + name.ToLowerInvariant() + "' "
        if not (List.contains provider providers) then reason () + "is unavailable for " + string provider + "."
        elif provider = MsSqlServer && (match name with "BIT_COUNT" | "GET_BIT" | "SET_BIT" | "LEFT_SHIFT" | "RIGHT_SHIFT" -> true | _ -> false) then
            if CapabilityProfile.profileAtLeast provider profile (Version(16,0)) then null
            else reason () + "requires SQL Server 2022+."
        elif provider = MySQL then
            let since major minor patch : string | null =
                let minimum = Version(major,minor,patch)
                if CapabilityProfile.profileAtLeast provider profile minimum then null
                else reason () + "requires MySQL " + string minimum + "+."
            match name with
            | "PS_CURRENT_THREAD_ID" | "PS_THREAD_ID" -> since 8 0 16
            | "JSON_UNQUOTE" -> since 5 7 13
            | "STATEMENT_DIGEST" | "STATEMENT_DIGEST_TEXT" -> since 8 0 4
            | "ICU_VERSION" -> since 8 0 4
            | "CURRENT_ROLE" | "ROLES_GRAPHML" -> since 8 0 0
            | _ -> null
        elif provider = Oracle then
            match name with
            | "NLS_COLLATION_ID" | "NLS_COLLATION_NAME" ->
                if CapabilityProfile.profileAtLeast provider profile (Version(12,2)) then null
                else reason () + "requires Oracle 12.2+."
            | "JSON" | "TO_BOOLEAN" | "VECTOR_SERIALIZE"
            | "UUID" | "IS_UUID" | "JSON_SCALAR"
            | "UUID_TO_RAW" | "RAW_TO_UUID" | "VECTOR" | "VECTOR_DIMENSION_COUNT" | "VECTOR_DIMENSION_FORMAT"
            | "VECTOR_NORM" | "VECTOR_DISTANCE" | "L1_DISTANCE" | "L2_DISTANCE" | "INNER_PRODUCT" | "COSINE_DISTANCE" ->
                if CapabilityProfile.profileAtLeast provider profile (Version(23,26)) then null
                else reason () + "requires the tested Oracle 23.26+ profile."
            | _ -> null
        elif provider = Postgres then
            let since major : string | null =
                let minimum = Version(major, 0)
                if CapabilityProfile.profileAtLeast provider profile minimum then null
                else reason () + "requires PostgreSQL " + string minimum + "+."
            match name with
            | n when n.StartsWith("PG_STAT_GET_", StringComparison.Ordinal) -> since 17
            | "PG_GET_REPLICA_IDENTITY_INDEX" | "PG_COLUMN_TOAST_CHUNK_ID" | "UNICODE_VERSION" -> since 17
            | "SYSTEM_USER" | "PG_INPUT_IS_VALID" | "PG_INPUT_ERROR_INFO" | "TO_REGTYPEMOD" -> since 16
            | "HAS_PARAMETER_PRIVILEGE" | "PG_DATABASE_COLLATION_ACTUAL_VERSION" -> since 15
            | "PG_COLUMN_COMPRESSION" | "PG_GET_FUNCTION_SQLBODY" | "PG_GET_STATISTICSOBJDEF_COLUMNS"
            | "PG_GET_STATISTICSOBJDEF_EXPRESSIONS" -> since 14
            | "PG_CURRENT_XACT_ID_IF_ASSIGNED" | "GEN_RANDOM_UUID" | "PG_CURRENT_SNAPSHOT" -> since 13
            | "SHA224" | "SHA256" | "SHA384" | "SHA512" -> since 11
            | "PG_BASETYPE" | "UUID_EXTRACT_TIMESTAMP" | "UUID_EXTRACT_VERSION"
            | "ERF" | "ERFC" | "TO_BIN" | "TO_OCT" | "UNICODE_ASSIGNED" -> since 17
            | "ANY_VALUE" | "DATE_ADD" | "DATE_SUBTRACT" | "ARRAY_SAMPLE" | "ARRAY_SHUFFLE"
            | "JSON_AGG_STRICT" | "JSONB_AGG_STRICT" | "JSON_OBJECT_AGG_STRICT" | "JSON_OBJECT_AGG_UNIQUE" | "JSON_OBJECT_AGG_UNIQUE_STRICT" | "JSONB_OBJECT_AGG_STRICT" | "JSONB_OBJECT_AGG_UNIQUE" | "JSONB_OBJECT_AGG_UNIQUE_STRICT" -> since 16
            | "BIT_COUNT" | "UNISTR" | "MULTIRANGE" | "RANGE_AGG" | "RANGE_INTERSECT_AGG"
            | "INT4MULTIRANGE" | "INT8MULTIRANGE" | "NUMMULTIRANGE" | "DATEMULTIRANGE"
            | "TSMULTIRANGE" | "TSTZMULTIRANGE" | "DATE_BIN" | "BIT_XOR" -> since 14
            | "NORMALIZE" | "IS_NORMALIZED" | "PG_SNAPSHOT_XMIN" | "PG_SNAPSHOT_XMAX" | "PG_VISIBLE_IN_SNAPSHOT"
            | "JSONB_PATH_EXISTS_TZ" | "JSONB_PATH_MATCH_TZ" | "JSONB_PATH_QUERY_ARRAY_TZ" | "JSONB_PATH_QUERY_FIRST_TZ" -> since 13
            | "JSONB_PATH_EXISTS_OPR" | "JSONB_PATH_MATCH_OPR"
            | "JSONB_PATH_EXISTS" | "JSONB_PATH_MATCH" | "JSONB_PATH_QUERY_ARRAY" | "JSONB_PATH_QUERY_FIRST" -> since 12
            | _ -> null
        elif provider <> Sqlite then null
        else
            let since minor : string | null =
                let minimum = Version(3, minor)
                if CapabilityProfile.profileAtLeast provider profile minimum then null
                else reason () + "requires SQLite " + string minimum + "+."
            match name with
            | "LIKELIHOOD" -> since 8
            | "FTS5_SOURCE_ID" ->
                if CapabilityProfile.profileAtLeast provider profile (Version(3, 9))
                   && (nonNull profile).GetSessionSetting("SQLITE_ENABLE_FTS5") = "1" then null
                else reason () + "requires SQLite 3.9+ with SQLITE_ENABLE_FTS5=1."
            | "CHANGES" | "LAST_INSERT_ROWID" | "TOTAL_CHANGES" | "SQLITE_COMPILEOPTION_GET" | "SQLITE_VERSION" | "SQLITE_SOURCE_ID" -> null
            | "SUBSTR" | "SUBSTRING" | "TOTAL" | "ZEROBLOB" -> null
            | "UNHEX" -> since 42
            | "CONCAT" | "CONCAT_WS" -> since 44
            | "JSONB" | "JSONB_ARRAY" | "JSONB_OBJECT" | "JSONB_EXTRACT" | "JSONB_INSERT"
            | "JSONB_GROUP_ARRAY" | "JSONB_GROUP_OBJECT"
            | "JSONB_PATCH" | "JSONB_REMOVE" | "JSONB_REPLACE" | "JSONB_SET" -> since 45
            | "UNISTR" | "UNISTR_QUOTE" -> since 50
            | "IF" -> since 48
            | "IIF" -> since 32
            | "JSON_ERROR_POSITION" -> since 42
            | "JSON_PRETTY" -> since 46
            | "JSON" | "JSON_ARRAY" | "JSON_OBJECT" | "JSON_ARRAY_LENGTH" | "JSON_INSERT" | "JSON_PATCH"
            | "JSON_QUOTE" | "JSON_REMOVE" | "JSON_REPLACE" | "JSON_TYPE" | "JSON_VALID" -> since 38
            | "JSON_GROUP_ARRAY" | "JSON_GROUP_OBJECT" -> since 38
            | "SUBTYPE" -> since 9
            | "SIGN" -> since 35
            | "UNIXEPOCH" -> since 38
            | "OCTET_LENGTH" | "TIMEDIFF" -> since 43
            | "HEX" | "UNICODE" | "CHAR" | "TYPEOF" | "QUOTE" | "GLOB"
            | "LIKE" | "RANDOMBLOB" | "SQLITE_COMPILEOPTION_USED" | "LIKELY" | "UNLIKELY" | "PRINTF" | "JULIANDAY" | "TIME" | "DATETIME" | "STRFTIME" -> null
            | _ -> SqlMathCapabilityRules.targetError name provider profile

module internal SqlWindowNullTreatmentCapabilityRules =
    let ValidationError(provider: SqlAgentToolType, profile: SqlProviderCapabilityProfile | null, side: string) : string | null =
        let minimum =
            match provider with
            | SqlAgentToolType.MsSqlServer -> Some(Version(16, 0))
            | SqlAgentToolType.Oracle -> Some(Version(12, 1))
            | _ -> None
        match minimum, profile with
        | None, _ ->
            "SQL capability 'window.null_treatment' is not proven for " + side
            + " provider " + string provider + "."
        | Some min, null ->
            "SQL capability 'window.null_treatment' requires an explicit " + side
            + " profile for " + string provider + " ServerVersion " + string min + "+."
        | Some min, value when (nonNull value).Provider <> provider ->
            "SQL capability 'window.null_treatment' requires a matching " + side
            + " profile for " + string provider + "."
        | Some min, value ->
            match (nonNull value).ServerVersion with
            | null ->
                "SQL capability 'window.null_treatment' requires an explicit " + side
                + " ServerVersion " + string min + "+."
            | declared when declared.CompareTo(min) < 0 ->
                "SQL capability 'window.null_treatment' requires " + side
                + " ServerVersion " + string min + "+; declared " + string declared + "."
            | _ -> null

    // SQL Server 2022 LAG/LEAD IGNORE NULLS was corrected in CU4.
    // Explicit RESPECT NULLS still needs only the original 16.0 syntax gate.
    let IgnoreNullsValidationError(provider: SqlAgentToolType, profile: SqlProviderCapabilityProfile | null, side: string) : string | null =
        let error = ValidationError(provider, profile, side)
        if not (isNull error) || provider <> SqlAgentToolType.MsSqlServer then error
        else
            let fixedBuild = Version(16, 0, 4035, 4)
            let declared = nonNull (nonNull profile).ServerVersion
            if declared.Major = 16 && declared.CompareTo(fixedBuild) < 0 then
                "SQL capability 'window.null_treatment' IGNORE NULLS requires " + side
                + " SQL Server 2022 CU4 (16.0.4035.4)+; declared " + string declared + "."
            else null

module internal SqlAggregateFilterCapabilityRules =
    let private pg = Version(9,4)
    let private sqlite = Version(3,30)
    let private firebird = Version(4,0)
    let private oracle = Version(26,0)

    let private minimum provider =
        match provider with
        | SqlAgentToolType.Postgres -> Some pg
        | SqlAgentToolType.Sqlite -> Some sqlite
        | SqlAgentToolType.Firebird -> Some firebird
        | SqlAgentToolType.Oracle -> Some oracle
        | _ -> None

    let RawSourceSyntaxError(sourceDialect: SqlAgentToolType) : string | null =
        match minimum sourceDialect with
        | Some _ -> null
        | None -> "Aggregate FILTER (WHERE ...) is not valid for declared source dialect " + string sourceDialect + " in the Core source capability profile."

    let ValidationError(provider: SqlAgentToolType, profile: SqlProviderCapabilityProfile | null, side: string) : string | null =
        match minimum provider with
        | None -> "SQL capability 'expression.filter' is not supported by provider " + string provider + " for " + side + " SQL."
        | Some min when provider = SqlAgentToolType.Postgres ->
            match profile with
            | null -> null
            | value ->
                match value.ServerVersion with
                | null -> null
                | version when version.CompareTo(min) < 0 ->
                    "SQL capability 'expression.filter' requires Postgres " + side + " ServerVersion 9.4+; declared version is " + version.ToString() + "."
                | _ -> null
        | Some min ->
            match profile with
            | null ->
                "SQL capability 'expression.filter' requires a declared " + string provider + " " + side + " capability profile with ServerVersion " + min.ToString() + "+."
            | value ->
                match value.ServerVersion with
                | null ->
                    "SQL capability 'expression.filter' requires a declared " + string provider + " " + side + " capability profile with ServerVersion " + min.ToString() + "+."
                | version when version.CompareTo(min) < 0 ->
                    "SQL capability 'expression.filter' requires " + string provider + " " + side + " ServerVersion " + min.ToString() + "+; declared version is " + version.ToString() + "."
                | _ -> null

    let PredicateValidationError(provider: SqlAgentToolType, side: string, feature: SqlAggregateFilterPredicateFeature) : string | null =
        if provider <> SqlAgentToolType.Oracle then null
        else
            let restriction =
                match feature with
                | SqlAggregateFilterPredicateFeature.OuterReference -> "outer references"
                | SqlAggregateFilterPredicateFeature.Subquery -> "subqueries"
                | SqlAggregateFilterPredicateFeature.WindowFunction -> "window functions"
                | _ -> "unsupported predicate features"
            "SQL capability 'expression.filter' requires an Oracle 26ai " + side + " FILTER condition without " + restriction + "."

module internal SqlFirebirdTimeZoneTypeCapabilityRules =
    let MinimumVersion = Version(4,0)
    let SupportsTargetProfile(targetProfile: SqlProviderCapabilityProfile | null) =
        CapabilityProfile.profileAtLeast SqlAgentToolType.Firebird targetProfile MinimumVersion

    let CastSourceValidationError(provider: SqlAgentToolType, sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        if provider <> SqlAgentToolType.Firebird || SupportsTargetProfile(sourceProfile) then null
        else
            "SQL capability 'temporal.firebird_time_zone_type' requires an explicit Firebird source capability profile with ServerVersion 4.0 or newer for TIME/TIMESTAMP WITH TIME ZONE CAST source syntax."

    let CastTargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        if provider <> SqlAgentToolType.Firebird || SupportsTargetProfile(targetProfile) then null
        else
            "SQL capability 'temporal.firebird_time_zone_type' requires an explicit Firebird target capability profile with ServerVersion 4.0 or newer because TIME WITH TIME ZONE and TIMESTAMP WITH TIME ZONE were introduced in Firebird 4.0."

module internal SqlOffsetTimestampCapabilityRules =
    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        let supported =
            match provider with
            | SqlAgentToolType.MySQL -> false
            | SqlAgentToolType.Firebird -> SqlFirebirdTimeZoneTypeCapabilityRules.SupportsTargetProfile(targetProfile)
            | _ -> true
        if supported then null
        elif provider = SqlAgentToolType.MySQL then
            "SQL capability 'temporal.offset_timestamp' is not supported by MySQL because it has no native timestamp type that preserves an input UTC offset."
        elif provider = SqlAgentToolType.Firebird then
            "SQL capability 'temporal.offset_timestamp' requires an explicit Firebird target capability profile with ServerVersion 4.0 or newer because TIMESTAMP WITH TIME ZONE was introduced in Firebird 4.0."
        else "SQL capability 'temporal.offset_timestamp' is not supported by the declared target profile."

module internal SqlRegexCapabilityRules =
    let private minVersion = Version(17,0)
    let SupportsTarget(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) =
        match provider with
        | SqlAgentToolType.Postgres | SqlAgentToolType.MySQL | SqlAgentToolType.Oracle -> true
        | SqlAgentToolType.MsSqlServer ->
            match targetProfile with
            | null -> false
            | profile when profile.Provider <> SqlAgentToolType.MsSqlServer -> false
            | profile ->
                CapabilityProfile.versionAtLeast profile.ServerVersion minVersion
                && profile.CompatibilityLevel.HasValue
                && profile.CompatibilityLevel.Value >= 170
        | _ -> false

    let ProviderValidationError(provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.Sqlite || provider = SqlAgentToolType.Firebird then
            "SQL capability 'function.regex_match' is not supported by provider " + string provider + " for this Core plan."
        else null

    let TargetValidationError(provider: SqlAgentToolType, targetProfile: SqlProviderCapabilityProfile | null) : string | null =
        if SupportsTarget(provider, targetProfile) then null
        elif provider = SqlAgentToolType.MsSqlServer then
            "SQL capability 'function.regex_match' requires a declared SQL Server target capability profile with ServerVersion 17.0 or newer and compatibility level 170 or above."
        else "SQL capability 'function.regex_match' is not supported by provider " + string provider + " for this Core plan."

module internal SqlScalarBooleanCapabilityRules =
    let TargetValidationError(provider: SqlAgentToolType, capability: string) : string | null =
        if provider <> SqlAgentToolType.Oracle && provider <> SqlAgentToolType.MsSqlServer then null
        else "SQL capability '" + capability + "' is not supported by provider " + string provider + " for this Core plan."

module internal SqlNestedCteCapabilityRules =
    let SupportsTarget(provider: SqlAgentToolType) =
        provider = SqlAgentToolType.Postgres || provider = SqlAgentToolType.MySQL || provider = SqlAgentToolType.Sqlite

module internal SqlTemporalFormatCapabilityRules =
    let TargetValidationError(canonicalFunctionName: string, provider: SqlAgentToolType) : string | null =
        match canonicalFunctionName with
        | "CORE_DATE_FORMAT" when provider <> SqlAgentToolType.Firebird -> null
        | "CORE_DATE_FORMAT" ->
            "portable date formatting is not supported by Firebird. SQL capability 'function.date_format' is not supported by provider "
            + string provider + " for this Core plan."
        | "CORE_DATE_PARSE" when provider = SqlAgentToolType.Postgres || provider = SqlAgentToolType.MySQL || provider = SqlAgentToolType.Oracle -> null
        | "CORE_DATE_PARSE" ->
            "formatted date parsing is not supported by this provider. SQL capability 'function.date_parse' is not supported by provider "
            + string provider + " for this Core plan."
        | value -> raise (ArgumentOutOfRangeException("canonicalFunctionName", value, "Unsupported canonical temporal format function."))

module internal SqlDateOnlyCapabilityRules =
    let IsMySqlSourceFunction(sourceDialect: SqlAgentToolType, functionName: string) =
        sourceDialect = SqlAgentToolType.MySQL
        && String.Equals(functionName.Trim(), "DATE", StringComparison.OrdinalIgnoreCase)

    let SourceValidationError(sourceDialect: SqlAgentToolType, functionName: string, argumentCount: int) : string | null =
        if not (IsMySqlSourceFunction(sourceDialect, functionName)) then null
        elif argumentCount = 1 then null
        else "MySQL DATE(expr) requires exactly 1 argument in the Core source capability profile."

    let TargetValidationError(provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.MySQL then null
        else
            "SQL capability 'temporal.date_only' currently preserves MySQL DATE(expr) semantics only for MySQL targets. Cross-dialect lowering remains fail-closed until Core can prove the operand is a temporal value rather than a provider-specific string coercion."

module internal SqlJsonCapabilityRules =
    let MySqlArrowMinimumVersion = Version(5,7,9)
    let MySqlTextArrowMinimumVersion = Version(5,7,13)
    let PostgresArrowMinimumVersion = Version(9,3)

    let private postgresArrowValidationError(
        provider: SqlAgentToolType,
        profile: SqlProviderCapabilityProfile | null,
        side: string) : string | null =
        if provider <> SqlAgentToolType.Postgres then
            "SQL capability 'json.operator.postgres_arrow' is PostgreSQL-native and is not supported by "
            + side + " provider " + string provider + "."
        else
            match profile with
            | null -> null
            | value ->
                match value.ServerVersion with
                | null -> null
                | version when version.CompareTo(PostgresArrowMinimumVersion) < 0 ->
                    "SQL capability 'json.operator.postgres_arrow' requires PostgreSQL "
                    + side + " ServerVersion 9.3+; declared version is "
                    + version.ToString() + "."
                | _ -> null

    let PostgresArrowSourceValidationError(
        provider: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) =
        postgresArrowValidationError(provider, sourceProfile, "source")

    let PostgresArrowTargetValidationError(
        provider: SqlAgentToolType,
        targetProfile: SqlProviderCapabilityProfile | null) =
        postgresArrowValidationError(provider, targetProfile, "target")

    let MySqlArrowSourceValidationError(
        sourceDialect: SqlAgentToolType,
        sourceProfile: SqlProviderCapabilityProfile | null) : string | null =
        let proven =
            sourceDialect = SqlAgentToolType.MySQL
            && CapabilityProfile.profileAtLeast SqlAgentToolType.MySQL sourceProfile MySqlArrowMinimumVersion
        if proven then null
        elif sourceDialect = SqlAgentToolType.MySQL then
            "SQL capability 'json.operator.mysql_arrow' requires an explicit MySQL source capability profile with ServerVersion 5.7.9 or newer."
        else
            "MySQL JSON -> source syntax is not valid for declared source dialect " + string sourceDialect + "."

    let MySqlTextArrowValidationError(provider, profile, side: string) : string | null =
        if provider = SqlAgentToolType.MySQL
           && CapabilityProfile.profileAtLeast SqlAgentToolType.MySQL profile MySqlTextArrowMinimumVersion then null
        else
            "SQL capability 'json.operator.mysql_unquoted_arrow' requires an explicit MySQL "
            + side + " ServerVersion 5.7.13+; other providers remain fail-closed."

    let TargetValidationError(canonicalFunctionName: string, provider: SqlAgentToolType) : string | null =
        match canonicalFunctionName with
        | "CORE_MYSQL_JSON_TEXT" when provider = SqlAgentToolType.MySQL -> null
        | "CORE_MYSQL_JSON_TEXT" -> "SQL capability 'json.operator.mysql_unquoted_arrow' is MySQL-native."
        | "CORE_JSON_EXTRACT" when provider = SqlAgentToolType.Postgres || provider = SqlAgentToolType.MySQL || provider = SqlAgentToolType.Sqlite -> null
        | "CORE_JSON_EXTRACT" -> "SQL capability 'function.json_extract' is not supported by provider " + string provider + " for this Core plan."
        | "CORE_JSON_SET" when provider <> SqlAgentToolType.Oracle && provider <> SqlAgentToolType.Firebird -> null
        | "CORE_JSON_SET" -> "SQL capability 'function.json_set' is not supported by provider " + string provider + " for this Core plan."
        | value -> raise (ArgumentOutOfRangeException("canonicalFunctionName", value, "Unsupported canonical JSON function."))

module internal SqlWindowCapabilityRules =
    let SupportsRangeOffset provider = provider <> SqlAgentToolType.MsSqlServer

    let OraclePeerFrameValidationError(provider, profile, side: string) : string | null =
        if provider = SqlAgentToolType.Oracle
           && CapabilityProfile.profileAtLeast SqlAgentToolType.Oracle profile (Version(21,0)) then null
        else
            "SQL capabilities 'window.groups' and 'window.exclude' require explicit Oracle "
            + side + " ServerVersion 21.0+ for native peer frames."
    let SupportsAggregateInWindowSpecification(provider: SqlAgentToolType) = provider = SqlAgentToolType.Postgres
    let FunctionValidationError(functionName: string, provider: SqlAgentToolType) : string | null =
        if provider = SqlAgentToolType.MsSqlServer then
            "SQL capability 'function." + functionName.Trim().ToLowerInvariant() + "' is not supported by provider MsSqlServer for this Core plan."
        else null
    let LiteralOffsetValidationError(functionName: string, offset: int64, provider: SqlAgentToolType) : string | null =
        if offset < 0L && (provider = SqlAgentToolType.MsSqlServer || provider = SqlAgentToolType.MySQL) then
            "SQL capability 'function." + functionName.Trim().ToLowerInvariant() + ".negative_offset' is not supported by provider "
            + string provider + " for this Core plan."
        else null

module internal SqlCurrentTemporalCapabilityRules =
    let SourceValidationError(kind: SqlCurrentTemporalKind, sourceDialect: SqlAgentToolType) : string | null =
        let supported =
            match kind with
            | SqlCurrentTemporalKind.Date -> sourceDialect <> SqlAgentToolType.MsSqlServer
            | SqlCurrentTemporalKind.Time -> sourceDialect <> SqlAgentToolType.MsSqlServer && sourceDialect <> SqlAgentToolType.Oracle
            | SqlCurrentTemporalKind.Timestamp -> true
            | _ -> false
        if supported then null
        else
            let fn = match kind with SqlCurrentTemporalKind.Date -> "CURRENT_DATE" | SqlCurrentTemporalKind.Time -> "CURRENT_TIME" | _ -> "CURRENT_TIMESTAMP"
            let dialect =
                if sourceDialect = SqlAgentToolType.MsSqlServer then "MsSqlServer (Transact-SQL / T-SQL)"
                else string sourceDialect
            "Function '" + fn + "' is not valid for declared source dialect " + dialect + " in the Core source capability profile."

    let TargetValidationError(kind: SqlCurrentTemporalKind, provider: SqlAgentToolType) : string | null =
        if kind <> SqlCurrentTemporalKind.Time || provider <> SqlAgentToolType.Oracle then null
        else "SQL capability 'function.current_time' is not supported by provider Oracle for this Core plan."

module internal SqlDatePartCapabilityRules =
    let private normalize (rawPart: string) = rawPart.Trim().ToUpperInvariant()

    let private portableParts =
        set [ "YEAR"; "MONTH"; "DAY" ]

    let private quarterTargets =
        set [
            SqlAgentToolType.Oracle
            SqlAgentToolType.Postgres
            SqlAgentToolType.MySQL
            SqlAgentToolType.MsSqlServer
            SqlAgentToolType.Sqlite
            // Lower via EXTRACT(MONTH) and integer arithmetic, not FB5-only QUARTER.
            SqlAgentToolType.Firebird
        ]

    let private clockPartTargets =
        set [
            SqlAgentToolType.Postgres
            SqlAgentToolType.MySQL
            SqlAgentToolType.MsSqlServer
            SqlAgentToolType.Sqlite
            SqlAgentToolType.Firebird
        ]

    let private postgresNativeParts =
        set [
            "QUARTER"
            "HOUR"; "MINUTE"; "SECOND"
            "DOW"; "DOY"; "ISODOW"; "ISOYEAR"; "WEEK"
            "EPOCH"; "CENTURY"; "DECADE"; "MILLENNIUM"; "JULIAN"
            "MILLISECONDS"; "MICROSECONDS"
            "TIMEZONE"; "TIMEZONE_HOUR"; "TIMEZONE_MINUTE"
        ]

    let IsRepresentedPart(rawPart: string) =
        let part = normalize rawPart
        Set.contains part portableParts || Set.contains part postgresNativeParts || part = "YEARDAY"

    let TargetValidationError(rawPart: string, provider: SqlAgentToolType) : string | null =
        let part = normalize rawPart
        let supported =
            Set.contains part portableParts
            || (part = "QUARTER" && Set.contains provider quarterTargets)
            || (Set.contains part (set [ "HOUR"; "MINUTE"; "SECOND" ])
                && Set.contains provider clockPartTargets)
            // Both source date-part meanings can be expressed through native
            // one-based day-of-year functions. YEARDAY subtracts exactly one.
            || (Set.contains part (set [ "DOY"; "YEARDAY" ])
                && (provider = SqlAgentToolType.MySQL || provider = SqlAgentToolType.Sqlite
                    || provider = SqlAgentToolType.MsSqlServer
                    || provider = SqlAgentToolType.Oracle))
            || (provider = SqlAgentToolType.Postgres
                && (Set.contains part postgresNativeParts || part = "YEARDAY"))
            // Canonical WEEK is ISO Monday-first week 1..53; SQL Server
            // must use ISO_WEEK, not the session-dependent WEEK datepart.
            || (part = "WEEK"
                && (provider = SqlAgentToolType.MySQL
                    || provider = SqlAgentToolType.Sqlite
                    || provider = SqlAgentToolType.MsSqlServer
                    || provider = SqlAgentToolType.Oracle))
            // WEEK/DOW share Sunday-zero numbering; ISODOW is Monday-one,
            // so Firebird needs a bounded modular conversion. DOY is
            // one-based in PostgreSQL, unlike native Firebird YEARDAY.
            || (provider = SqlAgentToolType.Firebird
                && Set.contains part (set [ "WEEK"; "DOW"; "ISODOW"; "DOY"; "YEARDAY" ]))
            // The ISO week-year belongs to the week's Thursday, not
            // necessarily the Gregorian year of the supplied date.
            || (part = "ISOYEAR"
                && (provider = SqlAgentToolType.MySQL
                    || provider = SqlAgentToolType.Sqlite
                    || provider = SqlAgentToolType.MsSqlServer
                    || provider = SqlAgentToolType.Firebird
                    || provider = SqlAgentToolType.Oracle))
            // PostgreSQL DOW and Firebird WEEKDAY share Sunday-zero.
            // MySQL DAYOFWEEK is Sunday-one; SQLite '%w' yields text.
            || (part = "DOW"
                && (provider = SqlAgentToolType.MySQL
                    || provider = SqlAgentToolType.Sqlite
                    || provider = SqlAgentToolType.MsSqlServer
                    || provider = SqlAgentToolType.Oracle))
            // MySQL WEEKDAY is Monday=0; SQLite STRFTIME('%w') is Sunday=0.
            // Both need a defined integer conversion to ISO Monday=1..Sunday=7.
            || (part = "ISODOW"
                && (provider = SqlAgentToolType.MySQL
                    || provider = SqlAgentToolType.Sqlite
                    || provider = SqlAgentToolType.MsSqlServer
                    || provider = SqlAgentToolType.Oracle))
        if supported then null
        elif not (IsRepresentedPart part) then
            "Date part " + part + " is outside the declared Core date-part family. SQL capability 'temporal.date_part."
            + part.ToLowerInvariant() + "' is not supported by provider " + string provider + " for this Core plan."
        else
            "SQL capability 'temporal.date_part." + part.ToLowerInvariant()
            + "' is represented by Core but does not yet have a declared lossless lowering for provider "
            + string provider + "."

    // The renderer is reached only after target capability validation.
    // DATETRUNC is a SQL Server 2022+ feature, not a baseline datepart.
    let IsoYearTargetValidationError(provider: SqlAgentToolType, profile: SqlProviderCapabilityProfile | null) : string | null =
        if provider = SqlAgentToolType.MsSqlServer
           && not (CapabilityProfile.profileAtLeast provider profile (Version(16,0))) then
            "SQL capability 'temporal.date_part.isoyear' requires an explicit SQL Server target capability profile with ServerVersion 16.0 or newer."
        elif provider = SqlAgentToolType.Firebird
             && not (CapabilityProfile.profileAtLeast provider profile (Version(5,0))) then
            "SQL capability 'temporal.date_part.isoyear' requires an explicit Firebird target capability profile with ServerVersion 5.0 or newer."
        else
            TargetValidationError("ISOYEAR", provider)

module internal SqlDateMathCapabilityRules =
    let TargetValidationError(unit: SqlDateMathUnit, provider: SqlAgentToolType, functionName: string) : string | null =
        let surface =
            if functionName = "CORE_DATE_ADD" then "DATEADD"
            elif functionName = "CORE_DATE_DIFF" then "DATEDIFF"
            else functionName
        let supported =
            match functionName, provider, unit with
            | "CORE_DATE_ADD", (SqlAgentToolType.Postgres
                              | SqlAgentToolType.MySQL
                              | SqlAgentToolType.MsSqlServer
                              | SqlAgentToolType.Firebird), _ -> true
            | "CORE_DATE_ADD", (SqlAgentToolType.Oracle | SqlAgentToolType.Sqlite),
                (SqlDateMathUnit.Day
                | SqlDateMathUnit.Week
                | SqlDateMathUnit.Hour
                | SqlDateMathUnit.Minute
                | SqlDateMathUnit.Second) -> true
            | "CORE_DATE_DIFF", (SqlAgentToolType.MySQL | SqlAgentToolType.MsSqlServer), _ -> true
            | "CORE_DATE_DIFF", SqlAgentToolType.Firebird, SqlDateMathUnit.Quarter -> false
            | "CORE_DATE_DIFF", SqlAgentToolType.Firebird, _ -> true
            | "CORE_DATE_DIFF", (SqlAgentToolType.Postgres | SqlAgentToolType.Oracle | SqlAgentToolType.Sqlite), SqlDateMathUnit.Day -> true
            | _ -> false
        if supported then null
        else
            let keyword = SqlDateMathUnit.Keyword unit
            surface + " unit " + keyword + " is not supported by " + string provider + ". SQL capability '"
            + functionName.ToLowerInvariant() + ".unit." + keyword.ToLowerInvariant() + "' is not supported by provider "
            + string provider + " for this Core plan."

module internal SqlExtractSourceCapabilityRules =
    let SourceValidationError(sourceDialect: SqlAgentToolType) : string | null =
        match sourceDialect with
        | SqlAgentToolType.Postgres
        | SqlAgentToolType.MySQL
        | SqlAgentToolType.Oracle
        | SqlAgentToolType.Firebird -> null
        | SqlAgentToolType.MsSqlServer
        | SqlAgentToolType.Sqlite ->
            "EXTRACT(... FROM ...) is not valid for declared source dialect "
            + string sourceDialect
            + " in the Core source capability profile; use the provider-native date-part surface."
        | value ->
            "EXTRACT source grammar is not modeled for " + string value + "."

[<Struct>]
type internal SqlDecimalShape =
    { Precision: int
      Scale: int }

module internal SqlFirebirdDecimalCapabilityRules =
    let LegacyMaximumPrecision = 18
    let Shape(value: decimal) =
        let text = Math.Abs(value).ToString("0.############################", CultureInfo.InvariantCulture)
        let separator = text.IndexOf('.')
        let integerPart = if separator < 0 then text else text.Substring(0, separator)
        let fractionalPart = if separator < 0 then String.Empty else text.Substring(separator + 1)
        let integerDigits = integerPart.TrimStart('0').Length
        let scale = fractionalPart.Length
        { Precision = max 1 (integerDigits + scale); Scale = scale }
    let FirebirdCastType(value: decimal) =
        let shape = Shape(value)
        "DECIMAL(" + string shape.Precision + "," + string shape.Scale + ")"
