import test from 'node:test';
import assert from 'node:assert/strict';
import { inventory, parseScope, providers } from './inventory.mjs';
const row = (provider,id,status,extra={}) => ({provider,id,status,profiledStatus:status,category:'function',
  detail:'fixture',serverVersion:'1.0',matrix:'test', ...extra});
test('records every directional ID exactly once, never credits static proof',()=>{
  const scope = parseScope('provider\tscope\trequirement\tnames\nOracle\tInternal\tCallback\tprivate\n');
  const rows = [row('Postgres','function.foo','Supported'),row('Oracle','function.foo','Rejected'),
    row('Sqlite','function.foo','Rejected',{profiledStatus:'Supported'}),
    row('Oracle','function.private','Rejected'),row('Postgres','function.private','Rejected'),
    {provider:'Postgres',id:'analysis.a'}];
  const result = inventory(rows,scope);
  assert.equal(result.directions.length,30*2);
  assert.equal(new Set(result.directions.map(x=>[x.source,x.target,x.id].join('/'))).size,60);
  assert(result.directions.every(x=>x.source!==x.target&&x.semanticProof==='NotRun'));
  assert.equal(result.rejected.length,4);
  assert.equal(result.rejected.find(x=>x.target==='Oracle'&&x.id==='function.foo').classification,'PotentialDirectionalGapReview');
  assert.equal(result.rejected.find(x=>x.target==='Oracle'&&x.id==='function.private').classification,'OutsideScopeOrUnimplemented');
  assert.equal(result.rejected.find(x=>x.target==='Sqlite').classification,'VersionProfileReview');
  assert.equal(Object.keys(result.summary.directionCounts).length,providers.length*5);
});
test('duplicate and unexpected status-less rows fail instead of silently disappearing',()=>{
  const a = row('Firebird','function.foo','Supported');
  assert.throws(()=>inventory([a,a],new Map()),/Duplicate/);
  assert.throws(()=>inventory([{provider:'Firebird',id:'unexpected'}],new Map()),/status-less/);
});
