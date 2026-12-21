namespace HsSqlCore.Compiler.Core.Binding

open System.Collections.Immutable

[<Sealed>]
type QueryAliasFact(alias: string, target: string, scopeId: int) =
    member _.Alias = alias
    member _.Target = target
    member _.ScopeId = scopeId

[<Sealed>]
type QueryFacts(referencedTables: ImmutableHashSet<string>, aliases: ImmutableArray<QueryAliasFact>, containsSubquery: bool, containsCte: bool) =
    member _.ReferencedTables = referencedTables
    member _.Aliases = aliases
    member _.ContainsSubquery = containsSubquery
    member _.ContainsCte = containsCte

namespace HsSqlCore.Compiler.Core.Compilation

open System
open HsSqlCore.Compiler.Core.Binding

/// Immutable result for a parser-native query compilation that also exposes audit/inspection facts
/// derived from the exact bound document consumed by the compiler pipeline.
[<Sealed>]
type CompiledQueryWithFacts(command: CompiledSqlCommand, facts: QueryFacts) =
    do
        ArgumentNullException.ThrowIfNull(command)
        ArgumentNullException.ThrowIfNull(facts)

    member _.Command = command
    member _.Facts = facts
