import assert from 'node:assert/strict'
import test from 'node:test'
import {fixtures,readScope} from './check-scope.mjs'
import {applyValues,checkSqliteOptions,projects,specs,verifyValues} from './check-values.mjs'

const all=readScope()
const keys=table=>Object.entries(table).flatMap(([p,cases])=>Object.keys(cases).map(n=>p+'.'+n))
const row={provider:'Postgres',name:'unnest',scope:'Conditional',version:'17.12'}
const input=fixtures.Postgres.unnest.Sql
const result={...row,input,control:input,sql:input,executedSql:input,actual:['1','2'],reference:['1','2']}
const check=overrides=>verifyValues(row,{...result,...overrides},specs.Postgres.unnest)

test('review covers 328 conditional cases once and excludes implementation names',()=>{
  const inventory=new Set(all.filter(r=>r.scope==='Conditional').map(r=>r.provider+'.'+r.name))
  const reviewed=keys(specs)
  assert.equal(reviewed.length,328)
  for (const id of reviewed) assert(inventory.delete(id),id)
  assert.equal(inventory.size,48)
  for (const [provider,cases] of Object.entries(specs))
    for (const [name,spec] of Object.entries(cases)) {
      const sql=spec.input??fixtures[provider][name].Sql
      for (const text of [sql,spec.control??sql]) assert(projects({provider,name},text),provider+'.'+name)
    }
  assert.equal(specs.Oracle.shard_chunk_id.check,'shard')
  assert.equal(specs.Oracle.ora_dst_convert.check,'upgrade')
  for (const name of ['soundex','sqlite_offset']) assert.equal(specs.Sqlite[name].check,'build')
})

test('actual and independent results must agree with each pinned value',()=>{
  assert.equal(check({}),'NativeValue')
  assert.equal(check({actual:[],reference:[]}), 'EmptyResult')
  assert.equal(check({actual:[null]}),'MissingValue')
  assert.equal(check({actual:['System.Byte[]']}),'MissingValue')
  assert.equal(check({reference:['1','3']}),'ValueMismatch')
  assert.equal(check({actual:['1','3'],reference:['1','3']}),'ValueMismatch')
  assert.equal(check({error:'expected error'}),'ExecutionFailed')
  for (const override of [{version:'17.11'}, {input:'SELECT 1'}, {control:'SELECT 1'},
    {sql:'SELECT 1'}, {executedSql:'SELECT 1'}, {name:'json_each'}])
    assert.throws(()=>check(override))
  assert.throws(()=>verifyValues({...row,scope:'Internal'},result,{}))
})

test('a row count, a wrapper, a rewritten measure or a different projected column cannot pass',()=>{
  for (const text of ['SELECT COUNT(UNNEST(xs)) FROM t','SELECT UNNEST(xs) IS NOT NULL FROM t',
    'SELECT UNNEST(xs),1 FROM t','SELECT UNNEST(xs) FROM t; SELECT 1','SELECT UNNEST(xs) + 1 FROM t'])
    assert(!projects(row,text))
  assert(projects(row,"SELECT UNNEST(f(')')) FROM t"))
  for (const [name,source] of [['hier_caption','observed'],['classifier','observed'],['json_to_record','r.x']]) {
    const provider=name==='json_to_record'?'Postgres':'Oracle'
    const sql=specs[provider][name].input
    assert(projects({provider,name},sql))
    assert(!projects({provider,name},sql.replace(source,'COUNT(*)')))
    assert(!projects({provider,name},sql.replace(name.toUpperCase(),'DUMMY')))
  }
})

test('missing, repeated and out-of-scope probes cannot disappear from a green report',()=>{
  const scope=()=>({rows:all.map(r=>({...r,version:row.version,
    verified:!specs[r.provider]?.[r.name]}))})
  assert.throws(()=>applyValues(scope(),[]),/Missing value probes/)
  assert.throws(()=>applyValues(scope(),[result,result]),/Duplicate/)
  for (const name of ['sys_op_rankm','shard_chunk_id_all_ru','json_value'])
    assert.throws(()=>applyValues(scope(),[{provider:'Oracle',name}]),/excluded/)
  assert.throws(()=>applyValues(scope(),[{...result,actual:[]}]),/Postgres.unnest/)
})

