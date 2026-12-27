import test from 'node:test'
import assert from 'node:assert/strict'
import {review89,followup,examples} from './check-followup.mjs'
import {plans} from './check-recovery.mjs'

function controls() {
  const cases=[],probes={Oracle:[],Postgres:[]}
  for (const [provider,group] of Object.entries(followup))
    for (const [name,candidates] of Object.entries(group)) {
      assert(plans[provider][name])
      cases.push({provider,name,version:'v',status:'Unresolved'})
      for (const {sql,mode} of candidates)
        probes[provider].push({provider,name,sql,mode,version:'v',observation:{
          error:provider==='Postgres'?'0A000: not supported':'ORA-40569: unimplemented',value:null,type:null,count:0}})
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
    ([,,a])=>a.pop(), ([,,a])=>a[0].sql=a[0].input, ([,,a])=>a[0].observation.value='wrong',
    ([,,a])=>a[0].observation.count=2, ([,,a])=>a[0].observation.error='rejected'
  ]) {
    const data=controls()
    corrupt(data)
    assert.throws(()=>review89(...data))
  }
})
