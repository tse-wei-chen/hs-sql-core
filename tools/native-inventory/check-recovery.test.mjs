import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import test from 'node:test'
import {checkPlan,checkRecovery,plans,summarizeChecks} from './check-recovery.mjs'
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

test('reports every bad follow-up in the same provider run',()=>{
  const cases = {a:{Kind:'Compiled', Sql:'SELECT A(x)', Expected:'1'},
    b:{Kind:'Compiled', Sql:'SELECT B(x)', Expected:'1'}}
  const rows = Object.keys(cases).map(name=>({name,provider:'Test',version:'1'}))
  const observations = rows.map(row=>{
    const plan = {Guard:false,Reason:null,Wrapper:null,...cases[row.name]}
    return {...row,plan,sql:plan.Sql,executed:plan.Sql,actual:'0',error:null,rows:1}
  })
  assert.throws(()=>checkRecovery('Test',cases,rows,observations,cases),/failures \(2\).*Test.a.*Test.b/s)
})

test('summary distinguishes actual execution, alternatives, rejection and parse-only checks',()=>{
  const row={name:'x',provider:'Oracle',coverage:'ExecutionFailed'}
  const rows=['Compiled','CompiledAlternative','Alternative','Restricted','NativeDescribed']
    .map(outcome=>({...row,recovery:{outcome}}))
  const original=structuredClone(rows)
  assert.deepEqual(summarizeChecks(rows),{Verified:1,CompiledAlternative:1,Alternative:1,Restricted:1,Described:1})
  assert.deepEqual(rows,original)
  for (const coverage of ['ExecutionFailed','DescribeRejected','NotInPragma','Pending'])
    assert.throws(()=>summarizeChecks([{...row,coverage}]))
})

test('the index probe admits only the observed positive index number',()=>{
  const name='sys_op_lbid', original=plans.Oracle[name]
  const plan={Guard:false,Reason:null,Wrapper:null,...original}
  const row={provider:'Oracle',version:'23',name}
  const item={...row,plan,indexId:123,sql:null,executed:plan.Sql.replace('{indexId}','123'),
    actual:'1',error:null,rows:1}
  const run=patch=>checkRecovery('Oracle',fixtures.Oracle,[row],[{...item,...patch}],{[name]:original})
  assert.deepEqual(run(),{NativeContext:1})
  for (const patch of [{indexId:null},{indexId:0},{indexId:12.3},{indexId:10},{executed:'SELECT 1 FROM dual'}])
    assert.throws(()=>run(patch))
})

test('DST samples are scoped to the selected alternate release and must return the expected scalar',()=>{
  const name='ora_dst_affected', original=plans.Oracle[name]
  const plan={Reason:null,Wrapper:null,...original}
  const row={provider:'Oracle',version:'23.26.3.0.0',name,targetRejection:'ORA_DST_AFFECTED'}
  const item={provider:'Oracle',name,plan,version:'23.26.0.0.0',sql:plan.Sql,executed:plan.Sql,
    actual:'0',error:null,rows:1}
  const run=patch=>checkRecovery('Oracle',fixtures.Oracle,[row],[{...item,...patch}],{[name]:original})
  assert.deepEqual(run(),{AlternateRelease:1})
  for (const patch of [{version:row.version},{actual:null},{rows:0},{error:'ORA-56921'}])
    assert.throws(()=>run(patch))
})

test('a restricted call requires both the target guard and the same independent server rejection',()=>{
  const name='ora_dst_convert', original=plans.Oracle[name]
  const plan={Expected:null,Sql:null,Wrapper:null,...original}
  const row={provider:'Oracle',version:'23.26.3.0.0',name,targetRejection:'ORA_DST_CONVERT',
    problem:'ORA-30091',nativeProblem:'ORA-30091'}
  const item={provider:'Oracle',name,plan,version:row.version,sql:null,executed:null,actual:null,error:null,rows:0}
  const run=patch=>checkRecovery('Oracle',fixtures.Oracle,[{...row,...patch}],[item],{[name]:original})
  assert.deepEqual(run(),{Restricted:1})
  for (const patch of [{targetRejection:null},{problem:null},{nativeProblem:'other'},{nativeProblem:null}])
    assert.throws(()=>run(patch))
})
