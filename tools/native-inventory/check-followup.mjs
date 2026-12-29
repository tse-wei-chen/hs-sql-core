import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

const read=file=>JSON.parse(readFileSync(new URL(file,import.meta.url)))
const controls=read('./oracle-pair-controls.json').cases
export const followup=read('./followup-89.json')
export const examples=read('./oracle-array-compat.json')

// The cohort is fixed at 29efd6f. Never derive it from the current rejection
// count, since successes would disappear from subsequent regression runs.
export function review89(cohort,probes,arrays) {
  const seen=new Set(),cases=[]
  for (const [provider,plans] of Object.entries(followup)) {
    const observations=probes[provider]
    assert.equal(observations.length,Object.values(plans).flat().length)
    for (const [name,queries] of Object.entries(plans)) {
      const prior=cohort.cases.filter(c=>c.provider===provider && c.name===name)
      assert.equal(prior.length,1,name)
      const {version,status}=prior[0]
      assert(['Executed','ExecutedDDL','Unresolved'].includes(status),name)
      const actual=observations.filter(o=>o.name===name)
      assert(queries.length && actual.length===queries.length,name+' missing candidate')
      assert.deepEqual(actual.map(({sql,mode})=>({sql,mode})),queries,name+' candidate changed')
      for (const {provider:p,version:v,sql,mode,observation:o} of actual) {
        assert(p===provider && v===version && sql.startsWith('SELECT ') && !/;|--|\/\*/.test(sql),name)
        const calls=sql.replace(/'(?:''|[^'])*'/g,'').match(/[a-z_][a-z0-9_$]*(?=\()/gi)??[]
        assert(calls.some(c=>c.toLowerCase()===name),name+' absent native call')
        assert(mode==='fetch'||mode==='describe'||mode==='control')
        if (mode==='control') {
          assert(provider==='Oracle' && controls[name]?.mode==='Compare' && sql===controls[name].input,name)
          assert.equal(o.error,controls[name].error,name+' lost paired rejection')
        }
        if (mode==='describe') assert(o.count===0 && o.value===null)
        if (o.error!==null) {
          assert(o.count===0 && o.value===null && o.type===null,name)
          assert.match(o.error,provider==='Postgres'?/^0A000:/:/^ORA-\d+:/)
          assert.doesNotMatch(o.error,/^ORA-(?:00600|03113|03114|01013|07445|00942|04063):/,name+' invalid environment')
        } else {
          assert(o.type && Number.isSafeInteger(o.count) && o.count>=0,name)
          assert.equal(provider,'Oracle',name+' expected an unsupported PostgreSQL call')
        }
      }
      const compatible=arrays.filter(a=>a.name===name)
      const fixtures=examples.filter(e=>e.name===name)
      assert.equal(compatible.length,fixtures.length,name+' array case count')
      if (name.startsWith('array_')) assert(fixtures.length>0,name)
      for (const {id,input,expected} of fixtures) {
        assert(!seen.has(id),id)
        seen.add(id)
        const a=compatible.find(a=>a.id===id)
        assert(a && a.version===version && a.input===input && a.sql.startsWith('SELECT '),id)
        assert(!a.sql.toLowerCase().includes(name+'(') && !a.sql.includes('CORE_INVENTORY_'),id)
        assert(a.observation.count===1 && a.observation.error===null,id+' '+JSON.stringify(a.observation))
        assert.equal(a.observation.value,expected,id+' incorrect translated value')
      }
      cases.push({provider,name,version,status,attempts:actual.map(({sql,mode,observation})=>({sql,mode,...observation})),
        compatibility:compatible.map(({id,input,sql,observation})=>({id,input,sql,value:observation.value}))})
    }
  }
  assert.equal(seen.size,examples.length)
  assert.equal(arrays.length,examples.length)
  assert.equal(cases.length,89)
  const executed=cases.filter(c=>c.status==='Executed').length
  const ddl=cases.filter(c=>c.status==='ExecutedDDL').length
  return {executed,ddl,unresolved:89-executed-ddl,translated:cases.filter(c=>c.compatibility.length).length,cases}
}

export const publicExamples=read('./oracle-public.json')
export function attachPublic(report,results,plans) {
  assert.deepEqual(results.map(r=>r.name).sort(),Object.keys(publicExamples).sort())
  const failures=[]
  for (const {name,input,version,sql,observation} of results) {
    const row=report.cases.find(c=>c.provider==='Oracle' && c.name===name)
    const original=plans.Oracle[name]
    assert(row && original.Kind==='Alternative' && row.version===version,name)
    assert.equal(input,publicExamples[name].input,name+' stale compiler input')
    assert(!input.toLowerCase().includes(name+'(') && !sql.toLowerCase().includes(name+'('),name)
    if (!sql) {
      failures.push(name+' missing SQL '+JSON.stringify(observation))
      continue
    }
    assert(sql.startsWith('SELECT ') && !sql.includes('CORE_INVENTORY_'),name)
    for (const fn of publicExamples[name].enable)
      assert(sql.includes(fn+'('),name+' missing enabled function '+fn)
    if (observation.count!==1 || observation.error!==null || observation.value!==original.Expected)
      failures.push(name+' '+JSON.stringify(observation))
    row.publicQuery={input,sql,value:observation.value}
  }
  assert.equal(failures.length,0,'Public SQL mismatch\n'+failures.join('\n'))
  report.publicChecks=results.length
}
