import assert from 'node:assert/strict'
import test from 'node:test'
import {attachOracleResults,attachPg74,attachRotations,nativeResults,projections,recoveryReport} from './check-native-execution.mjs'
import {summarizeChecks,plans} from './check-recovery.mjs'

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
  assert(Object.keys(projections).length>=106)
  assert.equal(Object.values(projections).filter(p=>p.call).length,30)
  const rows=Object.keys(projections).map(name=>({...oracle,name}))
  const results=rows.map(({name,version})=>({name,version,...projections[name],count:1,error:null,
    compiled:compilerEvidence(projections[name]),
    partId:projections[name].sql.includes(':part_id') ? 42 : null,
    user:name==='sys_et_image_to_blob'?'SYS':'SYSTEM'}))
  attachOracleResults(rows,results)
  assert(nativeResults(rows).every(row=>row.status==='Executed'))
})

test('Oracle JSON and XML observations preserve the original calls and complete results',()=>{
  const controls = [
    ['json_check','1',['0','TRUE']],
    ['json_compare','-1/0/1',['-1','1/0/-1','0/0/0']],
    ['json_textcontains2','1/0',['1','0/0','1/1','0/1']],
    ['sys_xmlconv','2024-02-29T16:52:14+08:00',['1','2024-02-29T16:52:14','2024-02-29T16:52:14+00:00']]
  ]
  for (const [name,value,wrong] of controls) {
    const row={...oracle,name,recovery:{outcome:'Alternative'}}
    const plan={[name]:projections[name]}
    const direct={name,version:row.version,sql:plan[name].sql,error:null,count:1,value}
    const verify=patch=>attachOracleResults([row],[{...direct,...patch}],plan)
    for (const other of wrong) assert.throws(()=>verify({value:other}))
    assert.throws(()=>verify({sql:plans.Oracle[name].Sql}))
    assert.equal(nativeResults([row])[0].status,'Unresolved')
    verify({})
    assert.equal(nativeResults([row])[0].status,'Executed')
  }
})

test('the XMLIndex assertion retains both path names and both compiler results',()=>{
  const name='sys_xmli_loc_istext', spec=projections[name], compiled=compilerEvidence(spec)
  const verify=(value,result)=>attachOracleResults([{...oracle,name}],
    [{name,version:oracle.version,sql:spec.sql,count:1,error:null,value,compiled:{...compiled,result}}],
    {[name]:spec})
  const both='a=1,r=0'
  verify(both,both)
  for (const partial of ['1','a=1','a=0,r=1']) {
    assert.throws(()=>verify(partial,both))
    assert.throws(()=>verify(both,partial))
  }
})

