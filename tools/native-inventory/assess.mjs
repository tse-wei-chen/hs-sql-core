// Sample discovered SQL forms against Core only. Never send generated inputs to a server.
import assert from 'node:assert/strict'
import {readFileSync,writeFileSync} from 'node:fs'
import {execFileSync} from 'node:child_process'

const out = 'artifacts/native-comparison/'
const read = path => readFileSync(path,'utf8').trim().split(/\r?\n/).map(JSON.parse)
const syntax = {
  'ddl.truncate_table': 'TRUNCATE TABLE app.samples',
  'transaction.savepoint': 'SAVEPOINT point1; ROLLBACK TO SAVEPOINT point1; COMMIT',
  'select.tablesample': 'SELECT * FROM samples TABLESAMPLE SYSTEM (10)',
  'select.pivot': 'SELECT * FROM samples PIVOT (SUM(v) FOR k IN (1,2)) p',
  'select.unpivot': 'SELECT * FROM samples UNPIVOT (v FOR k IN (a,b)) u'
}
const special = {
  cast: 'CAST(v AS INTEGER)', extract: 'EXTRACT(YEAR FROM v)', position: "POSITION('a' IN v)",
  current_date:'CURRENT_DATE',current_time:'CURRENT_TIME',current_timestamp:'CURRENT_TIMESTAMP',
  date_part:"DATE_PART('year',v)",date_format:"DATE_FORMAT(v, '%Y')",dateadd:'DATEADD(DAY,1,v)',
  json_extract:"JSON_EXTRACT(v, '$.a')",json_set:"JSON_SET(v, '$.a', 1)",
  regexp_like:"REGEXP_LIKE(v, 'a')",string_agg:"STRING_AGG(v, ',')",
  group_concat:'GROUP_CONCAT(v)',to_date:"TO_DATE(v, 'YYYY-MM-DD')"
}

function queries(provider,id,rows) {
  if (!id.startsWith('function.')) {
    assert(Object.hasOwn(syntax,id),id)
    if (id==='transaction.savepoint' && provider==='MySQL') return ['START TRANSACTION; '+syntax[id]]
    if (id==='transaction.savepoint' && provider==='Firebird') return ['SET TRANSACTION; '+syntax[id]]
    if (provider==='Oracle' && id==='select.tablesample') return ['SELECT * FROM samples SAMPLE (10)']
    if (provider==='MsSqlServer' && id==='select.pivot') return ['SELECT * FROM samples PIVOT (SUM(v) FOR k IN ([a],[b])) p']
    if (provider==='MsSqlServer' && id==='select.tablesample') return ['SELECT * FROM samples TABLESAMPLE (10 PERCENT)']
    return [syntax[id]]
  }
  const name = id.slice(9)
  assert(/^[a-z][a-z0-9_$]*$/.test(name))
  const arities = new Set()
  const add = value => {
    if (/^\d+$/.test(value) && Number(value)<=255) arities.add(Number(value))
  }
  for (const row of rows) {
    const f=row.fields ?? {}
    if (typeof f.argtypes === 'string') add(f.argtypes ? f.argtypes.split(' ').length : 0)
    add(f.MINARGS)
    add(f.narg)
    add(row.arity)
    add(row.min)
    const factory = row.factory?.match(/,\s*(\d+)(?:\s*,\s*\d+)?\s*\)$/)
    if (factory) add(factory[1])
  }
  if (!arities.size) [0,1,2,3].forEach(add)
  const expressions = [...arities].sort((a,b)=>a-b).map(n=>name.toUpperCase()+'('+Array(n).fill('v').join(', ')+')')
  if (Object.hasOwn(special,name)) expressions.push(special[name])
  if (name==='datediff') expressions.push(provider==='MySQL'?'DATEDIFF(v,v)':'DATEDIFF(DAY,v,v)')
  return [...new Set(expressions)].map(expr=>'SELECT '+expr+' FROM samples')
}

// Exercise the mapped grammar even once a matrix declaration removes it from discovery.
const grammar = read('docs/capabilities.jsonl')
  .filter(r=>Object.hasOwn(syntax,r.id) && (r.status==='Supported' ||
    (r.provider==='MySQL' && r.id==='select.tablesample')))
  .filter(r=>r.id!=='transaction.savepoint' || ['MySQL','Firebird','Oracle'].includes(r.provider))
  .map(({provider,id})=>({provider,id,queries:queries(provider,id,[])}))
assert.equal(grammar.length,15)
const samples = execFileSync('dotnet',['tools/native-inventory/live/bin/Debug/net10.0/Live.dll','--assess'],
  {input:grammar.map(r=>JSON.stringify(r)+'\n').join(''),encoding:'utf8'})
const verified = samples.trim().split(/\r?\n/).map(JSON.parse)
assert.equal(verified.length,grammar.length)
for (const [i,row] of verified.entries()) {
  assert.equal(row.provider,grammar[i].provider)
  assert.equal(row.id,grammar[i].id)
  assert.deepEqual(row.probes.map(p=>p.sql),grammar[i].queries)
  assert.equal(row.probes[0].outcome,row.id==='transaction.savepoint'?'ScriptAnalyzed':'Compiled',JSON.stringify(row))
}
console.log(verified.length+' grammar checks passed')
if (process.argv.includes('--grammar-only')) {
  process.stdout.write(samples)
  process.exitCode = 0
} else {
const totals = []
for (const {provider,ReviewCandidate} of JSON.parse(readFileSync(out+'summary.json'))) {
  const inputs = {source:read('artifacts/native-inventory/'+provider+'.jsonl'),
    live:read('artifacts/ci-live/live-'+provider+'/'+provider+'.jsonl')}
  const pending = read(out+provider+'.results.jsonl').filter(r=>r.state==='ReviewCandidate')
  assert.equal(pending.length, ReviewCandidate)
  const requests = pending.map(({id,refs})=>{
    const rows = refs.map(ref=>{
      const [origin,line] = ref.split(':')
      return inputs[origin][Number(line)-1]
    })
    return {provider,id,queries:queries(provider,id,rows)}
  })
  const input=requests.map(row=>JSON.stringify(row)+'\n').join('')
  const output = input && execFileSync('dotnet',['tools/native-inventory/live/bin/Debug/net10.0/Live.dll','--assess'],
    {input,encoding:'utf8',maxBuffer:32*1024*1024})
  const results = output ? output.trim().split(/\r?\n/).map(JSON.parse) : []
  assert.equal(results.length,pending.length)
  const counts = {}
  const lines=results.map((row,i)=>{
    const {id,probes}=row
    assert.equal(row.provider,provider)
    assert.equal(id,pending[i].id)
    assert.deepEqual(probes.map(p=>p.sql),requests[i].queries)
    assert(probes.length)
    const outcomes = new Set(probes.map(p=>p.outcome))
    const status=outcomes.has('Compiled')?'Compiled':outcomes.size===1?probes[0].outcome:'MixedRejections'
    counts[status]=(counts[status]??0)+1
    return JSON.stringify({provider,id,status,refs:pending[i].refs,probes})+'\n'
  })
  writeFileSync(out+provider+'.assessments.jsonl',lines.join(''))
  totals.push({provider,candidates:results.length,queries:results.reduce((n,r)=>n+r.probes.length,0),counts})
}
console.log(totals)
writeFileSync(out+'assessments.json',JSON.stringify(totals,null,2)+'\n')
}
