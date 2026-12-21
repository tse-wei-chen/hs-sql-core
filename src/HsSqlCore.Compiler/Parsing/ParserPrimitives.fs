namespace HsSqlCore.Compiler.Rewrite

open System
open System.Globalization
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlParsing
open HsSqlCore.Compiler.Rewrite.CoreModel
open HsSqlCore.Compiler.Rewrite.RewriteLexer
open HsSqlCore.Compiler.Rewrite.Typestate
open HsSqlCore.Compiler.Rewrite.SourceDialectConfig
open HsSqlCore.Compiler.Rewrite.ParserState

/// Token-level grammar, identifier parsing and source diagnostics.
/// Cursor operations remain independent of recursive SQL traversal.
module internal ParserPrimitives =

    let parsedSpan start (cursor: Cursor) =
        { Start = start
          Length = max 0 (cursor.Current.Start - start) }

    let markExpr start cursor expression =
        expression |> Expr.withSpan (parsedSpan start cursor)

    let sourceDialectName = function
        | SourceDialect.PostgreSql -> "Postgres"
        | SourceDialect.MySql -> "MySQL"
        | SourceDialect.SqlServer -> "MsSqlServer"
        | SourceDialect.SQLite -> "Sqlite"
        | SourceDialect.Oracle -> "Oracle"
        | SourceDialect.Firebird -> "Firebird"

    let sourceDialectToolType = function
        | SourceDialect.PostgreSql -> SqlAgentToolType.Postgres
        | SourceDialect.MySql -> SqlAgentToolType.MySQL
        | SourceDialect.SqlServer -> SqlAgentToolType.MsSqlServer
        | SourceDialect.SQLite -> SqlAgentToolType.Sqlite
        | SourceDialect.Oracle -> SqlAgentToolType.Oracle
        | SourceDialect.Firebird -> SqlAgentToolType.Firebird

    let sourceRowLimitGrammar (cursor: Cursor) =
        (SqlSourceDialectGrammarRules.For(sourceDialectToolType cursor.Dialect)).RowLimit

    let tokenDiagnostic code stage category (token: Token) message =
        let span = SqlDiagnosticSpan(token.Start, max token.Length 1)
        SqlDiagnostic(code, stage, category, message, span)

    let typedTemporalSourceError (cursor: Cursor) spelling : 'T =
        let token = cursor.Current
        let finish = token.Start + max token.Length 1
        let message =
            "Typed temporal literal " + spelling
            + " is not valid for source dialect " + sourceDialectName cursor.Dialect
            + " in the Core source profile. Position "
            + string token.Start + ", span ["
            + string token.Start + ".." + string finish + ")."
        raise (
            SqlParseException(
                message,
                tokenDiagnostic
                    "SQL_SOURCE_DIALECT_SYNTAX"
                    SqlDiagnosticStage.SourceValidation
                    SqlDiagnosticCategory.DialectSyntax
                    token
                    message))

    let fail (token: Token) (message: string) : 'T =
        let detail = message + " at offset " + string token.Start + "."
        raise (
            SqlParseException(
                detail,
                tokenDiagnostic
                    "SQL_PARSE_GRAMMAR"
                    SqlDiagnosticStage.Parse
                    SqlDiagnosticCategory.Syntax
                    token
                    detail))

    let sourceCapabilityMessage =
        RewriteCapabilityProvenance.sourceMessage "the source parser"

    let requireSourceCapability (token: Token) = function
        | ProvenCapability -> ()
        | RejectedCapability rejection ->
            let message = sourceCapabilityMessage rejection
            raise (
                SqlCompilationException(
                    message,
                    tokenDiagnostic
                        "SQL_SOURCE_CAPABILITY_REJECTED"
                        SqlDiagnosticStage.SourceValidation
                        SqlDiagnosticCategory.Capability
                        token
                        message))

    let requireSourceParseCapability (token: Token) = function
        | ProvenCapability -> ()
        | RejectedCapability rejection ->
            let message = sourceCapabilityMessage rejection
            let finish = token.Start + max token.Length 1
            let detail =
                message
                + " Position "
                + string token.Start
                + ", span ["
                + string token.Start
                + ".."
                + string finish
                + ")."
            raise (
                SqlParseException(
                    detail,
                    tokenDiagnostic
                        "SQL_SOURCE_CAPABILITY_REJECTED"
                        SqlDiagnosticStage.SourceValidation
                        SqlDiagnosticCategory.Capability
                        token
                        detail))

    let isKeyword keyword (token: Token) =
        match token.Kind with Keyword value -> value = keyword | _ -> false
    let isSymbol symbol (token: Token) =
        match token.Kind with Symbol value -> value = symbol | _ -> false
    let isOperator operator (token: Token) =
        match token.Kind with Operator value -> value = operator | _ -> false

    let private isUnquotedIdentifierText expected (token: Token) =
        match token.Kind with
        | Identifier(value, false) -> value.Equals(expected, StringComparison.OrdinalIgnoreCase)
        | _ -> false

    let isMySqlRegexOperator token =
        isUnquotedIdentifierText "REGEXP" token
        || isUnquotedIdentifierText "RLIKE" token

    let requireMySqlJsonArrowSourceDialect (cursor: Cursor) (token: Token) (spelling: string) =
        if cursor.Dialect <> SourceDialect.MySql then
            let finish = token.Start + max token.Length 1
            let message =
                "MySQL JSON " + spelling
                + " syntax is not valid for source dialect "
                + sourceDialectName cursor.Dialect
                + " in the Core source profile. Position "
                + string token.Start
                + ", span ["
                + string token.Start
                + ".."
                + string finish
                + ")."
            raise (
                SqlParseException(
                    message,
                    tokenDiagnostic
                        "SQL_SOURCE_DIALECT_SYNTAX"
                        SqlDiagnosticStage.SourceValidation
                        SqlDiagnosticCategory.DialectSyntax
                        token
                        message))

    let rejectSourceParseCapability (token: Token) message =
        requireSourceParseCapability
            token
            (RejectedCapability(
                CapabilityRejection.create CapabilitySide.SourceCapability message))

    let requireRegexSourceDialect
        (cursor: Cursor)
        (token: Token)
        (expectedDialect: SourceDialect)
        (spelling: string) =
        if cursor.Dialect <> expectedDialect then
            let finish = token.Start + max token.Length 1
            let message =
                spelling
                + " regular-expression syntax is not valid for source dialect "
                + sourceDialectName cursor.Dialect
                + " in the Core source profile. Position "
                + string token.Start
                + ", span ["
                + string token.Start
                + ".."
                + string finish
                + ")."
            raise (
                SqlParseException(
                    message,
                    tokenDiagnostic
                        "SQL_SOURCE_DIALECT_SYNTAX"
                        SqlDiagnosticStage.SourceValidation
                        SqlDiagnosticCategory.DialectSyntax
                        token
                        message))

    let acceptKeyword keyword (cursor: Cursor) =
        if isKeyword keyword cursor.Current then cursor.Advance(); true else false
    let acceptSymbol symbol (cursor: Cursor) =
        if isSymbol symbol cursor.Current then cursor.Advance(); true else false
    let acceptOperator operator (cursor: Cursor) =
        if isOperator operator cursor.Current then cursor.Advance(); true else false
    let expectKeyword keyword cursor =
        if not (acceptKeyword keyword cursor) then fail cursor.Current ("Expected " + keyword)
    let expectSymbol symbol cursor =
        if not (acceptSymbol symbol cursor) then fail cursor.Current ("Expected '" + string symbol + "'")
    let expectOperator operator cursor =
        if not (acceptOperator operator cursor) then fail cursor.Current ("Expected operator '" + operator + "'")

    let private contextualIdentifierKeywords =
        set [
            "FETCH"; "KEY"; "DATE"; "TIME"; "TIMESTAMP"; "ZONE"; "CONFLICT"; "EXCLUDED"; "PERCENT"
            "DELETE"; "UPDATE"; "INSERT"; "VALUES"; "ESCAPE"; "NOTHING"; "NEXT"; "TIES"
            "WITHIN"; "WITHOUT"; "TOP"; "DUPLICATE"; "MATCHING"; "MATCHED"; "MERGE"; "SEPARATOR"
        ]

    let isContextualIdentifierKeyword value =
        Set.contains value contextualIdentifierKeywords

    let private asRequiredAliasKeywords =
        set [ "DEFAULT"; "DO"; "INTO"; "ONLY"; "RETURNING" ]

    let isAliasKeyword value =
        isContextualIdentifierKeyword value || Set.contains value asRequiredAliasKeywords

    let private partFromToken token =
        match token.Kind with
        | Identifier(value, quoted) ->
            { Value = value; WasQuoted = quoted; PreserveSpelling = false; Span = { Start = token.Start; Length = token.Length } }
        | Keyword value when isContextualIdentifierKeyword value ->
            { Value = value; WasQuoted = false; PreserveSpelling = false; Span = { Start = token.Start; Length = token.Length } }
        | _ -> fail token "Expected identifier"

    let identifierPart (cursor: Cursor) = cursor.Take() |> partFromToken

    let private aliasPartFromToken token =
        match token.Kind with
        | Identifier(value, quoted) ->
            { Value = value; WasQuoted = quoted; PreserveSpelling = false; Span = { Start = token.Start; Length = token.Length } }
        | Keyword value when isAliasKeyword value ->
            { Value = value; WasQuoted = false; PreserveSpelling = false; Span = { Start = token.Start; Length = token.Length } }
        | _ -> fail token "Expected alias"

    let aliasIdentifierPart (cursor: Cursor) = cursor.Take() |> aliasPartFromToken

    let keywordOrIdentifierText (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | Identifier(value, _) | Keyword value -> value
        | _ -> fail token "Expected identifier or keyword"

    let identifier (cursor: Cursor) : Identifier =
        let parts = ResizeArray<IdentifierPart>()
        parts.Add(identifierPart cursor)
        let mutable scanning = true
        while scanning && acceptSymbol '.' cursor do
            match cursor.Current.Kind with
            | Identifier _ -> parts.Add(identifierPart cursor)
            | Keyword value when isContextualIdentifierKeyword value -> parts.Add(identifierPart cursor)
            | _ -> scanning <- false; fail cursor.Current "Expected identifier after '.'"
        Identifier.create (parts |> Seq.toList)

    let singlePartIdentifier (part: IdentifierPart) = Identifier.create [ part ]

    let functionName (identifier: Identifier) : FunctionName =
        FunctionName.ofIdentifier identifier

    let parseNonNegativeRowCount context (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | IntegerLiteral value when value >= 0L && value <= int64 Int32.MaxValue -> NonNegativeRowCount.create (int value)
        | _ -> fail token (context + " requires a non-negative integer")

    let parsePositiveRowCount context (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | IntegerLiteral value when value > 0L && value <= int64 Int32.MaxValue -> PositiveRowCount.create (int value)
        | _ -> fail token (context + " requires an integer greater than zero")

    let parseNonNegativePercentage context (cursor: Cursor) =
        let token = cursor.Take()
        match token.Kind with
        | IntegerLiteral value when value >= 0L ->
            NonNegativePercentage.create (decimal value)
        | DecimalLiteral value when value >= 0M ->
            NonNegativePercentage.create value
        | _ ->
            fail token (context + " requires a non-negative numeric literal")
