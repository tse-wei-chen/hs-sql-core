import {readFileSync,writeFileSync} from 'node:fs'
import assert from 'node:assert/strict'
const jsonl = path => readFileSync(path,'utf8').trim().split(/\r?\n/).map(JSON.parse)
const comparison = 'artifacts/native-comparison/'
const stats = JSON.parse(readFileSync(comparison+'summary.json'))
const candidates = new Map()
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
for (const {provider,source,catalog,probes} of stats) {
  const groups = new Map()
  const mapped = new Map()
  const results = jsonl(comparison+provider+'.results.jsonl')
  for (const {id,state,refs} of results) {
    if (state==='ReviewCandidate') {
      if (!candidates.has(id)) candidates.set(id,{id,providers:{}})
      const sourceRows = refs.filter(ref=>ref.startsWith('source:')).length
      candidates.get(id).providers[provider]={sourceRows,liveRows:refs.length-sourceRows}
    }
    for (const ref of refs) mapped.set(ref,{id,state})
  }
  for (const [origin,path] of [
    ['source','artifacts/native-inventory/'],
    ['live','artifacts/ci-live/live-'+provider+'/']
  ]) {
    for (const [i,row] of jsonl(path+provider+'.jsonl').entries()) {
      const ref = origin+':'+(i+1)
      const record = {kind:row.kind,name:label(row),...mapped.get(ref)}
      const key=JSON.stringify(record)
      if (!groups.has(key)) groups.set(key,{...record,source:[],live:[]})
      groups.get(key)[origin].push(i+1)
    }
  }
  const rows=[...groups.keys()].sort().map(key=>groups.get(key))
  assert.equal(rows.reduce((n,r)=>n+r.source.length+r.live.length,0), source+catalog+probes)
  save(provider+'.jsonl',rows)
  save(provider+'.probes.jsonl',results.filter(r=>r.example || r.compiled))
}
const ranked = [...candidates.values()].map(({id,providers})=>({
  id,providerCount:Object.keys(providers).length,providers
})).sort((a,b)=>b.providerCount-a.providerCount || (a.id < b.id ? -1 : 1))
assert.equal(ranked.reduce((sum,r)=>sum+r.providerCount,0),stats.reduce((sum,r)=>sum+r.ReviewCandidate,0))
save('review.jsonl',ranked)
writeFileSync(new URL('summary.json',import.meta.url),JSON.stringify(stats,null,2)+'\n')
