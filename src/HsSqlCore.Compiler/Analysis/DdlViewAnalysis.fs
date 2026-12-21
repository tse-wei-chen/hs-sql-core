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

/// Prove and publish a single CREATE [OR REPLACE] VIEW Catalog transition.
module internal DdlViewAnalysis =

    let analyze sourceDialect (state: SqlCatalogState) (syntax: SqlScriptStatementSyntax)
                (view: SqlCatalogQualifiedName) (sources: ViewFromSource list)
                (projection: ViewProjection) (joins: ViewJoinEdge list)
                (predicate: ViewWherePredicate option) (mode: ViewCreateMode)
                (outputHeader: ViewOutputHeader) =
        let fail message = DdlAnalysisOutcomes.fail state syntax message
        let dependencyUnproven message = DdlAnalysisOutcomes.dependencyUnproven state syntax message
        let exact name operation next = DdlAnalysisOutcomes.exact syntax name operation next
        let possiblySameIndexSchema = DdlNameResolution.possiblySameIndexSchema sourceDialect
        let relationName = DdlNameResolution.relationName
        // The whole relational graph must be structurally proven before
        // creating a Known View. No join syntax is an execution permit.
        let existingView = RewriteCatalogModel.lookupView state view
        if sourceDialect <> SqlAgentToolType.Postgres
           || state.Knowledge <> SqlCatalogKnowledge.Known then
            dependencyUnproven "CREATE VIEW requires a complete PostgreSQL Catalog."
        elif view.Parts.Count <> 2
             || (sources |> List.exists (fun s -> s.Relation.Parts.Count <> 2)) then
            dependencyUnproven "CREATE VIEW requires proven physical schemas for every source."
        elif RewriteCatalogModel.lookup state view |> Option.isSome
             || (mode = CreateOnly && existingView.IsSome) then
            fail ("CREATE VIEW " + view.DisplayName + " conflicts with an existing relation.")
        elif state.Tables |> Seq.exists (fun table ->
            possiblySameIndexSchema view table.QualifiedName
            && ((table.Indexes |> Seq.exists (fun idx ->
                String.Equals(idx.Name, relationName view, StringComparison.Ordinal)))
                || (table.Constraints |> Seq.exists (fun info ->
                    (info.Kind = SqlCatalogConstraintKind.PrimaryKey
                     || info.Kind = SqlCatalogConstraintKind.Unique)
                    && not (String.IsNullOrWhiteSpace info.Name)
                    && String.Equals(info.Name, relationName view,
                                     StringComparison.Ordinal))))) then
            fail ("CREATE VIEW " + view.DisplayName +
                  " conflicts with a known index or key-backed index.")
        elif sources.IsEmpty || sources.Length > 4
             || joins.Length <> sources.Length - 1
             || (joins |> List.exists (fun edge ->
                 match edge.Condition with
                 | OnEquality pairs -> pairs.IsEmpty || pairs.Length > 8
                 | OnBoolean predicate ->
                     let comparisons = viewOnLeaves predicate
                     comparisons.IsEmpty || comparisons.Length > 8
                 | UsingKeys keys -> keys.IsEmpty || keys.Length > 8)) then
            dependencyUnproven "CREATE VIEW graph is outside bounded JOIN capabilities."
        else
            let bindings =
                sources |> List.map (fun s ->
                    let columns =
                        match RewriteCatalogModel.lookup state s.Relation with
                        | Some table when table.Knowledge = SqlCatalogKnowledge.Known ->
                            Some(table.Columns |> Seq.toList)
                        | _ ->
                            match RewriteCatalogModel.lookupView state s.Relation with
                            | Some prior -> Some(prior.Columns |> Seq.toList)
                            | None -> None
                    let alias =
                        defaultArg s.Alias (relationName s.Relation)
                    s.Relation, alias, columns)
            if bindings |> List.exists (fun (_, _, cols) -> cols.IsNone) then
                fail "CREATE VIEW references a missing or unproven source relation."
            elif bindings |> List.map (fun (_, alias, _) -> alias)
                 |> List.distinct |> List.length <> bindings.Length then
                fail "CREATE VIEW has duplicate effective FROM aliases."
            else
                let proven =
                    bindings |> List.choose (fun (id, alias, cols) ->
                        Option.map (fun x -> id, alias, x) cols)
                // A closed JOIN-kind proof determines the physical
                // value of a merged USING key. LEFT uses the left key,
                // RIGHT the right key, FULL is COALESCE(left,right).
                // Qualified key references always resolve to their
                // physical owner and receive independent null extension.
                let usingJoin =
                    match joins with
                    | [{ Kind = kind; Condition = UsingKeys keys }]
                        when sources.Length = 2 -> Some(kind, keys)
                    | _ -> None
                let mergedUsingKeys =
                    match usingJoin with
                    | Some(_, keys) -> Set.ofList keys
                    | None -> Set.empty
                let mergedKeyProjection name =
                    match proven, usingJoin with
                    | [(leftId, _, leftCols); (rightId, _, rightCols)],
                      Some(kind, keys) when List.contains name keys ->
                        let lookup (cols: SqlCatalogColumn list) =
                            cols |> List.tryFind (fun col ->
                                String.Equals(col.Name, name, StringComparison.Ordinal))
                        match lookup leftCols, lookup rightCols with
                        | Some leftCol, Some rightCol when
                            String.Equals(leftCol.TypeName, rightCol.TypeName,
                                          StringComparison.Ordinal) ->
                            let nullable, owner =
                                match kind with
                                | InnerJoin | LeftOuterJoin ->
                                    leftCol.Nullable, leftId
                                | RightOuterJoin ->
                                    rightCol.Nullable, rightId
                                | FullOuterJoin ->
                                    // Unmatched rows from EITHER side
                                    // survive. COALESCE is non-null only
                                    // if both source keys are non-null.
                                    (leftCol.Nullable || rightCol.Nullable), leftId
                            Some(SqlCatalogColumn(name, leftCol.TypeName, nullable),
                                 (owner, name))
                        | _ -> None
                    | _ -> None
                let resolveColumn qualifier name =
                    let matches =
                        proven |> List.collect (fun (identity, alias, columns) ->
                            if qualifier |> Option.exists (fun q ->
                                not (String.Equals(q, alias, StringComparison.Ordinal))) then
                                []
                            else
                                columns |> List.filter (fun col ->
                                    String.Equals(col.Name, name, StringComparison.Ordinal))
                                |> List.map (fun col -> identity, col))
                    match matches with
                    | [only] -> Some only
                    | [(leftId, leftCol); (rightId, rightCol)]
                        when qualifier.IsNone
                             && Set.contains name mergedUsingKeys
                             && String.Equals(leftCol.TypeName, rightCol.TypeName,
                                              StringComparison.Ordinal) ->
                        // Used for WHERE type binding; final projection
                        // nullability is computed by mergedKeyProjection.
                        // JOIN references below retain both key owners.
                        match usingJoin with
                        | Some(RightOuterJoin, _) -> Some(rightId, rightCol)
                        | Some _ -> Some(leftId, leftCol)
                        | None -> None
                    | _ -> None
                // Nullability is a fold over the left-deep JOIN
                // graph. RIGHT null-extends *all* prior inputs; FULL
                // extends the prior graph and the newly bound source.
                // Previously extended columns remain conservative
                // even if a subsequent INNER ON happens to reject nulls.
                let nullableSources =
                    let mutable extended = Set.empty<string>
                    for index in 0 .. joins.Length - 1 do
                        RewriteResourceBudget.checkpoint ()
                        let edge = joins.[index]
                        let right = sources.[index + 1].Relation.Key
                        match edge.Kind with
                        | InnerJoin -> ()
                        | LeftOuterJoin ->
                            extended <- Set.add right extended
                        | RightOuterJoin ->
                            for prior in sources |> List.take (index + 1) do
                                extended <- Set.add prior.Relation.Key extended
                        | FullOuterJoin ->
                            extended <- Set.add right extended
                            for prior in sources |> List.take (index + 1) do
                                extended <- Set.add prior.Relation.Key extended
                    extended
                let nullExtended (identity: SqlCatalogQualifiedName) =
                    Set.contains identity.Key nullableSources
                let isSelfJoin =
                    (proven |> List.map (fun (id, _, _) -> id.Key)
                     |> List.distinct |> List.length) <> proven.Length
                let hasMultiUsing =
                    joins.Length > 1
                    && (joins |> List.exists (fun edge ->
                        match edge.Condition with
                        | UsingKeys _ -> true
                        | OnEquality _ | OnBoolean _ -> false))
                let joinGraph =
                    if isSelfJoin || hasMultiUsing then proveGraph proven joins
                    else None
                let physicalOwner (field: ViewInstanceField) =
                    let identity, _, _ = proven.[field.SourceIndex]
                    identity
                let bindInstance qualifier name =
                    match joinGraph with
                    | None -> None
                    | Some(fields, _, nullableIndices) ->
                        match qualifier with
                        | None ->
                            match fields |> List.filter (fun f ->
                                String.Equals(f.Output.Name, name,
                                              StringComparison.Ordinal)) with
                            | [f] ->
                                let identity, _, _ = proven.[f.SourceIndex]
                                Some(f.Output, (identity, f.PhysicalName))
                            | _ -> None
                        | Some alias ->
                            let matches =
                                proven |> List.mapi (fun index (identity, nodeAlias, cols) ->
                                    if not (String.Equals(alias, nodeAlias,
                                                          StringComparison.Ordinal))
                                    then []
                                    else
                                        cols |> List.filter (fun col ->
                                            String.Equals(col.Name, name,
                                                          StringComparison.Ordinal))
                                        |> List.map (fun col ->
                                            let nullable =
                                                col.Nullable
                                                || Set.contains index nullableIndices
                                            SqlCatalogColumn(
                                                col.Name, col.TypeName, nullable),
                                            (identity, col.Name)))
                                |> List.concat
                            match matches with
                            | [only] -> Some only
                            | _ -> None
                let projected =
                    match projection with
                    | Wildcard None when isSelfJoin ->
                        joinGraph |> Option.map (fun (fields, _, _) ->
                            fields |> List.map (fun f -> f.Output),
                            fields |> List.map (fun f ->
                                let identity, _, _ = proven.[f.SourceIndex]
                                identity, f.PhysicalName))
                    | Wildcard(Some alias) when isSelfJoin ->
                        match joinGraph with
                        | None -> None
                        | Some(_, _, nullableIndices) ->
                            let matches =
                                proven |> List.mapi (fun index (identity, nodeAlias, cols) ->
                                    if not (String.Equals(nodeAlias, alias,
                                                          StringComparison.Ordinal))
                                    then []
                                    else
                                        cols |> List.map (fun col ->
                                            SqlCatalogColumn(
                                                col.Name, col.TypeName,
                                                col.Nullable
                                                || Set.contains index nullableIndices),
                                            (identity, col.Name)))
                                |> List.concat
                            if matches.IsEmpty then None
                            else Some(matches |> List.map fst, matches |> List.map snd)
                    | NamedColumns members when isSelfJoin ->
                        let resolved =
                            members |> List.choose (fun memberInfo ->
                                bindInstance memberInfo.Qualifier memberInfo.SourceColumn
                                |> Option.map (fun (col, owner) ->
                                    SqlCatalogColumn(
                                        memberInfo.OutputColumn, col.TypeName, col.Nullable),
                                    owner))
                        if resolved.Length <> members.Length then None
                        else Some(resolved |> List.map fst, resolved |> List.map snd)
                    | Wildcard None when hasMultiUsing ->
                        joinGraph |> Option.map (fun (fields, _, _) ->
                            fields |> List.map (fun field -> field.Output),
                            fields |> List.map (fun field ->
                                physicalOwner field, field.PhysicalName))
                    | Wildcard None when not (Set.isEmpty mergedUsingKeys) ->
                        // PostgreSQL USING exposes keys once in USING
                        // order, then left nonkeys and right nonkeys in
                        // their physical order. Generic concatenation is
                        // wrong here. Both key owners remain in joinRefs.
                        match proven, joins with
                        | [(leftId, _, leftCols); (rightId, _, rightCols)],
                          [{ Condition = UsingKeys keys }] ->
                            let isKey (col: SqlCatalogColumn) =
                                Set.contains col.Name mergedUsingKeys
                            let keyColumns = keys |> List.choose mergedKeyProjection
                            if keyColumns.Length <> keys.Length then None
                            else
                                let remainingLeft =
                                    leftCols |> List.filter (isKey >> not)
                                    |> List.map (fun col ->
                                        SqlCatalogColumn(
                                            col.Name, col.TypeName,
                                            col.Nullable || nullExtended leftId),
                                        (leftId, col.Name))
                                let remainingRight =
                                    rightCols |> List.filter (isKey >> not)
                                    |> List.map (fun col ->
                                        SqlCatalogColumn(
                                            col.Name, col.TypeName,
                                            col.Nullable || nullExtended rightId),
                                        (rightId, col.Name))
                                let expanded =
                                    keyColumns @ remainingLeft @ remainingRight
                                Some(expanded |> List.map fst,
                                     expanded |> List.map snd)
                        | _ -> None
                    | Wildcard qualifier ->
                        let candidates =
                            proven |> List.filter (fun (_, alias, _) ->
                                qualifier |> Option.forall (fun q ->
                                    String.Equals(q, alias, StringComparison.Ordinal)))
                        if candidates.IsEmpty || (qualifier.IsSome && candidates.Length <> 1) then None
                        else
                            let expanded =
                                candidates |> List.collect (fun (identity, _, columns) ->
                                    columns |> List.map (fun col ->
                                        SqlCatalogColumn(col.Name, col.TypeName,
                                                         col.Nullable || nullExtended identity),
                                        (identity, col.Name)))
                            Some(expanded |> List.map fst, expanded |> List.map snd)
                    | NamedColumns members ->
                        let found =
                            members |> List.choose (fun memberInfo ->
                                if hasMultiUsing && memberInfo.Qualifier.IsNone then
                                    match joinGraph with
                                    | None -> None
                                    | Some(fields, _, _) ->
                                        match fields |> List.filter (fun field ->
                                            String.Equals(
                                                field.Output.Name,
                                                memberInfo.SourceColumn,
                                                StringComparison.Ordinal)) with
                                        | [field] ->
                                            Some(SqlCatalogColumn(
                                                memberInfo.OutputColumn,
                                                field.Output.TypeName,
                                                field.Output.Nullable),
                                                 (physicalOwner field, field.PhysicalName))
                                        | _ -> None
                                elif memberInfo.Qualifier.IsNone
                                     && Set.contains memberInfo.SourceColumn mergedUsingKeys then
                                    // Unqualified merged key is not the
                                    // same value as a qualified a.key or
                                    // b.key under RIGHT / FULL OUTER JOIN.
                                    mergedKeyProjection memberInfo.SourceColumn
                                    |> Option.map (fun (col, owner) ->
                                        SqlCatalogColumn(
                                            memberInfo.OutputColumn, col.TypeName,
                                            col.Nullable),
                                        owner)
                                else
                                    resolveColumn memberInfo.Qualifier memberInfo.SourceColumn
                                    |> Option.map (fun (identity, col) ->
                                        SqlCatalogColumn(
                                            memberInfo.OutputColumn, col.TypeName,
                                            col.Nullable || nullExtended identity),
                                        (identity, col.Name)))
                        if found.Length <> members.Length then None
                        else Some(found |> List.map fst, found |> List.map snd)
                // Every ON comparison must resolve inside this stage.
                // Pure local ON predicates are valid PostgreSQL SQL;
                // unlike WHERE, they retain unmatched OUTER JOIN rows.
                // No arbitrary expression, unresolved alias, or
                // unproven type is allowed to mint Catalog evidence.
                let legacyJoinRefs =
                    let proofs =
                        joins |> List.mapi (fun index edge ->
                            let right = sources.[index + 1].Relation.Key
                            let prior =
                                sources |> List.take (index + 1)
                                |> List.map (fun item -> item.Relation.Key)
                                |> Set.ofList
                            match edge.Condition with
                            | OnEquality _ | OnBoolean _ ->
                                let pairs = viewOnCriteriaLeaves edge.Condition
                                let atStage (id: SqlCatalogQualifiedName) =
                                    Set.contains id.Key prior
                                    || String.Equals(id.Key, right, StringComparison.Ordinal)
                                let comparisons =
                                    pairs |> List.map (fun (left, operator, rightOperand) ->
                                        RewriteResourceBudget.checkpoint ()
                                        match resolveColumn left.Qualifier left.SourceColumn,
                                              resolveColumn rightOperand.Qualifier rightOperand.SourceColumn with
                                        | Some(leftId, leftCol), Some(rightId, rightCol)
                                            when atStage leftId && atStage rightId
                                                 && String.Equals(
                                                    leftCol.TypeName,
                                                    rightCol.TypeName,
                                                    StringComparison.Ordinal)
                                                 && provenOnComparison operator leftCol.TypeName ->
                                            Some [leftId, leftCol.Name;
                                                  rightId, rightCol.Name]
                                        | _ -> None)
                                let fullJoinAnchor =
                                    edge.Kind <> FullOuterJoin
                                    || hasFullJoinEquiAnchor edge.Condition (fun leftOperand rightOperand ->
                                        match resolveColumn leftOperand.Qualifier leftOperand.SourceColumn,
                                              resolveColumn rightOperand.Qualifier rightOperand.SourceColumn with
                                        | Some(leftId, leftCol), Some(rightId, rightCol) ->
                                            let crossed =
                                                (String.Equals(leftId.Key, right,
                                                               StringComparison.Ordinal)
                                                 && Set.contains rightId.Key prior)
                                                || (String.Equals(rightId.Key, right,
                                                                  StringComparison.Ordinal)
                                                    && Set.contains leftId.Key prior)
                                            crossed
                                            && String.Equals(leftCol.TypeName,
                                                             rightCol.TypeName,
                                                             StringComparison.Ordinal)
                                            && provenOnComparison OrdinaryInequality
                                                leftCol.TypeName
                                        | _ -> false)
                                if comparisons.IsEmpty
                                   || (comparisons |> List.exists Option.isNone)
                                   || not fullJoinAnchor
                                then [None]
                                else
                                    [Some(comparisons |> List.choose id |> List.concat)]
                            | UsingKeys keys ->
                                match proven with
                                | [(leftId, _, leftCols); (rightId, _, rightCols)]
                                    when joins.Length = 1
                                         && (keys |> List.distinct |> List.length) = keys.Length ->
                                    keys |> List.map (fun key ->
                                        let lookup (cols: SqlCatalogColumn list) =
                                            cols |> List.tryFind (fun col ->
                                                String.Equals(col.Name, key, StringComparison.Ordinal))
                                        match lookup leftCols, lookup rightCols with
                                        | Some leftCol, Some rightCol
                                            when String.Equals(leftCol.TypeName, rightCol.TypeName,
                                                               StringComparison.Ordinal) ->
                                            Some [leftId, leftCol.Name; rightId, rightCol.Name]
                                        | _ -> None)
                                | _ -> [None])
                        |> List.concat
                    if proofs |> List.exists Option.isNone then None
                    else Some(proofs |> List.choose id |> List.concat)
                let joinRefs =
                    if isSelfJoin || hasMultiUsing then
                        joinGraph |> Option.map (fun (_, refs, _) -> refs)
                    else legacyJoinRefs
                let rec provePredicate expression =
                    let bind col =
                        if isSelfJoin then
                            bindInstance col.Qualifier col.SourceColumn
                            |> Option.map (fun (info, (identity, _)) -> identity, info)
                        elif hasMultiUsing && col.Qualifier.IsNone then
                            match joinGraph with
                            | None -> None
                            | Some(fields, _, _) ->
                                match fields |> List.filter (fun field ->
                                    String.Equals(
                                        field.Output.Name, col.SourceColumn,
                                        StringComparison.Ordinal)) with
                                | [field] -> Some(physicalOwner field, field.Output)
                                | _ -> None
                        else resolveColumn col.Qualifier col.SourceColumn
                    match expression with
                    | NullTest(col, _) ->
                        match bind col with
                        | Some(identity, info) -> Ok [identity, info.Name]
                        | None -> Error "unbound"
                    | Compare(col, op, literal) ->
                        match bind col with
                        | None -> Error "unbound"
                        | Some(identity, info) ->
                            let kind = info.TypeName.ToUpperInvariant()
                            let compatible =
                                match literal with
                                | IntegerValue _ ->
                                    List.contains kind
                                        ["SMALLINT"; "INTEGER"; "INT"; "BIGINT"]
                                | StringValue _ ->
                                    kind = "TEXT"
                                    || kind.StartsWith("VARCHAR(", StringComparison.Ordinal)
                                    || kind.StartsWith("CHAR(", StringComparison.Ordinal)
                                | BooleanValue _ -> kind = "BOOLEAN"
                            let supported =
                                // Exhaustive operator proof: future comparison variants
                                // must not silently inherit an execution-like capability.
                                match literal, op with
                                | _, (Equal | NotEqual | IsDistinctFrom | IsNotDistinctFrom) ->
                                    true
                                | IntegerValue _, (Less | LessOrEqual | Greater | GreaterOrEqual) ->
                                    true
                                | _ -> false
                            if compatible && supported then Ok [identity, info.Name]
                            else Error "type"
                    | Conjunction(left, right)
                    | Disjunction(left, right) ->
                        match provePredicate left, provePredicate right with
                        | Ok a, Ok b -> Ok(a @ b)
                        | Error "unbound", _
                        | _, Error "unbound" -> Error "unbound"
                        | _ -> Error "type"
                let filterRefs =
                    match predicate with
                    | None -> Ok []
                    | Some expression -> provePredicate expression
                match projected, joinRefs, filterRefs with
                | None, _, _ ->
                    fail "CREATE VIEW projection contains an ambiguous or unbound source column."
                | _, None, _ ->
                    fail "CREATE VIEW ON requires matching columns in two proven distinct sources with identical types."
                | _, _, Error "unbound" ->
                    fail "CREATE VIEW WHERE refers to an unbound or ambiguous source column."
                | _, _, Error _ ->
                    dependencyUnproven "CREATE VIEW WHERE literal/operator type compatibility is unproven."
                | Some(shape, _), _, _ when shape.IsEmpty ->
                    fail "CREATE VIEW projection cannot have zero columns."
                | Some(shape, projectedRefs), Some onRefs, Ok whereRefs ->
                    let visibleColumns =
                        match outputHeader with
                        | Inferred -> Some shape
                        | Explicit names when names.Length <= shape.Length ->
                            let specified = names |> List.toArray
                            Some(shape |> List.mapi (fun index col ->
                                if index < specified.Length then
                                    SqlCatalogColumn(specified.[index], col.TypeName,
                                                     col.Nullable)
                                else col))
                        | Explicit _ -> None
                    match visibleColumns with
                    | None ->
                        fail ("CREATE VIEW " + view.DisplayName +
                              " column-name list cannot exceed the SELECT projection.")
                    | Some visibleShape when
                        (visibleShape |> List.distinctBy (fun c -> c.Name)
                         |> List.length) <> visibleShape.Length ->
                        fail ("CREATE VIEW " + view.DisplayName +
                              " has duplicate output column names.")
                    | Some visibleShape ->
                        let compatiblePrefix (prior: SqlCatalogView) =
                            visibleShape.Length >= prior.Columns.Count
                            && (prior.Columns
                                |> Seq.mapi (fun index existing ->
                                    let replacement = visibleShape.[index]
                                    String.Equals(existing.Name, replacement.Name, StringComparison.Ordinal)
                                    && String.Equals(existing.TypeName, replacement.TypeName,
                                                     StringComparison.Ordinal)
                                    )
                                |> Seq.forall id)
                        let descendants =
                            if existingView.IsSome then
                                RewriteCatalogModel.dependentViews state (Set.singleton view.Key)
                                |> List.map (fun child -> child.QualifiedName.Key)
                                |> Set.ofList
                            else Set.empty
                        let cycle =
                            sources |> List.exists (fun s ->
                                String.Equals(s.Relation.Key, view.Key, StringComparison.Ordinal)
                                || Set.contains s.Relation.Key descendants)
                        if cycle then
                            fail ("CREATE OR REPLACE VIEW " + view.DisplayName +
                                  " would introduce a View dependency cycle.")
                        elif existingView |> Option.exists (compatiblePrefix >> not) then
                            fail ("CREATE OR REPLACE VIEW " + view.DisplayName +
                                  " must preserve existing output column names, order and types.")
                        elif existingView |> Option.exists (fun prior ->
                            not (Set.isEmpty descendants)
                            && (prior.Columns
                                |> Seq.mapi (fun index original ->
                                    original.Nullable <> visibleShape.[index].Nullable)
                                |> Seq.exists id)) then
                            // PostgreSQL permits an unchanged output
                            // name/type across INNER-to-LEFT replacement,
                            // but downstream immutable Catalog Views would
                            // otherwise retain an unsound NOT NULL proof.
                            fail ("CREATE OR REPLACE VIEW " + view.DisplayName +
                                  " changes output nullability with dependent Views.")
                        else
                            // Preserve projection multiplicity, dedupe
                            // only additional ON/WHERE dependency names.
                            let exactRefs = projectedRefs @ onRefs @ whereRefs
                            let owned =
                                proven |> List.distinctBy (fun (identity, _, _) ->
                                    identity.Key)
                                |> List.map (fun (identity, _, _) ->
                                    let names =
                                        exactRefs |> List.choose (fun (refId, name) ->
                                            if String.Equals(identity.Key, refId.Key, StringComparison.Ordinal)
                                            then Some name else None)
                                    let projectionCount =
                                        projectedRefs |> List.filter (fun (refId, _) ->
                                            String.Equals(identity.Key, refId.Key, StringComparison.Ordinal))
                                        |> List.length
                                    let direct = names |> List.take projectionCount
                                    let extra =
                                        names |> List.skip projectionCount
                                        |> List.distinct
                                        |> List.filter (fun name -> not (List.contains name direct))
                                    SqlCatalogViewSourceBinding(
                                        identity, Array.AsReadOnly(List.toArray (direct @ extra))))
                            let operation =
                                if existingView.IsSome then SqlCatalogOperation.ReplaceView
                                else SqlCatalogOperation.CreateView
                            RewriteCatalogModel.withViewSources state view visibleShape owned
                            |> exact view operation
