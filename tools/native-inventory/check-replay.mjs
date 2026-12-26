import assert from 'node:assert/strict'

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
