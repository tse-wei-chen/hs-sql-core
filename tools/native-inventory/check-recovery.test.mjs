import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import test from 'node:test'
import {checkPlan,checkRecovery,plans} from './check-recovery.mjs'
const load = file=>JSON.parse(readFileSync(new URL(file,import.meta.url)))
const fixtures=load('replay.json')
const pairs=load('oracle-pair-controls.json').cases
const baseline=load('../../docs/native-inventory/live-replay.json').providers

test('there is one reviewed recovery plan per rejected provider and name',()=>{
  const historical = Object.entries(baseline).flatMap(([p,b])=>
    Object.keys(b.results.ExecutionFailed??{}).map(n=>p+'.'+n))
  for (const [name,f] of Object.entries(pairs)) if (f.error) historical.push('Oracle.'+name)
  for (const [p,group] of Object.entries(fixtures))
    for (const [n,f] of Object.entries(group)) if (f.ExpectedError) historical.push(p+'.'+n)
  const actual = []
  for (const [p,group] of Object.entries(plans)) for (const [name,plan] of Object.entries(group)) {
    actual.push(p+'.'+name)
    checkPlan(p,name,plan,fixtures[p][name])
  }
  assert.equal(actual.length,199)
  // Both older probes had already recovered before this batch (4594fc0).
  const rejected = new Set(historical)
  rejected.delete('Oracle.calendar_since')
  rejected.delete('Oracle.json_id')
  assert.deepEqual(actual.sort(),[...rejected].sort())
})
test('recovery never substitutes a value, hides a rejection or changes the primary outcome',()=>{
  const name='ora_ibg_bucket', original=plans.Oracle[name]
  const plan = {Guard:false,Reason:null,Wrapper:null,...original}
  const row = {provider:'Oracle',version:'23',name,coverage:'ExecutionFailed'}
  const item={provider:'Oracle',version:'23',name,plan,sql:plan.Sql,executed:plan.Sql,actual:'0',error:null,rows:1}
  const run=(patch={})=>checkRecovery('Oracle',fixtures.Oracle,[row],[{...item,...patch}],{[name]:original})
  assert.deepEqual(run(),{Compiled:1})
  assert.equal(row.coverage,'ExecutionFailed')
  for (const patch of [{actual:'1'},{rows:0},{error:'failed'},{version:'22'},{executed:'SELECT 0'},{sql:null}])
    assert.throws(()=>run(patch))
})
test('no promotion to execution for opaque operands or absent compiled projections',()=>{
  const n='sys_get_privileges', plan=plans.Oracle[n]
  assert.throws(()=>checkPlan('Oracle',n,{...plan,Kind:'Compare'},fixtures.Oracle[n]),/unsafe/)
  assert.throws(()=>checkPlan('Oracle',n,{...plan,Sql:'DROP TABLE replay_inputs'},fixtures.Oracle[n]))
  assert.throws(()=>checkPlan('Oracle',n,{Kind:'Restricted',Reason:'missing'},fixtures.Oracle[n]))
})
