import test from 'node:test'
import {readFileSync} from 'node:fs'
import assert from 'node:assert/strict'
import {checkReplay,attachEvidence,summarizeReplay,attachSqliteBuild} from './check-replay.mjs'

const fixture = {Sql:'SELECT F()',Expected:'7'}
const row = {provider:'Test',name:'f',input:fixture.Sql,sql:fixture.Sql,rows:1,status:'Verified'}
const check = (baseline, actual=row, example=fixture) =>
  checkReplay('Test',baseline,{f:example},[actual])

test('permits stronger evidence but rejects weaker checks and stale inputs',()=>{
  check({RowCountChecked:['f']})
  assert.throws(()=>check({Verified:['f']},{...row,status:'RowCountChecked'},
    {Sql:fixture.Sql,ExpectedRows:1}),/lost Verified/)
  assert.throws(()=>check({Pending:['f']},{...row,input:'SELECT OLD()'}),/stale fixture/)
  assert.throws(()=>check({Pending:['f']},{...row,status:'Executed'}))
  assert.throws(()=>check({Pending:['f']},{...row,status:'Mismatch'}))
  assert.throws(()=>checkReplay('Test',{Verified:['f']},{},[{...row,input:null,sql:null,rows:0,status:'Pending'}]),/lost Verified/)
})

test('checks zero rows and variable catalogs independently',()=>{
  const actual = {...row,rows:0,status:'RowCountChecked'}
  check({Pending:['f']},actual,{Sql:fixture.Sql,ExpectedRows:0})
  assert.throws(()=>check({Pending:['f']},actual,{Sql:fixture.Sql,MinimumRows:1}))
})

test('only the recorded engine error is tolerated until the fixture passes',()=>{
  const failure = {...row,status:'ExecutionFailed',problem:'missing feature',nativeProblem:'missing feature',executedSql:row.sql,rows:0}
  const baseline = {ExecutionFailed:{f:failure.problem}}
  check(baseline,failure)
  for (const patch of [{nativeProblem:null},{nativeProblem:'unknown'},{rows:1},{executedSql:'SELECT G()'}])
    assert.throws(()=>check(baseline,{...failure,...patch}))
  check(baseline)
  assert.throws(()=>check(baseline,{...failure,problem:'connection lost'}),/unexpected execution failure/)
  assert.throws(()=>check({Pending:['f']},failure),/unexpected execution failure/)
  assert.throws(()=>checkReplay('Test',baseline,{},[{...row,input:null,sql:null,rows:0,status:'Pending'}]),/removed failure probe/)
})

test('rejects inconsistent evidence for pending and passing calls',()=>{
  const pending = {...row,input:null,sql:null,rows:0,status:'Pending'}
  const validate = value => checkReplay('Test',{Pending:['f']},{},[value])
  validate(pending)
  assert.throws(()=>validate({...pending,rows:1}),/unexpected rows/)
  assert.throws(()=>validate({...pending,status:'NotInPragma'}),/unreviewed input/)
  assert.throws(()=>check({Pending:['f']},{...row,problem:'failed'}),/error on passing/)
  assert.throws(()=>check({Pending:['f']},{...row,status:'RowCountChecked',rows:-1},
    {Sql:fixture.Sql,ExpectedRows:-1}),/invalid row count/)
})

test('Oracle rejected calls require matching direct SQL evidence',()=>{
  const input='SELECT SYS_XQFNROOT(node_ref) FROM replay_nodes'
  const problem='ORA-19226: XPTY0006'
  const actual={provider:'Oracle',name:'sys_xqfnroot',status:'ExecutionFailed',input,sql:input,executedSql:input,rows:0,problem,nativeProblem:problem}
  const run=change=>checkReplay('Oracle',{ExecutionFailed:{[actual.name]:problem}},{[actual.name]:{Sql:input,ExpectedRows:1}},[{...actual,...change}])
  run({})
  assert.throws(()=>run({nativeProblem:null}))
  assert.throws(()=>run({rows:1}))
  assert.throws(()=>run({problem:'ORA-00942:',nativeProblem:'ORA-00942:'}))
})

