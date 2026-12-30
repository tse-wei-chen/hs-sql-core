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
