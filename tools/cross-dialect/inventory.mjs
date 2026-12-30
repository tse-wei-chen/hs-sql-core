// Directional inventory, not a declaration of source syntax or semantic parity.
import assert from 'node:assert/strict';
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

export const providers = ['Firebird', 'MsSqlServer', 'MySQL', 'Oracle', 'Postgres', 'Sqlite'];
const statuses = new Set(['Supported', 'Translated', 'Rejected']);
const admitted = row => row && ['Supported', 'Translated'].includes(row.status);
const profiled = row => row && ['Supported', 'Translated'].includes(row.profiledStatus);
const key = (provider, id) => provider + '/' + id;
const bump = (counts, name) => { counts[name] = (counts[name] ?? 0) + 1; };
const nativeOnly = row => /\bnative[- ]only\b|\bsame[- ]provider\b|\bcross[- ]provider (?:lowering|translation|targets) remains? (?:rejected|fail-closed)/i.test(row?.profiledDetail ?? row?.detail ?? '');
const priority = category => ['aggregate','expression','query','join','window','numeric','temporal','operator','json'].includes(category) ? 'P0' : ['dml','function'].includes(category) ? 'P1' : 'P2';
export function parseScope(input) {
    const [header, ...lines] = input.trimEnd().split(/\r?\n/);
    assert.equal(header, 'provider\tscope\trequirement\tnames');
    const scope = new Map();
    for (const line of lines) {
        const [provider, classification, requirement, names] = line.split('\t');
        assert(providers.includes(provider) && ['Internal','Unimplemented','Conditional','Public'].includes(classification) && requirement && names);
        for (const name of names.split(' ')) {
            const k = key(provider, 'function.' + name);
            assert(!scope.has(k), k);
            scope.set(k, { classification, requirement });
        }
    }
    return scope;
}
function classify(source, target, sourceScope, targetScope) {
    if (['Internal', 'Unimplemented'].includes(sourceScope?.classification)) return 'SourceOutsideScope';
    if (!source) return 'SourceUndeclared';
    if (!admitted(source) && !profiled(source) && !['Conditional','Public'].includes(sourceScope?.classification))
        return 'SourceNotAdmitted';
    if (['Internal', 'Unimplemented'].includes(targetScope?.classification)) return 'TargetOutsideScope';
    if (nativeOnly(source) || nativeOnly(target)) return 'NativeOnlyContractReview';
    if (!admitted(source) || sourceScope?.classification === 'Conditional') return 'SourcePrerequisiteReview';
    if (!target) return 'TargetUndeclaredReview';
    if (!admitted(target) && profiled(target)) return 'VersionProfileReview';
    if (targetScope?.classification === 'Conditional') return 'TargetPrerequisiteReview';
    if (!admitted(target)) return 'RejectedTargetReview';
    return 'DeclaredTargetNeedsDirectionalProof';
}
export function inventory(rows, scope) {
    const ledger = new Map();
    const ids = new Map();
    const counts = {};
    const profileCounts = {};
    const providerCounts = {};
    for (const row of rows) {
        assert(providers.includes(row.provider) && typeof row.id === 'string');
        const k = key(row.provider,row.id);
        assert(!ledger.has(k), 'Duplicate ledger row: ' + k);
        ledger.set(k,row);
        if (!Object.hasOwn(row,'status')) {
            assert(row.id.startsWith('analysis.'), 'Unknown status-less entry: ' + k);
            bump(counts,'Analysis'); bump(profileCounts,'Analysis');
            bump(providerCounts[row.provider] ??= {},'Analysis');
            continue;
        }
        assert(statuses.has(row.status) && statuses.has(row.profiledStatus), k);
        assert(row.detail && row.serverVersion && row.category, k);
        bump(counts,row.status); bump(profileCounts,row.profiledStatus);
        bump(providerCounts[row.provider] ??= {},row.status);
        if (ids.has(row.id)) assert.equal(ids.get(row.id),row.category,k);
        ids.set(row.id,row.category);
    }
    const allIds = [...ids.keys()].sort();
    const directions = [];
    const directionCounts = {};
    const rejected = [];
    const rejectedCounts = {};
    for (const source of providers) {
        for (const target of providers) {
            if (source === target) continue;
            const pair = source + '->' + target;
            const totals = directionCounts[pair] = {};
            for (const id of allIds) {
                const a = ledger.get(key(source,id)), b = ledger.get(key(target,id));
                const sa = scope.get(key(source,id)), sb = scope.get(key(target,id));
                const classification = classify(a,b,sa,sb);
                bump(totals, classification);
                directions.push({source,target,id,category:ids.get(id),priority:priority(ids.get(id)),
                    sourceStatus:a?.status ?? null, targetStatus:b?.status ?? null,
                    sourceProfile:a?.profiledStatus ?? null,targetProfile:b?.profiledStatus ?? null,
                    sourceVersion:a?.serverVersion ?? null,targetVersion:b?.serverVersion ?? null,
                    sourceScope:sa ?? null,targetScope:sb ?? null,classification,
                    evidence:'ledger-only', semanticProof:'NotRun'});
            }
        }
    }
    assert.equal(directions.length, providers.length * (providers.length - 1) * allIds.length);
    for (const row of rows.filter(r => r.status === 'Rejected')) {
        const s = scope.get(key(row.provider,row.id));
        const candidates = providers.filter(p => p !== row.provider).filter(p => {
            const other = ledger.get(key(p,row.id));
            const otherScope = scope.get(key(p,row.id));
            return !['Internal','Unimplemented'].includes(otherScope?.classification) &&
                (admitted(other) || profiled(other) || ['Public','Conditional'].includes(otherScope?.classification));
        });
        let classification;
        if (['Internal','Unimplemented'].includes(s?.classification)) classification = 'OutsideScopeOrUnimplemented';
        else if (profiled(row)) classification = 'VersionProfileReview';
        else if (s?.classification === 'Conditional') classification = 'EnvironmentPrerequisiteReview';
        else if (nativeOnly(row) || (candidates.length && candidates.every(p => nativeOnly(ledger.get(key(p,row.id)))))) classification = 'NativeOnlyContractReview';
        else if (candidates.length && candidates.every(p => !admitted(ledger.get(key(p,row.id))) || scope.get(key(p,row.id))?.classification === 'Conditional')) classification = 'SourcePrerequisiteReview';
        else if (candidates.length) classification = 'PotentialDirectionalGapReview';
        else classification = 'NoAdmittedSameIdSourceReview';
        bump(rejectedCounts,classification);
        rejected.push({target:row.provider,id:row.id,category:row.category,priority:priority(row.category),
            classification,candidateSources:candidates,status:row.status,profiledStatus:row.profiledStatus,
            version:row.serverVersion,scope:s ?? null,detail:row.detail,profiledDetail:row.profiledDetail ?? null,
            evidence:'ledger-only', semanticProof:'NotRun'});
    }
    assert.equal(rejected.length,counts.Rejected ?? 0);
    return {directions,rejected,summary:{matrix:rows[0]?.matrix,records:rows.length,capabilityIds:ids.size,counts,profileCounts,providerCounts,
        rejectedCounts,directionCounts,directionRows:directions.length,rejectedRows:rejected.length}};
}