test('context evidence cannot hide a compiler failure or stale result',()=>{
  const row={provider:'Oracle',name:'f',version:'26',status:'Pending'}
  const proof={name:'f',version:'26',sql:'SELECT f() FROM dual',observed:'1',expected:'1',status:'Verified'}
  attachEvidence('Oracle',[row],[proof])
  assert.equal(row.coverage,'ContextVerified')
  assert.equal(row.status,'Pending')
  const failed={...row,status:'ExecutionFailed'}
  attachEvidence('Oracle',[failed],[proof])
  assert.equal(failed.coverage,'ExecutionFailed')
  for (const change of [{version:'19'},{name:'g'},{observed:'2'},{problem:'ORA-00904'}])
    assert.throws(()=>attachEvidence('Oracle',[row],[{...proof,...change}]))
  assert.throws(()=>attachEvidence('Oracle',[row],[proof,proof]),/duplicate/)
})
test('owner evidence links both callbacks without claiming direct calls',()=>{
  const rows=['a','b'].map(name=>({provider:'Postgres',name,version:'17',status:'Pending'}))
  attachEvidence('Postgres',rows,[{names:'a b',query:'select owner()',version:'17',observed:'1',expected:'1'}])
  assert.deepEqual(rows.map(r=>r.coverage),['OwnerVerified','OwnerVerified'])
})

test('expected PostgreSQL rejection requires the same direct error and no rows',()=>{
  const problem='0A000: xmlvalidate is not implemented'
  const input='SELECT XMLVALIDATE(xmldoc,relname) FROM replay'
  const run=change=>checkReplay('Postgres',{Pending:['xmlvalidate']},
    {xmlvalidate:{Sql:input,ExpectedError:problem}},
    [{provider:'Postgres',name:'xmlvalidate',input,sql:input,executedSql:input,
      status:'ExecutionFailed',rows:0,problem,nativeProblem:problem,...change}])
  run({})
  for (const patch of [{rows:1},{nativeProblem:null},{problem:'0A000: other'},{status:'Verified',problem:null}])
    assert.throws(()=>run(patch))
})

function pair(mode,error=null) {
  const input='SELECT F(ival,jval) FROM replay_inputs'
  const sql='SELECT F("IVAL", "JVAL") FROM "REPLAY_INPUTS"'
  const describe=mode==='Describe'
  const rows=describe || error ? 0 : 1
  const result={Rows:rows,Type:error ? null : describe ? '2' : 'NUMBER',Error:error}
  const status=describe ? error ? 'DescribeRejected' : 'Described' : error ? 'ExecutionFailed' : 'RowCountChecked'
  return {provider:'Oracle',name:'f',input,sql,executedSql:sql,status,rows,problem:error,nativeProblem:error,
    comparison:{Mode:mode,Direct:{...result},Compiled:{...result}}}
}

test('paired Oracle projections check column order, types, cardinality and actual command',()=>{
  for (const mode of ['Describe','Compare']) {
    const original=pair(mode)
    const run=(change,baseline={Pending:['f']})=>checkReplay('Oracle',baseline,
      {f:{Sql:original.input,Mode:mode}},[{...original,...change}])
    run({})
    const {comparison}=original
    for (const change of [{sql:'SELECT F(jval,ival) FROM replay_inputs',executedSql:'SELECT F(jval,ival) FROM replay_inputs'},
      {rows:9},{status:'Verified'},{comparison:null},{executedSql:'SELECT F()'},
      {comparison:{...comparison,Direct:{...comparison.Direct,Type:'other'}}}])
      assert.throws(()=>run(change))
    const rejected=pair(mode,'ORA-00909: invalid number of arguments')
    assert.throws(()=>run(rejected),/unexpected control error/)
    assert.throws(()=>run(rejected,{RowCountChecked:['f']}))
    assert.throws(()=>run(rejected,{Described:['f']}))
    for (const error of ['ORA-00942: missing table','ORA-03113: connection','ORA-00600: internal',
      'ORA-00904: "IVAL": invalid identifier','Timeout'])
      assert.throws(()=>run(pair(mode,error)))
    assert.throws(()=>run({...rejected,nativeProblem:null}))
  }
})

test('every scalar gap needs a verified callback or context, including on repeated comparisons',()=>{
  const pending={provider:'Oracle',version:'26',name:'f',status:'Pending',coverage:'Verified'}
  for (const item of [[],[{version:'26',name:'f',sql:'SELECT f()',expected:'1',observed:'2',status:'Mismatch'}]]) {
    const r={...pending}
    attachEvidence('Oracle',[r],item)
    assert.throws(()=>summarizeReplay('Oracle',[r]),/no verified execution context/)
  }
  const rows=[{...pending}]
  attachEvidence('Oracle',rows,[{version:'26',name:'f',sql:'SELECT f()',expected:'1',observed:'1',status:'Verified'}])
  assert.deepEqual(summarizeReplay('Oracle',rows),{ContextVerified:1})
  assert.throws(()=>summarizeReplay('Oracle',[{...rows[0],status:'ExecutionFailed'}]),/masked compiler/)
})

