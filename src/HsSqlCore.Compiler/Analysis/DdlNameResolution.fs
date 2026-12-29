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

/// Structured DDL name resolution; retain raw identity facts before qualification.
module internal DdlNameResolution =

    let resolveOperation dialect profile scope operation =
        let resolve = RewriteCatalogSchemaResolution.resolve scope
        let resolveConstraint (constraintInfo: SqlCatalogConstraint) =
            if isNull constraintInfo.ReferencedIdentity then constraintInfo
            else
            SqlCatalogConstraint(
                constraintInfo.Name, constraintInfo.Kind,
                constraintInfo.Columns,
                resolve constraintInfo.ReferencedIdentity,
                constraintInfo.ReferencedColumns)
        match operation with
        | Create(name, columns, constraints, conditional) ->
            Create(resolve name, columns, List.map resolveConstraint constraints, conditional)
        | Recreate(name, columns, constraints) ->
            Recreate(resolve name, columns, List.map resolveConstraint constraints)
        | CreateView(view, sources, projection, join, predicate, mode, header) ->
            CreateView(resolve view,
                       (sources |> List.map (fun item ->
                           { item with Relation = resolve item.Relation })),
                       projection, join, predicate, mode, header)
        | DropView(view, conditional, mode) ->
            DropView(resolve view, conditional, mode)
        | DropViewBatch(views, conditional, mode) ->
            DropViewBatch(List.map resolve views, conditional, mode)
        | Drop(name, conditional) -> Drop(resolve name, conditional)
        | Truncate name -> Truncate(resolve (truncateCatalogIdentity dialect profile name))
        | DropTableBatch(names, conditional, mode) ->
            DropTableBatch(List.map resolve names, conditional, mode)
        | AlterColumns(name, actions) -> AlterColumns(resolve name, actions)
        | RenameColumn(name, oldName, newName) ->
            RenameColumn(resolve name, oldName, newName)
        | RenameConstraint(name, oldName, newName) ->
            RenameConstraint(resolve name, oldName, newName)
        | CreateJsonMultivalueIndex(name, indexName, column, field, alias) ->
            CreateJsonMultivalueIndex(resolve name, indexName, column, field, alias)
        | CreateIndex(name, indexName, cols, conditional) ->
            CreateIndex(resolve name, indexName, cols, conditional)
        | DropIndex(indexName, target, conditional) ->
            DropIndex(indexName, Option.map resolve target, conditional)
        | DropQualifiedIndex(indexIdentity, conditional) ->
            DropQualifiedIndex(indexIdentity, conditional)
        | DropIndexBatch(identities, conditional) ->
            DropIndexBatch(identities, conditional)
        | AddConstraint(name, constraintInfo) ->
            AddConstraint(resolve name, resolveConstraint constraintInfo)
        | DropConstraint(name, constraintName, conditional, mode) ->
            DropConstraint(resolve name, constraintName, conditional, mode)
        | DropForeignKeys(name, symbols, columns) ->
            DropForeignKeys(resolve name, symbols, columns)
        | DropForeignKeysAndAddIndex(name, symbols, indexName, columns) ->
            DropForeignKeysAndAddIndex(resolve name, symbols, indexName, columns)
        | DropPrimaryKey name -> DropPrimaryKey(resolve name)

    let rawNameFacts parsed =
        // Inspect raw AST parts before qualifying them; a converted two-part
        // name must never hide an unsupported one-part lookup.
        let rawNames =
            match parsed with
            | Recognized operation ->
                match operation with
                | Create(name, _, constraints, _)
                | Recreate(name, _, constraints) ->
                    name :: (constraints |> List.choose (fun c ->
                        if isNull c.ReferencedIdentity then None
                        else Some c.ReferencedIdentity))
                | CreateView(view, sources, _, _, _, _, _) ->
                    view :: (sources |> List.map (fun item -> item.Relation))
                | DropView(view, _, _) -> [view]
                | DropViewBatch(views, _, _) -> views
                | AddConstraint(name, constraintInfo) ->
                    [name] @
                    (if isNull constraintInfo.ReferencedIdentity then []
                     else [constraintInfo.ReferencedIdentity])
                | Drop(name, _)
                | Truncate name
                | AlterColumns(name, _)
                | RenameColumn(name, _, _)
                | RenameConstraint(name, _, _)
                | CreateJsonMultivalueIndex(name, _, _, _, _)
                | CreateIndex(name, _, _, _)
                | DropConstraint(name, _, _, _)
                | DropForeignKeys(name, _, _)
                | DropForeignKeysAndAddIndex(name, _, _, _)
                | DropPrimaryKey name -> [name]
                | DropIndex(_, target, _) -> Option.toList target
                | DropQualifiedIndex(indexIdentity, _) -> [indexIdentity]
                | DropIndexBatch(identities, _) -> identities
                | DropTableBatch(names, _, _) -> names
            | _ -> []
        let rawUnqualified =
            rawNames |> List.exists (fun n -> n.Parts.Count = 1)
        let rawSystemName =
            rawNames |> List.exists (fun n ->
                n.Parts.Count = 1 &&
                n.Parts[0].StartsWith("pg_", StringComparison.OrdinalIgnoreCase))
        struct (rawUnqualified, rawSystemName)

    let referencedTableName = function
        | Create(name, _, _, _)
        | Recreate(name, _, _)
        | CreateView(name, _, _, _, _, _, _)
        | DropView(name, _, _)
        | Drop(name, _)
        | Truncate name
        | AlterColumns(name, _)
        | RenameColumn(name, _, _)
        | RenameConstraint(name, _, _)
        | CreateJsonMultivalueIndex(name, _, _, _, _)
        | CreateIndex(name, _, _, _)
        | AddConstraint(name, _)
        | DropConstraint(name, _, _, _)
        | DropForeignKeys(name, _, _)
        | DropForeignKeysAndAddIndex(name, _, _, _)
        | DropPrimaryKey name -> Some name
        | DropIndex(_, target, _) -> target
        | DropQualifiedIndex _
        | DropIndexBatch _
        | DropViewBatch _
        | DropTableBatch _ -> None
    // Indexes in PostgreSQL belong to their parent table's schema.
    // A caller-supplied one-part Catalog identity has no proven
    // physical schema: it can therefore collide with *any* explicit
    // schema and must never be filtered out by a qualified target.
    let possiblySameIndexSchema sourceDialect (left: SqlCatalogQualifiedName)
                                (right: SqlCatalogQualifiedName) =
        sourceDialect <> SqlAgentToolType.Postgres
        || left.Parts.Count <> 2
        || right.Parts.Count <> 2
        || String.Equals(left.Parts[0], right.Parts[0], StringComparison.Ordinal)
    let ambiguousIndexSchema sourceDialect (left: SqlCatalogQualifiedName)
                             (right: SqlCatalogQualifiedName) =
        // Keep existing conservative equality among two unqualified
        // Catalog owners; mixing an explicit and an unqualified
        // owner cannot establish a definite physical schema match.
        sourceDialect = SqlAgentToolType.Postgres
        && ((left.Parts.Count = 2) <> (right.Parts.Count = 2))
    let relationName (name: SqlCatalogQualifiedName) =
        name.Parts[name.Parts.Count - 1]
