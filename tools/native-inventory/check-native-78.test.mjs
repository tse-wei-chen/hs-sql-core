import test from 'node:test'
import assert from 'node:assert/strict'
import {followup} from './check-followup.mjs'
import {native78,values} from './check-native-78.mjs'

const version='23.26.3.0.0'
const report={base:'cd3424b',cases:Object.entries(followup).flatMap(([provider,plans])=>
  Object.keys(plans).filter(name=>name!=='sys_xq_atomcnvchk').map(name=>({
    name,provider,version:provider==='Oracle'?version:'17.12',
    status:name==='json_mkmvi'?'ExecutedDDL':'Unresolved',nativeExecution:{nullCheck:true},
    publicQuery:{value:'1'},compatibility:[{value:'1'}],
    attempts:[{mode:'describe',type:'Decimal',count:0,value:null}]
  })))}
const sample=()=>values.map(({name,sql})=>({name,sql,provider:'Oracle',version,mode:'fetch',
  observation:{error:'ORA-00932: incompatible types',count:0,value:null,type:null}}))
test('78 cases retain the null and DDL cases, unsupported calls and every PostgreSQL name',()=>{
  const rows=sample()
  const data=native78(report,rows)
  assert.deepEqual([data.passed,data.remaining,data.total],[0,78,78])
  assert.equal(data.cases.filter(c=>c.provider==='Postgres').length,3)
  assert.equal(data.cases.filter(c=>c.name.startsWith('array_')).length,27)
  assert(data.cases.some(c=>c.index) && data.cases.some(c=>c.nullCheck))
  assert.doesNotMatch(JSON.stringify(data),/publicQuery|compatibility/)
  assert.throws(()=>native78(report,rows.slice(1)))
  assert.throws(()=>native78({...report,cases:report.cases.slice(1)},rows))
  const swapped=structuredClone(report)
  swapped.cases.find(c=>c.name==='sys_xqerr').name='lookalike'
  assert.throws(()=>native78(swapped,rows))
  const old=structuredClone(report)
  old.cases.find(c=>c.name==='shell_in').version='7.4.30'
  assert.throws(()=>native78(old,rows))
})
test('native scalar proof requires a pinned result on the right database without substitution',()=>{
  const i=values.findIndex(x=>x.name==='sys_xmllocator_getsval')
  const rows=sample()
  const hit={error:null,count:1,value:'needle',type:'Varchar2'}
  rows[i].observation=hit
  const run=(patch={})=>native78(report,rows.map((row,n)=>n===i?{...row,...patch}:row))
  assert.equal(run().passed,1)
  assert.equal(run().remaining,77)
  for (const patch of [{value:null},{count:2},{value:'other'}])
    assert.equal(run({observation:{...hit,...patch}}).passed,0)
  for (const patch of [{name:'substitute'},{mode:'describe'},{provider:'Postgres'},{version:'23.26.4.0.0'},
    {sql:"SELECT 'needle' FROM dual"},{observation:{...hit,error:'ORA-00932: bad input'}}])
    assert.throws(()=>run(patch))
  const extra=values.findIndex(x=>x.expected===null)
  rows[extra].observation=hit
  assert.equal(run().passed,1)
  rows[i].observation={error:'ORA-00942: missing fixture',count:0,value:null,type:null}
  assert.throws(()=>run())
})

test('the XMLIndex incident remains visible and any new internal error fails comparison',()=>{
  const rows=sample()
  const result=native78(report,rows)
  const name='sys_xmllocator_getsval'
  const item=result.cases.find(c=>c.name===name)
  assert.equal(item.priorIncident.run,52223572754)
  assert.equal(item.priorIncident.error,'ORA-00600 [16608]')
  assert(!values.some(v=>v.sql===item.priorIncident.sql))
  assert.equal(item.observations.length,11)
  assert.equal(item.proof,undefined)
  assert.equal(result.remaining,78)
  const current=rows.find(r=>r.name===name)
  current.observation.error='ORA-00600: internal error code'
  assert.throws(()=>native78(report,rows),/sys_xmllocator_getsval .*ORA-00600/)
})