test('generated vectors must show the correct within-statement behavior',()=>{
  const name='vector_random_per_row',spec=specs.Oracle[name]
  const query=spec.input
  const r={provider:'Oracle',name,scope:'Conditional',version:'23.26.3.0.0'}
  const vectors=i=>[1,2,3,4].map(x=>JSON.stringify([x,i,0]))
  const run=actual=>verifyValues(r,{...r,input:query,control:query,sql:query,executedSql:query,
    actual,reference:vectors(1)},spec)
  assert.equal(run(vectors(2)),'NativeValue')
  assert.equal(run(vectors(1)),'ValueMismatch')
  assert.equal(run(Array(4).fill('[1,2,3]')),'ValueMismatch')
})

test('reviewed native clauses require the entire compiled command and fixture values',()=>{
  for (const [provider,cases] of Object.entries(specs)) {
    for (const [name,spec] of Object.entries(cases)) {
      if (!spec.compiled) continue
      const row={provider,name,scope:'Conditional',version:'test'}
      const sql=spec.compiled
      assert(projects(row,sql),name)
      assert(!projects(row,sql.replace(name.toUpperCase(),'OTHER')),name)
      assert(!projects(row,sql.replace('SELECT ','SELECT 1, ')),name)
      if (!spec.expected || spec.check==='build') continue
      const record={...row,version:spec.check==='upgrade'?'23.26.0.0.0':row.version,input:spec.input,control:spec.control??spec.input,sql,executedSql:sql,
        actual:spec.expected,reference:spec.expected}
      assert.equal(verifyValues(row,record,spec),'NativeValue',name)
      assert.equal(verifyValues(row,{...record,actual:['wrong'],reference:['wrong']},spec),'ValueMismatch',name)
      assert.throws(()=>verifyValues(row,{...record,sql:spec.input,executedSql:spec.input},spec),name)
    }
  }
})

test('sets, bounds, object attributes and tokenizer comparisons need actual data',()=>{
  const verify=(name,values,ref=values)=>{
    const provider=name==='fts3_tokenizer'?'Sqlite':'Oracle'
    const s=specs[provider][name]
    const row={provider,name,scope:'Conditional',version:'test'}
    return verifyValues(row,{...row,input:s.input,control:s.control??s.input,sql:s.compiled,executedSql:s.compiled,
      actual:values,reference:ref},s)
  }
  assert.equal(verify('prediction_bounds',['14','16']),'NativeValue')
  assert.equal(verify('prediction_bounds',['16','14']),'ValueMismatch')
  assert.equal(verify('powermultiset',['[2]','[1]','[1,2]']),'NativeValue')
  assert.equal(verify('powermultiset',['[1]','[1]','[1,2]']),'ValueMismatch')
  assert.equal(verify('prediction_set',['1','0'],['0','1']),'NativeValue')
  assert.equal(verify('prediction_set',['0','0']),'ValueMismatch')
  assert.equal(verify('sdo_geom_mbr',['POINT (1 2)']),'NativeValue')
  assert.equal(verify('sdo_geom_mbr',['POINT (2 1)']),'ValueMismatch')
  assert.equal(verify('sys_dburigen',['/SYSTEM/REPLAY_PK/ROW[ITEM_ID=7]/ITEM_ID']),'NativeValue')
  assert.equal(verify('sys_dburigen',['/SYSTEM/REPLAY_PK/ROW[ITEM_ID=17]/ITEM_ID']),'ValueMismatch')
  assert.equal(verify('fts3_tokenizer',['8']),'ValueMismatch')
  assert.equal(verify('fts3_tokenizer',['A'.repeat(64)],['B'.repeat(64)]),'ValueMismatch')
})

