namespace HsSqlCore.Compiler.Rewrite

open System
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Core.Pipeline
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models
open HsSqlCore.Compiler.Rewrite.CoreModel
open HsSqlCore.Compiler.Rewrite.RewritePolicy
open HsSqlCore.Compiler.Rewrite.Typestate

open HsSqlCore.Compiler.Rewrite.RewriteCompilerDialect

/// Assemble already proven dialect inputs and execution policy for the pipeline.
module internal CompilerOptions =

    let private verifiedSource source semantics sourceProfile =
        RewritePipeline.VerifiedSource.create
            (sourceDialect source)
            semantics
            sourceProfile

    let private verifiedTarget source target targetProfile resultRowAssurance =
        RewritePipeline.VerifiedTarget.create
            (targetRuntime target targetProfile)
            targetProfile
            (targetExpressionProofs source target targetProfile)
            (targetJoinProofs target targetProfile)
            (targetNullOrdering target)
            (targetDmlProofs source target targetProfile resultRowAssurance)

    let compileOptions source semantics target sourceProfile targetProfile conflictTargetAssurance resultRowAssurance policy allowed schemaSnapshot liveKeyAssurance sqlServerLiveProof =
        RewritePipeline.createOptions
            (verifiedSource source semantics sourceProfile)
            (verifiedTarget source target targetProfile resultRowAssurance)
            (conflictProofs source target targetProfile conflictTargetAssurance)
            policy
            allowed
            schemaSnapshot
            liveKeyAssurance
            sqlServerLiveProof
