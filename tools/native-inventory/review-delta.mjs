// Compare actual provider/ID pairs, including new or lost evidence. A missing
// ID never counts as a completed review.
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {join} from 'node:path'

function snapshot(directory) {
  const read = name => readFileSync(join(directory,name),'utf8').trim()
  const pairs = new Map()
  const pending = new Set()
  const ids = new Set()
  const summary = JSON.parse(read('summary.json'))
  assert.deepEqual(summary.map(row=>row.provider).sort(),
    ['Firebird','MsSqlServer','MySQL','Oracle','Postgres','Sqlite'])
  for (const {provider, ReviewCandidate} of summary) {
    const before = pending.size
    for (const line of read(provider+'.results.jsonl').split(/\r?\n/)) {
      const row = JSON.parse(line)
      const key = provider+'/'+row.id
      assert.equal(row.provider,provider)
      assert(!pairs.has(key),key)
      pairs.set(key,row)
      if (row.state === 'ReviewCandidate') {
        pending.add(key)
        ids.add(row.id)
      }
    }
    assert.equal(pending.size-before, ReviewCandidate, provider)
  }
  return {pairs,pending,ids}
}

const [base,head] = process.argv.slice(2)
assert(base && head, 'Pass the baseline and current native-comparison directories')
const old = snapshot(base), current = snapshot(head)
const excluded = [], roles = {}, compiled = [], unresolved = []
for (const key of old.pending) {
  if (current.pending.has(key)) continue
  const row = current.pairs.get(key)
  if (row?.state === 'ExcludedSideEffect' && row.exclusion && !row.compiled) excluded.push(key)
  else if (row?.state === 'ReviewedCatalogRole' && row.review?.length) {
    const role = [...new Set(row.review.map(entry=>entry.role))].sort().join('+')
    roles[role] = (roles[role] ?? 0)+1
  } else if (['NameOverlap','VerifiedForm'].includes(row?.state) && row.compiled?.id === row.id &&
      row.compiled.provider === row.provider && row.compiled.sql && row.compiled.value != null)
    compiled.push(key)
  else unresolved.push(key)
}
const added = [...current.pending].filter(key=>!old.pending.has(key))
const reviewed = Object.values(roles).reduce((a,b)=>a+b,0)
assert.equal(old.pending.size+added.length, current.pending.size+reviewed+excluded.length+compiled.length+unresolved.length)
console.log(JSON.stringify({
  before:old.pending.size, after:current.pending.size, distinctBefore:old.ids.size,
  distinctAfter:current.ids.size, reviewed, roles, excluded, compiled, added, unresolved,
  verifiedNetReduction:reviewed+excluded.length+compiled.length-added.length
},null,2))
