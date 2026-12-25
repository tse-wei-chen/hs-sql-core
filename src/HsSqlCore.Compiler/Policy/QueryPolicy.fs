namespace HsSqlCore.Compiler.Rewrite

open System
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.RewritePolicy

/// Query-only row-limit policy: cannot receive a Mutation AST as a valid query.
module internal RewriteQueryPolicy =

    let private deny code span message : 'T = RewritePolicy.deny code span message

    /// A whitelist authorizes tables visible in Query Facts; it cannot inspect the
    /// body of a provider-native opaque function. Keep native function policy typed
    /// so the default unrestricted grammar cannot be mistaken for an effect proof.
    type QueryFunctionSafety =
        | UnrestrictedFunctions
        | ProvenPostgresFunctions
        | RejectOpaqueNativeFunctions of SqlAgentToolType

    let private rejectUnprovenNativeFunctions (span: Span) provider query =
        let mapExpr expression =
            match expression with
            | FunctionCall call when FunctionName.requiresNativeIdentifierSemantics call.Name ->
                deny
                    "SQL_POLICY_NATIVE_QUERY_FUNCTION_NOT_PROVEN"
                    span
                    ("Query cannot authorize provider-native function '"
                     + FunctionName.value call.Name
                     + "' for " + string provider
                     + ": its function effects and hidden relation access are not proven. "
                     + "Use a modeled unqualified built-in or a database role limited to authorized data.")
            | _ -> expression

        RewriteAstTraversal.mapQueryGraphPostOrder
            ignore mapExpr ignore id query

    let private clampQueryLimit span (rowCap: RowCap) (query: Query) =
        match rowCap with
        | Unlimited -> query
        | MaxRows _ when query.FetchPercent.IsSome ->
            deny
                "SQL_POLICY_QUERY_MAX_ROWS_UNPROVABLE"
                span
                ("Security policy QueryMaxRows is a hard row cap, but FETCH ... PERCENT is relative to the query result cardinality. "
                 + "SQL capability 'select.fetch_percent' therefore remains policy-denied when QueryMaxRows is enabled.")
        | MaxRows _ when query.FetchWithTies ->
            deny
                "SQL_POLICY_QUERY_MAX_ROWS_UNPROVABLE"
                span
                ("Security policy QueryMaxRows is a hard row cap, but FETCH ... WITH TIES can return more rows than its FETCH count. "
                 + "SQL capability 'select.fetch_with_ties' therefore remains policy-denied when QueryMaxRows is enabled.")
        | MaxRows maxRows ->
            let maxValue = PositiveRowCount.value maxRows
            let limit =
                match query.Limit with
                | None -> Some(NonNegativeRowCount.create maxValue)
                | Some value -> Some(NonNegativeRowCount.create (min (NonNegativeRowCount.value value) maxValue))
            { query with Limit = limit }


    // A table whitelist cannot see SQL executed inside PostgreSQL functions.
    // Only a small set of SQL-native, argument-local built-ins is admitted and
    // pinned to pg_catalog to prevent search_path/overload resolution to user UDFs.
    // No name blacklist can close this boundary (query_to_xml is one example).
    let private safePostgresFunctions =
        set [
            "ABS"; "ACOS"; "ASIN"; "ATAN"; "ATAN2"; "CEIL"; "CEILING"
            "COS"; "COT"; "DEGREES"; "EXP"; "FLOOR"; "LN"; "LOG"
            "MOD"; "POWER"; "RADIANS"; "ROUND"; "SIGN"; "SIN"
            "SQRT"; "TAN"; "TRUNC"; "PI"; "LOG10"
            "COSH"; "SINH"; "TANH"; "ACOSH"; "ASINH"; "ATANH"
            "LPAD"; "RPAD"; "REVERSE"; "POW"; "ASCII"; "CHR"; "INITCAP"; "TRANSLATE"
            "LOWER"; "UPPER"; "LENGTH"; "CHAR_LENGTH"; "OCTET_LENGTH"
            "BIT_LENGTH"; "BTRIM"; "LTRIM"; "RTRIM"; "TRIM"
            "SUBSTR"; "SUBSTRING"; "OVERLAY"; "LEFT"; "RIGHT"; "REPLACE"
            "SPLIT_PART"; "STRPOS"; "CONCAT"; "CONCAT_WS"
            "ACOSD"; "ASIND"; "ATAND"; "ATAN2D"; "COSD"; "COTD"; "SIND"; "TAND"
            "CBRT"; "SCALE"; "MIN_SCALE"; "TRIM_SCALE"; "WIDTH_BUCKET"
            "QUOTE_IDENT"; "QUOTE_LITERAL"; "QUOTE_NULLABLE"
            "DIV"; "GCD"; "LCM"; "FACTORIAL"; "NUM_NONNULLS"
            "NUM_NULLS"; "TO_HEX"; "STRING_TO_ARRAY"; "ARRAY_LENGTH"; "ARRAY_LOWER"
            "ARRAY_UPPER"; "ARRAY_NDIMS"; "ARRAY_DIMS"; "ARRAY_POSITION"; "ARRAY_TO_STRING"
            "CARDINALITY"; "ARRAY_APPEND"; "ARRAY_PREPEND"; "ARRAY_CAT"; "ARRAY_REMOVE"
            "ARRAY_REPLACE"; "ARRAY_POSITIONS"; "ARRAY_TO_JSON"; "JSON_BUILD_ARRAY"; "JSON_BUILD_OBJECT"
            "JSONB_BUILD_ARRAY"; "JSONB_BUILD_OBJECT"; "TO_JSON"; "TO_JSONB"; "JSON_ARRAY_LENGTH"
            "JSONB_ARRAY_LENGTH"; "JSON_TYPEOF"; "JSONB_TYPEOF"; "JSON_EXTRACT_PATH_TEXT"; "JSONB_EXTRACT_PATH_TEXT"
            "JSON_STRIP_NULLS"; "JSONB_STRIP_NULLS"; "REGEXP_COUNT"; "REGEXP_INSTR"; "REGEXP_REPLACE"
            "REGEXP_SUBSTR"
            "CORR"; "COVAR_POP"; "COVAR_SAMP"; "REGR_AVGX"; "REGR_AVGY"; "REGR_COUNT"; "REGR_INTERCEPT"; "REGR_R2"; "REGR_SLOPE"; "REGR_SXX"; "REGR_SXY"; "REGR_SYY"
            "ERF"; "ERFC"; "TO_BIN"; "TO_OCT"; "UNICODE_ASSIGNED"; "STARTS_WITH"
            "PG_SIZE_BYTES"; "PG_SIZE_PRETTY"; "XML_IS_WELL_FORMED"; "XML_IS_WELL_FORMED_DOCUMENT"
            "XML_IS_WELL_FORMED_CONTENT"; "GET_BYTE"; "SET_BYTE"; "GET_BIT"; "SET_BIT"
            "JSON_EXTRACT_PATH"; "JSONB_EXTRACT_PATH"; "JSONB_SET"; "JSONB_INSERT"
            "JSONB_OBJECT"; "JSONB_PRETTY"; "REGEXP_SPLIT_TO_ARRAY"
            "BOOL_AND"; "BOOL_OR"; "EVERY"; "ARRAY_AGG"
            "POINT"; "BOX"; "CIRCLE"; "LSEG"; "POLYGON"; "ISHORIZONTAL"
            "ISVERTICAL"; "LINE"; "SLOPE"; "ISPARALLEL"; "ISPERP"; "AREA"
            "WIDTH"; "HEIGHT"; "DIAMETER"; "RADIUS"; "NPOINTS"; "CENTER"
            "DIAGONAL"; "ISEMPTY"; "LOWER_INC"; "UPPER_INC"; "LOWER_INF"; "UPPER_INF"
            "INT4RANGE"; "INT8RANGE"; "NUMRANGE"; "RANGE_MERGE"; "TO_TSVECTOR"; "PLAINTO_TSQUERY"
            "TSVECTOR_TO_ARRAY"; "ARRAY_TO_TSVECTOR"; "STRIP"; "NUMNODE"; "TS_DELETE"
            "ABBREV"; "HOST"; "FAMILY"; "MASKLEN"; "BROADCAST"
            "HOSTMASK"; "NETMASK"; "NETWORK"; "MACADDR8_SET7BIT"; "INET_MERGE"
            "INET_SAME_FAMILY"; "SET_MASKLEN"; "JSONB_PATH_EXISTS"; "JSONB_PATH_MATCH"; "JSONB_PATH_QUERY_ARRAY"
            "JSONB_PATH_QUERY_FIRST"; "JSONB_PATH_EXISTS_TZ"; "JSONB_PATH_MATCH_TZ"; "JSONB_PATH_QUERY_ARRAY_TZ"; "JSONB_PATH_QUERY_FIRST_TZ"
            "ISFINITE"; "JUSTIFY_DAYS"; "JUSTIFY_HOURS"; "JUSTIFY_INTERVAL"; "PG_COLUMN_SIZE"
            "PG_CHAR_TO_ENCODING"; "PG_ENCODING_TO_CHAR"; "PG_ENCODING_MAX_LENGTH"; "DATE_BIN"; "MAKE_TIMESTAMP"
            "MAKE_TIMESTAMPTZ"; "MAKE_INTERVAL"; "AGE"; "PHRASETO_TSQUERY"; "WEBSEARCH_TO_TSQUERY"
            "TO_TSQUERY"; "DATE_ADD"; "DATE_SUBTRACT"; "DATERANGE"; "TSRANGE"
            "TSTZRANGE"; "JSON_TO_TSVECTOR"; "JSONB_TO_TSVECTOR"; "CONVERT_FROM"; "CONVERT_TO"
            "CONVERT"; "INT4MULTIRANGE"; "INT8MULTIRANGE"; "NUMMULTIRANGE"; "DATEMULTIRANGE"
            "TSMULTIRANGE"; "TSTZMULTIRANGE"; "ARRAY_SHUFFLE"; "PATH"; "ISOPEN"
            "ISCLOSED"; "ARRAY_SAMPLE"; "JSON_AGG_STRICT"; "JSONB_AGG_STRICT"; "JSON_OBJECT_AGG"
            "JSON_OBJECT_AGG_STRICT"; "JSON_OBJECT_AGG_UNIQUE"; "JSON_OBJECT_AGG_UNIQUE_STRICT"; "JSONB_OBJECT_AGG"; "JSONB_OBJECT_AGG_STRICT"
            "JSONB_OBJECT_AGG_UNIQUE"; "JSONB_OBJECT_AGG_UNIQUE_STRICT"
            "INT2LARGER"; "INT2SMALLER"; "INT4LARGER"; "INT4SMALLER"; "INT8LARGER"
            "INT8SMALLER"; "FLOAT4LARGER"; "FLOAT4SMALLER"; "FLOAT8LARGER"; "FLOAT8SMALLER"
            "NUMERIC_LARGER"; "NUMERIC_SMALLER"; "OIDLARGER"; "OIDSMALLER"; "TEXT_LARGER"
            "TEXT_SMALLER"; "BPCHAR_LARGER"; "BPCHAR_SMALLER"; "DATE_LARGER"; "DATE_SMALLER"
            "TIMESTAMP_LARGER"; "TIMESTAMP_SMALLER"; "TIMESTAMPTZ_LARGER"; "TIMESTAMPTZ_SMALLER"; "TIME_LARGER"
            "TIME_SMALLER"; "ARRAY_LARGER"; "ARRAY_SMALLER"; "NETWORK_LARGER"; "NETWORK_SMALLER"
            "INTERVAL_LARGER"; "INTERVAL_SMALLER"; "INT4RANGE_SUBDIFF"; "INT8RANGE_SUBDIFF"; "NUMRANGE_SUBDIFF"
            "DATERANGE_SUBDIFF"; "TSRANGE_SUBDIFF"; "TSTZRANGE_SUBDIFF"; "NUMERIC_DIV_TRUNC"; "NUMERIC_LOG"
            "XPATH"; "QUERYTREE"; "SHA224"; "SHA256"; "SHA384"; "SHA512"
            "XPATH_EXISTS"; "INT4INC"; "INT8INC"; "INT8DEC"; "NUMERIC_INC"
            "NUMERIC_EXP"; "NUMERIC_LN"; "NUMERIC_SQRT"; "DEXP"; "DLOG1"
            "DLOG10"; "DROUND"; "DTRUNC"; "TEXTLEN"; "INT4RANGE_CANONICAL"
            "INT8RANGE_CANONICAL"; "DATERANGE_CANONICAL"; "UUID_EXTRACT_VERSION"; "UUID_EXTRACT_TIMESTAMP"; "PCLOSE"
            "POPEN"; "BOUND_BOX"; "MULTIRANGE"; "TSQUERY_PHRASE"; "TS_RANK"
            "TS_RANK_CD"; "TS_HEADLINE"; "TO_ASCII"; "RANGE_AGG"; "RANGE_INTERSECT_AGG"
            "ANY_VALUE"; "BIT_COUNT"; "UNISTR"; "TO_NUMBER"; "JSON_OBJECT"
            "INTERVAL"; "CHAR"
            "BOOL"; "INT2"; "INT4"; "INT8"; "FLOAT4"
            "FLOAT8"; "OID"; "TEXT"; "NAME"; "MONEY"
            "CIDR"; "MACADDR"; "MACADDR8"; "XID"; "PG_LSN"
            "PG_SNAPSHOT_XMIN"; "PG_SNAPSHOT_XMAX"; "TXID_SNAPSHOT_XMIN"; "TXID_SNAPSHOT_XMAX"; "XMLCOMMENT"
            "XMLTEXT"; "XML"; "PG_TYPEOF"; "PG_BASETYPE"; "TO_REGTYPE"
            "PG_TYPE_IS_VISIBLE"; "PG_TABLE_IS_VISIBLE"; "PG_FUNCTION_IS_VISIBLE"; "PG_OPERATOR_IS_VISIBLE"; "PG_COLLATION_IS_VISIBLE"
            "PG_TS_CONFIG_IS_VISIBLE"; "PG_TS_DICT_IS_VISIBLE"; "TO_REGCLASS"; "TO_REGNAMESPACE"; "TO_REGPROCEDURE"
            "TO_REGOPERATOR"; "TO_REGCOLLATION"; "NUMERIC"; "TIMESTAMP"; "TIMESTAMPTZ"
            "IS_NORMALIZED"; "NORMALIZE"; "CASHLARGER"; "CASHSMALLER"; "XID8_LARGER"
            "XID8_SMALLER"; "PG_LSN_LARGER"; "PG_LSN_SMALLER"; "PG_VISIBLE_IN_SNAPSHOT"; "TXID_VISIBLE_IN_SNAPSHOT"
            "JSONB_PATH_EXISTS_OPR"; "JSONB_PATH_MATCH_OPR"; "FORMAT_TYPE"; "TIMETZ_LARGER"; "TIMETZ_SMALLER"
            "ARRAY_FILL"; "SETWEIGHT"; "BIT"; "XMLAGG"; "PG_COLLATION_FOR"
            "OVERLAPS"; "BITAND"; "BITOR"; "BITXOR"
            "REGEXP_MATCH"; "TRIM_ARRAY"; "PARSE_IDENT"; "JSONB_SET_LAX"
            "BIT_AND"; "BIT_OR"; "BIT_XOR"
            "MD5"; "ENCODE"; "DECODE"
            "DATE_TRUNC"; "DATE_PART"; "MAKE_DATE"; "MAKE_TIME"
            "TO_CHAR"; "TO_DATE"; "TO_TIMESTAMP"; "NOW"
            // These built-in window functions have argument-local effects;
            // anchor their resolution to pg_catalog, never to search_path UDFs.
            "ROW_NUMBER"; "RANK"; "DENSE_RANK"; "PERCENT_RANK"
            "CUME_DIST"; "NTILE"; "LAG"; "LEAD"
            "FIRST_VALUE"; "LAST_VALUE"; "NTH_VALUE"
            "COUNT"; "SUM"; "AVG"; "MIN"; "MAX"; "ARRAY_AGG"
            "STRING_AGG"; "BOOL_AND"; "BOOL_OR"; "EVERY"
            "STDDEV"; "STDDEV_POP"; "STDDEV_SAMP"
            "VARIANCE"; "VAR_POP"; "VAR_SAMP"
            "JSON_AGG"; "JSONB_AGG"; "JSON_BUILD_OBJECT"; "JSONB_BUILD_OBJECT"
            "JSON_ARRAY_LENGTH"; "JSONB_ARRAY_LENGTH"
            "JSON_EXTRACT_PATH"; "JSONB_EXTRACT_PATH"
        ]

    // PostgreSQL parses these as special SQL expressions, not overloadable
    // user-defined functions. They cannot be prefixed with pg_catalog.
    let private specialPostgresExpressions =
        set [ "COALESCE"; "NULLIF"; "GREATEST"; "LEAST" ]

    let private provePostgresFunctions (span: Span) query =
        let reject name =
            deny
                "SQL_POLICY_POSTGRES_QUERY_FUNCTION_NOT_PROVEN"
                span
                ("PostgreSQL Query with a table whitelist cannot authorize function '"
                 + name + "': SQL inside functions is invisible to table binding. "
                 + "Use a proven pg_catalog built-in or a database role restricted to authorized relations.")

        let mapExpr expression =
            match expression with
            | FunctionCall call ->
                let parts = FunctionName.parts call.Name
                let unquoted (part: IdentifierPart) =
                    not part.WasQuoted && not part.PreserveSpelling
                let functionName = FunctionName.value call.Name
                let nativeName =
                    match parts with
                    | [name] when unquoted name -> name.Value.ToUpperInvariant()
                    | [schema; name] when unquoted schema && unquoted name
                                          && String.Equals(schema.Value, "pg_catalog", StringComparison.OrdinalIgnoreCase) ->
                        name.Value.ToUpperInvariant()
                    | _ -> reject functionName
                if nativeName = "CORE_POSITION" && parts.Length = 1 && call.Arguments.Length = 2 then
                    FunctionCall { call with Name = FunctionName.create "pg_catalog.STRPOS" }
                elif Set.contains nativeName safePostgresFunctions then
                    FunctionCall { call with Name = FunctionName.create ("pg_catalog." + nativeName) }
                elif parts.Length = 1 && Set.contains nativeName specialPostgresExpressions then
                    expression
                else
                    reject functionName
            | _ -> expression

        RewriteAstTraversal.mapQueryGraphPostOrder
            ignore mapExpr ignore id query

    let apply (rowCap: RowCap) functionSafety (validated: RewriteStages.ValidatedSql) =
        RewriteResourceBudget.checkpoint ()
        let document = RewriteStages.Validated.value validated
        match document.Statement with
        | QueryStatement query ->
            let bounded = clampQueryLimit document.Span rowCap query
            let guarded =
                match functionSafety with
                | UnrestrictedFunctions -> bounded
                | ProvenPostgresFunctions -> provePostgresFunctions document.Span bounded
                | RejectOpaqueNativeFunctions provider ->
                    rejectUnprovenNativeFunctions document.Span provider bounded
            QueryStatement guarded
            |> RewritePolicy.Executable.create validated
        | _ -> invalidOp "Query policy cannot authorize a mutation statement."