test('key vector projections require a grouped key, a joined match, the success flag and the loaded value',()=>{
  for (const [op,value] of Object.entries({create:'0',use:'0/0',succeeded:'0/0/01',payload:'7'})) {
    const name='sys_op_key_vector_'+op
    const spec=projections[name]
    assert.match(spec.sql,/SYS_OP_KEY_VECTOR_CREATE\(1\) JOIN KEYS \(k\) GROUPING KEYS \(k\)/)
    if (op!=='create') {
      assert.match(spec.sql,/SYS_OP_KEY_VECTOR_USE\(1\) INNER JOIN KEYS \(k\)/)
      assert.match(spec.sql,/ON d\.kv=f\.kv$/)
    }
    const row={...oracle,name,recovery:{outcome:'Restricted'}}
    const actual={name,version:oracle.version,sql:spec.sql,count:1,value,error:null}
    const verify=patch=>attachOracleResults([row],[{...actual,...patch}],{[name]:spec})
    assert.throws(()=>verify({value:null,count:0}))
    assert.throws(()=>verify({value:'1'}))
    verify({})
    assert.equal(nativeResults([row])[0].status,'Executed')
  }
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

function compilerEvidence({call,sql,value}) {
  if (!call) return null
  const source=/ FROM (replay_[a-z_]+)$/.exec(sql)[1]
  const input = 'SELECT '+call+' FROM '+source
  const fragment = call.replace(/'[^']*'|\b[a-z][a-z_0-9]*\b/g,
    value=>value.startsWith("'")?value:'"'+value.toUpperCase()+'"')
  return {input,sql:'SELECT '+fragment+' FROM "'+source.toUpperCase()+'"',executed:sql.replace(call,fragment),result:value}
}

test('direct Oracle XML successes cannot stand in for a compiler execution',()=>{
  const name='xmlqueryval',spec=projections[name]
  const result={name,version:oracle.version,sql:spec.sql,count:1,value:spec.value,error:null}
  const check=compiled=>attachOracleResults([{...oracle,name}],[{...result,compiled}],{[name]:spec})
  const proof=compilerEvidence(spec)
  check(proof)
  for (const patch of [{result:'0'},{input:'SELECT 7'},{sql:'SELECT 7 FROM "REPLAY_TYPED"'},{executed:spec.sql}])
    assert.throws(()=>check({...proof,...patch}))
  assert.throws(()=>check(null))
})

test('Firebird system functions require engine results and keep the rejected DSQL status',()=>{
  const results=['bin_shl_rot','bin_shr_rot'].map((name,i)=>({name,version:'5.0.4',
    api:'blr_sys_function',samples:i?[[2,1,257],[12,2,771],[128,1,16448]]:[[2,1,4],[12,2,48],[128,1,257]]}))
  const rows=results.map(({name})=>({name,provider:'Firebird',version:'LI-V5.0.4.1812',
    problem:'Function unknown '+name.toUpperCase(),coverage:'ExecutionFailed',recovery:{outcome:'CompiledAlternative'}}))
  for (const patch of [{api:'SQL'},{version:'4.0.0'},{samples:[[2,1,4]]},{samples:results[1].samples}])
    assert.throws(()=>attachRotations(rows,[{...results[0],...patch},results[1]]))
  // Reject ordinary right shifts even if the left-shift samples pass.
  assert.throws(()=>attachRotations(rows,[results[0],{...results[1],samples:[[2,1,1],[12,2,3],[128,1,64]]}]))
  attachRotations(rows,results)
  nativeResults(rows)
  assert.deepEqual(summarizeChecks(rows),{EngineOnly:2})
  assert(rows.every(row=>row.coverage==='ExecutionFailed'))
})

test('the 199-case report never credits an alternative or drops an unresolved pair',()=>{
  const rows=Object.entries(plans).flatMap(([provider,group])=>
    Object.entries(group).map(([name,plan])=>({provider,name,version:'1',nativeStatus:'Unresolved',
      recovery:{plan,version:'1',outcome:'Alternative'}})))
  assert.deepEqual(recoveryReport(rows,plans).counts,{Unresolved:199})
  assert.throws(()=>recoveryReport(rows.slice(1),plans))
  assert.throws(()=>recoveryReport([...rows.slice(1),rows[1]],plans))
  delete rows[0].nativeStatus
  assert.throws(()=>recoveryReport(rows,plans))
})

test('reviewed Oracle overloads preserve the historical rejection and use the verified argument count',()=>{
  const cases=Object.entries(plans.Oracle).filter(([,plan])=>plan.VerifiedArity)
  assert.equal(cases.length,11)
  for (const [name,{VerifiedArity,Guard}] of cases) {
    assert(Guard)
    const sql=projections[name].sql
    const offset=sql.indexOf(name.toUpperCase()+'(')
    assert(offset>=0,name)
    let depth=0,count=1
    for (const c of sql.slice(offset+name.length)) {
      if (c==='(') depth++
      if (c===',' && depth===1) count++
      if (c===')' && --depth===0) break
    }
    assert.equal(count,VerifiedArity,name)
  }
})

test('the typed Oracle wrapper must use the same relation and function as the compiled call',()=>{
  const name='sys_op_ceg',spec=projections[name],compiled=compilerEvidence(spec)
  const item={name,version:oracle.version,sql:spec.sql,count:1,value:spec.value,error:null,compiled}
  const check=proof=>attachOracleResults([{...oracle,name}],[{...item,compiled:proof}],{[name]:spec})
  check(compiled)
  assert.throws(()=>check({...compiled,sql:compiled.sql.replace('REPLAY_COLLECTIONS','REPLAY_TYPED')}))
  assert.throws(()=>check({...compiled,executed:spec.sql}))
})