function main() {
    const root = process.argv[2] ?? '.';
    const output = process.argv[3] ?? 'artifacts/cross-dialect/inventory';
    const rows = readFileSync(resolve(root,'docs/capabilities.jsonl'),'utf8').trimEnd().split(/\r?\n/).map(JSON.parse);
    const scope = parseScope(readFileSync(resolve(root,'src/HsSqlCore.Compiler/Capabilities/NativeScope.tsv'),'utf8'));
    const {directions,rejected,summary} = inventory(rows,scope);
    mkdirSync(output,{recursive:true});
    const candidates = rejected.filter(row=>row.classification==='PotentialDirectionalGapReview')
        .sort((a,b)=>a.priority.localeCompare(b.priority)||a.target.localeCompare(b.target)||a.id.localeCompare(b.id));
    for (const [name,data] of [['directions',directions],['rejected',rejected],['candidates',candidates]]) {
        writeFileSync(resolve(output,name+'.jsonl'),data.map(row=>JSON.stringify(row)).join('\n')+'\n');
    }
    writeFileSync(resolve(output,'summary.json'),JSON.stringify(summary,null,2)+'\n');
    console.log(JSON.stringify({matrix:summary.matrix,records:summary.records,counts:summary.counts,
        directionRows:summary.directionRows,rejectedCounts:summary.rejectedCounts},null,2));
}
if (process.argv[1] && resolve(process.argv[1]) === fileURLToPath(import.meta.url)) main();
