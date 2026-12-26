// From the repository root, download live-* artifacts into a fresh directory and
// save gh run view RUN --json databaseId,headSha,jobs,conclusion as run.json there.
import assert from 'node:assert/strict'
import {readFileSync,writeFileSync} from 'node:fs'
import {join} from 'node:path'
import {checkReplay,attachEvidence,summarizeReplay} from './check-replay.mjs'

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
const columns = ['Verified','RowCountChecked','OwnerVerified','ContextVerified','Described',
  'DescribeRejected','ExecutionFailed','NotInPragma']
const totals = Array(columns.length+1).fill(0)
const issues = []

for (const [provider,previous] of Object.entries(old.providers)) {
  const job = meta.jobs.find(j=>j.name==='Catalog '+provider)
  assert.equal(job.conclusion,'success')
  const rows = read(join(dir,'live-'+provider,provider+'.replay.jsonl')).split(/\r?\n/).map(JSON.parse)
  checkReplay(provider,previous.results,fixtures[provider],rows)
  const evidence = {Oracle:'Oracle.context',Postgres:'Postgres.callbacks'}[provider]
  attachEvidence(provider,rows,evidence ? read(join(dir,'live-'+provider,evidence+'.jsonl')).split(/\r?\n/).map(JSON.parse) : [])
  const coverage = summarizeReplay(provider,rows)
  const results = {}
  // Do not persist the transient Firebird container hostname.
  const version = rows[0].version.split(' ')[0]
  for (const row of rows) {
    assert.equal(row.provider,provider)
    assert.equal(row.version,rows[0].version)
    const {name,problem} = row
    assert.equal(row.input,fixtures[provider][name]?.Sql ?? null,provider+'.'+name)
    const status = row.coverage
    if (status==='ExecutionFailed' || status==='DescribeRejected') {
      assert(problem)
      const failures = results[status] ??= {}
      failures[name] = problem
    } else {
      assert(columns.includes(status),name+' '+status)
      const group = results[status] ??= []
      group.push(name)
    }
  }
  snapshot.providers[provider] = {job:job.databaseId,version,results}
  const counts = [rows.length,...columns.map(key=>coverage[key] ?? 0)]
  assert.equal(counts[0],counts.slice(1).reduce((a,b)=>a+b))
  counts.forEach((n,i)=>totals[i]+=n)
  table.push('| ['+provider+' '+version+']('+url+'/job/'+job.databaseId+') | '+counts.join(' | ')+' |')
  const failures = rows.filter(r=>r.status==='ExecutionFailed' || r.status==='DescribeRejected')
  for (const [reason,group] of Object.entries(Object.groupBy(failures,r=>r.status+' · '+r.problem.split(' https://')[0].trim()))) {
    issues.push('- '+provider+' · '+reason+' ('+group.length+') '+group.map(r=>'`'+r.name+'`').join(', '))
  }
}
table.push('| Total | '+totals.join(' | ')+' |')
const file = docs+'live-replay.md'
const alternate = JSON.parse(read(join(dir,'live-Sqlite','Sqlite.soundex.json')))
assert.equal(alternate.results.length,4)
const lines = ['# Native call execution evidence','',
  '[Inventory run '+snapshot.run+']('+url+') · [Per-name results](live-replay.json) · [Compiler inputs](../../tools/native-inventory/replay.json)','',
  'Each row covers one provider and name on the tested build. A row count does not establish scalar correctness.','',
  '| Engine | Pairs | Scalar | Rows | Owner | Context | Described only | Parse rejected | Execution failed | Absent |',
  '|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|',...table,'',
  'Owner and context checks use native operations. Descriptions check column types without fetching rows. Failures, parse rejections and absent functions remain outside successful execution counts.','',
  '## Rejections and failures','',...issues,'',
  '## Alternate SQLite build','',
  'The [system SQLite check](../../tools/native-inventory/check-soundex.py) ran `'+alternate.sql+'` on SQLite '+alternate.version+
  ' with four inputs. Its evidence is in `live-Sqlite/Sqlite.soundex.json`. The primary build totals above remain separate.','']
writeFileSync(docs+'live-replay.json',JSON.stringify(snapshot,null,2)+'\n')
writeFileSync(file,lines.join('\n'))
