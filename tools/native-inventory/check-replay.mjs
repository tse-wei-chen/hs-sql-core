import assert from 'node:assert/strict'

// Negative controls only for these exact Oracle inputs. Keep ExecutionFailed in the report.
const oracleControls = new Map([
  [
    "sys_xqbaseuri",
    {
      "sql": "SELECT SYS_XQBASEURI(node_ref) FROM replay_nodes",
      "code": "ORA-19226:"
    }
  ],
  [
    "sys_xqdocuri",
    {
      "sql": "SELECT SYS_XQDOCURI(node_ref) FROM replay_nodes",
      "code": "ORA-19226:"
    }
  ],
  [
    "sys_xqfnroot",
    {
      "sql": "SELECT SYS_XQFNROOT(node_ref) FROM replay_nodes",
      "code": "ORA-19226:"
    }
  ],
  [
    "sys_xqmknoderef",
    {
      "sql": "SELECT SYS_XQMKNODEREF(elem) FROM replay_xquery",
      "code": "ORA-00938:"
    }
  ]
])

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
      assert(!Object.hasOwn(baseline.ExecutionFailed ?? {},name),id+' removed failure probe')
      assert(status==='Pending' || (provider==='Sqlite' && status==='NotInPragma'),id+' unreviewed input')
      assert.equal(row.rows,0,id+' unexpected rows without fixture')
      assert(!problem,id+' unexpected error without fixture')
      if (baseline.NotInPragma?.includes(name)) {
        assert.equal(status,'NotInPragma',id+' registry changed')
        assert(row.executedSql?.startsWith('SELECT '+name+'(') && row.nativeProblem?.includes('no such function: '+name),id+' missing SQLite rejection')
      }
      assert.equal(row.sql,null,id)
      continue
    }
    assert.equal([fixture.Expected,fixture.ExpectedRows,fixture.MinimumRows].filter(v=>v!=null).length,1,id+' ambiguous check')
    if (fixture.ExpectedRows!=null) assert(Number.isSafeInteger(fixture.ExpectedRows) && fixture.ExpectedRows>=0,id+' invalid row count')
    if (fixture.MinimumRows!=null) assert(Number.isSafeInteger(fixture.MinimumRows) && fixture.MinimumRows>0,id+' invalid minimum')
    assert(row.sql,id+' did not compile: '+problem)
    if (status==='ExecutionFailed') {
      // Preserve known server errors as failures. An unrelated error must fail CI.
      const known = baseline.ExecutionFailed?.[name]
      const control = provider==='Oracle' && oracleControls.get(name)
      if (control && !known) {
        assert.equal(row.input,control.sql,id+' changed negative control')
        assert.equal(row.executedSql,row.sql,id+' changed rendered command')
        assert.equal(row.rows,0,id+' partial result')
        assert(problem?.startsWith(control.code) && row.nativeProblem===problem,id+' native error differs: '+problem)
        continue
      }
      assert(known && known===problem,id+' unexpected execution failure: '+problem)
      continue
    }
    assert(!problem,id+' error on passing result')
    assert.equal(status,fixture.Expected!=null?'Verified':'RowCountChecked',id+' '+(problem ?? status))
    if (fixture.Expected!=null) assert.equal(row.rows,1,id)
    else if (fixture.ExpectedRows!=null) assert.equal(row.rows,fixture.ExpectedRows,id)
    else assert(fixture.MinimumRows>0 && row.rows>=fixture.MinimumRows,id)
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
  for (const row of rows) row.coverage ??= row.status
}
