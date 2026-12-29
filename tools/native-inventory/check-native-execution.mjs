import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

// Keep the historical comparisons for regression checking. A successful
// alternative, descriptor or negative control leaves a gap in native coverage.
const gaps = new Set(['Alternative','CompiledAlternative','Described','NativeDescribed','Restricted'])
export const projections = JSON.parse(readFileSync(new URL('./oracle-execution.json',import.meta.url)))
const rejected = JSON.parse(readFileSync(new URL('./oracle-rejections.json',import.meta.url)))
const excluded = new Map([
  ['audit_data_share','Potential audit write'],
  ['ora_dst_convert','Requires a database time zone upgrade'],
  ['ora_end_user_context','Ends a user context'],
  ['json_command','Command dispatch'],
  ['json_execute','Command execution'],
  ['sys_op_cycled_seq','Potential sequence state change']
])

function isGap(row) {
  return gaps.has(row.recovery?.outcome??row.coverage)
}

export function attachOracleResults(rows,results,expected=projections) {
  assert.deepEqual(results.map(r=>r.name).sort(),Object.keys(expected).sort())
  const lookup = new Map(rows.map(row=>[row.name,row]))
  const failures = []
  for (const item of results) {
    const {name,version,sql,value,count,error} = item
    const row = lookup.get(name)
    assert(row?.provider==='Oracle' && row.version===version && isGap(row) && !excluded.has(name),name)
    if (name==='sys_et_image_to_blob') assert.equal(item.user,'SYS')
    if (name==='dataobj_to_partition' || name==='dataobj_to_mat_partition') {
      assert(sql.includes(':part_id') && Number.isSafeInteger(item.partId) && item.partId>0,name+' missing partition ID')
    }
    assert.equal(sql,expected[name].sql,name+' changed SQL')
    const local = 'WITH FUNCTION replay_double(i NUMBER) RETURN NUMBER IS BEGIN RETURN i*2; END;\n'
    const select = sql.startsWith(local) ? sql.slice(local.length) : sql
    const statement = select.replace(/'(?:''|[^'])*'/g,'')
    assert(/^SELECT /.test(statement) && !/;|--|\/\*/.test(statement),name+' invalid projection')
    const calls = statement.match(/[a-z_][a-z0-9_$]*(?=\()/gi)??[]
    assert(calls.some(fn=>fn.toLowerCase()===name),name+' lost native call')
    if (error!==null || typeof value!=='string' || !value || count!==1 || value!==expected[name].value) {
      failures.push(name+' '+JSON.stringify({error,count,value}))
      continue
    }
    const call = expected[name].call
    if (call) {
      const proof = item.compiled
      const source=/ FROM (replay_[a-z_]+)$/.exec(sql)?.[1]
      assert(source && call.startsWith(name.toUpperCase()+'('),name+' unknown expression source')
      assert.equal(proof?.input,'SELECT '+call+' FROM '+source,name+' missing compiler input')
      const fragment = /^SELECT (.+) FROM "REPLAY_[A-Z_]+"$/.exec(proof.sql)?.[1]
      assert(proof.sql.endsWith(' FROM "'+source.toUpperCase()+'"'),name+' changed table')
      assert(fragment && fragment.replaceAll('"','').replaceAll(', ', ',').toUpperCase()===call.toUpperCase(),name+' changed call')
      assert(sql.includes(call) && proof.executed===sql.replace(call,fragment),name+' lost compiled expression')
      assert.equal(proof.result,value,name+' compiled result mismatch')
    }
    row.nativeExecution = item
  }
  if (failures.length) assert.fail('Oracle native execution failures\n'+failures.join('\n'))
}

export function attachPg74(rows,results) {
  assert.deepEqual(results.map(r=>r.name).sort(),['aclinsert','aclremove'])
  for (const item of results) {
    const {name,sql,version,present} = item
    const row = rows.find(r=>r.name===name)
    assert(row?.provider==='Postgres' && row.version.startsWith('17.') && isGap(row) &&
      row.problem?.includes('no longer supported'),name)
    const owner = "makeaclitem(1,0,1,'SELECT',false)"
    const grant = "makeaclitem(0,0,1,'SELECT',false)"
    const entries = name==='aclinsert' ? owner : owner+','+grant
    assert.equal(sql,`SELECT version(), ACLCONTAINS(${name.toUpperCase()}(ARRAY[${entries}],${grant}),${grant}) AS present`)
    assert.equal(version,'7.4.30')
    assert.equal(present,name==='aclinsert')
    row.nativeExecution = item
  }
}

// BLR and SQL are separate interfaces. A callback result never establishes
// SQL syntax support or a particular rotation width.
export function attachRotations(rows, results) {
  assert.deepEqual(results.map(x=>x.name).sort(),['bin_shl_rot','bin_shr_rot'])
  for (const item of results) {
    const {name,version,api,samples}=item
    const row=rows.find(r=>r.name===name)
    assert(row?.provider==='Firebird' && row.version.startsWith('LI-V5.0.4.') &&
      row.recovery?.outcome==='CompiledAlternative' && row.problem?.includes('Function unknown '+name.toUpperCase()),name)
    assert.equal(version,'5.0.4')
    assert.equal(api,'blr_sys_function')
    assert.deepEqual(samples,name==='bin_shl_rot' ? [[2,1,4],[12,2,48],[128,1,257]] : [[2,1,257],[12,2,771],[128,1,16448]])
    row.nativeExecution=item
  }
}

export function nativeResults(rows) {
  const results = []
  for (const row of rows.filter(isGap)) {
    const {name,provider,version,nativeExecution} = row
    const reason = provider==='Oracle' && excluded.get(name)
    const status = reason ? 'ExcludedSideEffect' : !nativeExecution ? 'Unresolved' :
      provider==='Firebird' && nativeExecution.api==='blr_sys_function' ? 'EngineOnly' :
      nativeExecution.version!==version ? 'ExecutedOtherVersion' :
      nativeExecution.context==='CREATE MULTIVALUE INDEX' ? 'ExecutedDDL' : 'Executed'
    row.nativeStatus = status
    results.push({provider,name,version,status,reason:reason||undefined,nativeExecution,
      originalError:row.problem,originalSql:row.input})
  }
  return results
}

// This subset predates the separate group of 205 execution checks. Derive it
// from the actual 199 plans so new evidence cannot silently change its size.
export function recoveryReport(rows, plans) {
  const expected = Object.entries(plans).flatMap(([p,entries])=>
    Object.keys(entries).map(name=>p+'.'+name)).sort()
  const cases = rows.filter(row=>row.recovery).map(row=>{
    const {provider,name,version,nativeStatus,nativeExecution,recovery} = row
    const status = nativeStatus ?? recovery.outcome
    assert(!gaps.has(status),provider+'.'+name+' missing native decision')
    const prior=provider==='Oracle' ? rejected.observations[name] : null
    return {provider,name,version,status,check:recovery.outcome,
      evidenceVersion:nativeExecution?.version??row.alternateBuild?.version??recovery.version,
      reason:excluded.get(name)??recovery.plan.Reason??undefined,
      priorRejection:prior ? {...prior,version:rejected.version,job:rejected.job,run:rejected.run} : undefined}
  })
  assert.equal(expected.length,199)
  assert.deepEqual(cases.map(c=>c.provider+'.'+c.name).sort(),expected)
  const counts = {}
  for (const {status} of cases) counts[status]=(counts[status]??0)+1
  return {counts,cases}
}
