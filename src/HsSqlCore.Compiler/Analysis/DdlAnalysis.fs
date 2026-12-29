namespace HsSqlCore.Compiler.Rewrite

open System
open System.Collections.Generic
open HsSqlCore.Compiler.Catalog
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Script
open HsSqlCore.Compiler.Rewrite.RewriteSchemaAnalyzer
open HsSqlCore.Compiler.Rewrite.RewriteViewJoinProof

open HsSqlCore.Compiler.Rewrite.DdlAnalysisOutcomes
open HsSqlCore.Compiler.Rewrite.DdlNameResolution

module internal DdlAnalysis =

    type private BatchIndexResolution =
        | BatchIndexFound of SqlCatalogQualifiedName * string
        | BatchIndexAbsent
        | BatchIndexInvalid of string
        | BatchIndexUnproven of string

    let private changedColumn (syntax: SqlScriptStatementSyntax) name column operation =
        SqlCatalogChange(name, operation, SqlCatalogKnowledge.Known, syntax.Span, column)

    let private changedConstraintExact (syntax: SqlScriptStatementSyntax)
                                       (name: SqlCatalogQualifiedName) constraintName =
        SqlCatalogChange(
            name.DisplayName, SqlCatalogOperation.DropConstraint,
            SqlCatalogKnowledge.Known, syntax.Span, null, name, constraintName)

    let private changedColumnExact (syntax: SqlScriptStatementSyntax)
                                   (name: SqlCatalogQualifiedName) column operation =
        SqlCatalogChange(
            name.DisplayName, operation, SqlCatalogKnowledge.Known,
            syntax.Span, column, name)

    let analyze sourceDialect (sourceProfile: SqlProviderCapabilityProfile | null)
                           (scope: RewriteCatalogSchemaResolution.SchemaScope)
                           (state: SqlCatalogState) (syntax: SqlScriptStatementSyntax) =
        let tokens =
            RewriteResourceBudget.withStage "SchemaLexical" SqlDiagnosticStage.Lexical (fun () ->
                SourceFrontend.tokenizeSourceValidated RewriteLexer.IncludeEnd syntax.Text sourceDialect sourceProfile)
        let parsed =
            RewriteResourceBudget.withStage "SchemaParsing" SqlDiagnosticStage.Parse (fun () ->
                RewriteSchemaAnalyzer.parseForWith sourceDialect sourceProfile tokens)
        let fail message = DdlAnalysisOutcomes.fail state syntax message
        let partial (name: SqlCatalogQualifiedName) operation =
            let next = RewriteCatalogModel.unknownTable state name
            SqlStatementAnalysisStatus.PartiallyAnalyzed, SqlCatalogKnowledge.Unknown,
            next, [changed syntax name.DisplayName operation SqlCatalogKnowledge.Unknown], []
        let noChange =
            SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
            state, ([]: SqlCatalogChange list), ([]: SqlDiagnostic list)
        let exact name operation next = DdlAnalysisOutcomes.exact syntax name operation next
        let dependencyUnproven message = DdlAnalysisOutcomes.dependencyUnproven state syntax message
        let unsupportedDeclaredScope =
            sourceDialect = SqlAgentToolType.Postgres
            && (match scope with
                | RewriteCatalogSchemaResolution.Unproven ->
                    not (isNull sourceProfile)
                    && not (isNull ((nonNull sourceProfile).GetSessionSetting("SEARCH_PATH")))
                | _ -> false)
        let resolve = RewriteCatalogSchemaResolution.resolve scope
        let struct (rawUnqualified, rawSystemName) = DdlNameResolution.rawNameFacts parsed
        let parsed =
            match parsed with
            | Recognized operation ->
                Recognized(DdlNameResolution.resolveOperation sourceDialect sourceProfile scope operation)
            | other -> other

        let possiblySameIndexSchema = DdlNameResolution.possiblySameIndexSchema sourceDialect
        let ambiguousIndexSchema = DdlNameResolution.ambiguousIndexSchema sourceDialect
        match parsed with
        | Recognized (DropTableBatch _ | DropViewBatch _) when
            rawUnqualified &&
            not (match scope with
                 | RewriteCatalogSchemaResolution.SingleSchema _ ->
                     RewriteCatalogSchemaResolution.canProject scope state
                 | _ -> false) ->
            dependencyUnproven "Batch DROP TABLE requires a proven single search_path for unqualified members."
        | Recognized operation when
            unsupportedDeclaredScope && rawUnqualified ->
            dependencyUnproven "Declared PostgreSQL SEARCH_PATH is outside the supported single ordinary ASCII schema proof."
        | Recognized operation when
            rawSystemName &&
            (match scope with
             | RewriteCatalogSchemaResolution.SingleSchema _ -> true
             | _ -> false) ->
            dependencyUnproven "PostgreSQL pg_catalog/pg_temp implicit name resolution is not proven by a single user schema."
        | Recognized operation when
            (match scope with
             | RewriteCatalogSchemaResolution.SingleSchema _
             | RewriteCatalogSchemaResolution.SingleDatabase _ ->
                 not (RewriteCatalogSchemaResolution.canProject scope state)
                 && (referencedTableName operation
                     |> Option.exists (fun n -> n.Parts.Count = 2))
             | _ -> false) ->
            dependencyUnproven "Declared schema cannot be applied to a Catalog containing unqualified or system-schema identities."
        | Recognized operation when
            referencedTableName operation
            |> Option.exists (RewriteCatalogModel.hasUnqualifiedScopeConflict state) ->
            dependencyUnproven
                "Default schema/search_path is not modeled; unqualified table name may resolve to an existing qualified table."
        | Recognized _ when
            RewriteCatalogIdentifierProof.mode sourceDialect sourceProfile =
                RewriteCatalogIdentifierProof.FoldAscii
            && not (RewriteCatalogIdentifierProof.isAsciiSql syntax.Text) ->
            dependencyUnproven "Identifier names outside the ASCII-safe provider proof subset cannot establish a known DDL Catalog."
        | Invalid message -> fail message
        | Unsupported ->
            let unknown = RewriteCatalogModel.taintAll state
            let error =
                ScriptDiagnostics.diagnostic syntax "SQL_SCHEMA_UNSUPPORTED_STATEMENT"
                    SqlDiagnosticCategory.Capability
                    "Source dialect DDL is outside the statically proven TABLE subset; catalog facts are invalidated."
            SqlStatementAnalysisStatus.Unsupported, SqlCatalogKnowledge.Unknown,
            unknown, [changed syntax "*" SqlCatalogOperation.Indeterminate SqlCatalogKnowledge.Unknown], [error]
        | Recognized (Recreate(name, columns, constraints)) ->
            // Firebird RECREATE must not be modeled as two independent
            // statements: all preconditions are checked over the existing
            // immutable Catalog before publishing one replacement state.
            if sourceDialect <> SqlAgentToolType.Firebird
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Firebird RECREATE TABLE requires a complete known Catalog."
            elif RewriteCatalogModel.lookupView state name |> Option.isSome then
                fail ("RECREATE TABLE " + name.DisplayName +
                      " names an existing View, not a table.")
            else
                let present = RewriteCatalogModel.lookup state name
                let blockers =
                    if present.IsNone then RewriteSchemaDependencies.Proven
                    elif not (RewriteCatalogModel.dependentViews
                                  state (Set.singleton name.Key)).IsEmpty then
                        RewriteSchemaDependencies.Invalid
                            ("RECREATE TABLE " + name.DisplayName +
                             " is blocked by dependent Views.")
                    else
                        RewriteSchemaDependencies.canDropTable state name
                match blockers with
                | RewriteSchemaDependencies.Invalid message -> fail message
                | RewriteSchemaDependencies.Unproven message -> dependencyUnproven message
                | RewriteSchemaDependencies.Proven ->
                    // Validate the new definition against the staged
                    // dropped table, so stale key/index facts never survive.
                    let withoutOld = RewriteCatalogModel.dropKnown state name
                    match RewriteSchemaDependencies.validateCreate
                              sourceDialect sourceProfile withoutOld name columns constraints with
                    | RewriteSchemaDependencies.Invalid message -> fail message
                    | RewriteSchemaDependencies.Unproven message -> dependencyUnproven message
                    | RewriteSchemaDependencies.Proven ->
                        let next =
                            RewriteCatalogModel.knownTableWithConstraints
                                withoutOld name columns constraints
                        let dropped =
                            if present.IsSome then
                                [changedExact syntax name SqlCatalogOperation.DropTable
                                    SqlCatalogKnowledge.Known]
                            else []
                        let created =
                            changedExact syntax name SqlCatalogOperation.CreateTable
                                SqlCatalogKnowledge.Known
                        SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                        next, dropped @ [created], ([]: SqlDiagnostic list)
        | Recognized (Create(name, _, _, ifNotExists)) when
            RewriteCatalogModel.lookupView state name |> Option.isSome ->
            // PostgreSQL Views and tables are relation-kind siblings.
            if ifNotExists then noChange
            else fail ("CREATE TABLE " + name.DisplayName +
                       " conflicts with a known View relation.")
        | Recognized (Create(name, columns, constraints, ifNotExists)) ->
            // PostgreSQL tables and indexes share the schema-local
            // relation namespace. A virtual Catalog that knows an index
            // with this name cannot simultaneously prove a new table.
            // Unknown owner schema requires an Unproven result, not a
            // confident declaration of a conflicting physical relation.
            let existingIndexOwner =
                if sourceDialect = SqlAgentToolType.Postgres then
                    state.Tables
                    |> Seq.tryFind (fun owner ->
                        possiblySameIndexSchema name owner.QualifiedName
                        && (owner.Indexes |> Seq.exists (fun idx ->
                            String.Equals(idx.Name, relationName name, StringComparison.Ordinal))))
                else None
            match existingIndexOwner with
            | Some owner when ambiguousIndexSchema name owner.QualifiedName ->
                dependencyUnproven "Index owner schema is not proven; CREATE TABLE may collide with an existing index relation."
            | Some _ when ifNotExists ->
                // PostgreSQL IF NOT EXISTS skips creation if *any*
                // relation (not only a table) has the requested name.
                noChange
            | Some _ ->
                fail ("CREATE TABLE " + name.DisplayName + " conflicts with a known index relation in its schema.")
            | None ->
                match RewriteCatalogModel.lookup state name with
                | Some existing when existing.Knowledge = SqlCatalogKnowledge.Known && ifNotExists ->
                    noChange
                | Some existing when existing.Knowledge = SqlCatalogKnowledge.Known ->
                    fail ("CREATE TABLE " + name.DisplayName + " already exists in the known catalog.")
                | _ when RewriteCatalogModel.isKnownAbsent state name ->
                    match RewriteSchemaDependencies.validateCreate sourceDialect sourceProfile state name columns constraints with
                    | RewriteSchemaDependencies.Proven ->
                        RewriteCatalogModel.knownTableWithConstraints state name columns constraints
                        |> exact name SqlCatalogOperation.CreateTable
                    | RewriteSchemaDependencies.Invalid message -> fail message
                    | RewriteSchemaDependencies.Unproven message -> dependencyUnproven message
                | _ -> partial name SqlCatalogOperation.CreateTable
        | Recognized (CreateView(view, sources, projection, joins, predicate,
                                 mode, outputHeader)) ->
            DdlViewAnalysis.analyze sourceDialect state syntax view sources projection joins predicate mode outputHeader
        | Recognized (DropViewBatch(views, conditional, mode)) ->
            // PostgreSQL multi-view DROP validates the complete set using
            // the ORIGINAL immutable Catalog. Treat a batch-internal view
            // dependency as satisfied under RESTRICT, but not an external one.
            let duplicate =
                (views |> List.distinctBy (fun name -> name.Key) |> List.length)
                <> List.length views
            let complete =
                sourceDialect = SqlAgentToolType.Postgres
                && state.Knowledge = SqlCatalogKnowledge.Known
            let missing =
                views |> List.filter (fun name ->
                    (RewriteCatalogModel.lookupView state name).IsNone)
            let wrongTable =
                views |> List.tryFind (fun name ->
                    RewriteCatalogModel.lookup state name |> Option.isSome)
            let knownIndex =
                missing |> List.tryFind (fun name ->
                    state.Tables |> Seq.exists (fun owner ->
                        possiblySameIndexSchema name owner.QualifiedName
                        && owner.QualifiedName.Parts.Count = 2
                        && (owner.Indexes |> Seq.exists (fun idx ->
                            String.Equals(idx.Name, relationName name,
                                          StringComparison.Ordinal))
                            || (owner.Constraints |> Seq.exists (fun key ->
                                (key.Kind = SqlCatalogConstraintKind.PrimaryKey
                                 || key.Kind = SqlCatalogConstraintKind.Unique)
                                && not (String.IsNullOrWhiteSpace key.Name)
                                && String.Equals(key.Name, relationName name,
                                                 StringComparison.Ordinal))))))
            let potentialImplicit =
                missing |> List.exists (fun name ->
                    state.Tables |> Seq.exists (fun owner ->
                        possiblySameIndexSchema name owner.QualifiedName
                        && (owner.Constraints |> Seq.exists (fun key ->
                            key.Kind = SqlCatalogConstraintKind.PrimaryKey
                            || key.Kind = SqlCatalogConstraintKind.Unique))))
            let unknownOwner =
                views |> List.exists (fun name ->
                    name.Parts.Count <> 2
                    || (state.Views |> Seq.exists (fun owner ->
                        owner.QualifiedName.Parts.Count = 1
                        && String.Equals(relationName owner.QualifiedName,
                                         relationName name, StringComparison.Ordinal)))
                    || (state.Tables |> Seq.exists (fun owner ->
                        owner.QualifiedName.Parts.Count = 1
                        && (String.Equals(relationName owner.QualifiedName,
                                          relationName name, StringComparison.Ordinal)
                            || (owner.Indexes |> Seq.exists (fun idx ->
                                String.Equals(idx.Name, relationName name,
                                              StringComparison.Ordinal)))))))
            if not complete then
                dependencyUnproven "Multi-view DROP requires a complete known PostgreSQL Catalog."
            elif duplicate then
                fail "DROP VIEW batch contains duplicate physical view identities."
            elif unknownOwner then
                dependencyUnproven "Multi-view DROP requires proven schema ownership for all relation names."
            elif wrongTable.IsSome then
                fail ("DROP VIEW batch refers to a known table, not a View: " +
                      (Option.get wrongTable).DisplayName)
            elif knownIndex.IsSome then
                fail ("DROP VIEW batch refers to a known index, not a View: " +
                      (Option.get knownIndex).DisplayName)
            elif potentialImplicit then
                dependencyUnproven "Unmodeled implicit key indexes prevent a proven batch View absence."
            elif not conditional && not missing.IsEmpty then
                fail ("DROP VIEW " + missing.Head.DisplayName + " does not exist.")
            else
                let requested =
                    views |> List.choose (fun name ->
                        RewriteCatalogModel.lookupView state name)
                let requestedKeys =
                    requested |> List.map (fun view -> view.QualifiedName.Key)
                    |> Set.ofList
                let closure =
                    RewriteCatalogModel.dependentViews state requestedKeys
                    |> List.filter (fun dependent ->
                        not (Set.contains dependent.QualifiedName.Key requestedKeys))
                if mode = Restrict && not closure.IsEmpty then
                    fail "DROP VIEW batch has external dependent Views under RESTRICT."
                else
                    let removal =
                        requested @ (if mode = Cascade then closure else [])
                    let next =
                        removal
                        |> List.map (fun view -> view.QualifiedName.Key)
                        |> Set.ofList
                        |> RewriteCatalogModel.dropViews state
                    let deltas =
                        removal |> List.map (fun view ->
                            changedExact syntax view.QualifiedName
                                SqlCatalogOperation.DropView SqlCatalogKnowledge.Known)
                    SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                    next, deltas, ([]: SqlDiagnostic list)
        | Recognized (DropView(view, conditional, mode)) ->
            if sourceDialect <> SqlAgentToolType.Postgres
               || state.Knowledge <> SqlCatalogKnowledge.Known then
                dependencyUnproven "DROP VIEW requires a complete PostgreSQL Catalog."
            elif view.Parts.Count <> 2 then
                dependencyUnproven "DROP VIEW requires a proven physical schema."
            elif RewriteCatalogModel.lookup state view |> Option.isSome then
                fail ("DROP VIEW " + view.DisplayName + " refers to a known table.")
            elif state.Tables |> Seq.exists (fun owner ->
                possiblySameIndexSchema view owner.QualifiedName
                && ((owner.Indexes |> Seq.exists (fun index ->
                    String.Equals(index.Name, relationName view, StringComparison.Ordinal)))
                    || (owner.Constraints |> Seq.exists (fun constraintInfo ->
                        (constraintInfo.Kind = SqlCatalogConstraintKind.PrimaryKey
                         || constraintInfo.Kind = SqlCatalogConstraintKind.Unique)
                        && not (String.IsNullOrWhiteSpace constraintInfo.Name)
                        && String.Equals(constraintInfo.Name, relationName view,
                                         StringComparison.Ordinal))))) then
                fail ("DROP VIEW " + view.DisplayName + " refers to a known index.")
            elif (RewriteCatalogModel.lookupView state view |> Option.isNone)
                 && (state.Tables |> Seq.exists (fun owner ->
                     possiblySameIndexSchema view owner.QualifiedName
                     && (owner.Constraints |> Seq.exists (fun c ->
                         c.Kind = SqlCatalogConstraintKind.PrimaryKey
                         || c.Kind = SqlCatalogConstraintKind.Unique)))) then
                // Unknown names of implicit key-backed indexes may identify
                // a relation of the wrong kind. IF EXISTS cannot prove the
                // physical absence of this View name in that situation.
                dependencyUnproven "Implicit constraint-backed index names prevent a proven DROP VIEW absence."
            else
                match RewriteCatalogModel.lookupView state view with
                | None when conditional -> noChange
                | None -> fail ("DROP VIEW " + view.DisplayName + " does not exist.")
                | Some _ ->
                    let dependencies =
                        RewriteCatalogModel.dependentViews state (Set.singleton view.Key)
                    if mode = Restrict && not dependencies.IsEmpty then
                        fail ("DROP VIEW " + view.DisplayName +
                              " has dependent views under RESTRICT.")
                    else
                        let dropped =
                            view :: (dependencies |> List.map (fun d -> d.QualifiedName))
                        let next =
                            dropped
                            |> List.map (fun name -> name.Key)
                            |> Set.ofList
                            |> RewriteCatalogModel.dropViews state
                        let changes =
                            dropped |> List.map (fun name ->
                                changedExact syntax name SqlCatalogOperation.DropView
                                    SqlCatalogKnowledge.Known)
                        SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                        next, changes, ([]: SqlDiagnostic list)
        | Recognized (DropTableBatch(names, conditional, mode)) ->
            // Batch names are fully parsed and scope-resolved before this
            // branch. Examine every target against the same ORIGINAL
            // Catalog; independent single-table DROP validations would
            // incorrectly block an FK between two tables dropped together.
            let distinctNames =
                names |> List.distinctBy (fun name -> name.Key)
            let duplicate = distinctNames.Length <> names.Length
            let ambiguousOwner =
                (state.Tables |> Seq.exists (fun owner ->
                    owner.QualifiedName.Parts.Count = 1
                    && (names |> List.exists (fun name ->
                        String.Equals(
                            relationName name,
                            relationName owner.QualifiedName,
                            StringComparison.Ordinal)))))
                || (state.Views |> Seq.exists (fun view ->
                    view.QualifiedName.Parts.Count = 1
                    && (names |> List.exists (fun name ->
                        String.Equals(relationName name,
                                      relationName view.QualifiedName, StringComparison.Ordinal)))))
            if sourceDialect <> SqlAgentToolType.Postgres
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun table ->
                   table.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Batch DROP TABLE requires a complete known PostgreSQL Catalog."
            elif ambiguousOwner then
                dependencyUnproven "Unqualified Catalog identities may shadow schema-qualified DROP TABLE targets."
            elif duplicate then
                fail "DROP TABLE batch contains duplicate physical table identities."
            else
                let existing =
                    names |> List.choose (fun name ->
                        match RewriteCatalogModel.lookup state name with
                        | Some _ -> Some name
                        | None -> None)
                let missing =
                    names |> List.tryFind (fun name ->
                        (RewriteCatalogModel.lookup state name).IsNone)
                let sameSchema (left: SqlCatalogQualifiedName)
                               (right: SqlCatalogQualifiedName) =
                    left.Parts.Count = 2
                    && right.Parts.Count = 2
                    && String.Equals(left.Parts[0], right.Parts[0], StringComparison.Ordinal)
                let wrongKind =
                    names |> List.tryFind (fun name ->
                        (RewriteCatalogModel.lookup state name).IsNone
                        && (RewriteCatalogModel.lookupView state name |> Option.isSome
                            || (state.Tables |> Seq.exists (fun owner ->
                            sameSchema name owner.QualifiedName
                            && (owner.Indexes |> Seq.exists (fun index ->
                                String.Equals(index.Name, relationName name,
                                              StringComparison.Ordinal)))))))
                // Build the entire inbound FK dependency graph from the
                // original immutable Catalog. Nothing is changed until all
                // table identities and external constraints are proven.
                let targets =
                    names |> List.map (fun name -> name.Key) |> Set.ofList
                let externalForeignKeys =
                    existing |> List.collect (fun target ->
                        RewriteCatalogModel.inboundForeignKeys state target
                        |> Seq.filter (fun (owner, _) ->
                            not (Set.contains owner.QualifiedName.Key targets))
                        |> Seq.toList)
                let unnamed =
                    externalForeignKeys
                    |> List.tryFind (fun (_, fk) ->
                        String.IsNullOrWhiteSpace fk.Name)
                let dependentViews =
                    RewriteCatalogModel.dependentViews state targets
                match wrongKind, missing, externalForeignKeys, unnamed with
                | Some name, _, _, _ ->
                    fail ("DROP TABLE " + name.DisplayName +
                          " names a tracked index relation, not a table.")
                | None, Some name, _, _ when not conditional ->
                    fail ("DROP TABLE " + name.DisplayName +
                          " does not exist in the known Catalog.")
                | None, _, _, _ when mode = Restrict && not dependentViews.IsEmpty ->
                    fail "DROP TABLE batch is blocked by dependent Views under RESTRICT."
                | None, _, (dependent, _)::_, _ when mode = Restrict ->
                    fail ("DROP TABLE batch is blocked by a FOREIGN KEY in non-batch table '" +
                          dependent.Name + "'.")
                | None, _, _, Some(dependent, _) ->
                    dependencyUnproven
                        ("CASCADE cannot prove the physical name of an unnamed FOREIGN KEY on '" +
                         dependent.Name + "'.")
                | _ ->
                    // CASCADE removes the specified tables and precisely
                    // the named FKs referencing them on surviving tables.
                    // Referencing tables and unrelated constraints survive.
                    let afterDrop =
                        existing |> List.fold (fun catalog name ->
                            RewriteCatalogModel.dropKnown catalog name) state
                    let next =
                        externalForeignKeys |> List.fold (fun catalog (owner, fk) ->
                            let current =
                                RewriteCatalogModel.lookup catalog owner.QualifiedName
                                |> Option.get
                            let retained =
                                current.Constraints |> Seq.filter (fun item ->
                                    not (item.Kind = SqlCatalogConstraintKind.ForeignKey
                                         && String.Equals(item.Name, fk.Name,
                                                          StringComparison.Ordinal)))
                            RewriteCatalogModel.withConstraints catalog owner.QualifiedName retained
                        ) afterDrop
                    let nextWithViews =
                        dependentViews
                        |> List.map (fun view -> view.QualifiedName.Key)
                        |> Set.ofList
                        |> RewriteCatalogModel.dropViews next
                    let tableDeltas =
                        existing |> List.map (fun name ->
                            changedExact syntax name SqlCatalogOperation.DropTable
                                SqlCatalogKnowledge.Known)
                    let constraintDeltas =
                        externalForeignKeys |> List.map (fun (owner, fk) ->
                            changedConstraintExact syntax owner.QualifiedName fk.Name)
                    let viewDeltas =
                        dependentViews |> List.map (fun view ->
                            changedExact syntax view.QualifiedName SqlCatalogOperation.DropView
                                SqlCatalogKnowledge.Known)
                    SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                    nextWithViews, tableDeltas @ constraintDeltas @ viewDeltas,
                    ([]: SqlDiagnostic list)
        | Recognized (Truncate name) ->
            // Preserve columns, indexes, and view bindings. Neither row count
            // nor trigger, partition or identity effects are Catalog facts.
            if RewriteCatalogModel.lookupView state name |> Option.isSome then
                fail ("TRUNCATE TABLE " + name.DisplayName + " names a known View.")
            elif RewriteCatalogModel.isKnownAbsent state name then
                fail ("TRUNCATE TABLE " + name.DisplayName + " does not exist in the known Catalog.")
            elif RewriteCatalogModel.inboundForeignKeys state name
                 |> Seq.exists (fun (owner, _) -> owner.QualifiedName.Key <> name.Key) then
                fail ("TRUNCATE TABLE " + name.DisplayName + " is blocked by a referencing FOREIGN KEY.")
            else
                match RewriteCatalogModel.lookup state name with
                | Some table when table.Knowledge = SqlCatalogKnowledge.Known && state.IsClosedWorld ->
                    exact name SqlCatalogOperation.TruncateTable state
                | _ ->
                    SqlStatementAnalysisStatus.PartiallyAnalyzed, SqlCatalogKnowledge.Unknown,
                    state, [changed syntax name.DisplayName SqlCatalogOperation.TruncateTable SqlCatalogKnowledge.Unknown], []
        | Recognized (Drop(name, _)) when
            RewriteCatalogModel.lookupView state name |> Option.isSome ->
            fail ("DROP TABLE " + name.DisplayName + " names a known View, not a table.")
        | Recognized (Drop(name, ifExists)) ->
            match RewriteCatalogModel.lookup state name with
            | Some existing when existing.Knowledge = SqlCatalogKnowledge.Known ->
                let dependents =
                    RewriteCatalogModel.dependentViews state (Set.singleton name.Key)
                if not dependents.IsEmpty then
                    fail ("DROP TABLE " + name.DisplayName +
                          " is blocked by dependent Views under RESTRICT.")
                else
                    match RewriteSchemaDependencies.canDropTable state name with
                    | RewriteSchemaDependencies.Proven ->
                        RewriteCatalogModel.dropKnown state name
                        |> exact name SqlCatalogOperation.DropTable
                    | RewriteSchemaDependencies.Invalid message -> fail message
                    | RewriteSchemaDependencies.Unproven message -> dependencyUnproven message
            | _ when RewriteCatalogModel.isKnownAbsent state name && ifExists ->
                noChange
            | _ when RewriteCatalogModel.isKnownAbsent state name ->
                fail ("DROP TABLE " + name.DisplayName + " does not exist in the known catalog.")
            | _ -> partial name SqlCatalogOperation.DropTable
        | Recognized (CreateJsonMultivalueIndex(tableName, _, _, _, _)) ->
            // The virtual catalog does not represent a nested JSON key.
            partial tableName SqlCatalogOperation.CreateIndex
        | Recognized (CreateIndex(tableName, _, _, true))
            when sourceDialect = SqlAgentToolType.Sqlite
                 && (tableName.Parts.Count <> 1
                     || (state.Tables |> Seq.exists (fun table ->
                         table.QualifiedName.Parts.Count <> 1))
                     || (state.Views |> Seq.exists (fun view ->
                         view.QualifiedName.Parts.Count <> 1))) ->
            // Attached databases are not modeled as independent index namespaces.
            dependencyUnproven "SQLite conditional index requires a proven unqualified database namespace."
        | Recognized (CreateIndex(tableName, indexName, members, conditional)) ->
            match RewriteCatalogModel.lookup state tableName with
            | Some table when table.Knowledge = SqlCatalogKnowledge.Known
                              && state.IsClosedWorld ->
                // MySQL / SQL Server: owning table namespace.
                // PostgreSQL: parent table's schema-local relation namespace.
                // Unqualified PostgreSQL identities remain potentially in
                // every schema, so only two explicit *different* schemas may
                // be excluded from collision and implicit-index checks.
                // SQLite / Oracle / Firebird keep the original conservative
                // Catalog-wide namespace.
                let tableLocalNamespace =
                    sourceDialect = SqlAgentToolType.MySQL
                    || sourceDialect = SqlAgentToolType.MsSqlServer
                let indexNamespace : seq<SqlCatalogTable> =
                    if tableLocalNamespace then Seq.singleton table
                    elif sourceDialect = SqlAgentToolType.Postgres then
                        state.Tables
                        |> Seq.filter (fun owner ->
                            possiblySameIndexSchema tableName owner.QualifiedName)
                    else state.Tables :> seq<SqlCatalogTable>
                let indexOwner =
                    indexNamespace
                    |> Seq.tryFind (fun owner ->
                        owner.Indexes |> Seq.exists (fun idx ->
                            String.Equals(idx.Name, indexName,
                                if sourceDialect = SqlAgentToolType.MySQL then
                                    StringComparison.OrdinalIgnoreCase
                                else StringComparison.Ordinal)))
                // PostgreSQL indexes also conflict with ordinary tables
                // named the same within the target schema.
                let relationOwner =
                    if sourceDialect = SqlAgentToolType.Postgres
                       || sourceDialect = SqlAgentToolType.Sqlite then
                        indexNamespace |> Seq.tryFind (fun owner ->
                            String.Equals(relationName owner.QualifiedName, indexName,
                                          StringComparison.Ordinal))
                    else None
                let viewOwner =
                    if sourceDialect = SqlAgentToolType.Postgres
                       || sourceDialect = SqlAgentToolType.Sqlite then
                        state.Views |> Seq.tryFind (fun view ->
                            possiblySameIndexSchema tableName view.QualifiedName
                            && String.Equals(relationName view.QualifiedName, indexName,
                                             StringComparison.Ordinal))
                    else None
                match indexOwner, relationOwner, viewOwner with
                | Some owner, _, _ when ambiguousIndexSchema tableName owner.QualifiedName ->
                    dependencyUnproven "Index owner has no proven schema; index name collision cannot be resolved."
                | Some _, None, None
                    when conditional && sourceDialect = SqlAgentToolType.Sqlite ->
                    // SQLite IF NOT EXISTS checks the index-name namespace,
                    // not the declared indexed columns or their owning table.
                    // Lookup of a known target table has already succeeded.
                    noChange
                | Some _, _, _ ->
                    fail ("CREATE INDEX '" + indexName + "' already exists in the known Catalog.")
                | None, Some owner, _ when ambiguousIndexSchema tableName owner.QualifiedName ->
                    dependencyUnproven "Relation has no proven schema; index name may collide with an existing table."
                | None, Some _, _ ->
                    fail ("CREATE INDEX '" + indexName + "' conflicts with a known table relation in its schema.")
                | None, None, Some owner when ambiguousIndexSchema tableName owner.QualifiedName ->
                    dependencyUnproven "View schema is unproven; index name collision is possible."
                | None, None, Some _ ->
                    fail ("CREATE INDEX '" + indexName + "' conflicts with a known View relation.")
                | None, None, None ->
                    let namespaceProof =
                        if sourceDialect = SqlAgentToolType.MySQL then
                            RewriteSchemaDependencies.canCreateMySqlSecondaryIndex
                                sourceProfile state table indexName members
                        elif indexNamespace |> Seq.exists (fun t -> t.Constraints.Count > 0) then
                            Error(RewriteSchemaDependencies.Unproven
                                "Implicit constraint-backed index names are not modeled; index namespace uniqueness cannot be proven.")
                        else Ok RewriteSchemaDependencies.StableImplicitFkSupport
                    match namespaceProof with
                    | Error (RewriteSchemaDependencies.Invalid message) -> fail message
                    | Error (RewriteSchemaDependencies.Unproven message) -> dependencyUnproven message
                    | Error RewriteSchemaDependencies.Proven ->
                        dependencyUnproven "An unexpected physical index proof cannot be applied."
                    | Ok physicalTransition ->
                        if members.IsEmpty || List.distinct members <> members then
                            fail "CREATE INDEX has duplicate or empty column members."
                        elif members |> List.exists (fun memberName ->
                            not (table.Columns |> Seq.exists (fun col ->
                                String.Equals(col.Name, memberName, StringComparison.Ordinal)))) then
                            fail "CREATE INDEX references an absent column."
                        else
                            let idx = SqlCatalogIndex(indexName, Array.AsReadOnly(List.toArray members))
                            let kept =
                                seq { yield! table.Indexes; yield idx }
                            let updated =
                                if sourceDialect = SqlAgentToolType.MySQL
                                   && physicalTransition =
                                        RewriteSchemaDependencies.MayReplaceImplicitFkSupport then
                                    RewriteCatalogModel.withIndexesAndUnprovenFkReplacement
                                        state tableName kept
                                else
                                    RewriteCatalogModel.withIndexes state tableName kept
                            exact tableName SqlCatalogOperation.CreateIndex updated
            | _ -> dependencyUnproven "Index target is not a proven table in a closed Catalog."
        | Recognized (DropIndexBatch(identities, conditional)) ->
            // This statement must never commit a virtual Catalog delta
            // before ALL requested index relations have been resolved.
            // Resolve structured identities first; compare fully qualified
            // physical keys, not dotted display-name strings.
            let resolved = identities |> List.map (resolve)
            let duplicate =
                (resolved |> List.distinctBy (fun identity -> identity.Key) |> List.length)
                <> List.length resolved
            if sourceDialect <> SqlAgentToolType.Postgres
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun table ->
                   table.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "A multi-index DROP requires a complete PostgreSQL Catalog."
            elif duplicate then
                fail "DROP INDEX batch contains duplicate index identities."
            else
                let prove (identity: SqlCatalogQualifiedName) =
                    let schemaAndName =
                        if identity.Parts.Count = 2 then
                            Some(identity.Parts[0], identity.Parts[1])
                        else
                            match scope with
                            | RewriteCatalogSchemaResolution.SingleSchema schema when
                                RewriteCatalogSchemaResolution.canProject scope state ->
                                Some(schema, identity.Parts[0])
                            | _ -> None
                    match schemaAndName with
                    | None ->
                        BatchIndexUnproven
                            "Multi-index DROP unqualified names require a proven single search_path."
                    | Some(schema, indexName) ->
                        let sameIndex (index: SqlCatalogIndex) =
                            String.Equals(index.Name, indexName, StringComparison.Ordinal)
                        let inSchema (owner: SqlCatalogTable) =
                            owner.QualifiedName.Parts.Count = 2
                            && String.Equals(owner.QualifiedName.Parts[0], schema,
                                             StringComparison.Ordinal)
                        let ambiguousOwner =
                            state.Tables |> Seq.exists (fun owner ->
                                owner.QualifiedName.Parts.Count = 1
                                && ((owner.Indexes |> Seq.exists sameIndex)
                                    || owner.Constraints.Count > 0
                                    || String.Equals(relationName owner.QualifiedName,
                                                     indexName, StringComparison.Ordinal)))
                        let possibleImplicit =
                            state.Tables |> Seq.exists (fun owner ->
                                inSchema owner && owner.Constraints.Count > 0)
                        let namedTable =
                            (state.Tables |> Seq.exists (fun owner ->
                                inSchema owner
                                && String.Equals(relationName owner.QualifiedName,
                                                 indexName, StringComparison.Ordinal)))
                            || (state.Views |> Seq.exists (fun view ->
                                view.QualifiedName.Parts.Count = 2
                                && String.Equals(view.QualifiedName.Parts[0], schema,
                                                 StringComparison.Ordinal)
                                && String.Equals(relationName view.QualifiedName, indexName,
                                                 StringComparison.Ordinal)))
                        let matchingOwners =
                            state.Tables |> Seq.filter (fun owner ->
                                inSchema owner && (owner.Indexes |> Seq.exists sameIndex))
                            |> Seq.toList
                        if ambiguousOwner then
                            BatchIndexUnproven
                                ("Index '" + identity.DisplayName +
                                 "' may belong to an unqualified Catalog owner.")
                        elif possibleImplicit then
                            BatchIndexUnproven
                                ("Implicit constraint-backed index identity '" +
                                 identity.DisplayName + "' cannot be proven.")
                        elif namedTable then
                            BatchIndexInvalid
                                ("DROP INDEX '" + identity.DisplayName +
                                 "' names a known table relation.")
                        else
                            match matchingOwners with
                            | [owner] -> BatchIndexFound(owner.QualifiedName, indexName)
                            | [] when conditional -> BatchIndexAbsent
                            | [] ->
                                BatchIndexUnproven
                                    ("DROP INDEX '" + identity.DisplayName +
                                     "' is not a proven standalone index.")
                            | _ ->
                                BatchIndexUnproven
                                    ("DROP INDEX '" + identity.DisplayName +
                                     "' resolves to multiple Catalog owners.")
                // All proofs are evaluated over the ORIGINAL immutable
                // Catalog, and no mutation occurs until all have succeeded.
                let proofs = identities |> List.map prove
                let invalid =
                    proofs |> List.tryPick (function
                        | BatchIndexInvalid message -> Some message
                        | _ -> None)
                let unproven =
                    proofs |> List.tryPick (function
                        | BatchIndexUnproven message -> Some message
                        | _ -> None)
                match invalid, unproven with
                | Some message, _ -> fail message
                | None, Some message -> dependencyUnproven message
                | None, None ->
                    let removals =
                        proofs |> List.choose (function
                            | BatchIndexFound(owner, indexName) -> Some(owner, indexName)
                            | _ -> None)
                    // A single statement publishes every exact delta or
                    // none. Two indexes may belong to the same table: read
                    // the updated table from the local fold state.
                    let next =
                        removals |> List.fold (fun catalog (owner, indexName) ->
                            let current = RewriteCatalogModel.lookup catalog owner |> Option.get
                            let remaining =
                                current.Indexes |> Seq.filter (fun index ->
                                    not (String.Equals(index.Name, indexName,
                                                       StringComparison.Ordinal)))
                            RewriteCatalogModel.withIndexes catalog owner remaining
                        ) state
                    let deltas =
                        removals |> List.map (fun (owner, _) ->
                            changedExact syntax owner SqlCatalogOperation.DropIndex
                                SqlCatalogKnowledge.Known)
                    SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                    next, deltas, ([]: SqlDiagnostic list)
        | Recognized (DropQualifiedIndex(indexIdentity, conditional)) ->
            // Index identity and table identity are separate structured
            // names. A qualified index cannot inherit current search_path
            // or be projected into a synthetic table name.
            let schema = indexIdentity.Parts[0]
            let indexName = indexIdentity.Parts[1]
            let inSchema (table: SqlCatalogTable) =
                table.QualifiedName.Parts.Count = 2
                && String.Equals(table.QualifiedName.Parts[0], schema, StringComparison.Ordinal)
            let sameIndex (index: SqlCatalogIndex) =
                String.Equals(index.Name, indexName, StringComparison.Ordinal)
            if sourceDialect <> SqlAgentToolType.Postgres
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Qualified index requires a complete PostgreSQL Catalog."
            elif state.Tables |> Seq.exists (fun t ->
                t.QualifiedName.Parts.Count = 1
                && ((t.Indexes |> Seq.exists sameIndex) || t.Constraints.Count > 0)) then
                dependencyUnproven "An unqualified Catalog owner may carry the specified schema's index or implicit index."
            else
                let matchingOwners =
                    state.Tables
                    |> Seq.filter (fun t ->
                        inSchema t && (t.Indexes |> Seq.exists sameIndex))
                    |> Seq.toList
                let namedTable =
                    (state.Tables |> Seq.exists (fun t ->
                        inSchema t
                        && String.Equals(relationName t.QualifiedName, indexName,
                                         StringComparison.Ordinal)))
                    || (state.Views |> Seq.exists (fun view ->
                        view.QualifiedName.Parts.Count = 2
                        && String.Equals(view.QualifiedName.Parts[0], schema,
                                         StringComparison.Ordinal)
                        && String.Equals(relationName view.QualifiedName, indexName,
                                         StringComparison.Ordinal)))
                let possibleImplicitIndex =
                    state.Tables
                    |> Seq.exists (fun t -> inSchema t && t.Constraints.Count > 0)
                match matchingOwners with
                | [owner] when not namedTable && not possibleImplicitIndex ->
                    let remaining = owner.Indexes |> Seq.filter (sameIndex >> not)
                    RewriteCatalogModel.withIndexes state owner.QualifiedName remaining
                    |> exact owner.QualifiedName SqlCatalogOperation.DropIndex
                | [] when namedTable ->
                    // IF EXISTS does not license a wrong-kind relation.
                    fail ("DROP INDEX " + indexIdentity.DisplayName +
                          " names a known table relation, not an index.")
                | [] when conditional && not possibleImplicitIndex ->
                    noChange
                | [] ->
                    dependencyUnproven "Qualified index owner or absence cannot be proven against implicit indexes."
                | _ ->
                    dependencyUnproven "Qualified index identity has conflicting or unproven Catalog owners."
        | Recognized (DropIndex(indexName, Some tableName, true))
            when sourceDialect = SqlAgentToolType.MsSqlServer ->
            // T-SQL indexes are table-local, unlike PostgreSQL's
            // schema-local index relations. IF EXISTS only proves that a
            // missing index on a *known existing target* is a no-op.
            // Constraint-backed index identities remain unmodeled, so an
            // absent standalone index cannot be certified when the target
            // has any potentially implicit PK/UNIQUE backing index.
            if not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun table ->
                   table.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "SQL Server conditional DROP INDEX requires a closed, fully known Catalog."
            else
                match RewriteCatalogModel.lookup state tableName with
                | Some owner when owner.Knowledge = SqlCatalogKnowledge.Known ->
                    let isNamed (idx: SqlCatalogIndex) =
                        String.Equals(idx.Name, indexName, StringComparison.Ordinal)
                    match owner.Indexes |> Seq.tryFind isNamed with
                    | Some _ ->
                        let remaining = owner.Indexes |> Seq.filter (isNamed >> not)
                        RewriteCatalogModel.withIndexes state owner.QualifiedName remaining
                        |> exact owner.QualifiedName SqlCatalogOperation.DropIndex
                    | None when owner.Constraints.Count > 0 ->
                        dependencyUnproven
                            "SQL Server constraint-backed index identity cannot be proven absent from the target."
                    | None -> noChange
                | _ ->
                    dependencyUnproven
                        "SQL Server DROP INDEX IF EXISTS requires a proven existing target table."
        | Recognized (DropIndex(indexName, None, true))
            when sourceDialect = SqlAgentToolType.Sqlite ->
            // SQLite conditional DROP is an index-name lookup, not a
            // table-local lookup. Attached namespaces and implicit indexes
            // are not fully modeled; absence cannot be inferred from them.
            if not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun table ->
                   table.Knowledge <> SqlCatalogKnowledge.Known
                   || table.QualifiedName.Parts.Count <> 1))
               || (state.Views |> Seq.exists (fun view ->
                   view.QualifiedName.Parts.Count <> 1)) then
                dependencyUnproven "SQLite conditional DROP INDEX requires a closed, known unqualified database namespace."
            else
                let matches (idx: SqlCatalogIndex) =
                    String.Equals(RewriteCatalogIdentifierProof.sqliteAsciiUpper idx.Name,
                                  indexName, StringComparison.Ordinal)
                let owners =
                    state.Tables
                    |> Seq.filter (fun table -> table.Indexes |> Seq.exists matches)
                    |> Seq.toList
                match owners with
                | [owner] ->
                    let remaining = owner.Indexes |> Seq.filter (matches >> not)
                    RewriteCatalogModel.withIndexes state owner.QualifiedName remaining
                    |> exact owner.QualifiedName SqlCatalogOperation.DropIndex
                | [] when state.Tables |> Seq.exists (fun table -> table.Constraints.Count > 0) ->
                    dependencyUnproven "SQLite implicit constraint-backed index absence is not proven."
                | [] when indexName.StartsWith("sqlite_", StringComparison.OrdinalIgnoreCase) ->
                    dependencyUnproven "SQLite reserved internal index identity is not proven."
                | [] -> noChange
                | _ -> dependencyUnproven "SQLite index identity has conflicting modeled owners."
        | Recognized (DropIndex(indexName, None, true)) ->
            // IF EXISTS must not promote absence from an arbitrary SQL
            // search_path. The modeled single-schema session premise
            // provides the only safe name-resolution scope for this
            // unqualified conditional form. Caller-supplied unqualified
            // Catalog owners defeat that projection.
            let scopedSchema =
                match scope with
                | RewriteCatalogSchemaResolution.SingleSchema schema when
                    RewriteCatalogSchemaResolution.canProject scope state ->
                    Some schema
                | _ -> None
            if sourceDialect <> SqlAgentToolType.Postgres
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Unqualified IF EXISTS requires a fully known PostgreSQL Catalog."
            else
                match scopedSchema with
                | None ->
                    dependencyUnproven "Unqualified IF EXISTS requires a proven single PostgreSQL search_path schema."
                | Some schema ->
                    let inScope (owner: SqlCatalogTable) =
                        owner.QualifiedName.Parts.Count = 2
                        && String.Equals(owner.QualifiedName.Parts[0], schema,
                                         StringComparison.Ordinal)
                    let matchesIndex (idx: SqlCatalogIndex) =
                        String.Equals(idx.Name, indexName, StringComparison.Ordinal)
                    let possibleImplicit =
                        state.Tables |> Seq.exists (fun owner ->
                            inScope owner && owner.Constraints.Count > 0)
                    let namedTable =
                        (state.Tables |> Seq.exists (fun owner ->
                            inScope owner
                            && String.Equals(relationName owner.QualifiedName,
                                             indexName, StringComparison.Ordinal)))
                        || (state.Views |> Seq.exists (fun view ->
                            view.QualifiedName.Parts.Count = 2
                            && String.Equals(view.QualifiedName.Parts[0], schema,
                                             StringComparison.Ordinal)
                            && String.Equals(relationName view.QualifiedName, indexName,
                                             StringComparison.Ordinal)))
                    let matchingOwners =
                        state.Tables |> Seq.filter (fun owner ->
                            inScope owner && (owner.Indexes |> Seq.exists matchesIndex))
                        |> Seq.toList
                    // A modeled non-unique standalone index cannot be
                    // mistaken for an unmodeled PK / UNIQUE backing index.
                    // Reject the whole proof when implicit names are
                    // possible instead of guessing the collision behavior.
                    if possibleImplicit then
                        dependencyUnproven "Implicit constraint-backed index names in search_path are not proven."
                    elif namedTable then
                        fail ("DROP INDEX '" + indexName +
                              "' names a known table relation, not an index.")
                    else
                        match matchingOwners with
                        | [owner] ->
                            let remaining =
                                owner.Indexes |> Seq.filter (matchesIndex >> not)
                            RewriteCatalogModel.withIndexes state owner.QualifiedName remaining
                            |> exact owner.QualifiedName SqlCatalogOperation.DropIndex
                        | [] -> noChange
                        | _ ->
                            dependencyUnproven "Unqualified index identity has conflicting proven owners."
        | Recognized (DropIndex(indexName, target, _)) ->
            if not state.IsClosedWorld ||
               (state.Tables |> Seq.exists (fun t -> t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Index owner and absence require a complete known Catalog."
            else
                let owners =
                    state.Tables |> Seq.filter (fun t ->
                        let matchesScope =
                            match scope, target with
                            | RewriteCatalogSchemaResolution.SingleSchema schema, None ->
                                t.QualifiedName.Parts.Count = 2
                                && String.Equals(t.QualifiedName.Parts[0], schema, StringComparison.Ordinal)
                            | _ -> true
                        let matchesTarget =
                            match target with
                            | Some tableName ->
                                String.Equals(tableName.Key, t.QualifiedName.Key, StringComparison.Ordinal)
                            | None -> true
                        matchesScope && matchesTarget
                        && (t.Indexes |> Seq.exists (fun idx ->
                            String.Equals(idx.Name, indexName,
                                if sourceDialect = SqlAgentToolType.MySQL then
                                    StringComparison.OrdinalIgnoreCase
                                else StringComparison.Ordinal))))
                    |> Seq.toList
                match owners with
                | [owner] when sourceDialect = SqlAgentToolType.Postgres
                               && Option.isNone target
                               && owner.QualifiedName.IsQualified
                               && (match scope with
                                   | RewriteCatalogSchemaResolution.Unproven -> true
                                   | _ -> false) ->
                    // A sole known qualified Catalog owner does not
                    // prove that unqualified DROP INDEX resolves there:
                    // actual search_path could point elsewhere.
                    dependencyUnproven "Unqualified DROP INDEX requires a proven search_path for its qualified Catalog owner."
                | [owner] when sourceDialect = SqlAgentToolType.MySQL ->
                    match RewriteSchemaDependencies.canDropMySqlTrackedIndex
                            state owner indexName with
                    | RewriteSchemaDependencies.Invalid message -> fail message
                    | RewriteSchemaDependencies.Unproven message ->
                        dependencyUnproven message
                    | RewriteSchemaDependencies.Proven ->
                        let remaining =
                            owner.Indexes |> Seq.filter (fun idx ->
                                not (String.Equals(idx.Name, indexName,
                                    StringComparison.OrdinalIgnoreCase)))
                        RewriteCatalogModel.withIndexes
                            state owner.QualifiedName remaining
                        |> exact owner.QualifiedName SqlCatalogOperation.DropIndex
                | [owner] ->
                    let remaining =
                        owner.Indexes |> Seq.filter (fun idx ->
                            not (String.Equals(idx.Name, indexName,
                                if sourceDialect = SqlAgentToolType.MySQL then
                                    StringComparison.OrdinalIgnoreCase
                                else StringComparison.Ordinal)))
                    RewriteCatalogModel.withIndexes state owner.QualifiedName remaining
                    |> exact owner.QualifiedName SqlCatalogOperation.DropIndex
                | [] ->
                    dependencyUnproven
                        ("DROP INDEX '" + indexName +
                         "' is not a tracked standalone index; implicit constraint indexes cannot be ruled out.")
                | _ -> dependencyUnproven "Index name resolves to more than one modeled owner."
        | Recognized (DropPrimaryKey tableName) ->
            // MySQL physical PRIMARY identity is not an optional user-written
            // constraint name. Never represent a secondary-index change here.
            if sourceDialect <> SqlAgentToolType.MySQL
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven
                    "MySQL DROP PRIMARY KEY requires a complete known provider Catalog."
            else
                match RewriteCatalogModel.lookup state tableName with
                | Some owner when owner.Knowledge = SqlCatalogKnowledge.Known ->
                    let provenNames =
                        RewriteCatalogIdentifierProof.canProvePhysicalNames
                            sourceDialect sourceProfile state tableName.DisplayName
                        || RewriteCatalogIdentifierProof.canProveMySqlLowercaseZeroCatalog
                            sourceProfile state tableName
                            (owner.Columns |> Seq.toList)
                            (owner.Constraints |> Seq.toList)
                    if not provenNames then
                        dependencyUnproven
                            "MySQL DROP PRIMARY KEY needs explicit proven table/key identifier semantics."
                    else
                        match owner.Constraints
                              |> Seq.filter (fun c ->
                                  c.Kind = SqlCatalogConstraintKind.PrimaryKey)
                              |> Seq.toList with
                        | [] ->
                            fail ("ALTER TABLE " + tableName.DisplayName +
                                  " has no modeled PRIMARY KEY to drop.")
                        | [key] ->
                            match RewriteSchemaDependencies.canDropConstraint
                                    state tableName key with
                            | RewriteSchemaDependencies.Proven ->
                                let next =
                                    RewriteCatalogModel.withConstraints state tableName
                                        (owner.Constraints |> Seq.filter (fun c ->
                                            c.Kind <> SqlCatalogConstraintKind.PrimaryKey))
                                SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                                next,
                                [changedConstraintExact syntax tableName "PRIMARY"],
                                ([]: SqlDiagnostic list)
                            | RewriteSchemaDependencies.Invalid message -> fail message
                            | RewriteSchemaDependencies.Unproven message ->
                                dependencyUnproven message
                        | _ ->
                            dependencyUnproven
                                "Multiple PRIMARY KEY constraints have no unique physical proof."
                | _ when RewriteCatalogModel.isKnownAbsent state tableName ->
                    fail ("ALTER TABLE " + tableName.DisplayName +
                          " does not exist in the known Catalog.")
                | _ ->
                    dependencyUnproven
                        "MySQL DROP PRIMARY KEY requires a proven table owner."
        | Recognized (DropForeignKeys(tableName, symbols, columns)) ->
            // MySQL uses native DROP FOREIGN KEY, not DROP CONSTRAINT.
            // All requested names and local columns must resolve against
            // the original complete Catalog before ANY effect is published.
            if sourceDialect <> SqlAgentToolType.MySQL
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "MySQL FK ALTER requires a complete known provider Catalog."
            else
                match RewriteCatalogModel.lookup state tableName with
                | Some owner when owner.Knowledge = SqlCatalogKnowledge.Known ->
                    let knownNames =
                        RewriteCatalogIdentifierProof.canProvePhysicalNames
                            sourceDialect sourceProfile state tableName.DisplayName
                        || RewriteCatalogIdentifierProof.canProveMySqlLowercaseZeroCatalog
                            sourceProfile state tableName
                            (owner.Columns |> Seq.toList)
                            (owner.Constraints |> Seq.toList)
                    if not knownNames then
                        dependencyUnproven
                            "MySQL FK symbol ownership needs a declared, proven table/column identifier contract."
                    elif symbols.IsEmpty || symbols <> List.distinct symbols
                         || columns <> List.distinct columns then
                        fail "MySQL FOREIGN KEY/COLUMN drop contains empty or duplicate members."
                    elif columns.Length >= owner.Columns.Count then
                        fail "MySQL DROP FOREIGN KEY/COLUMN cannot drop every physical table column."
                    else
                        let same left right =
                            String.Equals(left, right, StringComparison.Ordinal)
                        let missingFk =
                            symbols |> List.tryFind (fun symbol ->
                                not (owner.Constraints |> Seq.exists (fun c ->
                                    c.Kind = SqlCatalogConstraintKind.ForeignKey
                                    && same c.Name symbol)))
                        let wrongKind =
                            symbols |> List.tryFind (fun symbol ->
                                owner.Constraints |> Seq.exists (fun c ->
                                    c.Kind <> SqlCatalogConstraintKind.ForeignKey
                                    && same c.Name symbol))
                        let missingColumn =
                            columns |> List.tryFind (fun column ->
                                not (owner.Columns |> Seq.exists (fun c ->
                                    same c.Name column)))
                        match wrongKind, missingFk, missingColumn with
                        | Some symbol, _, _ ->
                            fail ("DROP FOREIGN KEY '" + symbol +
                                  "' names a non-foreign-key constraint.")
                        | _, Some symbol, _ ->
                            fail ("DROP FOREIGN KEY '" + symbol +
                                  "' does not exist in the known table.")
                        | _, _, Some column ->
                            fail ("DROP COLUMN '" + column +
                                  "' does not exist in the known table.")
                        | _ ->
                            let remaining =
                                owner.Constraints |> Seq.filter (fun c ->
                                    not (c.Kind = SqlCatalogConstraintKind.ForeignKey
                                         && (symbols |> List.exists (same c.Name))))
                            let afterFk =
                                RewriteCatalogModel.withConstraints state tableName remaining
                            let blocker =
                                columns |> List.tryPick (fun column ->
                                    RewriteResourceBudget.checkpoint ()
                                    match RewriteSchemaDependencies.canDropColumn
                                            afterFk tableName column with
                                    | RewriteSchemaDependencies.Proven -> None
                                    | result -> Some result)
                            match blocker with
                            | Some (RewriteSchemaDependencies.Invalid message) -> fail message
                            | Some (RewriteSchemaDependencies.Unproven message) ->
                                dependencyUnproven message
                            | _ ->
                                let next =
                                    if columns.IsEmpty then afterFk
                                    else
                                        let kept =
                                            owner.Columns |> Seq.filter (fun c ->
                                                not (columns |> List.exists (same c.Name)))
                                        RewriteCatalogModel.knownTable
                                            afterFk tableName kept
                                let changes =
                                    (symbols |> List.map (fun symbol ->
                                        changedConstraintExact syntax tableName symbol))
                                    @ (columns |> List.map (fun column ->
                                        changedColumnExact syntax tableName column
                                            SqlCatalogOperation.DropColumn))
                                SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                                next, changes, ([]: SqlDiagnostic list)
                | _ when RewriteCatalogModel.isKnownAbsent state tableName ->
                    fail ("ALTER TABLE " + tableName.DisplayName +
                          " does not exist in the known Catalog.")
                | _ ->
                    dependencyUnproven "MySQL FK ALTER requires a proven table owner."
        | Recognized (DropForeignKeysAndAddIndex(tableName, symbols, indexName, members)) ->
            // One native MySQL ALTER has one all-or-nothing physical effect.
            // First prove the exact FK graph removal against the ORIGINAL
            // Catalog, then prove the new index using the updated graph.
            // Never publish the intermediate Catalog or a partial delta.
            if sourceDialect <> SqlAgentToolType.MySQL
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven
                    "Atomic MySQL DROP FOREIGN KEY + ADD INDEX requires a complete known Catalog."
            else
                match RewriteCatalogModel.lookup state tableName with
                | Some owner when owner.Knowledge = SqlCatalogKnowledge.Known ->
                    let namesKnown =
                        RewriteCatalogIdentifierProof.canProvePhysicalNames
                            sourceDialect sourceProfile state tableName.DisplayName
                        || RewriteCatalogIdentifierProof.canProveMySqlLowercaseZeroCatalog
                            sourceProfile state tableName
                            (owner.Columns |> Seq.toList)
                            (owner.Constraints |> Seq.toList)
                    let same left right =
                        String.Equals(left, right, StringComparison.Ordinal)
                    let wrongKind =
                        symbols |> List.tryFind (fun symbol ->
                            owner.Constraints |> Seq.exists (fun c ->
                                c.Kind <> SqlCatalogConstraintKind.ForeignKey
                                && same c.Name symbol))
                    let missing =
                        symbols |> List.tryFind (fun symbol ->
                            not (owner.Constraints |> Seq.exists (fun c ->
                                c.Kind = SqlCatalogConstraintKind.ForeignKey
                                && same c.Name symbol)))
                    if not namesKnown then
                        dependencyUnproven
                            "Atomic MySQL FK/index ALTER requires proven physical identifier semantics."
                    elif symbols.IsEmpty || symbols <> List.distinct symbols then
                        fail "Atomic MySQL ALTER contains empty or duplicate FOREIGN KEY symbols."
                    elif members.IsEmpty || members <> List.distinct members then
                        fail "Atomic MySQL ALTER contains empty or duplicate INDEX columns."
                    elif members |> List.exists (fun col ->
                        not (owner.Columns |> Seq.exists (fun known ->
                            same known.Name col))) then
                        fail "Atomic MySQL ALTER ADD INDEX references an absent column."
                    elif wrongKind.IsSome then
                        fail ("DROP FOREIGN KEY '" + wrongKind.Value +
                              "' names a non-foreign-key constraint.")
                    elif missing.IsSome then
                        fail ("DROP FOREIGN KEY '" + missing.Value +
                              "' does not exist in the known Catalog.")
                    elif owner.Indexes |> Seq.exists (fun idx ->
                        String.Equals(idx.Name, indexName,
                            StringComparison.OrdinalIgnoreCase)) then
                        fail ("Atomic MySQL ALTER ADD INDEX '" + indexName +
                              "' collides with a known standalone index.")
                    else
                        let keptConstraints =
                            owner.Constraints |> Seq.filter (fun c ->
                                not (c.Kind = SqlCatalogConstraintKind.ForeignKey
                                     && (symbols |> List.exists (same c.Name))))
                        let afterDrop =
                            RewriteCatalogModel.withConstraints
                                state tableName keptConstraints
                        match RewriteCatalogModel.lookup afterDrop tableName with
                        | None ->
                            dependencyUnproven "Atomic MySQL FK index owner disappeared."
                        | Some nextOwner ->
                            match RewriteSchemaDependencies.canCreateMySqlSecondaryIndex
                                    sourceProfile afterDrop nextOwner indexName members with
                            | Error (RewriteSchemaDependencies.Invalid message) ->
                                fail message
                            | Error (RewriteSchemaDependencies.Unproven message) ->
                                dependencyUnproven message
                            | Error RewriteSchemaDependencies.Proven ->
                                dependencyUnproven "Unexpected physical index proof."
                            | Ok transition ->
                                let idx =
                                    SqlCatalogIndex(indexName,
                                        Array.AsReadOnly(List.toArray members))
                                let kept = seq { yield! nextOwner.Indexes; yield idx }
                                let updated =
                                    if transition =
                                       RewriteSchemaDependencies.MayReplaceImplicitFkSupport then
                                        RewriteCatalogModel.withIndexesAndUnprovenFkReplacement
                                            afterDrop tableName kept
                                    else
                                        RewriteCatalogModel.withIndexes
                                            afterDrop tableName kept
                                let changes =
                                    (symbols |> List.map (fun symbol ->
                                        changedConstraintExact syntax tableName symbol))
                                    @ [changedExact syntax tableName
                                           SqlCatalogOperation.CreateIndex
                                           SqlCatalogKnowledge.Known]
                                SqlStatementAnalysisStatus.Analyzed,
                                SqlCatalogKnowledge.Known, updated, changes,
                                ([]: SqlDiagnostic list)
                | _ when RewriteCatalogModel.isKnownAbsent state tableName ->
                    fail ("ALTER TABLE " + tableName.DisplayName +
                          " does not exist in the known Catalog.")
                | _ ->
                    dependencyUnproven "Atomic MySQL FK/index ALTER requires a proven table owner."
        | Recognized (AddConstraint(tableName, newConstraint)) ->
            match RewriteCatalogModel.lookup state tableName with
            | Some table when table.Knowledge = SqlCatalogKnowledge.Known ->
                match RewriteSchemaDependencies.validateNewConstraint sourceDialect sourceProfile state
                          tableName newConstraint with
                | RewriteSchemaDependencies.Proven ->
                    let updated =
                        RewriteCatalogModel.withConstraints state tableName
                            (seq { yield! table.Constraints; yield newConstraint })
                    exact tableName SqlCatalogOperation.AddConstraint updated
                | RewriteSchemaDependencies.Invalid message -> fail message
                | RewriteSchemaDependencies.Unproven message -> dependencyUnproven message
            | _ -> dependencyUnproven "Cannot establish the table's known constraint set."
        | Recognized (DropConstraint(tableName, constraintName, conditional, mode)) ->
            match RewriteCatalogModel.lookup state tableName with
            | Some table when table.Knowledge = SqlCatalogKnowledge.Known ->
                match table.Constraints |> Seq.tryFind (fun item ->
                    String.Equals(item.Name, constraintName, StringComparison.Ordinal)) with
                | None when conditional
                            && sourceDialect = SqlAgentToolType.Postgres
                            && state.IsClosedWorld
                            && (state.Tables |> Seq.forall (fun t ->
                                t.Knowledge = SqlCatalogKnowledge.Known)) ->
                    // A missing constraint is a true PostgreSQL no-op,
                    // not a speculative DropConstraint effect.
                    noChange
                | None when conditional ->
                    dependencyUnproven "DROP CONSTRAINT IF EXISTS requires a complete known Catalog."
                | None ->
                    fail ("DROP CONSTRAINT '" + constraintName + "' does not exist.")
                | Some target when mode = Cascade
                                   && sourceDialect = SqlAgentToolType.Postgres ->
                    if not state.IsClosedWorld
                       || (state.Tables |> Seq.exists (fun t ->
                           t.Knowledge <> SqlCatalogKnowledge.Known)) then
                        dependencyUnproven "DROP CONSTRAINT CASCADE requires a complete known Catalog."
                    else
                        let inbound =
                            if target.Kind = SqlCatalogConstraintKind.PrimaryKey
                               || target.Kind = SqlCatalogConstraintKind.Unique then
                                RewriteCatalogModel.inboundForeignKeys state tableName
                                |> Seq.filter (fun (_, fk) ->
                                    fk.ReferencedColumns.Count = target.Columns.Count
                                    && Seq.forall2
                                        (fun a b -> String.Equals(a, b, StringComparison.Ordinal))
                                        fk.ReferencedColumns target.Columns)
                                |> Seq.toList
                            else []
                        let ambiguousParentKey =
                            not inbound.IsEmpty
                            && (table.Constraints
                                |> Seq.filter (fun key ->
                                    (key.Kind = SqlCatalogConstraintKind.PrimaryKey
                                     || key.Kind = SqlCatalogConstraintKind.Unique)
                                    && key.Columns.Count = target.Columns.Count
                                    && Seq.forall2
                                        (fun a b -> String.Equals(a, b, StringComparison.Ordinal))
                                        key.Columns target.Columns)
                                |> Seq.length) > 1
                        if ambiguousParentKey then
                            dependencyUnproven
                                "Multiple same-column parent keys make the exact referenced FK constraint unproven."
                        else
                            // Resolve the entire set against ONE pre-drop
                            // Catalog before publishing any state changes.
                            let removals =
                                (tableName, (constraintName : string | null))
                                :: (inbound |> List.map (fun (owner, fk) ->
                                    owner.QualifiedName, fk.Name))
                            if removals |> List.exists (fun (_, name) ->
                                String.IsNullOrWhiteSpace name) then
                                dependencyUnproven "Cascade cannot name an unmodeled inbound FK constraint."
                            else
                                let next =
                                    RewriteCatalogModel.dropProvenConstraintsAtomically
                                        state (removals |> List.map (fun (table, name) -> table, nonNull name))
                                let changes =
                                    removals |> List.map (fun (owner, key) ->
                                        changedConstraintExact syntax owner key)
                                SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                                next, changes, ([]: SqlDiagnostic list)
                | Some target ->
                    match RewriteSchemaDependencies.canDropConstraint state tableName target with
                    | RewriteSchemaDependencies.Proven ->
                        let updated =
                            RewriteCatalogModel.withConstraints state tableName
                                (table.Constraints |> Seq.filter (fun c ->
                                    not (String.Equals(c.Name, constraintName, StringComparison.Ordinal))))
                        SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                        updated, [changedConstraintExact syntax tableName constraintName],
                        ([]: SqlDiagnostic list)
                    | RewriteSchemaDependencies.Invalid message -> fail message
                    | RewriteSchemaDependencies.Unproven message -> dependencyUnproven message
            | _ -> dependencyUnproven "Constraint owner is not a proven table."
        | Recognized (RenameConstraint(name, oldName, newName)) ->
            // A named-constraint rename cannot be proved using only its
            // visible string: PostgreSQL also renames a PK/UNIQUE backing
            // index; Oracle constraint names are schema-global.
            let same a b = String.Equals(a, b, StringComparison.Ordinal)
            let providerSupported =
                sourceDialect = SqlAgentToolType.Postgres
                || sourceDialect = SqlAgentToolType.Oracle
            if not providerSupported
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun t ->
                   t.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Constraint rename requires a complete known provider Catalog."
            else
                match RewriteCatalogModel.lookup state name with
                | Some owner when owner.Knowledge = SqlCatalogKnowledge.Known ->
                    match owner.Constraints |> Seq.tryFind (fun c -> same c.Name oldName) with
                    | None -> fail ("RENAME CONSTRAINT '" + oldName +
                                    "' does not exist on table '" + name.DisplayName + "'.")
                    | Some _ when same oldName newName ->
                        fail "RENAME CONSTRAINT target must differ from the old name."
                    | Some target ->
                        let localCollision =
                            owner.Constraints |> Seq.exists (fun c -> same c.Name newName)
                        let oracleGlobalCollision =
                            sourceDialect = SqlAgentToolType.Oracle
                            && (state.Tables |> Seq.exists (fun table ->
                                table.Constraints |> Seq.exists (fun c ->
                                    same c.Name newName)))
                        // For PostgreSQL, PK/UNIQUE owns an index with the
                        // constraint's name. Indexes/tables/views share a
                        // schema relation namespace. Unqualified owners can
                        // overlap any explicit schema: do not infer search_path.
                        let samePossibleIndexSchema (other: SqlCatalogQualifiedName) =
                            name.Parts.Count <> 2
                            || other.Parts.Count <> 2
                            || same name.Parts[0] other.Parts[0]
                        let indexBacked =
                            target.Kind = SqlCatalogConstraintKind.PrimaryKey
                            || target.Kind = SqlCatalogConstraintKind.Unique
                        let indexOwners =
                            state.Tables
                            |> Seq.filter (fun t ->
                                samePossibleIndexSchema t.QualifiedName)
                            |> Seq.toList
                        let ambiguousImplicitIndex =
                            sourceDialect = SqlAgentToolType.Postgres && indexBacked
                            && (indexOwners |> List.exists (fun t ->
                                t.Constraints |> Seq.exists (fun c ->
                                    (c.Kind = SqlCatalogConstraintKind.PrimaryKey
                                     || c.Kind = SqlCatalogConstraintKind.Unique)
                                    && String.IsNullOrWhiteSpace c.Name)))
                        let postgresIndexCollision =
                            sourceDialect = SqlAgentToolType.Postgres && indexBacked
                            && ((indexOwners |> List.exists (fun t ->
                                    same t.QualifiedName.Parts[t.QualifiedName.Parts.Count - 1]
                                        newName
                                    || (t.Indexes |> Seq.exists (fun idx ->
                                        same idx.Name newName))
                                    || (t.Constraints |> Seq.exists (fun c ->
                                        (c.Kind = SqlCatalogConstraintKind.PrimaryKey
                                         || c.Kind = SqlCatalogConstraintKind.Unique)
                                        && same c.Name newName))))
                                || (state.Views |> Seq.exists (fun v ->
                                    samePossibleIndexSchema v.QualifiedName
                                    && same v.QualifiedName.Parts[v.QualifiedName.Parts.Count - 1]
                                        newName)))
                        if localCollision || oracleGlobalCollision || postgresIndexCollision then
                            fail ("RENAME CONSTRAINT target '" + newName +
                                  "' collides with a proven provider constraint/index namespace.")
                        elif ambiguousImplicitIndex then
                            dependencyUnproven
                                "Unnamed PK/UNIQUE backing indexes make the target name namespace unproven."
                        else
                            let updated =
                                RewriteCatalogModel.renameKnownConstraint
                                    state name oldName newName
                            let delta =
                                SqlCatalogChange(
                                    name.DisplayName, SqlCatalogOperation.RenameConstraint,
                                    SqlCatalogKnowledge.Known, syntax.Span,
                                    null, name, newName)
                            SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                            updated, [delta], ([]: SqlDiagnostic list)
                | _ when RewriteCatalogModel.isKnownAbsent state name ->
                    fail ("ALTER TABLE " + name.DisplayName +
                          " does not exist in the known Catalog.")
                | _ ->
                    dependencyUnproven "Constraint owner is not a proven known table."
        | Recognized (RenameColumn(name, oldName, newName)) ->
            // Preserve typed dependency lineage, not just visible headers.
            if (sourceDialect <> SqlAgentToolType.Oracle
                && sourceDialect <> SqlAgentToolType.Postgres
                && sourceDialect <> SqlAgentToolType.Sqlite
                && sourceDialect <> SqlAgentToolType.Firebird
                && sourceDialect <> SqlAgentToolType.MySQL
                && sourceDialect <> SqlAgentToolType.MsSqlServer)
               || not state.IsClosedWorld
               || (state.Tables |> Seq.exists (fun item ->
                   item.Knowledge <> SqlCatalogKnowledge.Known)) then
                dependencyUnproven "Column rename requires a closed, known Catalog."
            else
                match RewriteCatalogModel.lookup state name with
                | Some owner when owner.Knowledge = SqlCatalogKnowledge.Known ->
                    let same left right =
                        String.Equals(left, right, StringComparison.Ordinal)
                    let hasColumn columnName =
                        owner.Columns |> Seq.exists (fun col ->
                            same col.Name columnName)
                    if not (hasColumn oldName) then
                        fail ("ALTER TABLE " + name.DisplayName +
                              " column " + oldName + " does not exist.")
                    elif hasColumn newName then
                        fail ("ALTER TABLE " + name.DisplayName +
                              " target column " + newName + " already exists.")
                    elif sourceDialect = SqlAgentToolType.MsSqlServer
                         && (not (RewriteCatalogIdentifierProof.canProvePhysicalNames
                                      sourceDialect sourceProfile state syntax.Text)
                             || (state.Tables |> Seq.exists (fun table ->
                                 table.QualifiedName.Parts.Count <> 2
                                 || table.QualifiedName.Parts[0] <> "DBO"))
                             || owner.Constraints.Count <> 0
                             || state.Views.Count <> 0
                             || (state.Tables |> Seq.exists (fun table ->
                                 table.Constraints |> Seq.exists (fun c ->
                                     c.Kind = SqlCatalogConstraintKind.ForeignKey)))) then
                        dependencyUnproven "SQL Server column rename requires a proven dbo Catalog collation and no unproven constraint or view dependencies."
                    elif (sourceDialect = SqlAgentToolType.Sqlite
                          || sourceDialect = SqlAgentToolType.Firebird)
                         && (not (RewriteCatalogIdentifierProof.safeCatalog state)
                             || owner.Constraints.Count <> 0
                             || state.Views.Count <> 0
                             || (state.Tables |> Seq.exists (fun table ->
                                 table.Constraints |> Seq.exists (fun c ->
                                     c.Kind = SqlCatalogConstraintKind.ForeignKey)))) then
                        dependencyUnproven (string sourceDialect + " column rename requires canonical simple names and no unproven constraint or view dependencies.")
                    elif sourceDialect = SqlAgentToolType.MySQL
                         && (not (RewriteCatalogIdentifierProof.canProveMySqlLowercaseZeroCatalog
                                      sourceProfile state name
                                      (owner.Columns |> Seq.toList)
                                      (owner.Constraints |> Seq.toList))
                             || owner.Constraints.Count <> 0
                             || owner.MayRetainUnmodeledFkIndexes
                             || owner.PossibleFkIndexNames.Count <> 0
                             || state.Views.Count <> 0
                             || (state.Tables |> Seq.exists (fun table ->
                                 table.QualifiedName.Parts.Count <> 1
                                 || (table.Constraints |> Seq.exists (fun c ->
                                     c.Kind = SqlCatalogConstraintKind.ForeignKey))))) then
                        dependencyUnproven "MySQL column rename requires proven lowercase mode-0 names and no unproven key, index or view dependencies."
                    elif sourceDialect = SqlAgentToolType.Oracle
                         && not (RewriteCatalogModel.dependentViews
                                      state (Set.singleton name.Key)).IsEmpty then
                        // Oracle dependent View validity is not yet proven.
                        // PostgreSQL retains the View's public output schema
                        // while retargeting only directly owned source columns.
                        dependencyUnproven "Oracle View dependency invalidation after column rename is unproven."
                    else
                        // The existing immutable rewrite preserves ordered
                        // index columns. Provider-specific dependency fences
                        // above prevent inheriting unproven view/key semantics.
                        let updated =
                            RewriteCatalogModel.renameColumnWithProvenDependents
                                state name oldName newName
                        SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                        updated,
                        [changedColumnExact syntax name newName SqlCatalogOperation.RenameColumn],
                        ([]: SqlDiagnostic list)
                | _ when RewriteCatalogModel.isKnownAbsent state name ->
                    fail ("ALTER TABLE " + name.DisplayName +
                          " does not exist in the known Catalog.")
                | _ ->
                    dependencyUnproven "Column rename target table is not proven known."
        | Recognized (AlterColumns(name, actions)) ->
            match RewriteCatalogModel.lookup state name with
            | Some table when table.Knowledge = SqlCatalogKnowledge.Known ->
                // Transactional *analysis* within one ALTER statement: stage
                // every operation in local working state, then publish a single
                // immutable snapshot. If any action fails, publish no deltas.
                let working = ResizeArray<SqlCatalogColumn>(table.Columns)
                let pending = ResizeArray<SqlCatalogChange>()
                let mutable failure: string option = None
                let mutable unknownDependency: string option = None
                let locate column =
                    working |> Seq.tryFindIndex (fun c ->
                        String.Equals(c.Name, column, StringComparison.Ordinal))
                for action in actions do
                    RewriteResourceBudget.checkpoint ()
                    if failure.IsNone then
                        match action with
                        | Add column ->
                            if locate column.Name |> Option.isSome then
                                failure <- Some(
                                    "ALTER TABLE " + name.DisplayName + " column " + column.Name +
                                    " already exists.")
                            else
                                working.Add column
                                pending.Add(changedColumnExact syntax name column.Name SqlCatalogOperation.AddColumn)
                        | Remove(columnName, ifExists) ->
                            match locate columnName with
                            | Some index when working.Count = 1 ->
                                failure <- Some(
                                    "ALTER TABLE " + name.DisplayName + " cannot drop its last column.")
                            | Some index ->
                                match RewriteSchemaDependencies.canDropColumn state name columnName with
                                | RewriteSchemaDependencies.Proven ->
                                    working.RemoveAt index
                                    pending.Add(changedColumnExact syntax name columnName SqlCatalogOperation.DropColumn)
                                | RewriteSchemaDependencies.Invalid message ->
                                    failure <- Some message
                                | RewriteSchemaDependencies.Unproven message ->
                                    unknownDependency <- Some message
                            | None when ifExists -> ()
                            | None ->
                                failure <- Some(
                                    "ALTER TABLE " + name.DisplayName + " column " + columnName +
                                    " does not exist.")
                match failure, unknownDependency with
                | Some message, _ -> fail message
                | None, Some message -> dependencyUnproven message
                | None, None when pending.Count = 0 -> noChange
                | None, None ->
                    let updated = RewriteCatalogModel.knownTable state name working
                    SqlStatementAnalysisStatus.Analyzed, SqlCatalogKnowledge.Known,
                    updated, (pending |> Seq.toList), []
            | _ when RewriteCatalogModel.isKnownAbsent state name ->
                fail ("ALTER TABLE " + name.DisplayName + " does not exist in the known catalog.")
            | _ ->
                // The referenced table/columns are not proven. A composite
                // ALTER cannot claim its individual mutations succeeded.
                partial name SqlCatalogOperation.Indeterminate
