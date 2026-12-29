import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

// Literal and rendered observations came from the same disposable Oracle job.
// Pin each negative to its own input. Never accept an error category globally.
const controls = JSON.parse(readFileSync(new URL('./oracle-pair-controls.json',import.meta.url)))

// No generated historical assessment SQL is run. These pairs are restricted
// to reviewed projections whose identifiers and argument order survive rendering.
function checkOraclePair(row, fixture, baseline) {
  const {name, sql, input, comparison, problem, nativeProblem, status, rows} = row
  const id = 'Oracle.' + name
  assert.equal(row.provider, 'Oracle', id)
  assert(['Compare', 'Describe'].includes(fixture.Mode), id+' invalid mode')
  assert.equal(comparison?.Mode, fixture.Mode, id+' missing comparison')
  const shape = /^SELECT ([A-Z][A-Z0-9_$]*)\((?:[a-z][a-z0-9_]*(?:,[a-z][a-z0-9_]*)*)?\) FROM replay_[a-z_]+$/.exec(input)
  assert.equal(shape?.[1], name.toUpperCase(), id+' invalid projection')
  assert.equal(row.executedSql, sql, id+' substituted command')
  assert.equal(sql.replaceAll('"','').replaceAll(', ', ',').toUpperCase(), input.toUpperCase(), id+' changed projection')
  const {Direct, Compiled} = comparison
  assert.deepEqual(Direct, Compiled, id+' native and compiled results differ')
  assert.equal(Compiled.Rows, rows, id)
  assert.equal(Compiled.Error, problem, id)
  assert.equal(Direct.Error, nativeProblem, id)
  const control = controls.cases[name]
  if (control) {
    assert.equal(control.mode, fixture.Mode, id+' changed comparison mode')
    assert.equal(control.input, input, id+' changed control input')
  }
  const describe = fixture.Mode === 'Describe'
  if (problem !== null) {
    assert.equal(status, describe ? 'DescribeRejected' : 'ExecutionFailed', id)
    assert.equal(rows, 0, id+' partial result')
    assert.equal(Compiled.Type, null, id)
    assert(control?.error && problem === control.error && row.version === controls.version,
      id+' unexpected control error: '+problem)
    const prior = baseline[status]?.[name]
    if (prior != null) assert.equal(problem, prior, id+' changed rejection')
  } else {
    assert.equal(status, describe ? 'Described' : 'RowCountChecked', id)
    assert.equal(rows, describe ? 0 : 1, id+' unexpected cardinality')
    if (control?.type != null) assert.equal(Compiled.Type,control.type,id+' changed column type')
    assert(typeof Compiled.Type === 'string' && Compiled.Type.trim().length, id+' missing column type')
  }
}

export function checkReplay(provider, baseline, fixtures, rows) {
  const byName = new Map(rows.map(row=>[row.name,row]))
  const names = Object.values(baseline).flatMap(group=>Array.isArray(group)?group:Object.keys(group))
  assert.equal(rows.length,byName.size,provider+' duplicate replay row')
  assert.deepEqual([...byName.keys()].sort(),names.sort(),provider+' replay inventory changed')
  for (const name of Object.keys(fixtures)) assert(byName.has(name),provider+' unknown fixture '+name)
  for (const row of rows) {
    const {name,status,problem} = row
    const id = provider+'.'+name
    assert.equal(row.provider,provider,id)
    const fixture = fixtures[name]
    assert.equal(row.input,fixture?.Sql ?? null,id+' stale fixture')
    if (!fixture) {
      assert(!Object.hasOwn(baseline.ExecutionFailed ?? {},name) && !Object.hasOwn(baseline.DescribeRejected ?? {},name),id+' removed failure probe')
      assert(status==='Pending' || (provider==='Sqlite' && status==='NotInPragma'),id+' unreviewed input')
      assert.equal(row.rows,0,id+' unexpected rows without fixture')
      assert(!problem,id+' unexpected error without fixture')
      if (baseline.NotInPragma?.includes(name) || status==='NotInPragma') {
        assert(baseline.NotInPragma?.includes(name),id+' unreviewed registry absence')
        assert.equal(status,'NotInPragma',id+' registry changed')
        assert(row.executedSql?.startsWith('SELECT '+name+'(') && row.nativeProblem?.includes('no such function: '+name),id+' missing SQLite rejection')
      }
      assert.equal(row.sql,null,id)
      continue
    }
    assert.equal([fixture.Expected,fixture.ExpectedRows,fixture.MinimumRows,fixture.ExpectedError,fixture.Mode].filter(v=>v!=null).length,1,id+' ambiguous check')
    if (fixture.ExpectedRows!=null) assert(Number.isSafeInteger(fixture.ExpectedRows) && fixture.ExpectedRows>=0,id+' invalid row count')
    if (fixture.MinimumRows!=null) assert(Number.isSafeInteger(fixture.MinimumRows) && fixture.MinimumRows>0,id+' invalid minimum')
    assert(row.sql,id+' did not compile: '+problem)
    if (fixture.Mode != null) {
      assert(!baseline.Verified?.includes(name),id+' lost Verified')
      if (baseline.ExecutionFailed?.[name]) assert.equal(fixture.Mode,'Compare',id+' lost execution')
      assert.equal(provider,'Oracle',id+' unexpected comparison')
      checkOraclePair(row,fixture,baseline)
      continue
    }
    if (status==='ExecutionFailed') {
      if (fixture.ExpectedError!=null) assert.equal(problem,fixture.ExpectedError,id+' wrong negative control')
      // A known failure is still a failure. Independently verify the literal form
      // and fail CI on any other error, partial result or rendered-SQL substitution.
      const known = baseline.ExecutionFailed?.[name] ?? fixture.ExpectedError
      assert(known && known===problem,id+' unexpected execution failure: '+problem)
      assert.equal(row.rows,0,id+' partial result')
      assert.equal(row.nativeProblem,problem,id+' native error differs')
      assert.equal(row.executedSql,row.sql,id+' changed rendered command')
      continue
    }
    assert(fixture.ExpectedError==null,id+' expected server rejection')
    assert(!problem,id+' error on passing result')
    assert.equal(status,fixture.Expected!=null?'Verified':'RowCountChecked',id+' '+(problem ?? status))
    if (fixture.Expected!=null) assert.equal(row.rows,1,id)
    else if (fixture.ExpectedRows!=null) assert.equal(row.rows,fixture.ExpectedRows,id)
    else assert(fixture.MinimumRows>0 && row.rows>=fixture.MinimumRows,id)
  }
  for (const name of baseline.Described ?? []) {
    assert(['Described','Verified','RowCountChecked'].includes(byName.get(name).status),
      provider+'.'+name+' lost server description')
  }
  for (const status of ['Verified','RowCountChecked','Executed']) {
    for (const name of baseline[status] ?? []) {
      const row = byName.get(name)
      assert(row.status==='Verified' || (status!=='Verified' && row.status==='RowCountChecked'),
        provider+'.'+name+' lost '+status+': '+row.status)
    }
  }
}

