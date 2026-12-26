import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

export const plans = JSON.parse(readFileSync(new URL('./recovery.json',import.meta.url)))
const kinds = new Set(['Compiled','CompiledAlternative','Alternative','NativeContext','Context','Owner',
  'AlternateBuild','Restricted','Describe','Compare','LiteralDescribe','Dst'])

export function checkPlan(provider, name, plan, original) {
  const id = provider+'.'+name
  assert(original?.Sql && kinds.has(plan.Kind),id+' unknown plan')
  const {Kind:kind,Sql:sql,Wrapper:wrapper,Expected:expected} = plan
  if (kind==='Restricted') assert(plan.Guard && plan.Reason?.trim(),id+' missing restriction')
  if (['Restricted','Context','Owner','AlternateBuild'].includes(kind)) {
    assert(!sql && expected==null && !wrapper,id+' hidden query')
    return
  }
  assert(sql?.startsWith('SELECT ') && !sql.includes(';'),id+' invalid projection')
  if (kind==='Describe' || kind==='Compare') {
    assert.equal(provider,'Oracle')
    assert.equal(/^SELECT ([A-Z][A-Z0-9_$]*)\([a-z][a-z0-9_]*(?:,[a-z][a-z0-9_]*)*\) FROM replay_[a-z_]+$/.exec(sql)?.[1],name.toUpperCase(),id)
    assert(!wrapper && expected==null && sql!==original.Sql,id+' unchanged or wrapped projection')
    if (original.Mode==='Describe') assert.equal(kind,'Describe',id+' unsafe execution')
  } else if (kind==='LiteralDescribe') {
    assert(['json_textcontains2','sys_ctx_contains2'].includes(name) && !wrapper && expected==null,id)
  } else {
    assert.equal(typeof expected,'string',id+' missing expected result')
    if (kind.endsWith('Alternative')) {
      assert(!sql.toLowerCase().includes(name+'(') && !wrapper,id+' unexpected original call')
    } else assert(sql.toLowerCase().includes(name+'('),id+' missing native call')
  }
}

export function checkRecovery(provider, fixtures, rows, observations, cases=plans[provider]) {
  const result = {}, byName = new Map(rows.map(row=>[row.name,row]))
  assert.deepEqual(observations.map(r=>r.name).sort(),Object.keys(cases).sort(),provider+' recovery inventory changed')
  for (const item of observations) {
    const {name,plan,sql,executed,actual,rows:count,error,pair,description} = item
    const row = byName.get(name), id=provider+'.'+name
    assert(row && item.provider===provider && row.version===item.version,id+' mismatched target')
    const {Kind:kind,Sql:input,Wrapper:wrapper,Expected:expected,Guard:guard} = cases[name]
    checkPlan(provider,name,cases[name],fixtures[name])
    assert.deepEqual(plan,{Kind:kind,Sql:input??null,Wrapper:wrapper??null,Expected:expected??null,
      Guard:guard??false,Reason:cases[name].Reason??null},id+' stale plan')
    assert.equal(!!row.targetRejection,!!guard,id+' unexpected target decision')
    if (guard) assert(row.targetRejection.includes(name.toUpperCase()),id+' wrong target restriction')
    let outcome = kind
    if (input) {
      if (['Compiled','CompiledAlternative','Dst','Compare','Describe'].includes(kind)) {
        assert(sql?.trim(),id+' no compiled SQL')
        if (kind!=='CompiledAlternative') assert(sql.toLowerCase().includes(name+'('),id+' lost call')
      } else assert.equal(sql,null,id+' unexpected compiled claim')
      const base=sql??input
      const start=base.toLowerCase().indexOf(name+'(')
      const call=base.slice(start,base.indexOf(')',start)+1)
      assert.equal(executed,wrapper?.replace('{sql}',base).replace('{call}',call)??base,id+' substituted command')
      if (kind==='Describe'||kind==='Compare') {
        assert.equal(sql.replaceAll('"','').replaceAll(', ', ',').toUpperCase(),input.toUpperCase(),id+' call changed')
        assert.equal(pair?.Mode,kind,id+' missing pair')
        assert.deepEqual(pair.Direct,pair.Compiled,id+' different native result')
        assert.equal(pair.Compiled.Error,error,id)
        assert.equal(pair.Compiled.Rows,count,id)
        if (!error) assert(pair.Compiled.Type?.trim(),id+' missing type')
      }
      if (kind==='LiteralDescribe') {
        assert.equal(description?.Error,error,id)
        assert.equal(description.Rows,0,id)
        if (!error) assert(description.Type?.trim(),id+' missing type')
      }
      assert.equal(error,null,id+' '+error)
      if (kind==='Describe'||kind==='LiteralDescribe') {
        assert.equal(count,0,id+' executed description')
        outcome=kind==='Describe'?'Described':'NativeDescribed'
      } else {
        assert.equal(count,1,id+' unexpected cardinality')
        if (kind==='Compare') outcome='RowCountChecked'
        else {
          assert.equal(actual,expected,id+' wrong scalar')
          outcome=kind==='Dst'?'Compiled':kind
        }
      }
    } else {
      assert(!sql && !executed && !error && !actual && count===0,id+' unexpected execution')
      if (kind==='Owner' || kind==='Context') {
        const proof = row.nativeEvidence
        assert(proof && !proof.problem && proof.expected===proof.observed,id+' missing context')
      }
      if (kind==='AlternateBuild') assert(row.alternateBuild?.results.length,id+' missing alternate build')
      if (kind==='Restricted') assert(guard && row.problem && row.problem===row.nativeProblem,id+' missing negative control')
    }
    row.recovery={...item,outcome}
    result[outcome]=(result[outcome]??0)+1
  }
  return result
}
