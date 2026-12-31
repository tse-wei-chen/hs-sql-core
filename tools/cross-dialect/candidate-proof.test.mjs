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

test('bounded full join requires the entire reviewed matrix and matching executed rows',()=>{
    const fixtures=cases.filter(c=>c.capability==='join.full');
    // Synthetic observations exercise proof logic only, never the live report.
    const results=fixtures.flatMap(f=>f.directions.map(({source,target})=>{
        const common={source,id:f.id,input:f.byProvider[source],version:'test',outcome:'Executed',
            result:{columns:1,rows:[[{kind:'number',value:'1'}]]}};
        return {source,target,id:f.id,capability:f.capability,status:'Equivalent',
            native:{...common,kind:'native',target:source},
            compiled:{...structuredClone(common),kind:'compiled',target,rendered:'test'}};
    }));
    const status=(inputs,rows)=>candidateProof(queue,inputs,{results:rows}).records.find(r=>r.id==='join.full').status;
    assert.equal(status(cases,results),'Equivalent');
    assert.equal(status(cases,results.slice(1)),'NotRun');
    assert.equal(status(cases.filter(c=>c.id!==fixtures[0].id),results),'IncompleteScope');
    const changed=structuredClone(cases);
    changed.find(c=>c.id===fixtures[0].id).partialCandidateScope=false;
    assert.equal(status(changed,results),'IncompleteScope');
    results[0].compiled.result.rows[0][0].value='2';
    assert.equal(status(cases,results),'IncompleteScope');
    results[0].compiled.outcome='CompileRejected';
    assert.equal(status(cases,results),'Failed');
});

test('equal recursive results still require driver types and every step exactly once',()=>{
    const results=cases.filter(c=>c.capability==='select.recursive_cte').flatMap(f=>
        f.directions.filter(d=>d.target==='MsSqlServer').map(({source,target})=>{
            const length=Number(f.id.split('-').at(-1));
            const rows=Array.from({length},(_,i)=>[{kind:'number',value:String(i+1)}]);
            const common={source,id:f.id,input:f.byProvider[source],version:'test',outcome:'Executed'};
            const type=['Sqlite','MySQL'].includes(source)?'System.Int64':'System.Int32';
            return {source,target,id:f.id,capability:f.capability,status:'Equivalent',
                native:{...common,kind:'native',target:source,result:{columns:1,rows,driverTypes:[type]}},
                compiled:{...common,kind:'compiled',target,rendered:'test',result:{columns:1,rows,driverTypes:['System.Int32']}}};
        }));
    const status=()=>candidateProof(queue,cases,{results}).records.find(r=>
        r.id==='select.recursive_cte' && r.target==='MsSqlServer').status;
    assert.equal(status(),'Equivalent');
    const row=results.find(r=>r.id==='candidate-series-5');
    row.compiled.result.driverTypes=['System.String'];
    assert.equal(status(),'IncompleteScope');
    row.compiled.result.driverTypes=['System.Int32'];
    // Both synthetic sides share the same rows. Equality alone would pass.
    row.native.result.rows[4][0].value='4';
    assert.equal(status(),'IncompleteScope');
});

test('a shared lexical capture on both sides fails the derived CTE proof',()=>{
    const expected={
        'candidate-cte-derived-null':[[2,null]],
        'candidate-cte-derived-empty':[],
        'candidate-cte-derived-shadow':[[3,10]],
        'candidate-cte-derived-dependent':[[2,null],[3,10]]
    };
    const results=cases.filter(c=>c.capability==='select.cte_derived').flatMap(f=>
        f.directions.filter(d=>d.target==='Oracle').map(({source,target})=>{
            const rows=expected[f.id].map(row=>row.map(v=>v===null
                ? {kind:'null',value:null} : {kind:'number',value:String(v)}));
            const common={source,id:f.id,input:f.byProvider[source],version:'test',outcome:'Executed',
                result:{columns:rows.length?2:1,rows}};
            return {source,target,id:f.id,capability:f.capability,status:'Equivalent',
                native:{...common,kind:'native',target:source},
                compiled:{...structuredClone(common),kind:'compiled',target,rendered:'test'}};
        }));
    const status=()=>candidateProof(queue,cases,{results}).records.find(
        r=>r.id==='select.cte_derived' && r.target==='Oracle').status;
    assert.equal(status(),'Equivalent');
    const shadow=results.find(r=>r.id==='candidate-cte-derived-shadow');
    for(const side of [shadow.native,shadow.compiled]) side.result.rows[0][0].value='1';
    assert.equal(status(),'IncompleteScope');
});
