import {readFileSync,writeFileSync} from 'node:fs'
import assert from 'node:assert/strict'
const jsonl = path => { const text = readFileSync(path,'utf8').trim(); return text ? text.split(/\r?\n/).map(JSON.parse) : [] }
const comparison = 'artifacts/native-comparison/'
const stats = JSON.parse(readFileSync(comparison+'summary.json'))
const candidates = new Map()
const excluded = []
const reviewed = []
const assessments = []
const save=(filename,items)=>writeFileSync(new URL(filename,import.meta.url),items.map(r=>JSON.stringify(r)+'\n').join(''))
function label(row) {
  const f = row.fields ?? {}
  switch (row.kind) {
    case 'cast': return [row.name ?? f.source_type,f.casttarget ?? f.target_type].join(' -> ')
    case 'argument': return 'FUNC_ID='+f.FUNC_ID+' ARGNUM='+f.ARGNUM
    case 'system_object': return f.owner_name+'.'+f.name
    case 'type_code': return f.RDB$FIELD_NAME+'.'+f.RDB$TYPE_NAME
    case 'compiled':
    case 'translation':
    case 'probe': return row.id
    default: return row.name ?? f.name ?? f.proname ?? f.oprname ?? f.typname ?? f.NAME ??
      f.word ?? f.WORD ?? f.KEYWORD ?? f.RDB$KEYWORD_NAME ?? f.RDB$COLLATION_NAME ??
      f.COLLATION_NAME ?? f.engine ?? f.compile_options ?? '(unnamed)'
  }
}
for (const summary of stats) {
  const {provider,source,catalog,probes} = summary
  const groups = new Map()
  const mapped = new Map()
  const results = jsonl(comparison+provider+'.results.jsonl')
  const checks = jsonl(comparison+provider+'.assessments.jsonl')
  const assessed = new Map(checks.map(row=>[row.id,row]))
  assert.equal(assessed.size,checks.length)
  assert.equal(assessed.size,summary.ReviewCandidate)
  const ids = new Set()
  const states = ['ReviewCandidate','ReviewedCatalogRole','VerifiedForm','ExcludedSideEffect','NameOverlap','NoMappedEvidence']
  for (const row of results) {
    const {id,state,refs} = row
    assert.equal(row.provider,provider)
    assert(!ids.has(id), provider+' duplicate ID '+id)
    ids.add(id)
    assert(states.includes(state), provider+' unexpected state '+state)
    assert(Array.isArray(refs), provider+' missing refs '+id)
    if (state==='ExcludedSideEffect') {
      assert(row.exclusion && refs.length && !row.compiled)
      excluded.push(row)
    }
    if (state==='ReviewedCatalogRole') {
      assert(Array.isArray(row.review) && row.review.length > 0, provider+' missing review '+id)
      reviewed.push(row)
    }
    if (state==='ReviewCandidate') {
      const check=assessed.get(id)
      assert.equal(check.provider,provider)
      assert.deepEqual(check.refs,refs)
      assert(check.probes.length>0)
      assessments.push(check)
      if (!candidates.has(id)) candidates.set(id,{id,providers:{}})
      const sourceRows = refs.filter(ref=>ref.startsWith('source:')).length
      candidates.get(id).providers[provider]={sourceRows,liveRows:refs.length-sourceRows,assessment:check.status}
    }
    for (const ref of refs) {
      assert(!mapped.has(ref), provider+' duplicate reference '+ref)
      mapped.set(ref,{id,state})
    }
  }
  for (const state of states)
    assert.equal(results.filter(row=>row.state===state).length, summary[state] ?? 0, provider+' '+state+' count')
  const unmatched = new Set()
  for (const {ref} of jsonl(comparison+provider+'.unmapped.jsonl')) {
    assert(!unmatched.has(ref) && !mapped.has(ref), provider+' duplicate or classified unmapped reference '+ref)
    unmatched.add(ref)
  }
  assert.equal(unmatched.size,summary.unmapped,provider+' unmapped count')
  for (const [origin,path] of [
    ['source','artifacts/native-inventory/'],
    ['live','artifacts/ci-live/live-'+provider+'/']
  ]) {
    for (const [i,row] of jsonl(path+provider+'.jsonl').entries()) {
      const ref = origin+':'+(i+1)
      const record = {kind:row.kind,name:label(row),...mapped.get(ref)}
      assert(mapped.has(ref) !== unmatched.has(ref), provider+' missing or ambiguous reference '+ref)
      mapped.delete(ref)
      unmatched.delete(ref)
      const key=JSON.stringify(record)
      if (!groups.has(key)) groups.set(key,{...record,source:[],live:[]})
      groups.get(key)[origin].push(i+1)
    }
  }
  assert.equal(mapped.size+unmatched.size,0,provider+' references outside input')
  const rows=[...groups.keys()].sort().map(key=>groups.get(key))
  assert.equal(rows.reduce((n,r)=>n+r.source.length+r.live.length,0), source+catalog+probes)
  save(provider+'.jsonl',rows)
  save(provider+'.probes.jsonl',results.filter(r=>r.example || r.compiled))
}
const ranked = [...candidates.values()].map(({id,providers})=>({
  id,providerCount:Object.keys(providers).length,providers
})).sort((a,b)=>b.providerCount-a.providerCount || (a.id < b.id ? -1 : 1))
assert.equal(ranked.reduce((sum,r)=>sum+r.providerCount,0),stats.reduce((sum,r)=>sum+r.ReviewCandidate,0))
save('historical-review.jsonl',ranked)
save('assessments.jsonl',assessments)
writeFileSync(new URL('assessments.json',import.meta.url),readFileSync(comparison+'assessments.json'))
reviewed.sort((a,b)=>a.provider.localeCompare(b.provider) || a.id.localeCompare(b.id))
assert.equal(reviewed.length,stats.reduce((sum,r)=>sum+(r.ReviewedCatalogRole ?? 0),0))
save('reviewed.jsonl',reviewed)
save('excluded.jsonl',excluded)
writeFileSync(new URL('summary.json',import.meta.url),JSON.stringify(stats,null,2)+'\n')
