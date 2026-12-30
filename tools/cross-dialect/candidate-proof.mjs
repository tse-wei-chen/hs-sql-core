import assert from 'node:assert/strict';
import { readFileSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { createHash } from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { fixtureDirections } from './compare.mjs';

// Use the immutable PR #91 queue, not the changing current matrix: removing
// a rejection must never shrink the 82-item proof denominator.
export function candidateProof(queue, cases, report) {
    assert.equal(queue.length,82,'PR #91 candidate denominator');
    const digest=value=>createHash('sha256').update(JSON.stringify(value)).digest('hex');
    assert.equal(digest(queue),'58de298b0713a50140f6d3b980347ee6683710be851f6ebd22fef474fe02b9d0',
        'PR #91 candidate identities or source sets changed');
    const baseline=cases.filter(c=>!c.directions);
    assert.equal(baseline.length,21,'PR #91 regression fixture count changed');
    assert.equal(digest(baseline),'8b42f9cded664371a19355112147e9da88a9a63c629c96378501e3bffa49f7f5',
        'PR #91 regression fixtures changed');
    const key=(id,target)=>JSON.stringify([id,target]);
    const items=new Map(queue.map(row=>[key(row.id,row.target),{...row,fixtures:[]}]));
    assert.equal(items.size,82,'Duplicated PR #91 candidate');
    const observations=new Map();
    for(const row of report.results) {
        const k=JSON.stringify([row.id,row.source,row.target]);
        assert(!observations.has(k),'Repeated comparison result: '+k);
        observations.set(k,row);
    }
    for(const fixture of cases.filter(c=>c.directions)) {
        assert.equal(fixture.required,true,'Candidate fixtures must be required');
        for(const {source,target} of fixtureDirections(fixture)) {
            const item=items.get(key(fixture.capability,target));
            assert(item,'Directed fixture not in the PR #91 queue');
            assert(item.candidateSources.includes(source),'Source outside reviewed candidate set');
            const result=observations.get(JSON.stringify([fixture.id,source,target]));
            const equivalent=result?.status==='Equivalent' && result.capability===fixture.capability
              && result.native?.outcome==='Executed' && result.compiled?.outcome==='Executed';
            item.fixtures.push({id:fixture.id,source,partialCandidateScope:fixture.partialCandidateScope===true,status:equivalent?'Equivalent':result?.status==='Equivalent'?'InvalidEvidence':result?.status??'NotRun'});
        }
    }
    const records=[...items.values()].map(row=>{
        const coveredSources=new Set(row.fixtures.map(f=>f.source));
        const missingSources=row.candidateSources.filter(s=>!coveredSources.has(s));
        const status=row.fixtures.length===0?'MissingFixture':
            row.fixtures.some(f=>f.status==='NotRun')?'NotRun':
            row.fixtures.some(f=>f.status!=='Equivalent')?'Failed':
            missingSources.length?'MissingSource':
            row.fixtures.some(f=>f.partialCandidateScope)?'IncompleteScope':'Equivalent';
        return {...row,missingSources,status};
    });
    const passed=records.filter(r=>r.status==='Equivalent').length;
    return {total:82,passed,remaining:82-passed,records};
}
if(process.argv[1] && resolve(process.argv[1])===fileURLToPath(import.meta.url)) {
    const queue=JSON.parse(readFileSync('tools/cross-dialect/candidate-baseline.json','utf8'));
    const cases=JSON.parse(readFileSync('tools/cross-dialect/cases.json','utf8'));
    const path=process.argv[2]??'artifacts/cross-dialect/comparison/results.json';
    const report=candidateProof(queue,cases,{results:JSON.parse(readFileSync(path,'utf8'))});
    writeFileSync(resolve(path,'../candidate-proof.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify({total:report.total,passed:report.passed,remaining:report.remaining}));
    if(report.remaining) process.exitCode=1;
}
