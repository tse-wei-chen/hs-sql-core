import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

export const forms = JSON.parse(readFileSync(new URL('./oracle-native-forms.json',import.meta.url)))
const releases = ['23.26.3.0.0','23.26.4.0.0']

function scalar(sql, row, expected) {
  const {count,value,error,type}=row
  assert(Number.isSafeInteger(count) && count>=0,sql)
  if (error!==null) {
    assert.match(error,/^(?:ORA-\d+:|Driver: (?:InvalidCast|NotSupported)Exception$)/)
    assert.doesNotMatch(error,/^ORA-(?:00600|03113|03114|01013|07445|00942|04063|125\d\d):/,sql+' '+error)
    assert(count===0 && value===null && type===null,sql)
    return false
  }
  assert(typeof type==='string' && type.length>0,sql)
  assert(value===null || (typeof value==='string' && count>0),sql)
  return count===1 && typeof expected==='string' && expected.length>0 && value===expected
}

// Only the target patch can supply target proof. The second patch has its
// own totals, even if one release supports a name the other one rejects.
export function attachForms(report, primary, secondary) {
  const targets=report.cases.filter(c=>c.provider==='Oracle')
  assert.deepEqual(new Set(forms.map(p=>p.name)),new Set(targets.map(c=>c.name)))
  assert.equal(new Set(forms.map(p=>p.sql)).size,forms.length)
  assert.equal(forms.filter(p=>p.compile).length,4)
  for (const target of targets) target.forms=[]
  for (const [release, rows] of [primary,secondary].entries()) {
    const version=releases[release]
    assert.equal(rows.length,forms.length,version)
    const paired=new Map()
    for (const [i,plan] of forms.entries()) {
      const {name,sql,expected}=plan
      const target=targets.find(t=>t.name===name)
      const row=rows[i]
      assert(sql.startsWith('SELECT '+name.toUpperCase()+'(') && sql.includes(') FROM replay_'),sql)
      assert(!/;|--|\/\*|\b(?:INSERT|UPDATE|DELETE|MERGE|EXECUTE|UNION|NEXTVAL|INTO|OVER|PIVOT|WITHIN)\b/i.test(sql),sql)
      assert(row.sql===sql && row.name===name && row.version===version,version+' '+sql)
      if (name==='sys_xmllocator_getsval') {
        assert.equal(plan.fixture,'clob')
        assert.equal(expected,'needle')
        assert.match(sql,/^SELECT SYS_XMLLOCATOR_GETSVAL\(table_id,column_id,doc_rid,locval\) FROM replay_clob_keys WHERE doc_no=[123]$/)
      }
      const record=observed=>{
        target.forms.push(observed)
        if (plan.pair) {
          const pair=name+'/'+plan.pair
          if (!paired.has(pair)) paired.set(pair,[])
          paired.get(pair).push(observed)
        }
      }
      if (row.fixtureError!==undefined) {
        if (plan.fixture==='stored') {
          assert.match(sql,/ FROM replay_stored s WHERE s\.k=[12]$/)
          assert.match(row.fixtureError,/^ORA-\d+:/)
        } else {
          assert(name==='sys_xmllocator_getsval' && plan.fixture==='clob',sql)
          assert.match(row.fixtureError,/^(?:ORA-\d+:|No unique CLOB path(?:$|: ))/)
        }
        assert.doesNotMatch(row.fixtureError,/^ORA-(?:00600|03113|03114|01013|07445|125\d\d):/)
        assert(!row.observation && !row.compiled && !row.mode)
        record({...row,expected,verified:false})
        continue
      }
      assert.equal(row.mode,'fetch',sql)
      let verified=scalar(sql,row.observation,expected)
      if (plan.compile) {
        assert(['ora_check_data_privilege','ora_is_column_authorized'].includes(name))
        assert(row.compiled?.sql,row.compiled?.problem ?? sql)
        const {sql:rendered,observation}=row.compiled
        // Inputs contain only identifiers and the fixed SELECT privilege.
        const normalize=s=>s.replace(/["\s]/g,'').toUpperCase()
        assert.equal(normalize(rendered).replace('FROMREPLAY_ACCESSASA','FROMREPLAY_ACCESSA'),normalize(sql))
        const compiled=scalar(rendered,observation,expected)
        assert.equal(compiled,verified,'Different direct and compiled results for '+sql)
        verified=verified && compiled
      } else assert.equal(row.compiled,null)
      record({...row,expected,verified})
    }
    // Each paired projection must produce both distinct, pinned results
    // on this release. A constant, single hit or cross-release match fails.
    for (const [label,pair] of paired) {
      assert.equal(pair.length,2,label)
      assert.equal(new Set(pair.map(row=>row.expected)).size,2,label)
      const both=pair.every(row=>row.verified)
      for (const row of pair) row.verified=both
    }
    const key=release===0?'proof':'secondProof'
    for (const target of targets) {
      const hit=target.forms.find(row=>row.version===version && row.verified)
      if (hit) target[key]??={version,sql:hit.sql,count:1,value:hit.observation.value}
    }
  }
  report.passed=report.cases.filter(c=>c.proof).length
  report.remaining=report.total-report.passed
  report.formRuns=releases.map(version=>{
    const attempts=targets.flatMap(t=>t.forms.filter(f=>f.version===version))
    const blocked=attempts.filter(f=>f.fixtureError).length
    const passed=new Set(attempts.filter(f=>f.verified).map(f=>f.name)).size
    return {version,executed:attempts.length-blocked,blocked,passed,remaining:targets.length-passed}
  })
  return report
}