test('same-source SQLite build evidence cannot replace missing bundled calls',()=>{
  const rows=['soundex','sqlite_offset'].map(name=>{
    const fn=name.toUpperCase()
    const sql='SELECT '+fn+'("v") FROM "samples" ORDER BY "k" ASC'
    const actual=name==='soundex'?['R163','A226']:['8183','8170']
    return {provider:'Sqlite',version:'3.50.3',profile:'options',enabled:true,name,input:'SELECT '+fn+'(v) FROM samples ORDER BY k',
      source:'2025-07-17 13:25:10 3ce993b8657d6d9deda380a93cdd6404a8c8ba1b185b2bc423703e41ae5f2543',
      actual,reference:actual,sql,executedSql:sql}
  })
  assert.equal(checkSqliteOptions(rows),rows)
  for (const r of rows) {
    const row={...r,scope:'Conditional'},spec=specs.Sqlite[r.name]
    const run=patch=>verifyValues(row,{...r,control:r.input,...patch},spec)
    assert.throws(()=>run({}))
    assert.throws(()=>checkSqliteOptions(rows.map(x=>({...x,profile:'bundled'}))))
    const error="SQLite Error 1: 'no such function: "+r.name.toUpperCase()+"'."
    assert.equal(run({profile:'bundled',enabled:false,error}),'MissingEnvironment')
    assert.equal(run({profile:'bundled',enabled:true,error}),'ExecutionFailed')
    assert.equal(run({profile:'bundled',enabled:false,error:'no such function'}),'ExecutionFailed')
    assert.equal(run({profile:'bundled',enabled:false}),'ValueMismatch')
    assert.equal(run({profile:'bundled',actual:['0','0'],reference:['0','0']}),'ValueMismatch')
  }
  for (const patch of [{actual:['1','1']},{executedSql:'SELECT 1'},{source:'other'},{version:'3.46.0'}])
    assert.throws(()=>checkSqliteOptions([rows[0],{...rows[1],...patch}]))
  assert.throws(()=>checkSqliteOptions([rows[0],rows[0]]))
})

test('only the dedicated DST instance can prove the converted timestamp',()=>{
  const row={provider:'Oracle',name:'ora_dst_convert',scope:'Conditional',version:'23.26.3.0.0'}
  const spec=specs.Oracle.ora_dst_convert
  const record={...row,input:spec.input,control:spec.input,sql:spec.compiled,executedSql:spec.compiled,
    actual:spec.expected,reference:spec.expected}
  assert.throws(()=>verifyValues(row,record,spec))
  const run=changes=>verifyValues(row,{...record,version:'23.26.0.0.0',...changes},spec)
  assert.equal(run({}),'NativeValue')
  assert.equal(run({error:'No active time zone upgrade window'}),'ExecutionFailed')
  assert.equal(run({actual:['2024-01-03 12:34:56 +01:00']}),'ValueMismatch')
})

test('statement vectors repeat within each execution and may match across sessions',()=>{
  const name='vector_random',spec=specs.Oracle[name]
  const row={provider:'Oracle',name,scope:'Conditional',version:'test'}
  const reference=Array(4).fill('[1,2,3]')
  const run=actual=>verifyValues(row,{...row,input:spec.input,control:spec.input,sql:spec.compiled,
    executedSql:spec.compiled,actual,reference},spec)
  assert.equal(run(reference),'NativeValue')
  assert.equal(run(reference.slice(1)),'ValueMismatch')
  for (const invalid of ['[1,2]','[1,null,3]','[1,2,1e999]'])
    assert.equal(run(Array(4).fill(invalid)),'ValueMismatch')
  assert.equal(run(['[2,3,4]',...reference.slice(1)]),'ValueMismatch')
  assert.equal(run(Array(4).fill('[2,3,4]')),'NativeValue')
})

test('shard IDs must match the independently mapped chunks in key order',()=>{
  const name='shard_chunk_id',spec=specs.Oracle[name]
  const row={provider:'Oracle',name,scope:'Conditional',version:'test'}
  const run=(chunkMap,actual=['12','31'])=>verifyValues(row,{...row,input:spec.input,
    control:spec.input,sql:spec.compiled,executedSql:spec.compiled,actual,reference:actual,chunkMap},spec)
  assert.equal(run(['12','31']),'NativeValue')
  assert.equal(run(['12','12'],['12','12']),'NativeValue')
  const missing={...row,input:spec.input,control:spec.input,sql:spec.compiled,
    error:'InvalidDataException: Requires a mapped REPLAY_SHARDS.REPLAY_SHARD_ROOT on a real shard'}
  assert.equal(verifyValues(row,missing,spec),'MissingEnvironment')
  assert.equal(verifyValues(row,{...missing,error:'ORA-00936'},spec),'ExecutionFailed')
  assert.equal(run(['31','12']),'ValueMismatch')
  assert.equal(run(undefined),'ValueMismatch')
  for (const values of [['0','31'],['12.5','31']])
    assert.equal(run(values,values),'ValueMismatch')
})
