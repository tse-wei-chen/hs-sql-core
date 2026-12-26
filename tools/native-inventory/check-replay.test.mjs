import test from 'node:test'
import assert from 'node:assert/strict'
import {checkReplay,attachEvidence} from './check-replay.mjs'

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
  const failure = {...row,status:'ExecutionFailed',problem:'missing feature',rows:0}
  const baseline = {ExecutionFailed:{f:failure.problem}}
  check(baseline,failure)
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
  const run=change=>checkReplay('Oracle',{PendingSys:[actual.name]},{[actual.name]:{Sql:input,ExpectedRows:1}},[{...actual,...change}])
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
