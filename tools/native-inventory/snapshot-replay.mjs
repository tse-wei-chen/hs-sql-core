// From the repository root, download live-* artifacts into a fresh directory and
// save gh run view RUN --json databaseId,headSha,jobs,conclusion as run.json there.
import assert from 'node:assert/strict'
import {readFileSync,writeFileSync} from 'node:fs'
import {join} from 'node:path'
import {checkReplay} from './check-replay.mjs'

const dir = process.argv[2]
const read = file => readFileSync(file,'utf8').replace(/^\uFEFF/,'').trim()
const meta = JSON.parse(read(join(dir,'run.json')))
assert.equal(meta.conclusion,'success')
const docs = 'docs/native-inventory/'
const old = JSON.parse(read(docs+'live-replay.json'))
const fixtures = JSON.parse(read('tools/native-inventory/replay.json'))
const snapshot = {commit:meta.headSha,run:meta.databaseId,providers:{}}
const url = 'https://github.com/tse-wei-chen/hs-sql-core/actions/runs/'+snapshot.run
const table = []
const totals = Array(6).fill(0)
const issues = []
const pending = []
for (const [provider,previous] of Object.entries(old.providers)) {
  const job = meta.jobs.find(j=>j.name==='Catalog '+provider)
  assert.equal(job.conclusion,'success')
  const rows = read(join(dir,'live-'+provider,provider+'.replay.jsonl')).split(/\r?\n/).map(JSON.parse)
  const results = {}
  // Do not persist the transient Firebird container hostname.
  const version = rows[0].version.split(' ')[0]
  for (const row of rows) {
    assert.equal(row.provider,provider)
    assert.equal(row.version,rows[0].version)
    const {name,problem} = row
    assert.equal(row.input,fixtures[provider][name]?.Sql ?? null,provider+'.'+name)
    let status = row.status
    if (status==='Pending' && previous.results.ExcludedStateChange?.includes(name)) status='ExcludedStateChange'
    if (status==='Pending' && provider==='Oracle' && name.startsWith('sys_')) status='PendingSys'
    if (status==='ExecutionFailed') {
      assert(problem)
      const failures = results[status] ??= {}
      failures[name] = problem
    } else {
      assert(['Verified','RowCountChecked','Pending','PendingSys','ExcludedStateChange','NotInPragma'].includes(status),name+' '+status)
      const group = results[status] ??= []
      group.push(name)
    }
  }
  // Allow a reviewed change to the error list, never the loss of a previous success.
  const prior = previous.results
  const names = groups=>Object.values(groups).flatMap(g=>Array.isArray(g)?g:Object.keys(g)).sort()
  assert.deepEqual(names(results),names(prior))
  checkReplay(provider,results,fixtures[provider],rows)
  for (const key of ['Executed','RowCountChecked','Verified']) {
    for (const name of prior[key] ?? []) {
      assert(results.Verified?.includes(name) || (key!=='Verified' && results.RowCountChecked?.includes(name)),provider+'.'+name)
    }
  }
  snapshot.providers[provider] = {job:job.databaseId,version,results}
  const count = (...keys)=>keys.reduce((n,k)=>n+Object.keys(results[k]??{}).length,0)
  const counts = [rows.length,count('Verified'),count('RowCountChecked'),count('Executed'),
    count('ExecutionFailed'),count('Pending','PendingSys','ExcludedStateChange','NotInPragma')]
  assert.equal(counts[0],counts.slice(1).reduce((a,b)=>a+b))
  counts.forEach((n,i)=>totals[i]+=n)
  table.push('| ['+provider+' '+version+']('+url+'/job/'+job.databaseId+') | '+counts.join(' | ')+' |')
  pending.push('| '+provider+' | '+['Pending','PendingSys','ExcludedStateChange','NotInPragma'].map(k=>count(k)).join(' | ')+' |')
  const failures = rows.filter(r=>r.status==='ExecutionFailed')
  for (const [reason,group] of Object.entries(Object.groupBy(failures,r=>r.problem.split(' https://')[0].trim()))) {
    issues.push('- '+provider+' · '+reason+' ('+group.length+') '+group.map(r=>'`'+r.name+'`').join(', '))
  }
}
table.push('| Total | '+totals.join(' | ')+' |')
const file = docs+'live-replay.md'
const alternate = JSON.parse(read(join(dir,'live-Sqlite','Sqlite.soundex.json')))
assert.equal(alternate.results.length,4)
const lines = ['# Native call execution evidence','',
  '[Inventory run '+snapshot.run+']('+url+') · [Per-name results](live-replay.json) · [Compiler inputs](../../tools/native-inventory/replay.json)','',
  'Each reviewed fixture runs compiled SQL with bound parameters on a disposable database. A passing example covers only its tested overload and server configuration.','',
  '| Engine | Pairs | Scalar checked | Row count checked | Execution only | Attempted without passing | No fixture |',
  '|---|---:|---:|---:|---:|---:|---:|',...table,'',
  'Row count checks assert exact cardinality or a minimum for variable system catalogs. They do not establish scalar correctness. All fixtures now require a value or row count assertion.','',
  '## Cases without a fixture','',
  '| Engine | Pending review | Oracle SYS_ names | Excluded state changes | Absent from SQLite registry |',
  '|---|---:|---:|---:|---:|',...pending,'',
  'SYS_ groups names by spelling only. None of these cases counts as passing. Never submit the historical assessment inputs as a batch.','',
  '## Remaining failures','',...issues,'',
  'The comparison job permits only these recorded server errors for their specific functions. A new error, a mismatch or a weaker check fails CI.','',
  '## Alternate SQLite build','',
  'The [system SQLite check](../../tools/native-inventory/check-soundex.py) ran `'+alternate.sql+'` on SQLite '+alternate.version+
  ' with four inputs. Its evidence is in `live-Sqlite/Sqlite.soundex.json`. The primary build totals above remain separate.','']
writeFileSync(docs+'live-replay.json',JSON.stringify(snapshot,null,2)+'\n')
writeFileSync(file,lines.join('\n'))
