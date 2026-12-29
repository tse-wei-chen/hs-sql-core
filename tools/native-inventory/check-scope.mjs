import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

const file=path=>readFileSync(new URL(path,import.meta.url),'utf8').trimEnd().split(/\r?\n/)
const tsv=path=>file(path).slice(1).map(line=>line.split('\t'))
const key=({provider,name})=>provider+'.'+name
const classes=['Public','Conditional','Internal','Unimplemented']
export const eligible=row=>row.scope==='Public' || row.scope==='Conditional'
export const fixtures=JSON.parse(file('replay.json').join('\n'))

// Require one explicit decision per original provider/name, including every
// exclusion. A successful call in an older artifact is never current proof.
export function readScope() {
  const policy=new Map()
  for (const [provider,scope,requirement,names] of tsv('../../src/HsSqlCore.Compiler/Capabilities/NativeScope.tsv')) {
    assert(classes.includes(scope) && requirement)
    for (const name of names.split(' ')) {
      const id=key({provider,name})
      assert.match(name,/^[a-z][a-z0-9_$]*$/)
      assert(!policy.has(id),id)
      policy.set(id,{provider,name,scope,requirement})
    }
  }
  const historical=file('../../docs/native-inventory/historical-review.jsonl').map(JSON.parse)
    .flatMap(({id,providers})=>Object.keys(providers).map(p=>p+'.'+id.slice('function.'.length)))
  assert.equal(historical.length,834)
  assert.deepEqual([...policy.keys()].sort(),historical.sort())
  const cases=tsv('../../docs/native-inventory/a7bf9e1.tsv').map(([provider,name,cohort,check,observation])=>{
    const id=key({provider,name})
    const row=policy.get(id)
    assert(row && check && observation,id)
    policy.delete(id)
    return {...row,cohort,history:{check,observation}}
  })
  assert.equal(policy.size,0)
  for (const [group,n] of Object.entries({investigate28:28,engine37:37,acl2:2,prior3:3,incident8:8}))
    assert.equal(cases.filter(x=>x.cohort===group).length,n,group)
  return cases
}

export function scheduled(row) {
  if (!eligible(row)) return false
  const f=fixtures[row.provider][row.name]
  if (row.provider==='Oracle' && ['ora_dst_affected','ora_dst_error','ora_dst_convert','vector_origin'].includes(row.name)) return false
  return !f || (f.Mode!=='Describe' && (!f.ExpectedError || row.name==='soundex'))
}

export function verifyReplay(row,r) {
  const id=key(row)
  assert(scheduled(row) && key(r)===id,id)
  const f=fixtures[row.provider][row.name]
  if (!f) {
    assert(r.status===(id==='Sqlite.sqlite_offset'?'NotInPragma':'Pending') && !r.executedSql && !r.sql,id)
    return 'Pending'
  }
  assert.equal(r.input,f.Sql,id)
  assert(r.sql?.toLowerCase().includes(row.name+'('),id)
  if (id==='Sqlite.soundex') {
    assert(r.status==='ExecutionFailed' && /no such function: soundex/i.test(r.problem),id)
    return 'AlternateBuild'
  }
  assert(!r.problem && !r.nativeProblem && !r.targetRejection && Number.isSafeInteger(r.rows) && r.rows>=0,id)
  if (f.Mode==='Compare' || f.ExpectedRows!=null || f.MinimumRows!=null) {
    assert.equal(r.status,'RowCountChecked',id)
    if (f.Mode==='Compare') {
      assert.equal(r.comparison.Mode,'Compare')
      assert.deepEqual(r.comparison.Compiled,r.comparison.Direct,id)
      for (const x of [r.comparison.Compiled,r.comparison.Direct])
        assert(x.Error===null && x.Rows===r.rows,id)
    } else if (f.ExpectedRows!=null) assert.equal(r.rows,f.ExpectedRows,id)
    else assert(r.rows>=f.MinimumRows,id)
    return 'RowCountOnly'
  }
  assert(r.status==='Verified' && r.rows===1 && typeof f.Expected==='string' &&
    f.Expected.length && r.scalar===f.Expected,id)
  // Do not credit a wrapper (including null/type checks), a different
  // expression, a callback's owner, or a rewritten statement.
  const start='SELECT '+row.name.toUpperCase()+'('
  // These fixtures have no nested argument lists. Fail closed for new
  // syntax until the whole projection has been reviewed.
  const direct=sql=>sql.startsWith(start) &&
    /^[^()]*\)(?: OVER \(\))?(?: FROM .+)?$/.test(sql.slice(start.length))
  return r.sql===r.executedSql && direct(r.sql) && direct(f.Sql) ?
    'NativeValue' : 'ContextOnly'
}

export function publicChecks(rows,version) {
  const checks={rank:'2',pivot:'42',grouping:'1',xmlquery:'7',xmltable:'8'}
  const access=['ora_is_column_authorized','ora_check_data_privilege']
  assert.equal(rows.length,9)
  const proof=new Map()
  for (const [operation,value] of Object.entries(checks)) {
    const r=rows.find(x=>x.operation===operation)
    assert(r && r.version===version && r.sql.toLowerCase().includes(operation) &&
      r.observation.count===1 && !r.observation.error && r.observation.value===value,operation)
  }
  for (const name of access) {
    const pair=rows.filter(r=>r.name===name)
    assert.equal(pair.length,2)
    for (const [i,col] of ['k','masked'].entries()) {
      const call=name==='ora_is_column_authorized' ? 'ORA_IS_COLUMN_AUTHORIZED(a.'+col+')' :
        "ORA_CHECK_DATA_PRIVILEGE(a,'SELECT',"+col+")"
      const r=pair[i]
      assert.equal(r.version,version)
      assert.equal(r.sql,'SELECT '+call+' FROM replay_app.replay_acl a')
      const norm=s=>s.replace(/["\s]/g,'').toUpperCase().replace('REPLAY_ACLASA','REPLAY_ACLA')
      assert.equal(norm(r.rendered),norm(r.sql))
      for (const o of [r.observation,r.compiled])
        assert(o.count===1 && !o.error && o.value===(i===0?'True':'False'),name)
    }
    proof.set(name,pair)
  }
  return proof
}

export function compareScope(cases,replay,versions,access) {
  const active=new Map(cases.filter(scheduled).map(r=>[key(r),r]))
  const results=new Map()
  for (const r of replay) {
    const id=key(r), row=active.get(id)
    assert(row,'Duplicate or excluded replay '+id)
    active.delete(id)
    assert.equal(r.version,versions[r.provider],id)
    results.set(id,{result:verifyReplay(row,r),replay:r})
  }
  assert.deepEqual([...active.keys()],[],'Missing replay fixtures')
  const rows=cases.map(row=>{
    const id=key(row)
    const evidence=row.provider==='Oracle' && access.get(row.name)
    if (evidence) assert(eligible(row) && row.requirement==='DeepSec',id)
    const observed=evidence?{result:'NativeValue',pair:evidence}:results.get(id)
    const result=observed?.result ?? (eligible(row)?'Pending':row.scope==='Internal'?'Excluded':'Unavailable')
    if (row.scope==='Public') assert.equal(result,'NativeValue',id)
    if (!eligible(row)) assert(!observed,id)
    return {...row,version:versions[row.provider],result,verified:result==='NativeValue',...observed}
  })
  const summary=classes.map(scope=>{
    const group=rows.filter(row=>row.scope===scope)
    const verified=group.filter(r=>r.verified).length
    return {scope,total:group.length,verified,unverified:group.length-verified}
  })
  return {baseline:'a7bf9e1',total:rows.length,summary,rows}
}
