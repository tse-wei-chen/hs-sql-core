import assert from 'node:assert/strict'
import test from 'node:test'
import {attachOracleResults,attachPg74,nativeResults,projections} from './check-native-execution.mjs'
import {summarizeChecks} from './check-recovery.mjs'

const oracle = {name:'sys_op_dsb_deserialize',version:'23.26.3.0.0',provider:'Oracle',coverage:'Described'}
const sql='SELECT SYS_OP_DSB_DESERIALIZE(SYS_OP_DSB_SERIALIZE(7)) FROM dual'

test('only one successful fetch of exactly the reviewed native projection qualifies',()=>{
  const plan = {[oracle.name]:{sql,value:'7'}}
  const observation = {name:oracle.name,version:oracle.version,sql,count:1,error:null,value:'7'}
  const row = {...oracle}
  attachOracleResults([row],[observation],plan)
  assert.equal(nativeResults([row])[0].status,'Executed')
  assert.deepEqual(summarizeChecks([row]),{Executed:1})
  assert.equal(row.coverage,'Described')
  for (const patch of [{count:0},{count:2},{error:'rejected'},{value:null},{value:'8'},
    {version:'23.26.0.0.0'},{name:'other'},{sql:'SELECT 7 FROM dual'}])
    assert.throws(()=>attachOracleResults([{...oracle}],[{...observation,...patch}],plan))
  for (const items of [[],[observation,observation]]) assert.throws(()=>attachOracleResults([oracle],items,plan))
  for (const other of ["SELECT 'SYS_OP_DSB_DESERIALIZE(' FROM dual",'SELECT OTHER_SYS_OP_DSB_DESERIALIZE(7) FROM dual'])
    assert.throws(()=>attachOracleResults([oracle],[{...observation,sql:other}],{[oracle.name]:{sql:other,value:'7'}}))
})

test('matching errors, alternatives and descriptors never pass as executions',()=>{
  const rows=['Restricted','Alternative','CompiledAlternative','Described','NativeDescribed']
    .map(outcome=>({...oracle,name:outcome,coverage:'ExecutionFailed',recovery:{outcome}}))
  rows.push({...oracle,name:'ora_dst_convert'})
  nativeResults(rows)
  assert.deepEqual(summarizeChecks(rows),{Unresolved:5,ExcludedSideEffect:1})
})

test('ACL tests must demonstrate both directions and retain the target rejection',()=>{
  const rows=['aclinsert','aclremove'].map(name=>({name,provider:'Postgres',version:'17.12',
    coverage:'ExecutionFailed',problem:name+' is no longer supported',recovery:{outcome:'Alternative'}}))
  const owner="makeaclitem(1,0,1,'SELECT',false)", grant="makeaclitem(0,0,1,'SELECT',false)"
  const items=[
    {name:'aclinsert',version:'7.4.30',present:true,sql:`SELECT version(), ACLCONTAINS(ACLINSERT(ARRAY[${owner}],${grant}),${grant}) AS present`},
    {name:'aclremove',version:'7.4.30',present:false,sql:`SELECT version(), ACLCONTAINS(ACLREMOVE(ARRAY[${owner},${grant}],${grant}),${grant}) AS present`}
  ]
  for (const patch of [{present:false},{version:'17.12'},{sql:'SELECT true'}])
    assert.throws(()=>attachPg74(rows,[{...items[0],...patch},items[1]]))
  attachPg74(rows,items)
  nativeResults(rows)
  assert.deepEqual(summarizeChecks(rows),{ExecutedOtherVersion:2})
  assert(rows.every(r=>r.coverage==='ExecutionFailed'))
})

test('the live Oracle manifest retains the native projections in this batch',()=>{
  assert(Object.keys(projections).length>=95)
  const rows=Object.keys(projections).map(name=>({...oracle,name}))
  const results=rows.map(({name,version})=>({name,version,...projections[name],count:1,error:null,
    partId:projections[name].sql.includes(':part_id') ? 42 : null,
    user:name==='sys_et_image_to_blob'?'SYS':'SYSTEM'}))
  attachOracleResults(rows,results)
  assert(nativeResults(rows).every(row=>row.status==='Executed'))
})

test('partition functions require evidence of a real bound object ID',()=>{
  for (const name of ['dataobj_to_partition','dataobj_to_mat_partition']) {
    const plan = {[name]:projections[name]}
    for (const partId of [null,undefined,0,-1,1.5,'42']) {
      const observation = {name,...plan[name],version:oracle.version,partId,count:1,error:null}
      assert.throws(()=>attachOracleResults([{...oracle,name}],[observation],plan))
    }
  }
})

test('the isolated ANYDATA execution must record its actual SYS session',()=>{
  const name = 'sys_et_image_to_blob'
  const plan = {[name]:projections[name]}
  const item = {...plan[name],name,version:oracle.version,count:1,error:null}
  for (const user of [undefined,'SYSTEM'])
    assert.throws(()=>attachOracleResults([{...oracle,name}],[{...item,user}],plan))
  const row = {...oracle,name}
  attachOracleResults([row],[{...item,user:'SYS'}],plan)
  assert.equal(nativeResults([row])[0].nativeExecution.user,'SYS')
})

test('only the fixed query-local function can precede a metric projection',()=>{
  const name = 'sys_plsql_count'
  for (const sql of [projections[name].sql.replace('i*2','i*3'),projections[name].sql+'; SELECT 1 FROM dual']) {
    const plan = {[name]:{sql,value:'1'}}
    const item = {name,version:oracle.version,sql,value:'1',count:1,error:null}
    assert.throws(()=>attachOracleResults([{...oracle,name}],[item],plan))
  }
})
