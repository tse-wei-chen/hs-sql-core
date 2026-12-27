namespace HsSqlCore.Compiler.Rewrite

open System.Globalization
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.RenderSupport

/// Explicit SQL/JSON translations for the numeric-array profile. User data
/// takes the regular parameter path. Only bounded grammar integers are inlined.
module internal OracleJsonArrays =
    let private index expr =
        match Expr.unspan expr with
        | Literal(ScalarValue.Integer n) when n >= 0L && n <= 1000000L -> n
        | _ -> raise (SqlCompilationException("Array index or range bound must be a literal integer between 0 and 1000000."))

    let private number (n: int64) = n.ToString(CultureInfo.InvariantCulture)

    let private rangeSize first stop step =
        if step = 0L then raise (SqlCompilationException("Array range step must be positive."))
        let count = if stop <= first then 0L else (stop - first - 1L) / step + 1L
        if count > 10000L then raise (SqlCompilationException("Array range exceeds 10000 elements."))
        count

    let render ctx renderExpr name args =
        let (+) (left: obj) (right: obj) = addDocument ctx left right
        let render expr : RenderSupport.SqlDocument = renderExpr expr
        // Keep projected columns out of the caller's unquoted identifier space.
        // Oracle 23.26 treats a JSON null as a numeric conversion error.
        // Keep the row and its ordinal. As in the independent JSON_TABLE
        // reference queries, this profile accepts numeric arrays with nulls.
        let elements expr path =
            "JSON_TABLE(" + render expr + ", '" + path +
            "' COLUMNS (\"_hs_i\" FOR ORDINALITY, \"_hs_v\" NUMBER PATH '$' NULL ON ERROR))"
        let items expr = elements expr "$[*]"
        let collect source order =
            "(SELECT COALESCE(JSON_ARRAYAGG(\"_hs_v\" ORDER BY " + order + " NULL ON NULL), '[]') FROM " + source + ")"
        let inOrder source = collect source "\"_hs_i\""
        let sorted source = collect source "\"_hs_v\""
        let transform expr change = "JSON_SERIALIZE(JSON_TRANSFORM(" + render expr + ", " + change + "))"
        let generate startExpr stopExpr step =
            let first, stop = index startExpr, index stopExpr
            let count = rangeSize first stop step
            if count = 0L then doc ctx "'[]'"
            else
                "(SELECT JSON_ARRAYAGG(" + number first + " + (LEVEL-1)*" + number step
                + " ORDER BY LEVEL) FROM dual CONNECT BY LEVEL <= " + number count + ")"
        match name, args with
        | "ARRAY_AGG", [value; sortKey] ->
            "JSON_ARRAYAGG(" + render value + " ORDER BY " + render sortKey + " NULL ON NULL)"
        | ("ARRAY_CONSTRUCT" | "ARRAY_CONSTRUCT_COMPACT"), values ->
            let nulls = if name = "ARRAY_CONSTRUCT" then " NULL ON NULL)" else " ABSENT ON NULL)"
            "JSON_ARRAY(" + joinDocuments ctx ", " (List.map render values) + nulls
        | ("ARRAY_APPEND" | "ARRAY_PREPEND"), [a; value] ->
            let op = if name = "ARRAY_APPEND" then "APPEND" else "PREPEND"
            let source = render a
            "JSON_SERIALIZE(JSON_TRANSFORM(" + source + ", " + op + " '$' = " + render value + "))"
        | "ARRAY_INSERT", [a; position; value] ->
            "JSON_SERIALIZE(JSON_TRANSFORM(" + render a + ", INSERT '$[" + number (index position) + "]' = " + render value + "))"
        | "ARRAY_REMOVE_AT", [a; position] ->
            transform a ("REMOVE '$[" + number (index position) + "]'")
        | "ARRAY_SLICE", [a; startExpr; stopExpr] ->
            inOrder (items a + " WHERE \"_hs_i\" > " + number (index startExpr) + " AND \"_hs_i\" <= " + number (index stopExpr))
        | "ARRAY_GENERATE_RANGE", [first; stop] -> generate first stop 1L
        | "ARRAY_GENERATE_RANGE", [first; stop; step] -> generate first stop (index step)
        | "ARRAY_CAT", [a; b] ->
            collect ("(SELECT 1 \"_hs_g\", \"_hs_l\".* FROM " + items a + " \"_hs_l\" UNION ALL SELECT 2, \"_hs_r\".* FROM " + items b + " \"_hs_r\")") "\"_hs_g\", \"_hs_i\""
        | "ARRAY_FLATTEN", [a] -> inOrder (elements a "$[*][*]")
        | "ARRAY_COMPACT", [a] -> inOrder (items a + " WHERE \"_hs_v\" IS NOT NULL")
        | "ARRAY_SORT", [a] -> sorted (items a)
        | "ARRAY_DISTINCT", [a] -> sorted ("(SELECT DISTINCT \"_hs_v\" FROM " + items a + ")")
        | "ARRAY_UNION", [a; b] ->
            sorted ("(SELECT \"_hs_v\" FROM " + items a + " UNION SELECT \"_hs_v\" FROM " + items b + ")")
        | ("ARRAY_EXCEPT" | "ARRAY_INTERSECT" | "ARRAY_OVERLAP"), [a; b] ->
            let op = if name = "ARRAY_EXCEPT" then " WHERE NOT EXISTS " else " WHERE EXISTS "
            let matches = items a + " \"_hs_l\"" + op + "(SELECT 1 FROM " + items b + " \"_hs_r\" WHERE DECODE(\"_hs_l\".\"_hs_v\",\"_hs_r\".\"_hs_v\",1,0)=1)"
            if name = "ARRAY_OVERLAP" then "(SELECT SIGN(COUNT(*)) FROM " + matches + ")"
            else inOrder matches
        | "ARRAY_COMPARE", [a; b] -> "(CASE WHEN JSON_EQUAL(" + render a + ", " + render b + ") THEN 1 ELSE 0 END)"
        | "ARRAY_SIZE", [a] -> "(SELECT COUNT(*) FROM " + items a + ")"
        | ("ARRAY_MAX" | "ARRAY_MIN"), [a] ->
            let op = if name = "ARRAY_MAX" then "MAX" else "MIN"
            "(SELECT " + op + "(\"_hs_v\") FROM " + items a + ")"
        | ("ARRAY_CONTAINS" | "ARRAY_POSITION" | "ARRAY_REMOVE"), [a; value] ->
            let source = items a + " WHERE DECODE(\"_hs_v\", " + render value + ", 1, 0)"
            match name with
            | "ARRAY_CONTAINS" -> "(SELECT SIGN(COUNT(*)) FROM " + source + "=1)"
            | "ARRAY_POSITION" -> "(SELECT MIN(\"_hs_i\")-1 FROM " + source + "=1)"
            | _ -> inOrder (source + "=0")
        | "ARRAY_TO_STRING", [a; separator] ->
            "(SELECT LISTAGG(\"_hs_v\", " + render separator + ") WITHIN GROUP (ORDER BY \"_hs_i\") FROM " + items a + ")"
        | "ARRAY_TO_OBJECT", [a] ->
            "(SELECT COALESCE(JSON_OBJECTAGG(KEY \"_hs_k\" VALUE \"_hs_v\" WITH UNIQUE KEYS), '{}') FROM JSON_TABLE(" +
            render a + ", '$[*]' COLUMNS (\"_hs_k\" VARCHAR2(128) PATH '$[0]' ERROR ON ERROR, \"_hs_v\" NUMBER PATH '$[1]' NULL ON ERROR)))"
        | _ -> raise (SqlCompilationException("Unsupported Oracle SQL/JSON array shape."))
