import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { candidateProof } from './candidate-proof.mjs';
const queue=JSON.parse(readFileSync('tools/cross-dialect/candidate-baseline.json','utf8'));
const cases=JSON.parse(readFileSync('tools/cross-dialect/cases.json','utf8'));
test('all 82 candidates stay in the denominator before execution',()=>{
    const report=candidateProof(queue,cases,{results:[]});
    assert.equal(report.total,82);
    assert.equal(report.passed,0);
    assert.equal(report.remaining,82);
    assert.equal(report.records.filter(r=>r.status==='NotRun').length,82);
    assert.equal(report.records.filter(r=>r.status==='MissingFixture').length,0);
    assert.throws(()=>candidateProof(queue.slice(1),cases,{results:[]}),/denominator/);
});
test('one successful fixture is not enough if other controls are absent or rejected',()=>{
    const f=cases.find(c=>c.directions);
    const {source,target}=f.directions[0];
    const row={id:f.id,capability:f.capability,source,target,status:'Equivalent',
        native:{outcome:'Executed'},compiled:{outcome:'Executed'}};
    assert.equal(candidateProof(queue,cases,{results:[row]}).passed,0);
    assert.equal(candidateProof(queue,cases,{results:[{...row,compiled:{outcome:'CompileRejected'}}]}).passed,0);
    assert.throws(()=>candidateProof(queue,cases,{results:[row,row]}),/Repeated/);
});

test('the original 630 regression comparisons and exact 82 identities cannot silently shrink',()=>{
    assert.throws(()=>candidateProof(queue,cases.slice(1),{results:[]}),/regression fixture count/);
    const changed=structuredClone(cases);
    changed[0].required=false;
    assert.throws(()=>candidateProof(queue,changed,{results:[]}),/regression fixtures changed/);
    const changedQueue=structuredClone(queue);
    changedQueue[0].id='different';
    assert.throws(()=>candidateProof(changedQueue,cases,{results:[]}),/candidate identities/);
});

test('successful fixtures cannot conceal untested reviewed source dialects',()=>{
    const f=cases.find(c=>c.capability==='function.lag.negative_offset');
    const target=f.directions[0].target;
    const results=cases.filter(c=>c.capability===f.capability).flatMap(c=>
        c.directions.filter(d=>d.target===target).map(d=>({
            id:c.id,capability:c.capability,source:d.source,target:d.target,status:'Equivalent',
            native:{outcome:'Executed'},compiled:{outcome:'Executed'}
        })));
    const row=candidateProof(queue,cases,{results}).records.find(r=>r.id===f.capability && r.target===target);
    assert.equal(row.status,'MissingSource');
    assert(row.missingSources.length>0);
    assert.equal(candidateProof(queue,cases,{results}).passed,0);
});

test('executed fixed-interval subset does not promote the unfinished interval contract',()=>{
    const target='Sqlite';
    const results=cases.filter(c=>c.capability==='expression.interval').flatMap(c=>
        c.directions.filter(d=>d.target===target).map(d=>({
            id:c.id,capability:c.capability,source:d.source,target:d.target,status:'Equivalent',
            native:{outcome:'Executed'},compiled:{outcome:'Executed'}
        })));
    const row=candidateProof(queue,cases,{results}).records.find(r=>r.id==='expression.interval' && r.target===target);
    assert.equal(row.status,'IncompleteScope');
    assert.equal(candidateProof(queue,cases,{results}).passed,0);
});

test('new JSON and temporal cases cover the reviewed sources without claiming full scope',()=>{
    const report=candidateProof(queue,cases,{results:[]});
    const rows=report.records.filter(r=>['json.extract','json.path.array_index_extract','json.set',
        'temporal.date_part.clock','temporal.date_format'].includes(r.id));
    assert.equal(rows.length,10);
    for(const row of rows){
        assert.deepEqual(row.missingSources,[]);
        assert(row.fixtures.some(f=>f.partialCandidateScope));
    }
});
