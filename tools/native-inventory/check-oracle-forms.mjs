import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

export const forms = JSON.parse(readFileSync(new URL('./oracle-native-forms.json',import.meta.url)))
const releases = ['23.26.3.0.0','23.26.4.0.0']

// Historical only. Neither failure supplied a value or a current observation.
const parentIncident = Object.freeze({
  run:52328952987,
  sql:'SELECT SYS_XMLLOCATOR_GETSVAL(table_id,column_id,doc_rid,locval) FROM replay_clob_keys WHERE doc_no=3',
  target:{version:'23.26.3.0.0',job:161843520142,error:'Lost connection at sys_xmllocator_getsval'},
  secondary:{version:'23.26.4.0.0',job:161843519931,error:'ORA-00600 [qmixpmSetMarkOffsetInLocator:1]'}
})

// Keep the failed measure SQL as history. The standalone call stays live.
const measureIncident = Object.freeze({
  run:52338954462,
  error:'ORA-00600 [msqhcs:calcHrColMD]',
  statements:[
    "SELECT observed FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_COLUMN(replay_h.member_name)))) WHERE replay_h.level_name='LEAF_LEVEL'",
    "SELECT observed FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) ADD MEASURES (observed AS (HIER_COLUMN(replay_h.labelval)))) WHERE replay_h.level_name='LEAF_LEVEL'"
  ]
})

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
  assert.equal(forms.filter(p=>p.compile).length,16)
  for (const target of targets) target.forms=[]
  targets.find(t=>t.name==='sys_xmllocator_getsval').priorParentIncident=parentIncident
  targets.find(t=>t.name==='hier_column').priorMeasureIncident=measureIncident
  for (const [release, rows] of [primary,secondary].entries()) {
    const version=releases[release]
    assert.equal(rows.length,forms.length,version)
    const paired=new Map()
    const grants=new Map()
    for (const [i,plan] of forms.entries()) {
      const {name,sql}=plan
      let expected=plan.expected
      const target=targets.find(t=>t.name===name)
      const row=rows[i]
      if (name==='sys_xqmknoderef')
        assert.equal(sql,"SELECT SYS_XQMKNODEREF(xdoc,'/r/a',1,1,1,1) FROM replay_scalar")
      if (plan.measure) {
        assert.equal(name,'hier_listagg')
        assert(plan.measure.startsWith(name.toUpperCase()+'('))
        assert.match(plan.measure,/^HIER_LISTAGG\(amt\[replay_h(?: = (?:CURRENT MEMBER|HIER_MEMBER_SET\(CURRENT MEMBER\)))?\](?:, ',')?\)$/)
        assert.equal(sql,'SELECT observed FROM ANALYTIC VIEW (USING replay_av HIERARCHIES (replay_h) '+
          "ADD MEASURES (observed AS ("+plan.measure+"))) WHERE replay_h.level_name='LEAF_LEVEL'")
        assert.equal(expected,'7')
      } else assert(sql.startsWith('SELECT '+name.toUpperCase()+'(') && sql.includes(') FROM replay_'),sql)
      assert(!/;|--|\/\*|\b(?:INSERT|UPDATE|DELETE|MERGE|EXECUTE|UNION|NEXTVAL|INTO|OVER|PIVOT|WITHIN)\b/i.test(sql),sql)
      assert(row.sql===sql && row.name===name && row.version===version,version+' '+sql)
      if (plan.externalTable) {
        assert.equal(plan.pair,'external')
        assert.equal(plan.compile,true)
        assert.match(plan.externalTable,/^replay_xt_(?:one|two)$/)
        assert.equal(sql,'SELECT SYS_OP_XTROWIDTOOBJ(a.rowid) FROM '+plan.externalTable+' a')
        if (row.fixtureError===undefined) {
          assert.match(row.objectId,/^[1-9]\d*$/)
          expected=row.objectId
        }
      } else assert.equal(row.objectId,undefined)
      if (plan.grantTable) {
        assert.equal(plan.fixture,'endUser')
        assert.equal(plan.compile,true)
        assert.match(plan.grantTable,/^replay_acl(?:_two)?$/)
        const projection={
          select:"SYS_GET_ACLIDS(a,'SELECT')", row:'SYS_GET_ACLIDS(a)',
          column:'SYS_GET_COL_ACLIDS(a,masked)'
        }[plan.pair]
        assert.equal(sql,'SELECT '+projection+' FROM replay_app.'+plan.grantTable+' a')
        if (row.fixtureError===undefined) {
          assert.match(row.grantId,/^[A-F0-9]{16}$/)
          assert.notEqual(row.grantId,'0000000000000000')
          const prior=grants.get(plan.grantTable)
          if (prior) assert.equal(row.grantId,prior)
          grants.set(plan.grantTable,row.grantId)
          assert.equal(grants.size,new Set(grants.values()).size)
          expected=row.grantId
        } else assert.equal(row.grantId,undefined)
      } else assert.equal(row.grantId,undefined)
      if (plan.fixture==='endUser' && !plan.grantTable) {
        assert.equal(plan.pair,'access')
        assert.equal(plan.compile,true)
        assert.match(sql,/^SELECT (?:ORA_IS_COLUMN_AUTHORIZED\(a\.(?:k|masked)\)|ORA_CHECK_DATA_PRIVILEGE\(a,'SELECT',(?:k|masked)\)) FROM replay_app\.replay_acl a$/)
        assert.equal(expected,sql.includes('masked')?'False':'True')
      }
      if (name==='sys_xmllocator_getsval') {
        assert.equal(plan.fixture,'clob')
        assert.equal(expected,'needle')
        assert.match(sql,/^SELECT SYS_XMLLOCATOR_GETSVAL\(table_id,column_id,doc_rid,locval\) FROM replay_clob_keys WHERE doc_no=[12]$/)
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
        if (plan.externalTable) {
          assert.equal(row.objectId,undefined)
          assert.match(row.fixtureError,/^(?:ORA-\d+: external table setup|Disposable Oracle fixture disabled)$/)
        } else if (plan.fixture==='endUser') {
          assert.match(row.fixtureError,/^(?:ORA-\d+: Deep Sec setup \([a-z -]+\)|Disposable Oracle fixture disabled)$/)
        } else if (plan.fixture==='stored') {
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
        assert(plan.externalTable || plan.grantTable || ['ora_check_data_privilege','ora_is_column_authorized'].includes(name))
        assert(row.compiled?.sql,row.compiled?.problem ?? sql)
        const {sql:rendered,observation}=row.compiled
        // Inputs contain only identifiers and the fixed SELECT privilege.
        const normalize=s=>s.replace(/["\s]/g,'').toUpperCase()
        assert.equal(normalize(rendered).replace(/(FROMREPLAY_(?:ACCESS|APP\.REPLAY_ACL(?:_TWO)?|XT_(?:ONE|TWO)))ASA$/,'$1A'),normalize(sql))
        if (plan.grantTable) {
          for (const result of [row.observation,observation])
            if (result.value!==null) assert.match(result.type,/^RAW$/i)
        }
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
      if (!pair.some(row=>row.fixtureError))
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

// Pin the names selected from the 171371c investigation. This set cannot
// shrink if an error code changes or one of its queries starts succeeding.
const focus = new Set(`
hier_column hier_listagg json_cast json_mkmvi optcnvtlab optterr
ora_check_data_privilege ora_concat_rwkey ora_is_column_authorized
ora_search_rwkey shd$col$map sys_ctxinfopk sys_et_blob_to_image
sys_extpdtxt sys_get_aclids sys_get_col_aclids sys_getxtival sys_op_adt2bin
sys_op_cume_distm sys_op_dense_rankm sys_op_firstm sys_op_grouping
sys_op_percent_rankm sys_op_pivot sys_op_rankm sys_op_xtrowidtoobj
sys_row_delta sys_xmllocator_getsval sys_xmltype2sql sys_xqerr
sys_xqinsert sys_xqlang sys_xqmknoderef sys_xqreplace sys_xqryenvpget
sys_xqryvarget sys_xqseqtypmatch sys_xqxform to_time to_time_tz with_expression
`.trim().split(/\s+/))

export function native41(report) {
  const cases=report.cases.filter(c=>c.provider==='Oracle' && focus.has(c.name))
  assert.equal(cases.length,41)
  assert.deepEqual(new Set(cases.map(c=>c.name)),focus)
  const passed=cases.filter(c=>c.proof).length
  return {base:'171371c',total:cases.length,passed,remaining:cases.length-passed,cases}
}
