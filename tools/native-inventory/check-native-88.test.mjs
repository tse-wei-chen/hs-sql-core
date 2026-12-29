import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {attachNativeQueries,attachMultivalueIndex,native88} from './check-native-88.mjs'
import {nativeResults,projections} from './check-native-execution.mjs'
import {followup} from './check-followup.mjs'

test('a dotted path index or a stale multivalue index does not count as JSON_MKMVI',()=>{
  // Only the historical artifact ever contained the private wrapper.
  const sql=`CREATE MULTIVALUE INDEX replay_direct_mvi ON replay_direct_json (
  JSON_MKMVI(JSON_TABLE(parts, '$' COLUMNS (
    NESTED PATH '$.a[*]' COLUMNS (
      k0 ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
    )
  )))
)`
  const name='json_mkmvi',version='23.26.3.0.0'
  const row={provider:'Oracle',name,version,recovery:{outcome:'Restricted'}}
  const compiled={input:sql.replaceAll('replay_direct_', 'replay_compiled_'),
    sql:`CREATE MULTIVALUE INDEX "REPLAY_COMPILED_MVI" ON "REPLAY_COMPILED_JSON" (JSON_MKMVI(JSON_TABLE("PARTS", '$' COLUMNS (NESTED PATH '$.a[*]' COLUMNS ("K0" ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH)))))`,counts:[2,5,3]}
  const item={name,version,sql,error:null,counts:[2,5,3],compiled}
  for (const change of [undefined, {...compiled,input:sql}, {...compiled,sql}, {...compiled,counts:[2,5,5]},
    {...compiled,sql:compiled.sql.replace('$.a[*]','$.b[*]')}])
    assert.throws(()=>attachMultivalueIndex([row],{...item,compiled:change}))
  for (const patch of [{counts:[2,5]},{counts:[2,5,5]},{version:'23.26.4.0.0'},{error:'rejected'},
    {sql:'CREATE MULTIVALUE INDEX ix ON tbl t (t.doc.a.numberOnly())'},{sql:sql.replace('JSON_MKMVI','JSON_TABLE')}])
    assert.throws(()=>attachMultivalueIndex([row],{...item,...patch}))
  attachMultivalueIndex([row],item)
  assert.equal(row.nativeExecution.sql,sql)
  assert.equal(nativeResults([row])[0].status,'ExecutedDDL')
  assert.throws(()=>attachMultivalueIndex([row],item))
})

test('88-name scope excludes the earlier native success and all compatibility paths',()=>{
  const cases=[],patch=[]
  const rejected={error:'ORA-40569: Unimplemented JSON feature.',count:0,value:null,type:null}
  for (const [provider,group] of Object.entries(followup))
    for (const [name,[{sql}]] of Object.entries(group)) {
      const status=name==='sys_xq_atomcnvchk'?'Executed':'Unresolved'
      cases.push({provider,name,status,version:'v',nativeStatus:status,attempts:[{sql,...rejected}],
        publicQuery:{value:'1'},compatibility:[{value:'1'}]})
      if(name.startsWith('array_')) patch.push({version:'23.26.4.0.0',name,sql,observation:rejected})
    }
  const run=p=>native88({cases},cases,p)
  const result=run(patch)
  assert.equal(result.unresolved,88)
  assert.equal(result.executed,0)
  assert(!JSON.stringify(result).match(/publicQuery|compatibility|sys_xq_atomcnvchk/))
  for (const change of [{version:'23.26.3.0.0'},{name:patch[1].name},{sql:'SELECT 1 FROM dual'},
    {observation:{...rejected,error:null,value:'1'}},{observation:{...rejected,error:'ORA-00942: missing table'}}])
    assert.throws(()=>run([{...patch[0],...change},...patch.slice(1)]))
  assert.throws(()=>run(patch.slice(1)))
})

test('native statements need the exact direct input, all named operations and the same result',()=>{
  const rows=[],queries=[]
  for (const [name,plan] of Object.entries(projections)) {
    if (!plan.verifyQuery) continue
    const {sql,value}=plan
    rows.push({name,provider:'Oracle',nativeExecution:{version:'v',sql,value}})
    queries.push({name,version:'v',input:sql,sql,observation:{value,count:1,error:null}})
  }
  assert.equal(queries.length,10)
  const checked=structuredClone(rows)
  attachNativeQueries(checked,queries)
  assert.deepEqual(checked.filter(r=>r.nativeExecution.nullCheck).map(r=>r.name),['sys_xqseqtypmatch'])
  const verify=items=>attachNativeQueries(structuredClone(rows),items)
  verify(queries)
  assert.throws(()=>verify(queries.slice(1)))
  for (const q of queries) {
    const modify=patch=>verify(queries.map(x=>x===q?{...x,...patch}:x))
    assert.throws(()=>modify({input:'SELECT 1 FROM dual'}))
    assert.throws(()=>modify({version:'other'}))
    if (q.name==='sys_optxicmp') {
      assert.throws(()=>modify({sql:q.sql.replace('ABS(', 'SIGN(')}))
      assert.throws(()=>modify({sql:q.sql.replace("'/r'", "'/r/a'")}))
      assert.throws(()=>modify({observation:{count:1,value:'0',error:null}}))
    }
    if (q.name==='sys_xqseqtypmatch')
      assert.throws(()=>modify({sql:q.sql.replace('IS NOT NULL','IS NULL')}))
    for (const fn of projections[q.name].verifyQuery)
      assert.throws(()=>modify({sql:q.sql.replace(fn+'(','OTHER(')}))
    for (const patch of [{count:2},{count:0},{value:'bad'},{error:'ORA-00904'}])
      assert.throws(()=>modify({observation:{...q.observation,...patch}}))
  }
})