// Preserve the compiler result independently of direct SQL and owner callbacks.
export function attachEvidence(provider, rows, evidence) {
  const byName = new Map(rows.map(row => [row.name, row]))
  const seen = new Set()
  for (const item of evidence) {
    const callback = provider === 'Postgres'
    const names = callback ? item.names.split(' ') : [item.name]
    const sql = callback ? item.query : item.sql
    assert(sql?.trim() && typeof item.expected === 'string', 'missing evidence input')
    const status = item.problem ? 'Rejected' :
      item.observed === item.expected ? 'Verified' : 'Mismatch'
    assert.equal(callback ? 'Verified' : item.status, status, 'inconsistent evidence')
    for (const name of names) {
      const row = byName.get(name)
      assert(row && row.provider === provider && row.version === item.version, 'unmatched evidence '+name)
      assert(!seen.has(name), 'duplicate evidence '+name)
      seen.add(name)
      row.nativeEvidence = item
      row.coverage = row.status === 'Pending'
        ? status === 'Verified' ? callback ? 'OwnerVerified' : 'ContextVerified' : status
        : row.status
    }
  }
  for (const row of rows) if (!seen.has(row.name)) row.coverage = row.status
}

// The only rows without compiled scalar fixtures are callbacks, grammar cases
// and the ten SQLite names proven absent by both registry and SQL checks.
export function summarizeReplay(provider, rows) {
  const counts = {}
  for (const row of rows) {
    const {coverage, name, status} = row
    if (status === 'Pending') {
      const expected = {Oracle:'ContextVerified', Postgres:'OwnerVerified'}[provider]
      assert(expected && coverage === expected && row.nativeEvidence,
        provider+'.'+name+' has no verified execution context')
    } else assert.equal(coverage, status, provider+'.'+name+' masked compiler status')
    counts[coverage] = (counts[coverage] ?? 0) + 1
  }
  return counts
}

const optional = JSON.parse(readFileSync(new URL('./sqlite-optional.json',import.meta.url)))
export function attachSqliteBuild(rows, evidence) {
  const source = '2024-05-23 13:25:27 96c92aba00c8375bc32fafcdf12429c58bd8aabfcadab6683e35bbb9cdebf19e'
  assert.equal(evidence.source,source,'wrong SQLite test build')
  const absent = rows.filter(r=>r.status==='NotInPragma')
  const names = Object.keys(optional).sort()
  assert.deepEqual(absent.map(r=>r.name).sort(),names,'changed SQLite registry')
  assert.deepEqual(Object.keys(evidence.observations).sort(),names,'missing SQLite test build command')
  for (const row of absent) {
    const {name} = row
    const [input,expected] = optional[name]
    const observation = evidence.observations[name]
    assert.equal(row.provider,'Sqlite',name)
    assert.equal(observation.sql.replaceAll('"','').replaceAll(', ', ',').toUpperCase(),input.toUpperCase(),name)
    assert.equal(observation.rows,1,name)
    assert.equal(observation.actual,expected,name)
    row.alternateBuild = {source,input,...observation}
  }
}