test('reviewed Oracle controls use a single projection at the recorded arity',()=>{
  const {Oracle}=JSON.parse(readFileSync(new URL('./replay.json',import.meta.url)))
  const historical=readFileSync(new URL('../../docs/native-inventory/assessments.jsonl',import.meta.url),'utf8')
    .trim().split(/\r?\n/).map(JSON.parse).filter(r=>r.provider==='Oracle')
  const names=new Map(historical.map(r=>[r.id.slice('function.'.length),r.probes]))
  for (const [name,{Sql,Mode}] of Object.entries(Oracle)) {
    if (!Mode) continue
    assert(['Compare','Describe'].includes(Mode))
    const match=/^SELECT ([A-Z][A-Z0-9_$]*)\(((?:[a-z][a-z0-9_]*(?:,[a-z][a-z0-9_]*)*)?)\) FROM replay_[a-z_]+$/.exec(Sql)
    assert.equal(match?.[1],name.toUpperCase(),name)
    const args=match[2] ? match[2].split(',').map(()=>'v').join(', ') : ''
    assert(names.get(name).some(p=>p.sql==='SELECT '+match[1]+'('+args+') FROM samples'),name)
  }
})

test('Oracle rejections require the exact name, input, mode, version and server error',()=>{
  const control = JSON.parse(readFileSync(new URL('./oracle-pair-controls.json',import.meta.url)))
  const {Oracle}=JSON.parse(readFileSync(new URL('./replay.json',import.meta.url)))
  const cases=Object.entries(Oracle).filter(([,f])=>f.Mode)
  assert.deepEqual(cases.map(([name])=>name).sort(),Object.keys(control.cases).sort())
  for (const [name,fixture] of cases) {
    const {mode,input,error,type}=control.cases[name]
    assert.equal(mode,fixture.Mode,name)
    assert.equal(input,fixture.Sql,name)
    assert(Boolean(error)!==Boolean(type),name)
    const sql=input.toUpperCase()
    const observation={Rows:!error && mode==='Compare' ? 1 : 0,Type:type??null,Error:error??null}
    const row={...pair(mode,error),name,input,sql,executedSql:sql,version:control.version,
      comparison:{Mode:mode,Compiled:observation,Direct:observation}}
    const run=change=>checkReplay('Oracle',{Pending:[name]},{[name]:fixture},[{...row,...change}])
    run({})
    if (error) {
      assert.throws(()=>run({version:'19'}))
      const altered=error+' changed'
      const other={...observation,Error:altered}
      assert.throws(()=>run({problem:altered,nativeProblem:altered,
        comparison:{Mode:mode,Compiled:other,Direct:other}}),/unexpected control error/)
    } else {
      const other={...observation,Type:'other'}
      assert.throws(()=>run({comparison:{Mode:mode,Compiled:other,Direct:other}}),/changed column type/)
    }
  }
})

test('SQLite optional build checks exact projections, actual NULL, versions and cardinality',()=>{
  const cases = JSON.parse(readFileSync(new URL('./sqlite-optional.json',import.meta.url)))
  const rows = Object.keys(cases).map(name=>({provider:'Sqlite',name,status:'NotInPragma'}))
  const source = '2024-05-23 13:25:27 96c92aba00c8375bc32fafcdf12429c58bd8aabfcadab6683e35bbb9cdebf19e'
  const observations = Object.fromEntries(Object.entries(cases).map(([n,[sql,actual]])=>[n,{sql,actual,rows:1}]))
  const check = patch => attachSqliteBuild(rows,{source,observations,...patch})
  check()
  assert(rows.every(r=>r.alternateBuild && r.status==='NotInPragma'))
  assert.throws(()=>check({source:'other'}))
  assert.throws(()=>check({observations:{}}))
  for (const patch of [{sql:'SELECT NULL'},{actual:undefined},{actual:0},{rows:0}])
    assert.throws(()=>check({observations:{...observations,unknown:{...observations.unknown,...patch}}}))
})
