import assert from 'node:assert/strict'
import {followup} from './check-followup.mjs'
import {projections} from './check-native-execution.mjs'

export function attachNativeQueries(rows,queries) {
  const expected=Object.keys(projections).filter(name=>projections[name].verifyQuery)
  assert.deepEqual(queries.map(q=>q.name).sort(),expected.sort())
  const failures=[]
  for (const {name,input,sql,version,observation} of queries) {
    const direct=rows.find(r=>r.provider==='Oracle' && r.name===name)?.nativeExecution
    const plan=projections[name]
    assert(direct && direct.version===version && input===direct.sql && input===plan.sql,name)
    const {error,count,value}=observation
    if (error!==null || count!==1 || value!==plan.value || value!==direct.value) {
      failures.push(name+' '+JSON.stringify(observation))
      continue
    }
    assert(sql.startsWith('SELECT ') && !/;|--|\/\*|CORE_INVENTORY_/i.test(sql),name)
    assert(plan.verifyQuery.includes(name.toUpperCase()))
    const calls=text=>text.replace(/'(?:''|[^'])*'/g,'').match(/[a-z_][a-z0-9_$]*(?=\()/gi)??[]
    const names=calls(sql)
    for (const fn of plan.verifyQuery) {
      const required=calls(input).filter(k=>k===fn).length
      assert(required>0 && names.filter(k=>k===fn).length===required,name+' changed native call '+fn)
    }
    if (name==='sys_optxicmp') {
      for (const statement of [input,sql]) {
        assert.match(statement,/ABS\(SYS_OPTXICMP\(/)
        assert(statement.includes("'/r'") && statement.includes("'/r/a'"))
      }
    }
    if (plan.nullCheck) {
      assert.equal(value,'0')
      assert.match(sql,/IS NULL.*SYS_XQSEQTYPMATCH\(.*IS NOT NULL/i)
      direct.nullCheck=true
    }
    direct.compiledQuery={input,sql,count,value}
  }
  assert.equal(failures.length,0,'Oracle compiled native queries failed\n'+failures.join('\n'))
}

// A successful scalar substitute or the pre-existing dotted-path index
// cannot attest this DDL. Require an explicit invocation and DML evidence.
const indexSql = `CREATE MULTIVALUE INDEX replay_direct_mvi ON replay_direct_json (
  JSON_MKMVI(JSON_TABLE(parts, '$' COLUMNS (
    NESTED PATH '$.a[*]' COLUMNS (
      k0 ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH
    )
  )))
)`

export function attachMultivalueIndex(rows, item) {
  const row = rows.find(r=>r.provider==='Oracle' && r.name==='json_mkmvi')
  assert(row && row.recovery?.outcome==='Restricted' && !row.nativeExecution)
  assert.equal(item.name,row.name)
  assert.equal(item.version,row.version)
  assert.equal(item.sql,indexSql)
  assert.equal(item.error,null,'JSON_MKMVI: '+item.error)
  assert.deepEqual(item.counts,[2,5,3],'missing index keys on build, insert or update')
  const compiledSql = `CREATE MULTIVALUE INDEX "REPLAY_COMPILED_MVI" ON "REPLAY_COMPILED_JSON" (JSON_MKMVI(JSON_TABLE("PARTS", '$' COLUMNS (NESTED PATH '$.a[*]' COLUMNS ("K0" ANY ORA_RAWCOMPARE PATH '$' ERROR ON ERROR NULL ON EMPTY NULL ON MISMATCH)))))`
  assert.deepEqual(item.compiled,{
    input:indexSql.replaceAll('replay_direct_', 'replay_compiled_'),
    sql:compiledSql,counts:[2,5,3]
  },'missing or mismatched compiler-created index')
  row.nativeExecution={...item,context:'CREATE MULTIVALUE INDEX'}
}

// Never assign native credit across releases. A new result requires a
// reviewed value and documentation before updating the release contract.
export function native88(report,rows,patch) {
  const cases = []
  const arrays=Object.keys(followup.Oracle).filter(n=>n.startsWith('array_'))
  assert.equal(arrays.length,27)
  assert.deepEqual(patch.map(r=>r.name).sort(),arrays.sort())
  for (const {name,provider,version,status,attempts} of report.cases) {
    if(provider==='Oracle' && name==='sys_xq_atomcnvchk') {
      assert.equal(status,'Executed')
      continue
    }
    const row=rows.find(r=>r.provider===provider && r.name===name)
    assert(row && row.version===version && row.nativeStatus===status,name)
    assert.equal(status==='Executed' || status==='ExecutedDDL',!!row.nativeExecution,name)
    if (status==='ExecutedDDL') assert(name==='json_mkmvi' && row.nativeExecution.context==='CREATE MULTIVALUE INDEX')
    const item={name,provider,version,status,attempts,nativeExecution:row.nativeExecution}
    if (arrays.includes(name)) {
      const next=patch.find(r=>r.name===name)
      assert.equal(next.version,'23.26.4.0.0')
      assert.equal(attempts.length,1)
      assert.equal(next.sql,attempts[0].sql)
      assert(next.sql.startsWith('SELECT '+name.toUpperCase()+'('))
      for (const attempt of [attempts[0],next.observation]) {
        assert.equal(attempt.error,'ORA-40569: Unimplemented JSON feature.',name+' review new native result '+JSON.stringify(attempt))
        assert.equal(attempt.count,0)
        assert.equal(attempt.value,null)
        assert.equal(attempt.type,null)
      }
      item.otherRelease=next
    }
    cases.push(item)
  }
  assert.equal(cases.length,88)
  assert.equal(new Set(cases.map(c=>c.provider+'.'+c.name)).size,88)
  const executed=cases.filter(c=>c.status==='Executed').length
  const ddl=cases.filter(c=>c.status==='ExecutedDDL').length
  // The statement succeeds, but a NULL check is not a non-NULL scalar result.
  const nullChecks=cases.filter(c=>c.nativeExecution?.nullCheck===true).length
  return {base:'cd3424b',executed,nullChecks,ddl,unresolved:88-executed-ddl,cases}
}
