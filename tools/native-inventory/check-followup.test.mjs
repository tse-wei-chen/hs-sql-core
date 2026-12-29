import test from 'node:test'
import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'
import {review89,followup,examples,publicExamples,attachPublic} from './check-followup.mjs'
import {plans} from './check-recovery.mjs'

const paired=JSON.parse(readFileSync(new URL('./oracle-pair-controls.json',import.meta.url))).cases
function controls() {
  const cases=[],probes={Oracle:[],Postgres:[]}
  for (const [provider,group] of Object.entries(followup))
    for (const [name,candidates] of Object.entries(group)) {
      assert(plans[provider][name])
      cases.push({provider,name,version:'v',status:'Unresolved'})
      for (const {sql,mode} of candidates)
        probes[provider].push({provider,name,sql,mode,version:'v',observation:{
          error:mode==='control'?paired[name].error:provider==='Postgres'?'0A000: not supported':'ORA-40569: unimplemented',value:null,type:null,count:0}})
    }
  const arrays=examples.map(({name,id,input,expected})=>({name,id,input,version:'v',sql:'SELECT JSON_ARRAY(x) FROM samples',
    observation:{value:expected,error:null,count:1}}))
  return [{cases},probes,arrays]
}

test('compatibility, parse-only and non-pinned trials never confer native status',()=>{
  const data=controls()
  const obs=data[1].Oracle.find(r=>r.mode==='fetch')
  obs.observation={type:'NUMBER',error:null,count:1,value:'1'}
  const report=review89(...data)
  assert.deepEqual([report.executed,report.unresolved,report.translated],[0,89,27])
  assert.equal(report.cases.filter(c=>c.provider==='Postgres').length,3)
  for (const c of examples.filter(c=>c.id.endsWith('.primary'))) {
    const value=c.name==='array_to_object'?String(JSON.parse(c.expected).b):c.expected
    assert.equal(value,plans.Oracle[c.name].Expected,c.name)
  }
})

test('incomplete or corrupt follow-up and array results fail comparison',()=>{
  for (const corrupt of [
    ([c])=>c.cases.pop(), ([,p])=>p.Oracle.pop(), ([,p])=>p.Postgres[0].observation.error='42601: syntax',
    ([,p])=>p.Oracle[0].sql='SELECT 1 FROM dual', ([,p])=>p.Oracle[0].observation.error='ORA-00942: missing table',
    ([,p])=>p.Oracle.find(o=>o.mode==='describe').observation.count=1,
    ([,p])=>p.Oracle.find(o=>o.mode==='control').observation.error='ORA-00904: other',
    ([,,a])=>a.pop(), ([,,a])=>a[0].sql=a[0].input, ([,,a])=>a[0].observation.value='wrong',
    ([,,a])=>a[0].observation.count=2, ([,,a])=>a[0].observation.error='rejected'
  ]) {
    const data=controls()
    corrupt(data)
    assert.throws(()=>review89(...data))
  }
})

test('public equivalents must match the control without receiving native credit',()=>{
  const report=review89(...controls())
  const results=Object.entries(publicExamples).map(([name,{input}])=>({name,input,sql:input,version:'v',
    observation:{count:1,error:null,value:plans.Oracle[name].Expected}}))
  attachPublic(report,results,plans)
  const publicNames=Object.keys(followup.Oracle).filter(n=>plans.Oracle[n].Kind==='Alternative' && !n.startsWith('array_'))
  assert.deepEqual(Object.keys(publicExamples).sort(),publicNames.sort())
  assert.equal(report.publicChecks,31)
  assert.equal(report.executed,0)
  assert.equal(report.unresolved,89)
  assert.throws(()=>attachPublic(report,results.slice(1),plans))
  for (const patch of [{version:'other'},{input:'SELECT 1'},{observation:{count:1,error:null,value:'wrong'}}])
    assert.throws(()=>attachPublic(report,[{...results[0],...patch},...results.slice(1)],plans))
})
