# Compiler source map

The compiler uses `HsSqlCore.Compiler` as its root namespace. The assembly
retains the name `HsSqlAgent.SqlCore`. Folders group related code.
Namespaces and access modifiers define the API surface.

## Where to start

| Task | Entry points |
| --- | --- |
| Trace a public call | [Api/Facade.fs](Api/Facade.fs), then [Pipeline/Pipeline.fs](Pipeline/Pipeline.fs) |
| Change an exposed type or document operation | Contracts, Core and Api |
| Change tokenization, grammar or statement classification | Parsing |
| Inspect shared AST types and stage transitions | [Core/CoreModel.fs](Core/CoreModel.fs) and [Core/Typestate.fs](Core/Typestate.fs) |
| Resolve schema objects and names | Catalog and Binding |
| Derive statement semantics and check constraints | Analysis and Validation |
| Check dialect support or execution restrictions | Capabilities and Policy |
| Generate target SQL or preview schema changes | Rendering and Ddl |

## Responsibility boundaries

- [SourceDialect](Parsing/SourceDialect.fs) defines source semantics.
  [ParserState](Parsing/ParserState.fs) tracks the token cursor and completed
  parse boundaries. [Parser](Parsing/Parser.fs) implements the grammar.
- For dialect support, start with [DML](Capabilities/DmlRules.fs),
  [queries](Capabilities/QueryRules.fs), or [expressions](Capabilities/ExpressionRules.fs).
  [FunctionRegistry](Capabilities/FunctionRegistry.fs) maps function names to
  canonical contracts and source dialect rules.
- [RenderContext](Rendering/RenderContext.fs) manages parameter bindings,
  deferred SQL text and output limits. [Renderer](Rendering/Renderer.fs)
  chooses SQL syntax for the target dialect.
- [ScriptAnalyzer](Analysis/ScriptAnalyzer.fs) coordinates statements and
  transaction state. [DdlAnalysis](Analysis/DdlAnalysis.fs) computes changes
  to the simulated catalog for one DDL statement.
- [Stages](Pipeline/Stages.fs) controls validation order.
  [SemanticValidation](Validation/SemanticValidation.fs) checks expressions
  in their clause context and validates mutation predicates.
  [AggregateValidation](Validation/AggregateValidation.fs) walks the document
  and validates source and target capabilities.
- Existing internal modules retain their `Rewrite` prefix. For example,
  `RewriteParser` lives in [Parsing/Parser.fs](Parsing/Parser.fs).
  Keep the rewrite namespace internal and database drivers outside the compiler.
  [CompilerBoundaryTests](../../tests/SqlCore.Test/Services/Compiler/Architecture/CompilerBoundaryTests.cs)
  checks exported types and direct assembly references.

## Adding an F# file

Place the file with its related code. In [HsSqlCore.Compiler.fsproj](HsSqlCore.Compiler.fsproj),
insert its `Compile` entry after its dependencies and before its first consumer.
Keep entries from different folders interleaved where needed. For example,
[Parsing/StatementDispatch.fs](Parsing/StatementDispatch.fs)
uses [Analysis/SchemaAnalyzer.fs](Analysis/SchemaAnalyzer.fs).

Run `dotnet test tests/SqlCore.Test -c Release` from the repository root to
exercise both target frameworks.
