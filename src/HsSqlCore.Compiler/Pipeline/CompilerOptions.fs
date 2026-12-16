namespace HsSqlAgent.SqlCore.Rewrite

open System
open HsSqlAgent.SqlCore.Core.Compilation
open HsSqlAgent.SqlCore.Core.Pipeline
open HsSqlAgent.SqlCore.Enums
open HsSqlAgent.SqlCore.Models
open HsSqlAgent.SqlCore.Rewrite.CoreModel
open HsSqlAgent.SqlCore.Rewrite.RewritePolicy
open HsSqlAgent.SqlCore.Rewrite.Typestate

open HsSqlAgent.SqlCore.Rewrite.RewriteCompilerDialect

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
