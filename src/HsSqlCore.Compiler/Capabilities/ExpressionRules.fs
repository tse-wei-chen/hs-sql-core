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

/// Offline probes establish call shapes only. A target must attest each name
/// explicitly, including extension availability and suitability for its workload.
module internal InventoryCalls =
    open type SqlAgentToolType

    // Scope is keyed by provider and exact name. SYS_OP_ZONE_ID, for example,
    // has a documented contract despite its prefix. No host flag grants
    // access to implementation callbacks.
    type Scope = Public | Conditional | Internal | Unimplemented
    let label = function
        | Public -> "Public"
        | Conditional -> "Conditional"
        | Internal -> "Internal"
        | Unimplemented -> "Unimplemented"

    let private policy =
        let entries = Dictionary<SqlAgentToolType * string, Scope * string>()
        use stream = typeof<Scope>.Assembly.GetManifestResourceStream("HsSqlCore.Compiler.NativeScope.tsv") |> nonNull
        use reader = new IO.StreamReader(stream)
        reader.ReadLine() |> ignore
        while not reader.EndOfStream do
            match (nonNull (reader.ReadLine())).Split('\t') with
            | [| owner; kind; requirement; names |] ->
                let provider = Enum.Parse<SqlAgentToolType>(owner)
                let scope =
                    match kind with
                    | "Public" -> Public
                    | "Conditional" -> Conditional
                    | "Internal" -> Internal
                    | "Unimplemented" -> Unimplemented
                    | _ -> invalidOp ("Unknown native SQL scope " + kind)
                for name in names.Split(' ') do
                    entries.Add((provider, name.ToUpperInvariant()), (scope, requirement))
            | _ -> invalidOp "Invalid native inventory entry."
        entries

    let classification provider name = policy[(provider, name)]

    let blocked provider (name:string) =
        match policy.TryGetValue((provider, name.ToUpperInvariant())) with
        | true, (Internal, _) | true, (Unimplemented, _) -> true
        | _ -> false

    let private groups =
        [
            Postgres, [2], "ACLCONTAINS ACLDEFAULT ACLINSERT ACLREMOVE BTRECORDIMAGECMP CURRTID2 ENUM_IN ENUM_LARGER"
            Postgres, [2], "ENUM_SMALLER HASH_MULTIRANGE_EXTENDED HASH_RANGE_EXTENDED INT8_SUM INT8DEC_ANY INT8INC_ANY JSONB_POPULATE_RECORD JSONB_POPULATE_RECORD_VALID"
            Postgres, [2], "JSONB_POPULATE_RECORDSET LIKE LO_OPEN LOREAD MULTIRANGE_INTERSECT_AGG_TRANSFN NAMECONCATOID PG_ISOLATION_TEST_SESSION_IS_BLOCKED PG_REPLICATION_ORIGIN_PROGRESS"
            Postgres, [2], "POSTGRESQL_FDW_VALIDATOR RANGE_INTERSECT_AGG_TRANSFN SIMILAR_ESCAPE TIDLARGER TIDSMALLER TS_FILTER TS_LEXIZE"
            Postgres, [0; 1; 2], "RANDOM_NORMAL"
            Postgres, [2], "TS_PARSE XMLEXISTS XMLVALIDATE"
            Postgres, [1], "ACLEXPLODE AMVALIDATE BTEQUALIMAGE BTVARSTREQUALIMAGE CASH_WORDS CURRVAL DATE DSNOWBALL_INIT"
            Postgres, [1], "ENUM_FIRST ENUM_LAST ENUM_OUT ENUM_SEND FMGR_C_VALIDATOR FMGR_INTERNAL_VALIDATOR FMGR_SQL_VALIDATOR HASH_MULTIRANGE"
            Postgres, [1], "HASH_RANGE JSON_ARRAY_ELEMENTS JSON_ARRAY_ELEMENTS_TEXT JSON_EACH JSON_EACH_TEXT JSON_OBJECT_KEYS JSON_TO_RECORD JSON_TO_RECORDSET"
            Postgres, [1], "JSONB_ARRAY_ELEMENTS JSONB_ARRAY_ELEMENTS_TEXT JSONB_EACH JSONB_EACH_TEXT JSONB_OBJECT_KEYS JSONB_TO_RECORD JSONB_TO_RECORDSET LO_CLOSE"
            Postgres, [1], "LO_TELL LO_TELL64 MXID_AGE OIDVECTORTYPES PG_EXTENSION_UPDATE_PATHS PG_GET_MULTIXACT_MEMBERS PG_GET_PUBLICATION_TABLES PG_MCV_LIST_ITEMS"
            Postgres, [1], "PG_OPTIONS_TO_TABLE PG_PARTITION_ANCESTORS PG_PARTITION_TREE PG_REPLICATION_ORIGIN_OID PG_REPLICATION_ORIGIN_SESSION_PROGRESS PG_SEQUENCE_LAST_VALUE PG_SEQUENCE_PARAMETERS PG_SNAPSHOT_XIP"
            Postgres, [1], "PG_SPLIT_WALFILE_NAME PG_STAT_GET_ACTIVITY PG_STAT_GET_BACKEND_ACTIVITY PG_STAT_GET_BACKEND_CLIENT_ADDR PG_STAT_GET_BACKEND_SUBXACT PG_STAT_GET_PROGRESS_INFO PG_STAT_GET_REPLICATION_SLOT PG_STAT_GET_SUBSCRIPTION"
            Postgres, [1], "PG_STAT_GET_SUBSCRIPTION_STATS PG_TABLESPACE_DATABASES PG_TABLESPACE_LOCATION PG_XACT_COMMIT_TIMESTAMP PG_XACT_COMMIT_TIMESTAMP_ORIGIN PG_XACT_STATUS PLPGSQL_INLINE_HANDLER PLPGSQL_VALIDATOR"
            Postgres, [1], "REGCLASS SHELL_IN SHELL_OUT SPG_POLY_QUAD_COMPRESS TS_TOKEN_TYPE TXID_SNAPSHOT_XIP TXID_STATUS UNNEST"
            Postgres, [1; 3], "BPCHAR LO_GET VARCHAR"
            Postgres, [0], "CURRENT_QUERY GETPGUSERNAME ICU_UNICODE_VERSION INET_CLIENT_ADDR INET_CLIENT_PORT INET_SERVER_ADDR INET_SERVER_PORT LASTVAL"
            Postgres, [0], "PG_AVAILABLE_EXTENSION_VERSIONS PG_AVAILABLE_EXTENSIONS PG_AVAILABLE_WAL_SUMMARIES PG_CONFIG PG_CONTROL_CHECKPOINT PG_CONTROL_INIT PG_CONTROL_RECOVERY PG_CONTROL_SYSTEM"
            Postgres, [0], "PG_CURRENT_XACT_ID PG_CURSOR PG_EVENT_TRIGGER_DDL_COMMANDS PG_EVENT_TRIGGER_DROPPED_OBJECTS PG_EVENT_TRIGGER_TABLE_REWRITE_OID PG_EVENT_TRIGGER_TABLE_REWRITE_REASON PG_EXPORT_SNAPSHOT PG_GET_BACKEND_MEMORY_CONTEXTS"
            Postgres, [0], "PG_GET_CATALOG_FOREIGN_KEYS PG_GET_KEYWORDS PG_GET_REPLICATION_SLOTS PG_GET_SHMEM_ALLOCATIONS PG_GET_WAIT_EVENTS PG_GET_WAL_REPLAY_PAUSE_STATE PG_GET_WAL_RESOURCE_MANAGERS PG_GET_WAL_SUMMARIZER_STATE"
            Postgres, [0], "PG_HBA_FILE_RULES PG_IDENT_FILE_MAPPINGS PG_IS_WAL_REPLAY_PAUSED PG_LAST_COMMITTED_XACT PG_LISTENING_CHANNELS PG_LOCK_STATUS PG_PREPARED_STATEMENT PG_PREPARED_XACT"
            Postgres, [0], "PG_REPLICATION_ORIGIN_SESSION_IS_SETUP PG_SHOW_ALL_FILE_SETTINGS PG_SHOW_ALL_SETTINGS PG_SHOW_REPLICATION_ORIGIN_STATUS PG_STAT_GET_ARCHIVER PG_STAT_GET_BACKEND_IDSET PG_STAT_GET_IO PG_STAT_GET_RECOVERY_PREFETCH"
            Postgres, [0], "PG_STAT_GET_SLRU PG_STAT_GET_WAL PG_STAT_GET_WAL_RECEIVER PG_STAT_GET_WAL_SENDERS PG_TIMEZONE_ABBREVS PG_TIMEZONE_NAMES PLPGSQL_CALL_HANDLER TXID_CURRENT"
            Postgres, [1; 2], "CURRENT_SETTING ENUM_RANGE ROW_TO_JSON TIME TIMETZ TS_DEBUG"
            Postgres, [4], "DSNOWBALL_LEXIZE MAKEACLITEM SATISFIES_HASH_PARTITION"
            Postgres, [3; 4], "PG_LOGICAL_SLOT_PEEK_BINARY_CHANGES PG_LOGICAL_SLOT_PEEK_CHANGES"
            Postgres, [2; 3; 4], "JSONB_PATH_QUERY JSONB_PATH_QUERY_TZ"
            Postgres, [2; 3; 4], "GENERATE_SERIES"
            Postgres, [2; 3], "GENERATE_SUBSCRIPTS REGEXP_LIKE REGEXP_MATCHES REGEXP_SPLIT_TO_TABLE STRING_TO_TABLE TS_REWRITE"
            Postgres, [5], "IN_RANGE"
            Postgres, [3], "LO_LSEEK LO_LSEEK64 PG_GET_OBJECT_ADDRESS PG_IDENTIFY_OBJECT PG_IDENTIFY_OBJECT_AS_ADDRESS PG_NEXTOID"
            Postgres, [2; 3], "JSON_POPULATE_RECORD JSON_POPULATE_RECORDSET"
            Postgres, [3], "PG_STAT_HAVE_STATS PG_WAL_SUMMARY_CONTENTS VARBIT"
            Postgres, [0; 1], "PG_CURRENT_LOGFILE"
            Sqlite, [1], "AFFINITY FTS5 FTS5_INSTTOKEN GEOPOLY_AREA GEOPOLY_BBOX GEOPOLY_BLOB GEOPOLY_CCW GEOPOLY_DEBUG"
            Sqlite, [1], "GEOPOLY_GROUP_BBOX GEOPOLY_JSON JSON_PARSE OFFSETS OPTIMIZE RTREEDEPTH SOUNDEX SQLITE_OFFSET"
            Sqlite, [0; 1; 2; 3], "BM25 DATEDEBUG FTS5_GET_LOCALE GEOPOLY_SVG RTREECHECK UNKNOWN"
            Sqlite, [0; 1; 2; 3; 4], "HIGHLIGHT"
            Sqlite, [0; 1; 2; 3; 4; 5; 6], "SNIPPET"
            Sqlite, [2], "EXPR_COMPARE EXPR_IMPLIES_EXPR FTS5_LOCALE GEOPOLY_OVERLAP GEOPOLY_WITHIN IMPLIES_NONNULL_ROW MATCH RTREENODE"
            Sqlite, [2], "SQLITE_CRYPT SQLITE_LOG"
            Sqlite, [3], "FPDECODE GEOPOLY_CONTAINS_POINT"
            Sqlite, [1; 2], "FTS3_TOKENIZER MATCHINFO"
            Sqlite, [4], "GEOPOLY_REGULAR"
            Sqlite, [7], "GEOPOLY_XFORM"
            Firebird, [2], "BIN_SHL_ROT BIN_SHR_ROT"
            Firebird, [0; 1; 2; 3], "DECRYPT ENCRYPT RSA_DECRYPT RSA_ENCRYPT RSA_SIGN_HASH RSA_VERIFY_HASH"
            Firebird, [1], "RDB$GET_TRANSACTION_CN RDB$SYSTEM_PRIVILEGE RSA_PRIVATE RSA_PUBLIC"
            Oracle, [1], "ADJ_DATE APPROX_COUNT APPROX_COUNT_DISTINCT_AGG APPROX_COUNT_DISTINCT_DETAIL APPROX_PERCENTILE APPROX_PERCENTILE_AGG APPROX_PERCENTILE_DETAIL"
            Oracle, [1; 3; 4], "APPENDCHILDXML"
            Oracle, [1], "APPROX_RANK APPROX_SUM AS_JSON BINDING_COUNT BITMAP_CONSTRUCT_AGG BITMAP_COUNT BITMAP_OR_AGG BOOLEAN_AND_AGG"
            Oracle, [1], "BOOLEAN_OR_AGG CALENDAR_MONTH_START_DATE CARDINALITY CHECKSUM CLUSTER_DISTANCE CLUSTER_PROBABILITY CO_AUTH_IND COLUMNS"
            Oracle, [1], "CURRENTV CV DBSTR2UTF8 DEREF DOMAIN_DISPLAY DOMAIN_NAME DOMAIN_ORDER"
            Oracle, [1; 2; 3], "DELETEXML"
            Oracle, [1], "ETAG_MATCHES FEATURE_VALUE FIRST HEXTOREF HIER_CAPTION"
            Oracle, [1; 2; 3], "EXISTSNODE EXTRACTVALUE"
            Oracle, [1], "HIER_CHILD_COUNT HIER_COLUMN HIER_COUNT HIER_DEPTH HIER_DESCRIPTION HIER_HAS_CHILDREN HIER_LEVEL HIER_LISTAGG"
            Oracle, [1], "HIER_MEMBER_NAME HIER_MEMBER_UNIQUE_NAME HIER_ORDER"
            Oracle, [1; 4; 5], "INSERTCHILDXML INSERTCHILDXMLAFTER INSERTCHILDXMLBEFORE"
            Oracle, [1; 3; 4], "INSERTXMLAFTER INSERTXMLBEFORE"
            Oracle, [1], "JSON_HASH JSON_ID JSONTOXML LAST LOB_VALUE MAKE_REF NEXT OBJECT2XML"
            Oracle, [1], "OPTCNVTLAB ORA_DST_AFFECTED ORA_DST_CONVERT ORA_DST_ERROR ORA_NORMALIZE ORA_PARTITION_VALIDATION PART$NUM$INST"
            Oracle, [1; 2], "PHONIC_ENCODE"
            Oracle, [1], "POWERMULTISET PREDICTION_COST PREDICTION_PROBABILITY PREV PREVIOUS RATIO_TO_REPORT RAWTOREF REFTOHEX"
            Oracle, [1], "REFTORAW SDO_GEOM_MAX_X SDO_GEOM_MAX_Y SDO_GEOM_MAX_Z SDO_GEOM_MBB SDO_GEOM_MBR SDO_GEOM_MIN_X SDO_GEOM_MIN_Y"
            Oracle, [1], "SDO_GEOM_MIN_Z SET SHARE_OF SYS_DBURIGEN SYS_DIR_SHARD_KEY2CID SYS_ET_BFILE_TO_RAW SYS_ET_IMAGE_TO_BLOB SYS_ET_RAW_TO_BFILE"
            Oracle, [1], "SYS_EXTPDTXT SYS_EXTRACT_BINXML SYS_GET_ANY_SCALAR SYS_GET_HASH_FROM_ETAG SYS_GET_PRIVILEGES SYS_GET_SCN_FROM_ETAG SYS_GETXTIVAL"
            Oracle, [1], "SYS_JSONCONVSCALAR SYS_MAKE_OID_FROM_PK SYS_MAKEXML SYS_MK_FULL_ETAG SYS_MKXTI SYS_OBJ_ETAG SYS_OP_ADT2BIN"
            Oracle, [1], "SYS_OP_BL2R SYS_OP_C2C SYS_OP_CL2C SYS_OP_COMBINED_HASH SYS_OP_CUME_DISTM SYS_OP_CYCLED_SEQ SYS_OP_DBUPGRADE_CHECK SYS_OP_DENSE_RANKM"
            Oracle, [1], "SYS_OP_DESCEND SYS_OP_DSB_DESERIALIZE SYS_OP_DSB_SERIALIZE SYS_OP_DUMP SYS_OP_FIRSTM SYS_OP_KEY_VECTOR_PAYLOAD SYS_OP_KEY_VECTOR_SUCCEEDED SYS_OP_LBID"
            Oracle, [1], "SYS_OP_LVL SYS_OP_MAP_NONNULL SYS_OP_NUMTORAW SYS_OP_OBJ_UPD_IN_TXN SYS_OP_OPNSIZE SYS_OP_PAR SYS_OP_PARGID"
            Oracle, [1], "SYS_OP_PART_ID SYS_OP_PERCENT_RANKM SYS_OP_PMARKER SYS_OP_R2O SYS_OP_RANKM SYS_OP_RAWTONUM SYS_OP_ROWIDTOOBJ SYS_OP_RPB"
            Oracle, [1], "SYS_OP_TOSETID SYS_OP_UNDESCEND SYS_OP_USER_CTX_JTRANS SYS_OP_VERSION SYS_OP_XPTHIDX SYS_OP_XTROWIDTOOBJ SYS_OP_ZONE_ID SYS_OPTXQCASTASNQ"
            Oracle, [1], "SYS_ORDERKEY_DEPTH SYS_ORDERKEY_MAXCHILD SYS_ORDERKEY_PARENT SYS_PATH_REVERSE SYS_PATHID_IS_ATTR SYS_PATHID_IS_NMSPC SYS_PATHID_LASTNAME SYS_PATHID_LASTNMSPC"
            Oracle, [1], "SYS_PLSQL_COUNT SYS_PLSQL_CPU SYS_PLSQL_IO SYS_RAW_TO_XSID SYS_ROW_DELTA SYS_ROW_ETAG SYS_TYPEID"
            Oracle, [1], "SYS_XMLANALYZE SYS_XMLGEN SYS_XMLI_LOC_ISNODE SYS_XMLI_LOC_ISTEXT SYS_XMLLOCATOR_GETSVAL SYS_XMLNODEID_GETLOCATOR"
            Oracle, [1], "SYS_XMLNODEID_GETOKEY SYS_XMLNODEID_GETPATHID SYS_XMLNODEID_GETPTRID SYS_XMLNODEID_GETRID SYS_XMLNODEID_GETSVAL SYS_XMLT_2_SC SYS_XMLT_2_TBX"
            Oracle, [1], "SYS_XMLTYPE2SQL SYS_XOR_ETAGS SYS_XQBASEURI SYS_XQCODEP2STR SYS_XQCON2SEQ SYS_XQCONCAT SYS_XQDELETE SYS_XQDOC"
            Oracle, [1], "SYS_XQDOCURI SYS_XQED4URI SYS_XQERRH SYS_XQESHTMLURI SYS_XQEXLOBVAL SYS_XQEXSTWRP"
            Oracle, [1], "SYS_XQEXVAL SYS_XQFB2STR SYS_XQFNBOOL SYS_XQFNLNAME SYS_XQFNNM SYS_XQFNNSURI SYS_XQFNROOT SYS_XQFTCONTAIN"
            Oracle, [1], "SYS_XQFUNCR SYS_XQGETCONTENT SYS_XQINSERT SYS_XQIRI2URI SYS_XQLANG SYS_XQLLNMFRMQNM SYS_XQMKNODEREF SYS_XQNILLED"
            Oracle, [1], "SYS_XQNODENAME SYS_XQNORMSPACE SYS_XQNSPFRMQNM SYS_XQPFXFRMQNM SYS_XQPOLYABS SYS_XQPOLYCEL SYS_XQPOLYCST SYS_XQPOLYCSTBL"
            Oracle, [1], "SYS_XQPOLYFLR SYS_XQPOLYRND SYS_XQPOLYSQRT SYS_XQPOLYUMUS SYS_XQPOLYUPLS SYS_XQREF2VAL SYS_XQRENAME SYS_XQREPLACE"
            Oracle, [1], "SYS_XQRYWRP SYS_XQSEQ2CON SYS_XQSEQ2CON4XC SYS_XQSEQRVS SYS_XQSEQTYPMATCH SYS_XQSTR2CODEP SYS_XQTREATAS SYS_XQXFORM"
            Oracle, [1], "SYS_XSID_TO_RAW TBL$OR$IDX$PART$NUM TIMESTAMP_TO_NUMBER TO_ACLID TO_APPROX_COUNT_DISTINCT TO_ISO_STRING TO_LOB"
            Oracle, [1; 3; 4], "UPDATEXML"
            Oracle, [1], "VECTOR_ENCODE VECTOR_RANDOM VECTOR_RANDOM_PER_ROW VECTOR_SPARSE_DIMENSION_COUNT VECTOR_SPARSE_MAX_DIMENSION_POSITION XML2OBJECT"
            Oracle, [1; 2], "VALIDATE_CONVERSION"
            Oracle, [1], "XMLEXISTS2 XMLISNODE XMLTOJSON"
            Oracle, [1; 2], "XMLTRANSFORM EXTRACTCLOBXML XMLTRANSFORMBLOB"
            Oracle, [2], "ARRAY_AGG ARRAY_APPEND ARRAY_CAT ARRAY_COMPACT ARRAY_COMPARE ARRAY_CONSTRUCT ARRAY_CONSTRUCT_COMPACT ARRAY_CONTAINS"
            Oracle, [2], "ARRAY_DISTINCT ARRAY_EXCEPT ARRAY_FLATTEN ARRAY_INTERSECT ARRAY_MAX ARRAY_MIN"
            Oracle, [2; 3], "ARRAY_GENERATE_RANGE ARRAY_INSERT"
            Oracle, [2], "ARRAY_OVERLAP ARRAY_POSITION ARRAY_PREPEND ARRAY_REMOVE ARRAY_REMOVE_AT ARRAY_SIZE ARRAY_SORT"
            Oracle, [2; 3], "ARRAY_SLICE"
            Oracle, [2], "ARRAY_TO_OBJECT ARRAY_TO_STRING ARRAY_UNION AUDIT_DATA_SHARE BFILENAME"
            Oracle, [1; 2], "CALENDAR_DAY_OF_MONTH CALENDAR_DAY_OF_QUARTER"
            Oracle, [1; 2], "CALENDAR_DAY_OF_YEAR CALENDAR_MONTH_END_DATE CALENDAR_MONTH_OF_QUARTER CALENDAR_MONTH_OF_YEAR CALENDAR_QUARTER_END_DATE CALENDAR_QUARTER_OF_YEAR CALENDAR_QUARTER_START_DATE CALENDAR_WEEK_END_DATE"
            Oracle, [2], "CLUSTER_DETAILS CLUSTER_SET COLLATE"
            Oracle, [1; 2], "CALENDAR_WEEK_OF_YEAR CALENDAR_WEEK_START_DATE CALENDAR_YEAR_END_DATE CALENDAR_YEAR_NUMBER CALENDAR_YEAR_START_DATE"
            Oracle, [2], "CSCONVERT DOMAIN_CHECK DOMAIN_CHECK_TYPE FEATURE_DETAILS FEATURE_SET HAMMING_DISTANCE"
            Oracle, [1; 2], "FISCAL_YEAR_START_DATE"
            Oracle, [2; 3], "FUZZY_MATCH"
            Oracle, [2], "HIER_POSITION JACCARD_DISTANCE LAG_DIFF LAG_DIFF_PERCENT LEAD_DIFF LEAD_DIFF_PERCENT LOBNVL MERGE$ACTIONS"
            Oracle, [2], "ORA_CHECK_FINE_GRAIN_PRIVILEGE ORA_CHECK_PRIVILEGE ORA_CHECK_SYS_PRIVILEGE ORA_IS_COLUMN_AUTHORIZED POWERMULTISET_BY_CARDINALITY PREDICTION_BOUNDS PREDICTION_DETAILS PREDICTION_SET"
            Oracle, [2], "QUALIFY"
            Oracle, [1; 2], "RETAIL_DAY_EXISTS RETAIL_DAY_OF_MONTH RETAIL_DAY_OF_QUARTER RETAIL_DAY_OF_YEAR RETAIL_MONTH_END_DATE RETAIL_MONTH_OF_QUARTER RETAIL_MONTH_START_DATE"
            Oracle, [1; 2], "RETAIL_QUARTER_END_DATE RETAIL_QUARTER_OF_YEAR RETAIL_QUARTER_START_DATE RETAIL_WEEK_END_DATE RETAIL_WEEK_OF_MONTH RETAIL_WEEK_OF_QUARTER RETAIL_WEEK_OF_YEAR RETAIL_WEEK_START_DATE"
            Oracle, [2], "SDO_GEOM_KEY SHARD_CHUNK_ID SHARD_CHUNK_ID_ALL_RU SUBMULTISET SYS_CHECK_PRIVILEGE"
            Oracle, [1; 2], "RETAIL_YEAR_END_DATE RETAIL_YEAR_NUMBER RETAIL_YEAR_START_DATE"
            Oracle, [2], "SYS_CONNECT_BY_PATH SYS_DOM_COMPARE SYS_FILTER_ACLS SYS_FNMATCHES SYS_GET_ACLIDS SYS_GETTOKENID"
            Oracle, [2], "SYS_OP_CEG SYS_OP_COUNTCHG SYS_OP_CSX_PATCH SYS_OP_DISTINCT SYS_OP_DV_CHECK SYS_OP_IIX SYS_OP_ITR SYS_OP_KEY_VECTOR_USE"
            Oracle, [2], "SYS_OP_NII SYS_OP_PIVOT SYS_OP_VECAND SYS_OP_VECBIT SYS_OP_VECOR SYS_OP_VECTOR_POS_GET SYS_OP_VECXOR"
            Oracle, [2], "SYS_OP_XPTHOP SYS_OP_XTXT2SQLT SYS_REMAP_XMLTYPE SYS_SC_2_XMLT SYS_XMLINSTR SYS_XQ_NRNG SYS_XQCASTABLEERRH SYS_XQCODEPEQ"
            Oracle, [2], "SYS_XQDURDIV SYS_XQFNDATIM SYS_XQFNPREDTRUTH SYS_XQFNQNM SYS_XQFORMATNUM SYS_XQINSPFX SYS_XQNORMUCODE SYS_XQNSP4PFX"
            Oracle, [2; 3], "SYS_XQSTARTSWITH SYS_XQENDSWITH SYS_XQSUBSTRBEF SYS_XQSUBSTRAFT SYS_XQFNCMP"
            Oracle, [2], "SYS_XQPOLYADD SYS_XQPOLYDIV SYS_XQPOLYMOD SYS_XQPOLYMUL SYS_XQPOLYSUB SYS_XQPOLYVEQ SYS_XQPOLYVGE SYS_XQPOLYVGT"
            Oracle, [2], "SYS_XQPOLYVLE SYS_XQPOLYVLT SYS_XQPOLYVNE SYS_XQRESVURI SYS_XQRNDHALF2EVN SYS_XQRSLVQNM SYS_XQSEQDEEPEQ SYS_XQSEQRM"
            Oracle, [2], "SYS_XQSTRJOIN TO_APPROX_PERCENTILE WITH_EXPRESSION XMLCAST XS_SYS_CONTEXT"
            Oracle, [0], "AVERAGE_RANK CLASSIFIER CLUSTER_ID FEATURE_COMPARE FEATURE_ID MATCH_NUMBER OPTTERR ORA_DM_PARTITION_NAME"
            Oracle, [0], "ORA_END_USER_CONTEXT PREDICTION SYS_OP_GUID SYS_XQDFLTCOLATION SYS_XQRYENVPGET SYS_XQRYVARGET SYS_XQSTATBURI VECTOR_EMBEDDING"
            Oracle, [2; 3], "CALENDAR_ADD_DAYS CALENDAR_ADD_MONTHS CALENDAR_ADD_QUARTERS CALENDAR_ADD_WEEKS CALENDAR_ADD_YEARS"
            Oracle, [1; 3], "CALENDAR_DAY CALENDAR_DAY_OF_WEEK CALENDAR_MONTH"
            Oracle, [3], "CALENDAR_SINCE DATEADD DATEDIFF"
            Oracle, [1; 3], "CALENDAR_QUARTER CALENDAR_WEEK CALENDAR_YEAR"
            Oracle, [2; 3], "CORR_K CORR_S"
            Oracle, [1; 3], "FISCAL_DAY_OF_MONTH FISCAL_DAY_OF_QUARTER FISCAL_DAY_OF_YEAR FISCAL_MONTH_END_DATE FISCAL_MONTH_OF_QUARTER FISCAL_MONTH_START_DATE FISCAL_QUARTER_END_DATE FISCAL_QUARTER_OF_YEAR"
            Oracle, [3], "OBJ_ID"
            Oracle, [1; 3], "FISCAL_QUARTER_START_DATE FISCAL_WEEK_END_DATE FISCAL_WEEK_OF_YEAR FISCAL_WEEK_START_DATE FISCAL_YEAR_END_DATE FISCAL_YEAR_NUMBER"
            Oracle, [3], "ORA_CHECK_DATA_GRANTS ORA_CHECK_DATA_PRIVILEGE ORA_CONCAT_RWKEY"
            Oracle, [1; 3], "ORA_EPOCH_DAY ORA_EPOCH_HOUR ORA_EPOCH_MICROSECOND ORA_EPOCH_MILLISECOND ORA_EPOCH_MONTH"
            Oracle, [3], "ORA_IBG_BUCKET ORA_SEARCH_RWKEY PRESENTNNV PRESENTV"
            Oracle, [1; 3], "ORA_EPOCH_NANOSECOND ORA_EPOCH_SECOND ORA_EPOCH_YEAR"
            Oracle, [2; 3], "ORA_RAWCOMPARE"
            Oracle, [3], "SDO_TOLERANCE"
            Oracle, [2; 3], "RETAIL_ADD_DAYS RETAIL_ADD_MONTHS RETAIL_ADD_QUARTERS RETAIL_ADD_WEEKS RETAIL_ADD_YEARS"
            Oracle, [1; 3], "RETAIL_DAY_OF_WEEK RETAIL_MONTH_OF_YEAR"
            Oracle, [3], "SHD$COL$MAP SYS_CHECKACL"
            Oracle, [2; 3], "STATS_CROSSTAB STATS_KS_TEST STATS_ONE_WAY_ANOVA STATS_T_TEST_ONE STATS_T_TEST_PAIRED STATS_WSR_TEST"
            Oracle, [3], "SYS_ET_BLOB_TO_IMAGE SYS_GET_COL_ACLIDS SYS_OP_CONVERT SYS_OP_CSCONV SYS_OP_CSCONVTEST SYS_OP_INTERVAL_HIGH_BOUND SYS_OP_KEY_VECTOR_CREATE SYS_OP_OIDVALUE"
            Oracle, [3], "SYS_OPTXICMP SYS_XQ_ASQLCNV SYS_XQ_ATOMCNVCHK SYS_XQ_PKSQL2XML SYS_XQ_UPKXML2SQL SYS_XQERR"
            Oracle, [3], "SYS_XQINDXOF SYS_XQSEQINSB SYS_XQSEQSUB SYS_XQTOKENIZE"
            Oracle, [2; 3], "SYS_DM_RXFORM_LAB SYS_FNREPLACE TO_TIME"
            Oracle, [2; 3], "XMLPATCH TO_TIME_TZ"
            Oracle, [1; 2; 3], "XMLISVALID"
            Oracle, [5], "DATAOBJ_TO_MAT_PARTITION DATAOBJ_TO_PARTITION SYS_DM_RXFORM_CHR SYS_DM_RXFORM_NUM"
            Oracle, [2; 4], "FISCAL_ADD_DAYS FISCAL_ADD_MONTHS FISCAL_ADD_QUARTERS FISCAL_ADD_WEEKS FISCAL_ADD_YEARS"
            Oracle, [1; 4], "FISCAL_DAY FISCAL_DAY_OF_WEEK FISCAL_MONTH"
            Oracle, [4], "GET_MVISPEC GET_MVISPECS JSON_CAST"
            Oracle, [4], "JSON_CHECK"
            Oracle, [2; 4], "JSON_COMPARE"
            Oracle, [5], "SYS_XMLCONV"
            Oracle, [1; 4], "FISCAL_MONTH_OF_YEAR FISCAL_QUARTER FISCAL_WEEK FISCAL_YEAR"
            Oracle, [4], "JSON_COMMAND JSON_EXECUTE JSON_MKMVI"
            Oracle, [2; 4], "JSON_DIFF JSON_OBJECT JSON_OBJECTAGG"
            Oracle, [2; 4], "JSON_EXISTS"
            Oracle, [3; 4], "JSON_TEXTCONTAINS2"
            Oracle, [4], "JSON_TRANSFORM"
            Oracle, [2; 4], "JSON_PATCH"
            Oracle, [1; 4], "OSON RETAIL_DAY SYS_CONS_ANY_SCALAR"
            Oracle, [2; 4], "JSON_QUERY JSON_VALUE"
            Oracle, [1; 4], "RETAIL_MONTH RETAIL_QUARTER RETAIL_WEEK RETAIL_YEAR"
            Oracle, [3; 4], "STATS_BINOMIAL_TEST"
            Oracle, [2; 3; 4], "STATS_F_TEST STATS_MW_TEST STATS_T_TEST_INDEP"
            Oracle, [4], "SYS_AGG_ETAGS SYS_CTX_CONTAINS2 SYS_CTX_MKIVIDX SYS_OP_GROUPING SYS_OP_TRTB TIME_BUCKET"
            Oracle, [2; 3; 4], "STATS_T_TEST_INDEPU"
            Oracle, [2; 4], "XMLDIFF"
            Oracle, [10], "SYS_CTXINFOPK"
            Oracle, [7], "SYS_MAKE_XMLNODEID"
            Oracle, [1; 2], "AV_AGGREGATE VECTOR_ORIGIN"
            Oracle, [1; 2], "SYS_OP_MAKEOID SYS_PXQEXTRACT SYS_XMLCONTAINS SYS_XMLEXNSURI SYS_XMLTRANSLATE SYS_XQEXTRACT SYS_XQEXTRREF XMLQUERY XMLQUERYVAL"
            Oracle, [1; 3], "SYS_EXTRACT_PK_COL_FROM_OID SYS_MKXMLATTR"
            Oracle, [2; 3], "ORA_CHECK_ACL SYS_OP_XPTHATG"
            Oracle, [2; 4], "JSON_PROJECTPATHS"
        ]

    // The historical scalar controls for these names have the wrong
    // argument count. Keep them parseable for unversioned diagnostics.
    let private reviewedOracleCount = function
        | "SYS_AGG_ETAGS" | "SYS_CTX_MKIVIDX" | "JSON_CHECK" -> Some 1
        | "ETAG_MATCHES" | "SYS_XOR_ETAGS" | "GET_MVISPEC" | "GET_MVISPECS"
        | "MAKE_REF" | "DATAOBJ_TO_PARTITION"
        | "DATAOBJ_TO_MAT_PARTITION" | "SYS_XMLI_LOC_ISTEXT" -> Some 2
        | "SYS_CHECK_PRIVILEGE" | "JSON_COMPARE" -> Some 3
        | "SYS_OP_PAR" -> Some 4
        | "SYS_OP_PARGID" -> Some 5
        | "SYS_XMLCONV" -> Some 6
        | _ -> None

    // Numeric JSON arrays are a distinct opt-in contract. The original
    // arities stay available to diagnostics, never as implicit rewrites.
    let jsonArrayCounts = function
        | "ARRAY_COMPACT" | "ARRAY_DISTINCT" | "ARRAY_FLATTEN" | "ARRAY_MAX"
        | "ARRAY_MIN" | "ARRAY_SIZE" | "ARRAY_SORT" | "ARRAY_TO_OBJECT" -> [1]
        | "ARRAY_AGG" | "ARRAY_APPEND" | "ARRAY_CAT" | "ARRAY_COMPARE"
        | "ARRAY_CONTAINS" | "ARRAY_EXCEPT" | "ARRAY_INTERSECT" | "ARRAY_OVERLAP"
        | "ARRAY_POSITION" | "ARRAY_PREPEND" | "ARRAY_REMOVE" | "ARRAY_REMOVE_AT"
        | "ARRAY_TO_STRING" | "ARRAY_UNION" -> [2]
        | "ARRAY_INSERT" | "ARRAY_SLICE" -> [3]
        | "ARRAY_GENERATE_RANGE" -> [2; 3]
        | "ARRAY_CONSTRUCT" | "ARRAY_CONSTRUCT_COMPACT" -> [1..16]
        | _ -> []

    let usesJsonArrays (profile: SqlProviderCapabilityProfile | null) =
        if isNull profile then false
        else
            let p = nonNull profile
            match p.ServerVersion with
            | null -> false
            | v -> v.Major = 23 && v.Minor = 26 && p.GetSessionSetting("ORACLE_JSON_ARRAY_COMPAT") = "1"

    let oracle2326 (profile: SqlProviderCapabilityProfile | null) =
        if isNull profile then false
        else
            match (nonNull profile).ServerVersion with
            | null -> false
            | v -> v.Major = 23 && v.Minor = 26

    // Deep Sec calls have distinct signatures. Keep the original scalar
    // inventory probes on their old arities unless the host attests Deep Sec.
    let accessCounts = function
        | "ORA_END_USER_CONTEXT" -> [1]
        | "ORA_IS_COLUMN_AUTHORIZED" | "SYS_GET_ACLIDS" -> [1; 2]
        | "SYS_GET_COL_ACLIDS" -> [2]
        | "ORA_CHECK_DATA_PRIVILEGE" -> [2; 3]
        | _ -> []

    let usesDeepSec (profile: SqlProviderCapabilityProfile | null) =
        if not (oracle2326 profile) then false
        else
            let p = nonNull profile
            match p.ServerVersion with
            | null -> false
            | v -> v.Build >= 2 && p.GetSessionSetting("ORACLE_DEEP_SEC") = "1"

    let keyVectorCounts = function
        | "SYS_OP_KEY_VECTOR_CREATE" -> [3; 4]
        | "SYS_OP_KEY_VECTOR_USE" | "SYS_OP_KEY_VECTOR_SUCCEEDED" -> [2]
        | "SYS_OP_KEY_VECTOR_PAYLOAD" -> [3]
        | _ -> []

    // Each model signature contains a model identifier and two attributes
    // per USING list. FEATURE_COMPARE compares two separate lists.
    let modelCounts = function
        | "CLUSTER_DETAILS" | "CLUSTER_DISTANCE" | "CLUSTER_ID" | "CLUSTER_PROBABILITY"
        | "CLUSTER_SET" | "FEATURE_DETAILS" | "FEATURE_ID" | "FEATURE_SET" | "FEATURE_VALUE"
        | "PREDICTION" | "PREDICTION_PROBABILITY" | "PREDICTION_DETAILS"
        | "PREDICTION_SET" | "ORA_DM_PARTITION_NAME" | "VECTOR_EMBEDDING" -> [3]
        | "PREDICTION_BOUNDS" -> [3; 4]
        | "PREDICTION_COST" -> [4]
        | "FEATURE_COMPARE" -> [5]
        | _ -> []

    let usesModel (profile: SqlProviderCapabilityProfile | null) =
        oracle2326 profile && (nonNull profile).GetSessionSetting("ORACLE_MINING_MODEL") = "1"

    let private clauseCounts = function
        | "SYS_DBURIGEN" | "SDO_GEOM_MBR" -> [2]
        | "COLLATE" | "SUBMULTISET" -> [3]
        | "JSON_TRANSFORM" -> [3]
        | "APPROX_RANK" | "APPROX_PERCENTILE" -> [2]
        | name -> modelCounts name

    let private originalCounts =
        [ for provider, counts, names in groups do
              for name in names.Split(' ') do
                  yield (provider, name), counts ] |> dict

    let targetCounts provider name counts (profile: SqlProviderCapabilityProfile | null) =
        if provider <> SqlAgentToolType.Oracle then counts
        elif not (modelCounts name).IsEmpty then
            if usesModel profile then modelCounts name
            else originalCounts[(provider, name)]
        elif not (clauseCounts name).IsEmpty then
            if oracle2326 profile then counts
            else originalCounts[(provider, name)]
        elif not (accessCounts name).IsEmpty then
            if usesDeepSec profile then accessCounts name
            else originalCounts[(provider, name)]
        elif not (jsonArrayCounts name).IsEmpty then
            if usesJsonArrays profile then jsonArrayCounts name
            else originalCounts[(provider, name)]
        elif isNull profile then counts
        else
            match (nonNull profile).ServerVersion, reviewedOracleCount name with
            | null, _ -> counts
            | v, _ when v.Major = 23 && v.Minor = 26 && not (keyVectorCounts name).IsEmpty -> keyVectorCounts name
            | v, Some count when v.Major = 23 && v.Minor = 26 -> [count]
            | _ -> counts

    let entries =
        [ for provider, counts, names in groups do
              for name in names.Split(' ') do
                  match provider, reviewedOracleCount name with
                  | SqlAgentToolType.Oracle, Some n -> yield provider, name, List.sort (n :: counts)
                  | SqlAgentToolType.Oracle, None -> yield provider, name, (counts @ jsonArrayCounts name @ keyVectorCounts name @ accessCounts name @ clauseCounts name |> List.distinct |> List.sort)
                  | _ -> yield provider, name, counts ]

    let private bySource =
        entries |> Seq.map (fun (provider, name, counts) -> (provider, name), counts) |> dict

    let contains provider name = bySource.ContainsKey((provider, name))
    let accepts provider name count = List.contains count bySource[(provider, name)]
    let canonical provider name = "CORE_INVENTORY_" + string provider |> fun prefix -> prefix.ToUpperInvariant() + "_" + name
    let byCanonical =
        entries |> Seq.map (fun (provider, name, counts) -> canonical provider name, (provider, name, counts)) |> dict

    let analyticError provider name (profile: SqlProviderCapabilityProfile | null) : string | null =
        if provider <> SqlAgentToolType.Oracle || not (oracle2326 profile)
           || classification provider name <> (Conditional, "AnalyticView")
           || (nonNull profile).GetSessionSetting("ORACLE_ANALYTIC_VIEW") <> "1"
           || (nonNull profile).GetSessionSetting("NATIVE_" + name) <> "1" then
            name + " requires an Oracle 23.26 analytic view and explicit native opt-in."
        else null

    let targetError provider (name: string) (profile: SqlProviderCapabilityProfile | null) : string | null =
        let key = "NATIVE_" + name
        let scope, requirement = classification provider name
        let translation = provider = SqlAgentToolType.Oracle && not (jsonArrayCounts name).IsEmpty && usesJsonArrays profile
        if scope = Internal then
            name + " is inventory-only (" + requirement + "). Internal calls cannot be enabled."
        elif scope = Unimplemented && not translation then
            name + " is unavailable on the reviewed engine (" + requirement + ")."
        elif isNull profile || (nonNull profile).GetSessionSetting(key) <> "1" then
            label scope + " (" + requirement + "): Native " + name + " requires " + key + "=1 on the corresponding target profile."
        else
            // A catalog entry is insufficient on a release that explicitly rejects it.
            // Keep this scoped to the tested release lines. Operand mismatches alone
            // are not a reason to disable a whole function.
            let target = nonNull profile
            match provider, target.ServerVersion, name with
            | SqlAgentToolType.Sqlite, _, "SOUNDEX" when target.GetSessionSetting("SQLITE_SOUNDEX") <> "1" ->
                "SQLite SOUNDEX requires SQLITE_SOUNDEX=1 on a build that registers the function."
            // Never allow a bare hierarchy predicate, even on an unversioned
            // profile. Only the typed CURRENT MEMBER clause may emit it.
            | SqlAgentToolType.Oracle, _, "HIER_HAS_CHILDREN" ->
                name + " requires CURRENT MEMBER WITHIN HIERARCHY in an analytic view."
            | _, null, _ -> null
            | SqlAgentToolType.Postgres, v, ("ACLINSERT" | "ACLREMOVE") when v.Major = 17 ->
                name + " is no longer supported by PostgreSQL 17."
            | SqlAgentToolType.Postgres, v, ("SHELL_IN" | "SHELL_OUT") when v.Major = 17 ->
                name + " is a PostgreSQL shell type handler without a callable scalar representation."
            | SqlAgentToolType.Postgres, v, "XMLVALIDATE" when v.Major = 17 ->
                "PostgreSQL 17 does not implement XMLVALIDATE."
            | SqlAgentToolType.Postgres, v, "BTVARSTREQUALIMAGE" when v.Major = 17 ->
                "BTVARSTREQUALIMAGE requires the collation provided by the B-tree access method."
            | SqlAgentToolType.Firebird, v, ("BIN_SHL_ROT" | "BIN_SHR_ROT") when v.Major = 5 && v.Minor = 0 ->
                name + " is absent from Firebird 5.0 SQL. Use explicit shifts and a width mask."
            | SqlAgentToolType.Oracle, v, _ when v.Major = 23 && v.Minor = 26 ->
                match name with
                | "ORA_DST_AFFECTED" | "ORA_DST_ERROR" | "ORA_DST_CONVERT" when target.GetSessionSetting("ORACLE_DST_UPGRADE") = "1" -> null
                | "ORA_DST_CONVERT" -> name + " requires ORACLE_DST_UPGRADE=1 during a DBMS_DST upgrade window."
                | "ORA_DST_AFFECTED" | "ORA_DST_ERROR" when target.GetSessionSetting("ORACLE_DST_PREPARE") <> "1" ->
                    name + " requires an active DBMS_DST prepare or upgrade window."
                | n when not (jsonArrayCounts n).IsEmpty ->
                    if usesJsonArrays profile then null
                    else name + " is unimplemented on Oracle 23.26 (ORA-40569)."
                | "LOBNVL" | "SYS_EXTRACT_BINXML" | "SYS_OP_ADT2BIN" | "SYS_OP_VECTOR_POS_GET"
                | "SYS_OP_XPTHIDX" | "SYS_OP_XPTHOP" | "SYS_XQ_ASQLCNV" ->
                    name + " is unimplemented on Oracle 23.26 (ORA-03001)."
                | "ORA_END_USER_CONTEXT" | "ORA_IS_COLUMN_AUTHORIZED" | "ORA_CHECK_DATA_PRIVILEGE" | "SYS_GET_ACLIDS" | "SYS_GET_COL_ACLIDS"
                    when usesDeepSec profile -> null
                | "TO_TIME" | "TO_TIME_TZ" | "OPTCNVTLAB" | "OPTTERR" | "ORA_IS_COLUMN_AUTHORIZED" ->
                    name + " is not a resolvable scalar on Oracle 23.26 (ORA-00904)."
                | "SYS_PLSQL_COUNT" | "SYS_PLSQL_CPU" | "SYS_PLSQL_IO" ->
                    name + " requires a WITH clause context (ORA-39966)."
                | "FEATURE_COMPARE" | "ORA_DM_PARTITION_NAME" | "VECTOR_EMBEDDING" when not (usesModel profile) ->
                    name + " requires a model and USING clause."
                | "HIER_COLUMN" | "HIER_COUNT" | "HIER_POSITION" | "HIER_LISTAGG" ->
                    name + " requires an analytic view hierarchy expression."
                | "SYS_OP_PIVOT" | "SYS_OP_DENSE_RANKM" | "SYS_OP_RANKM" | "SYS_OP_PERCENT_RANKM"
                | "SYS_OP_FIRSTM" | "SYS_OP_CUME_DISTM" | "SYS_ROW_DELTA" ->
                    name + " is not a standalone Oracle 23.26 scalar. Use the owning SQL operation."
                | "JSON_MKMVI" | "JSON_COMMAND" | "JSON_EXECUTE" | "SYS_CTXINFOPK"
                | "ORA_CONCAT_RWKEY" | "ORA_SEARCH_RWKEY" | "SHD$COL$MAP"
                | "ORA_END_USER_CONTEXT" | "ORA_CHECK_DATA_PRIVILEGE" | "SYS_GET_ACLIDS" | "SYS_GET_COL_ACLIDS"
                | "SYS_XQRYENVPGET" | "SYS_XQRYVARGET" | "SYS_XQFTCONTAIN" | "SYS_XMLLOCATOR_GETSVAL" | "SYS_XMLNODEID_GETPTRID"
                | "SYS_ET_BLOB_TO_IMAGE" | "WITH_EXPRESSION" ->
                    name + " has no verified standalone signature for the modeled Oracle 23.26 arity."
                | _ -> null
            | _ -> null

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
                "JSON_EQUAL XMLSERIALIZE", 2, 2, [ Oracle ]
                "IS_JSON_STRICT ROLLUP", 1, 1, [ Oracle ]
                "JSON_TEXTCONTAINS", 3, 3, [ Oracle ]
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
            | "IS_JSON_STRICT" | "JSON_TEXTCONTAINS" | "XMLSERIALIZE" | "ROLLUP"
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

    let TargetValidationError(provider: SqlAgentToolType, provenOperand: bool) : string | null =
        if provider = SqlAgentToolType.MySQL || provenOperand then null
        else
            "SQL capability 'temporal.date_only': MySQL DATE(expr) requires a proven temporal value (local whole-second timestamp or date literal, year 1753 or later) or NULL for cross-dialect lowering. Provider-specific string coercion, timezone and precision are not proven."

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
