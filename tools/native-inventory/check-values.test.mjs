import assert from 'node:assert/strict'
import test from 'node:test'
import {fixtures,readScope} from './check-scope.mjs'
import {applyValues,gaps,projects,specs,verifyValues} from './check-values.mjs'

const all=readScope()
const keys=table=>Object.entries(table).flatMap(([p,cases])=>Object.keys(cases).map(n=>p+'.'+n))
const row={provider:'Postgres',name:'unnest',scope:'Conditional',version:'17.12'}
const input=fixtures.Postgres.unnest.Sql
const result={...row,input,control:input,sql:input,executedSql:input,actual:['1','2'],reference:['1','2']}
const check=overrides=>verifyValues(row,{...result,...overrides},specs.Postgres.unnest)

test('review covers 328 conditional cases once and excludes implementation names',()=>{
  const inventory=new Set(all.filter(r=>r.scope==='Conditional').map(r=>r.provider+'.'+r.name))
  const reviewed=[...keys(specs),...keys(gaps)]
  assert.equal(reviewed.length,328)
  for (const id of reviewed) assert(inventory.delete(id),id)
  assert.equal(inventory.size,48)
  for (const [provider,cases] of Object.entries(specs))
    for (const [name,spec] of Object.entries(cases)) {
      const sql=spec.input??fixtures[provider][name].Sql
      for (const text of [sql,spec.control??sql]) assert(projects({provider,name},text),provider+'.'+name)
    }
  for (const name of ['hier_has_children','ora_dst_convert','to_lob']) assert(gaps.Oracle[name])
  assert(gaps.Sqlite.soundex && gaps.Sqlite.sqlite_offset)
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
    verified:!specs[r.provider]?.[r.name]&&!gaps[r.provider]?.[r.name]}))})
  assert.throws(()=>applyValues(scope(),[]),/Missing value probes/)
  assert.throws(()=>applyValues(scope(),[result,result]),/Duplicate/)
  for (const name of ['sys_op_rankm','hier_has_children','json_value'])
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
