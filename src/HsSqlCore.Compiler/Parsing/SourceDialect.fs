namespace HsSqlCore.Compiler.Rewrite

open System
open System.Globalization
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.SqlParsing
open HsSqlCore.Compiler.SqlSyntax
open HsSqlCore.Compiler.Rewrite.RewriteLexer
open HsSqlCore.Compiler.Rewrite.Typestate

module internal SourceDialectConfig =

    type SourceDialect = PostgreSql | MySql | SqlServer | SQLite | Oracle | Firebird

    type MySqlPipesSemantics =
        | RejectAmbiguousPipes
        | PipesAsConcat

    type SourceSemantics =
        { EnforceDialectSyntax: bool
          MySqlPipes: MySqlPipesSemantics
          MySqlNoBackslashEscapes: bool
          MySqlNullSafeEqualitySyntax: CapabilityProof
          MySqlJsonArrowSyntax: CapabilityProof
          MySqlJsonTextArrowSyntax: CapabilityProof
          PostgresJsonArrowSyntax: CapabilityProof
          OraclePeerFrameSyntax: CapabilityProof
          DistinctFromSyntax: CapabilityProof
          Joins: JoinProofs
          Expressions: ExpressionProofs
          Dml: DmlProofs
          SqlServerWithMutationCte: CapabilityProof
          MySqlOrdinaryCte: CapabilityProof
          MySqlWithUpdateCte: CapabilityProof
          SqliteWithUpdateCte: CapabilityProof
          MySqlWithDeleteCte: CapabilityProof
          SqliteWithDeleteCte: CapabilityProof
          OnConflict: CapabilityProof
          Ordering: SourceOrderingProofs
          FetchPercent: CapabilityProof
          FetchWithTies: CapabilityProof
          ApplyJoin: CapabilityProof
          TableSample: CapabilityProof
          TableRotation: CapabilityProof
          NaturalJoin: CapabilityProof
          LateralDerivedTable: CapabilityProof
          RecursiveCte: CapabilityProof
          SetAll: CapabilityProof
          OracleExceptSyntax: CapabilityProof
          Lexical: RewriteLexer.LexicalSemantics }

    module SourceSemantics =
        let private permissiveJoins =
            { RightJoin = ProvenCapability
              FullJoin = ProvenCapability }

        let private permissiveFilterPredicate =
            { OuterReference = ProvenCapability
              Subquery = ProvenCapability
              WindowFunction = ProvenCapability }

        let private permissiveExpressions =
            { ILike = ProvenCapability
              DistinctFrom = ProvenCapability
              IntervalLiteral = ProvenCapability
              RegexMatch = ProvenCapability
              AggregateFilter = ProvenCapability
              QuotedFunction = ProvenCapability
              QualifiedFunction = ProvenCapability
              OffsetTimestamp = ProvenCapability
              FirebirdTimeZoneType = ProvenCapability
              FirebirdExtendedDecimal = ProvenCapability
              StandaloneTime = ProvenCapability
              FilterPredicate = permissiveFilterPredicate }

        let private permissiveDml =
            { Returning = ProvenCapability
              ReturningExpression = ProvenCapability
              TargetAlias = ProvenCapability
              TargetAliasComposition = ProvenCapability
              UpdateFrom = ProvenCapability
              DeleteUsing = ProvenCapability
              Merge = ProvenCapability
              SqlServerOutput = OutputAssuranceNotRequired }

        let private permissiveOrdering =
            { NullsFirst = ProvenCapability
              NullsLast = ProvenCapability }

        let defaultValue =
            { EnforceDialectSyntax = false
              MySqlPipes = RejectAmbiguousPipes
              MySqlNoBackslashEscapes = false
              MySqlNullSafeEqualitySyntax = ProvenCapability
              MySqlJsonArrowSyntax = ProvenCapability
              MySqlJsonTextArrowSyntax = ProvenCapability
              PostgresJsonArrowSyntax = ProvenCapability
              OraclePeerFrameSyntax = ProvenCapability
              DistinctFromSyntax = ProvenCapability
              Joins = permissiveJoins
              Expressions = permissiveExpressions
              Dml = permissiveDml
              SqlServerWithMutationCte = ProvenCapability
              MySqlOrdinaryCte = ProvenCapability
              MySqlWithUpdateCte = ProvenCapability
              SqliteWithUpdateCte = ProvenCapability
              MySqlWithDeleteCte = ProvenCapability
              SqliteWithDeleteCte = ProvenCapability
              OnConflict = ProvenCapability
              Ordering = permissiveOrdering
              FetchPercent = ProvenCapability
              FetchWithTies = ProvenCapability
              ApplyJoin = ProvenCapability
              TableSample = ProvenCapability
              TableRotation = ProvenCapability
              NaturalJoin = ProvenCapability
              LateralDerivedTable = ProvenCapability
              RecursiveCte = ProvenCapability
              SetAll =
                RejectedCapability(CapabilityRejection.create
                    CapabilitySide.SourceCapability
                    "Duplicate-preserving set syntax requires explicit source capability proof")
              OracleExceptSyntax = ProvenCapability
              Lexical = RewriteLexer.LexicalSemantics.standard }

        let mysqlPipesAsConcat =
            { EnforceDialectSyntax = true
              MySqlPipes = PipesAsConcat
              MySqlNoBackslashEscapes = false
              MySqlNullSafeEqualitySyntax = ProvenCapability
              MySqlJsonArrowSyntax = ProvenCapability
              MySqlJsonTextArrowSyntax = ProvenCapability
              PostgresJsonArrowSyntax = ProvenCapability
              OraclePeerFrameSyntax = ProvenCapability
              DistinctFromSyntax = ProvenCapability
              Joins = permissiveJoins
              Expressions = permissiveExpressions
              Dml = permissiveDml
              SqlServerWithMutationCte = ProvenCapability
              MySqlOrdinaryCte = ProvenCapability
              MySqlWithUpdateCte = ProvenCapability
              SqliteWithUpdateCte = ProvenCapability
              MySqlWithDeleteCte = ProvenCapability
              SqliteWithDeleteCte = ProvenCapability
              OnConflict = ProvenCapability
              Ordering = permissiveOrdering
              FetchPercent = ProvenCapability
              FetchWithTies = ProvenCapability
              ApplyJoin = ProvenCapability
              TableSample = ProvenCapability
              TableRotation = ProvenCapability
              NaturalJoin = ProvenCapability
              LateralDerivedTable = ProvenCapability
              RecursiveCte = ProvenCapability
              SetAll =
                RejectedCapability(CapabilityRejection.create
                    CapabilitySide.SourceCapability
                    "Duplicate-preserving set syntax requires explicit source capability proof")
              OracleExceptSyntax = ProvenCapability
              Lexical = RewriteLexer.LexicalSemantics.mysql false false }
