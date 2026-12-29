import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {readScope,scheduled,compareScope,fixtures,verifyReplay,publicChecks} from './check-scope.mjs'

const all=readScope()
const oracle=name=>all.find(x=>x.provider==='Oracle' && x.name===name)
const sample=oracle('json_value')
const f=fixtures.Oracle[sample.name]
const sql='SELECT JSON_VALUE(:p0, \'$.a\') FROM "DUAL"'
const hit={name:sample.name,provider:'Oracle',version:'23.26.3.0.0',input:f.Sql,sql,executedSql:sql,
  rows:1,scalar:f.Expected,status:'Verified'}
const compare=(cases,rows)=>compareScope(cases,rows,{Oracle:hit.version},new Map())

test('policy covers each of the original 834 pairs once and keeps the original 67',()=>{
  assert.equal(all.length,834)
  assert.deepEqual(Object.fromEntries(['Public','Conditional','Internal','Unimplemented']
    .map(k=>[k,all.filter(r=>r.scope===k).length])),{Public:19,Conditional:376,Internal:398,Unimplemented:41})
  assert.equal(all.filter(r=>['investigate28','engine37','acl2'].includes(r.cohort)).length,67)
  assert(all.filter(r=>r.cohort==='engine37').every(r=>r.scope==='Unimplemented'))
  for (const name of ['sys_connect_by_path','sys_op_zone_id','sys_typeid','sys_xmlgen'])
    assert.equal(oracle(name).scope,'Conditional')
  for (const name of ['sys_op_rankm','sys_op_pivot','sys_op_grouping','sys_xqryvarget',
    'sys_xmllocator_getsval','sys_xqmknoderef','hier_column','shd$col$map','sys_get_aclids'])
    assert.equal(oracle(name).scope,'Internal')
  for (const r of all.filter(row=>!scheduled(row)))
    assert.throws(()=>verifyReplay(r,{...hit,provider:r.provider,name:r.name}))
})

test('the live path cannot dispatch internal names through another fixture',()=>{
  const blocked=all.filter(r=>['Internal','Unimplemented'].includes(r.scope))
  for (const r of all.filter(scheduled)) {
    const input=fixtures[r.provider][r.name]?.Sql??''
    for (const [,name] of input.matchAll(/([\w$]+)\s*\(/g))
      assert(!blocked.some(b=>b.provider===r.provider && b.name===name.toLowerCase()),input)
  }
  const live=file=>readFileSync(new URL('./live/'+file+'.cs',import.meta.url),'utf8')
  for (const path of ['NativeReplay','OracleNativeForms','OracleIndexReplay','OracleContextReplay','Followup89','RecoveryReplay','OraclePairReplay']) {
    const source=live(path)
    assert.doesNotMatch(source,/SYS_XQ\w*\(|SYS_XMLLOCATOR|SYS_OP_(?!ZONE_ID)|SHD\$COL\$MAP|JSON_MKMVI|HIER_COLUMN\(/i)
  }
  assert(live('NativeReplay').includes('if (!InScope(provider,name)) continue;'))
})

test('a public name requires its own pinned value on the exact target release',()=>{
  assert.equal(compare([sample],[hit]).summary[0].verified,1)
  for (const change of [{version:'23.26.4.0.0'},{status:'RowCountChecked'},{scalar:null},{scalar:'8'},
    {rows:0},{rows:2},{status:'Described'},{problem:'ORA-00600'},{nativeProblem:'ORA-07445'},
    {executedSql:'SELECT 7 FROM dual'},{sql:'SELECT CASE WHEN JSON_VALUE(x) IS NULL THEN 0 ELSE 7 END'}])
    assert.throws(()=>compare([sample],[{...hit,...change}]))
  for (const suffix of [' IS NOT NULL',' >= 0',' + 1',', 7']) {
    const expression='SELECT JSON_VALUE(:p0, :p1)'+suffix+' FROM dual'
    assert.throws(()=>compare([sample],[{...hit,sql:expression,executedSql:expression}]))
  }
  for (const rows of [[],[hit,hit]]) assert.throws(()=>compare([sample],rows))
})

test('earlier values and unimplemented errors stay visible without credit',()=>{
  const rows=[oracle('sys_op_xtrowidtoobj'),oracle('array_append')]
  const report=compare(rows,[])
  assert.equal(report.rows[0].history.observation,'Value')
  assert.match(report.rows[1].history.observation,/ORA-40569/)
  assert(report.rows.every(r=>!r.verified))
  assert.deepEqual(report.rows.map(r=>r.result),['Excluded','Unavailable'])
  assert.throws(()=>compare(rows,[{...hit,name:rows[0].name}]))
  assert.throws(()=>publicChecks([],hit.version))
})

test('Oracle hierarchy probes use the analytic view context and fail on setup errors',()=>{
  const live=file=>readFileSync(new URL('./live/'+file+'.cs',import.meta.url),'utf8')
  const setup=live('NativeReplay'), context=live('OracleContextReplay')
  assert.doesNotMatch(setup,/CREATE ANALYTIC VIEW av_|\{measure\}\(replay_h\)|Fixture unavailable:/i)
  assert.match(setup,/Followup89\.AnalyticFixture\(Setup\)/)
  assert.match(setup,/OracleContextReplay\.Run\(db,version\)/)
  for (const fn of ['hier_caption','hier_child_count','hier_depth','hier_description','hier_level',
    'hier_member_name','hier_member_unique_name','hier_order','hier_has_children']) {
    const statement=context.split('\n').find(line=>line.includes('("'+fn+'", "SELECT'))
    assert(statement?.includes('USING replay_av HIERARCHIES (replay_h)'),fn)
    assert(statement.toLowerCase().includes(fn+'(current member within hierarchy replay_h)'),fn)
  }
})
