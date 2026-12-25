namespace HsSqlCore.Compiler.Rewrite

open System
open System.Buffers
open System.Collections.Generic
open System.Collections.Immutable
open System.Globalization
open System.Security.Cryptography
open System.Text
open HsSqlCore.Compiler.Core.Compilation
open HsSqlCore.Compiler.Core.Pipeline
open HsSqlCore.Compiler.Enums
open HsSqlCore.Compiler.Models

module internal CompileEvidenceBuilder =

    let schemaVersion = "2026-09-02.1"

    [<Struct; NoEquality; NoComparison>]
    type private CapabilityBlock =
        { Items: ImmutableArray<SqlCompileCapabilityEvidence>
          Encoded: byte[] | null }

    type Context =
        private
            { SourceProfile: SqlCompileProfileEvidence
              TargetProfile: SqlCompileProfileEvidence
              SourceCapabilities: CapabilityBlock
              TargetCapabilities: CapabilityBlock
              Policy: SqlCompilePolicyEvidence
              Assurances: ImmutableArray<SqlCompileAssuranceEvidence> }

    let private ordinalIgnoreCaseCompare (left: string) (right: string) =
        let insensitive = StringComparer.OrdinalIgnoreCase.Compare(left, right)
        if insensitive <> 0 then insensitive else StringComparer.Ordinal.Compare(left, right)

    let private sortedStrings (values: seq<string>) =
        values
        |> Seq.sortWith ordinalIgnoreCaseCompare
        |> ImmutableArray.CreateRange

    let private settings (values: seq<string * string>) =
        values
        |> Seq.sortWith (fun (leftName, leftValue) (rightName, rightValue) ->
            let nameComparison = ordinalIgnoreCaseCompare leftName rightName
            if nameComparison <> 0 then nameComparison
            else StringComparer.Ordinal.Compare(leftValue, rightValue))
        |> Seq.map (fun (name, value) -> SqlCompileSettingEvidence(name, value))
        |> ImmutableArray.CreateRange

    let private relevantSessionModes provider (profile: SqlProviderCapabilityProfile) =
        match provider with
        | SqlAgentToolType.MySQL ->
            [ "ANSI"; "ANSI_QUOTES"; "NO_BACKSLASH_ESCAPES"; "PIPES_AS_CONCAT" ]
            |> Seq.filter profile.HasSessionMode
            |> sortedStrings
        | _ -> ImmutableArray<string>.Empty

    let private relevantSessionSettings provider (profile: SqlProviderCapabilityProfile) =
        let names =
            match provider with
            | SqlAgentToolType.MsSqlServer -> [ "CONCAT_NULL_YIELDS_NULL" ]
            | SqlAgentToolType.Sqlite -> [ "SQLITE_ENABLE_MATH_FUNCTIONS" ]
            | SqlAgentToolType.MySQL -> [ "MYSQL_HEATWAVE" ]
            // Oracle Set ALL uses this declared invariant to preserve values
            // under duplicate-preserving native and cross-dialect operations.
            | SqlAgentToolType.Oracle -> [ "NLS_SORT" ]
            | SqlAgentToolType.Firebird -> [ "DATABASE_SQL_DIALECT"; "CLIENT_SQL_DIALECT" ]
            | _ -> []
        names
        |> Seq.choose (fun name ->
            match profile.GetSessionSetting(name) with
            | null -> None
            | value -> Some(name, value))
        |> settings

    let private profileEvidence provider (profile: SqlProviderCapabilityProfile | null) =
        let serverVersion, compatibilityLevel, sessionModes, sessionSettings =
            match profile with
            | null ->
                null,
                Nullable<int>(),
                ImmutableArray<string>.Empty,
                ImmutableArray<SqlCompileSettingEvidence>.Empty
            | value ->
                let version =
                    match value.ServerVersion with
                    | null -> null
                    | version -> version.ToString()
                version,
                value.CompatibilityLevel,
                relevantSessionModes provider value,
                relevantSessionSettings provider value

        SqlCompileProfileEvidence(
            provider,
            serverVersion,
            compatibilityLevel,
            sessionModes,
            sessionSettings)

    let private capabilityStatus = function
        | SqlCapabilityStatus.Supported -> SqlCompileCapabilityStatus.Supported
        | SqlCapabilityStatus.Translated -> SqlCompileCapabilityStatus.Translated
        | SqlCapabilityStatus.Rejected -> SqlCompileCapabilityStatus.Rejected
        | value -> invalidOp ("Unknown capability status '" + string value + "'.")

    let private buildCapabilityEvidence side provider (profile: SqlProviderCapabilityProfile | null) =
        SqlCapabilityMatrix.ForProvider(provider, profile).Capabilities
        |> Seq.sortWith (fun left right ->
            let idComparison = ordinalIgnoreCaseCompare left.Id right.Id
            if idComparison <> 0 then idComparison
            else ordinalIgnoreCaseCompare left.Category right.Category)
        |> Seq.map (fun capability ->
            SqlCompileCapabilityEvidence(
                side,
                capability.Id,
                capability.Category,
                capabilityStatus capability.Status,
                capability.Detail))
        |> ImmutableArray.CreateRange

    [<AbstractClass>]
    type private Utf8Writer() =
        let pool = ArrayPool<byte>.Shared
        let encoding = Encoding.UTF8
        let mutable buffer = pool.Rent(8192)
        let mutable pending = 0
        let mutable disposed = false

        // Keep the original token bytes and order, batching small writes as the
        // capability matrix grows. Never split a string across encodings.
        abstract Write: buffer: byte[] * count: int -> unit

        member this.Flush() =
            if pending > 0 then
                this.Write(buffer, pending)
                pending <- 0

        member this.AppendEncoded(bytes: byte[]) =
            this.Flush()
            this.Write(bytes, bytes.Length)

        member private this.EnsureCapacity(required: int) =
            if required > buffer.Length - pending then this.Flush()
            if required > buffer.Length then
                let replacement = pool.Rent(required)
                pool.Return(buffer)
                buffer <- replacement

        member this.Append(value: string) =
            if disposed then
                raise (ObjectDisposedException("Utf8Writer"))
            if not (String.IsNullOrEmpty(value)) then
                let required = encoding.GetByteCount(value)
                this.EnsureCapacity(required)
                pending <- pending + encoding.GetBytes(value, 0, value.Length, buffer, pending)

        member this.AppendNullToken() =
            this.Append("-1:;")

        member this.AppendToken(value: string) =
            this.Append(value.Length.ToString(CultureInfo.InvariantCulture))
            this.Append(":")
            this.Append(value)
            this.Append(";")

        member this.AppendInt(value: int) =
            this.AppendToken(value.ToString(CultureInfo.InvariantCulture))

        member this.AppendBool(value: bool) =
            this.AppendToken(if value then "1" else "0")

        interface IDisposable with
            member _.Dispose() =
                if not disposed then
                    disposed <- true
                    pool.Return(buffer)
                    buffer <- [||]

    let private appendCapabilities (writer: Utf8Writer) (block: CapabilityBlock) =
        match block.Encoded with
        | null ->
            let items = block.Items
            writer.AppendInt(items.Length)
            for i = 0 to items.Length - 1 do
                let capability = items[i]
                writer.AppendInt(int capability.Side)
                writer.AppendToken(capability.Id)
                writer.AppendToken(capability.Category)
                writer.AppendInt(int capability.Status)
        | bytes -> writer.AppendEncoded(bytes)

    // Serialize the immutable, profile-free snapshot once per provider and side.
    // Use the same framing as custom profiles. Only these fixed bytes are shared,
    // never a caller's policy, profile, query, or a mutable hash instance.
    let private defaultCapabilityBlock side provider =
        let block = { Items = buildCapabilityEvidence side provider null; Encoded = null }
        use stream = new IO.MemoryStream()
        use writer =
            { new Utf8Writer() with
                override _.Write(buffer, count) = stream.Write(buffer, 0, count) }
        appendCapabilities writer block
        writer.Flush()
        { block with Encoded = stream.ToArray() }

    // Only the profile-free projection is constant. Never cache caller settings or
    // the mutable array exposed by the public matrix through IReadOnlyList.
    let private defaultCapabilities =
        [ for provider in Enum.GetValues<SqlAgentToolType>() do
              for side in [ SqlCompileCapabilitySide.Source; SqlCompileCapabilitySide.Target ] do
                  yield struct (provider, side), lazy (defaultCapabilityBlock side provider) ]
        |> dict

    let private capabilityEvidence side provider (profile: SqlProviderCapabilityProfile | null) =
        match profile with
        | null ->
            match defaultCapabilities.TryGetValue(struct (provider, side)) with
            | true, cached -> cached.Value
            | _ -> { Items = buildCapabilityEvidence side provider null; Encoded = null }
        | value -> { Items = buildCapabilityEvidence side provider value; Encoded = null }

    let private joinColumns (columns: ImmutableArray<string>) =
        if columns.IsDefaultOrEmpty then String.Empty
        else String.Join("|", columns)

    let private nonNullText (value: string | null) =
        match value with
        | null -> String.Empty
        | nonNull -> nonNull

    let private conflictAssuranceEvidence (assurance: DmlConflictTargetAssurance) =
        let details =
            [
                "primaryKeyColumns", joinColumns assurance.PrimaryKeyColumns
                "matchedUniqueKeyColumns", joinColumns assurance.MatchedUniqueKeyColumns
                "matchedUniqueKeyName", nonNullText assurance.MatchedUniqueKeyName
                "matchedUniqueKeyIsPrimaryKey", assurance.MatchedUniqueKeyIsPrimaryKey.ToString(CultureInfo.InvariantCulture)
                "enforcedUniqueKeyCount", assurance.EnforcedUniqueKeyCount.ToString(CultureInfo.InvariantCulture)
                "hasUnsupportedEnforcedUniqueKeys", assurance.HasUnsupportedEnforcedUniqueKeys.ToString(CultureInfo.InvariantCulture)
                "isSoleEnforcedUniqueKey", assurance.IsSoleEnforcedUniqueKey.ToString(CultureInfo.InvariantCulture)
                "sourceRowsUniqueByInsertColumns", joinColumns assurance.SourceRowsUniqueByInsertColumns
            ]
            |> settings
        SqlCompileAssuranceEvidence("dml.conflict_target", details)

    let private resultRowAssuranceEvidence (assurance: DmlResultRowAssurance) =
        let details =
            [
                "targetTable", assurance.TargetTable
                "operation", assurance.Operation.ToString()
            ]
            |> settings
        SqlCompileAssuranceEvidence("dml.result_rows", details)

    let private assuranceEvidence
        (conflictTargetAssurance: DmlConflictTargetAssurance | null)
        (resultRowAssurance: DmlResultRowAssurance | null)
        (schemaDigest: string option) =

        match conflictTargetAssurance, resultRowAssurance, schemaDigest with
        | null, null, None -> ImmutableArray<SqlCompileAssuranceEvidence>.Empty
        | _ ->
            [
                match conflictTargetAssurance with
                | Null -> ()
                | NonNull value -> yield conflictAssuranceEvidence value
                match resultRowAssurance with
                | Null -> ()
                | NonNull value -> yield resultRowAssuranceEvidence value
                match schemaDigest with
                | Some digest ->
                    yield SqlCompileAssuranceEvidence(
                        "sqlcore.schema_snapshot",
                        settings [ "sha256", digest ])
                | None -> ()
            ]
            |> Seq.sortBy (fun evidence -> evidence.Kind)
            |> ImmutableArray.CreateRange

    let create
        sourceProvider
        targetProvider
        (sourceProfile: SqlProviderCapabilityProfile | null)
        (targetProfile: SqlProviderCapabilityProfile | null)
        (conflictTargetAssurance: DmlConflictTargetAssurance | null)
        (resultRowAssurance: DmlResultRowAssurance | null)
        policyVersion
        queryMaxRows
        requireUpdatePredicate
        requireDeletePredicate
        (allowedTables: string list option)
        (schemaDigest: string option) =

        let allowed =
            match allowedTables with
            | None -> ImmutableArray<string>.Empty
            | Some values -> values |> sortedStrings

        { SourceProfile = profileEvidence sourceProvider sourceProfile
          TargetProfile = profileEvidence targetProvider targetProfile
          SourceCapabilities =
            capabilityEvidence SqlCompileCapabilitySide.Source sourceProvider sourceProfile
          TargetCapabilities =
            capabilityEvidence SqlCompileCapabilitySide.Target targetProvider targetProfile
          Policy =
            SqlCompilePolicyEvidence(
                policyVersion,
                queryMaxRows,
                requireUpdatePredicate,
                requireDeletePredicate,
                allowed)
          Assurances =
            assuranceEvidence conflictTargetAssurance resultRowAssurance schemaDigest }

    let private appendProfile (writer: Utf8Writer) (profile: SqlCompileProfileEvidence) =
        writer.AppendInt(int profile.Provider)
        match profile.ServerVersion with
        | null -> writer.AppendNullToken()
        | serverVersion -> writer.AppendToken(serverVersion)
        if profile.CompatibilityLevel.HasValue then
            writer.AppendToken(
                profile.CompatibilityLevel.Value.ToString(CultureInfo.InvariantCulture))
        else
            writer.AppendNullToken()
        writer.AppendInt(profile.SessionModes.Length)
        for i = 0 to profile.SessionModes.Length - 1 do
            writer.AppendToken(profile.SessionModes[i])
        writer.AppendInt(profile.SessionSettings.Length)
        for i = 0 to profile.SessionSettings.Length - 1 do
            let item = profile.SessionSettings[i]
            writer.AppendToken(item.Name)
            writer.AppendToken(item.Value)

    let private appendPolicy (writer: Utf8Writer) (policy: SqlCompilePolicyEvidence) =
        writer.AppendToken(policy.PolicyVersion)
        writer.AppendInt(policy.QueryMaxRows)
        writer.AppendBool(policy.RequireUpdatePredicate)
        writer.AppendBool(policy.RequireDeletePredicate)
        writer.AppendInt(policy.AllowedTables.Length)
        for i = 0 to policy.AllowedTables.Length - 1 do
            writer.AppendToken(policy.AllowedTables[i])

    let private appendAssurances
        (writer: Utf8Writer)
        (assurances: ImmutableArray<SqlCompileAssuranceEvidence>) =
        writer.AppendInt(assurances.Length)
        for i = 0 to assurances.Length - 1 do
            let assurance = assurances[i]
            writer.AppendToken(assurance.Kind)
            writer.AppendInt(assurance.Details.Length)
            for j = 0 to assurance.Details.Length - 1 do
                let detail = assurance.Details[j]
                writer.AppendToken(detail.Name)
                writer.AppendToken(detail.Value)

    let private fingerprint context verdict decisionBoundary decisionCode =
        use hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256)
        use writer =
            { new Utf8Writer() with
                override _.Write(buffer, count) = hash.AppendData(buffer, 0, count) }
        writer.AppendToken(schemaVersion)
        writer.AppendToken(SqlCapabilityMatrix.Version)
        appendProfile writer context.SourceProfile
        appendProfile writer context.TargetProfile
        appendCapabilities writer context.SourceCapabilities
        appendCapabilities writer context.TargetCapabilities
        appendPolicy writer context.Policy
        appendAssurances writer context.Assurances
        writer.AppendInt(int verdict)
        writer.AppendInt(int decisionBoundary)
        writer.AppendToken(decisionCode)
        writer.Flush()
        hash.GetHashAndReset()
        |> Convert.ToHexString
        |> fun value -> value.ToLowerInvariant()

    let build context verdict decisionBoundary decisionCode (planFingerprint: string | null) =
        if String.IsNullOrWhiteSpace(decisionCode) then
            invalidArg "decisionCode" "Compile-evidence decision code cannot be empty."
        let normalizedPlanFingerprint =
            if String.IsNullOrWhiteSpace(planFingerprint) then null else planFingerprint
        SqlCompileEvidence(
            schemaVersion,
            SqlCapabilityMatrix.Version,
            context.SourceProfile,
            context.TargetProfile,
            context.SourceCapabilities.Items,
            context.TargetCapabilities.Items,
            context.Policy,
            context.Assurances,
            verdict,
            decisionBoundary,
            decisionCode,
            normalizedPlanFingerprint,
            fingerprint context verdict decisionBoundary decisionCode)

    let reclassify
        (evidence: SqlCompileEvidence)
        verdict
        decisionBoundary
        decisionCode
        (planFingerprint: string | null) =

        if Object.ReferenceEquals(evidence, null) then nullArg "evidence"
        let context =
            { SourceProfile = evidence.SourceProfile
              TargetProfile = evidence.TargetProfile
              SourceCapabilities = { Items = evidence.SourceCapabilities; Encoded = null }
              TargetCapabilities = { Items = evidence.TargetCapabilities; Encoded = null }
              Policy = evidence.Policy
              Assurances = evidence.Assurances }
        build context verdict decisionBoundary decisionCode planFingerprint
