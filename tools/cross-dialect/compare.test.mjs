import test from 'node:test';
import assert from 'node:assert/strict';
import { providers } from './inventory.mjs';
import { compare } from './compare.mjs';

const fixture={id:'example',capability:'select.basic',sql:'SELECT label FROM samples',ordered:false,required:true};
const text=value=>[{kind:'text',value}], nullRow=[{kind:'null',value:null}];
const keep = () => providers.flatMap(source=>providers.map(target=>({
    source,target,kind:source===target?'native':'compiled',version:'1.0',id:'example',
    input:fixture.sql,rendered:'SELECT label FROM samples',outcome:'Executed',
    result:{columns:1,rows:source===target?[text('a'),nullRow,text('a')]:[nullRow,text('a'),text('a')]}
})));
test('all 30 directions must compare duplicate-preserving unordered typed rows',()=>{
    const output=compare([fixture],keep());
    assert.equal(output.summary.comparisons,30);
    assert.equal(output.summary.totals.Equivalent,30);
    assert.equal(Object.keys(output.summary.byDirection).length,30);
    assert.deepEqual(output.semanticFailures,[]);
});
test('ordering, duplicates, type, NULL, native errors and rejection cannot receive credit',()=>{
    const cases=[{...fixture,ordered:true}];
    assert.equal(compare(cases,keep()).summary.totals.SemanticMismatch,30);
    const rows=keep();
    const cross=rows.find(r=>r.kind==='compiled');
    cross.result.rows.pop();
    assert.equal(compare([fixture],rows).summary.totals.SemanticMismatch,1);
    cross.result.rows=[nullRow,text('a'),[{kind:'number',value:'1'}]];
    assert.equal(compare([fixture],rows).summary.totals.SemanticMismatch,1);
    cross.outcome='CompileRejected';
    const rejected=compare([fixture],rows);
    assert.equal(rejected.summary.totals.CompileRejected,1);
    assert.equal(rejected.requiredFailures.length,1);
    const native=rows.find(r=>r.kind==='native');
    native.outcome='NativeError';
    assert.equal(compare([fixture],rows).summary.totals.SourceNativeError,5);
});
test('missing and duplicated inputs fail instead of shrinking the denominator',()=>{
    const rows=keep();
    assert.throws(()=>compare([fixture],rows.slice(1)),/Incomplete/);
    assert.throws(()=>compare([fixture],[...rows,rows[0]]),/Duplicate/);
});
test('directed fixtures require only the declared native and translated observations',()=>{
    const directed={...fixture, directions:[{source:'Postgres',target:'MySQL'},
        {source:'Postgres',target:'MsSqlServer'}], byProvider:{Postgres:fixture.sql}};
    const rows=keep().filter(r=>r.source==='Postgres' &&
        ['Postgres','MySQL','MsSqlServer'].includes(r.target));
    const result=compare([directed],rows);
    assert.equal(result.summary.comparisons,2);
    assert.equal(result.native.length,1);
    assert.equal(result.summary.totals.Equivalent,2);
    assert.throws(()=>compare([directed],rows.slice(1)),/Incomplete/);
    assert.throws(()=>compare([directed],[...rows,keep().find(r=>r.source==='Sqlite')]),/Unexpected/);
    assert.throws(()=>compare([{...directed,byProvider:{}}],rows),/Missing explicit native SQL/);
    assert.throws(()=>compare([{...directed,directions:[directed.directions[0],directed.directions[0]]}],rows),/Duplicate direction/);
});
test('date equality requires the declared calendar domain, not text or rounded clocks',()=>{
    const directed={...fixture,dateColumns:[0],directions:[{source:'MySQL',target:'Sqlite'}],
        byProvider:{MySQL:fixture.sql}};
    const rows=keep().filter(r=>r.source==='MySQL' && ['MySQL','Sqlite'].includes(r.target));
    for(const row of rows) row.result.rows=[[{kind:'date',value:'2024-02-29'}],nullRow];
    assert.equal(compare([directed],rows).summary.totals.Equivalent,1);
    rows[1].result.rows[0][0].value='2024-03-01';
    assert.equal(compare([directed],rows).summary.totals.SemanticMismatch,1);
    rows[1].result.rows[0][0].value='2023-02-29';
    assert.throws(()=>compare([directed],rows),/Invalid calendar date/);
    rows[1].result.rows[0][0]={kind:'text',value:'2024-02-29'};
    assert.throws(()=>compare([directed],rows),/Incorrect date result domain/);
});
test('whole-second local timestamps are exact, not timezone or precision adjusted',()=>{
    const directed={...fixture,timestampColumns:[0],directions:[{source:'Postgres',target:'Sqlite'}],
        byProvider:{Postgres:fixture.sql}};
    const rows=keep().filter(r=>r.source==='Postgres' && ['Postgres','Sqlite'].includes(r.target));
    for(const row of rows) row.result.rows=[[{kind:'timestamp',value:'1969-12-31 23:15:00'}]];
    assert.equal(compare([directed],rows).summary.totals.Equivalent,1);
    rows[1].result.rows[0][0].value='1969-12-31 23:15:01';
    assert.equal(compare([directed],rows).summary.totals.SemanticMismatch,1);
    rows[1].result.rows[0][0].value='1969-12-31 23:15:00.000';
    assert.throws(()=>compare([directed],rows),/Invalid local timestamp/);
});

test('GROUPS rejects agreement on row counts instead of peer counts',()=>{
    const source='Postgres',target='MySQL',id='numeric-peer-check';
    const input='SELECT id, COUNT(*) OVER (PARTITION BY grp ORDER BY score ASC NULLS LAST GROUPS BETWEEN CURRENT ROW AND CURRENT ROW) AS result_value FROM sqlcore_cross_fixture ORDER BY id';
    const cases=[{id,capability:'window.groups',required:true,ordered:true,byProvider:{[source]:input},directions:[{source,target}]}];
    const rows=[2,1,2,1,2,2].map((count,i)=>[i+1,count].map(n=>({kind:'number',value:String(n)})));
    const base={id,source,input,outcome:'Executed',version:'test',result:{columns:2,rows}};
    const observations=[{...base,target:source,kind:'native'},{...base,target,kind:'compiled',rendered:'test'}];
    assert.equal(compare(cases,observations).summary.totals.Equivalent,1);
    rows[0][1].value='1';
    assert.throws(()=>compare(cases,observations),/GROUPS reference mismatch/);
});
