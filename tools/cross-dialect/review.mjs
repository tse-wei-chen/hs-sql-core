import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const dispositions = new Set(['BoundedImplementationCandidate','ProfileOrEnvironment','NoGeneralPortableContract','NameOrOverloadAudit','DeferredSideEffect','ExistingBoundedContract']);

// A reviewed queue entry is not a positive capability or live parity result.
// Check exact ID/target coverage so additions cannot silently escape review.
export function review(candidates, spec) {
    const keys = new Set(), groups = new Map(), records = [], totals = {};
    for (const row of candidates) {
        assert.equal(row.classification, 'PotentialDirectionalGapReview');
        const k = row.target + '/' + row.id;
        assert(!keys.has(k),'Duplicate candidate: '+k);
        keys.add(k);
        const group = spec.groups[row.id];
        assert(group && group.targets.includes(row.target),'Unreviewed candidate: '+k);
        const present = groups.get(row.id) ?? new Set();
        present.add(row.target); groups.set(row.id,present);
        const decision = group.overrides?.[row.target] ?? group;
        assert(dispositions.has(decision.disposition),k);
        assert(decision.reason?.length && decision.nextEvidence?.length,k);
        const references = [...new Set([row.target,...row.candidateSources,...group.references,...decision.references])];
        const urls = references.map(ref=>{
            assert(spec.references[ref]?.startsWith('https://'),'Unknown reference '+ref);
            return spec.references[ref];
        });
        totals[decision.disposition]=(totals[decision.disposition]??0)+1;
        records.push({...row,disposition:decision.disposition,reason:decision.reason,
            nextEvidence:decision.nextEvidence,references:urls,reviewEvidence:'contract-triage',
            semanticProof:'NotRun'});
    }
    assert.equal(groups.size,Object.keys(spec.groups).length,'Stale review group');
    for (const [id,group] of Object.entries(spec.groups)) {
        assert.equal(group.targets.length,new Set(group.targets).size,'Duplicate reviewed target '+id);
        assert.deepEqual([...groups.get(id)].sort(),[...group.targets].sort(),'Stale reviewed target '+id);
        for (const target of Object.keys(group.overrides??{})) assert(group.targets.includes(target),'Stale override');
    }
    records.sort((a,b)=>a.id.localeCompare(b.id)||a.target.localeCompare(b.target));
    return {records,summary:{candidateRecords:records.length,capabilityIds:groups.size,totals,semanticPasses:0}};
}
function main() {
    const dir=process.argv[2]??'artifacts/cross-dialect/inventory';
    const candidates=readFileSync(resolve(dir,'candidates.jsonl'),'utf8').trimEnd().split(/\r?\n/).map(JSON.parse);
    const spec=JSON.parse(readFileSync('tools/cross-dialect/review.json','utf8'));
    const {records,summary}=review(candidates,spec);
    writeFileSync(resolve(dir,'reviewed.jsonl'),records.map(r=>JSON.stringify(r)).join('\n')+'\n');
    writeFileSync(resolve(dir,'review-summary.json'),JSON.stringify(summary,null,2)+'\n');
    console.log(JSON.stringify(summary,null,2));
}
if(process.argv[1] && resolve(process.argv[1])===fileURLToPath(import.meta.url)) main();
