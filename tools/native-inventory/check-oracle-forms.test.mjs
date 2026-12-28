import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {forms,attachForms} from './check-oracle-forms.mjs'
import {followup} from './check-followup.mjs'
import {values,native78} from './check-native-78.mjs'

const v='23.26.3.0.0', patch='23.26.4.0.0'
const error={count:0,value:null,type:null,error:'ORA-00904: invalid identifier'}
const baseline=()=>native78({
  base:'cd3424b',cases:Object.entries(followup).flatMap(([provider,plans])=>
    Object.keys(plans).filter(name=>name!=='sys_xq_atomcnvchk').map(name=>({
      name,provider,version:provider==='Oracle'?v:'17.12',attempts:[{mode:'control',...error}],
      status:name==='json_mkmvi'?'ExecutedDDL':'Unresolved',nativeExecution:{nullCheck:true}
    })))},values.map(({name,sql})=>({name,sql,provider:'Oracle',version:v,mode:'fetch',observation:error})))
const hit=(value)=>({value,count:1,type:'Decimal',error:null})
const samples=version=>forms.map(({name,sql,compile})=>({name,version,sql,mode:'fetch',observation:error,
  compiled:compile?{sql,observation:error}:null}))
const run=(a=samples(v),b=samples(patch))=>attachForms(baseline(),a,b)
test('the checked-in manifest covers all 75 Oracle names without the incident or private callbacks',()=>{
  const report=run()
  assert.equal(report.remaining,78)
  assert.equal(report.cases.filter(x=>x.forms?.length).length,75)
  const live=readFileSync(new URL('./live/OracleNativeForms.cs',import.meta.url),'utf8')
  for (const {sql} of forms) {
    assert(!sql.includes('index_id') && !sql.includes('HIER_COLUMN(replay_h)'))
    assert.doesNotMatch(sql,/\b(?:OVER|PIVOT|WITHIN)\b|\bCASE\b|\bIS NULL\b/i)
    assert(live.includes(sql.match(/ FROM (replay_\w+)/)[1]),sql)
  }
  assert.equal(report.formRuns[1].executed,forms.length)
  assert.throws(()=>run(samples(v).slice(1)))
  assert.throws(()=>run(samples(patch),samples(v)))
  const x=samples(v)
  x[0].sql="SELECT '1' FROM replay_scalar"
  assert.throws(()=>run(x))
})
test('neither a second patch nor a null, description, empty or unpinned result closes the primary case',()=>{
  const a=samples(v),b=samples(patch),i=forms.findIndex(p=>p.name==='array_size')
  b[i].observation=hit('2')
  a.find((_,j)=>forms[j].expected===null).observation=hit('7')
  for (const result of [hit(null),hit('0'),{...hit(null),count:0},{...hit('2'),count:2}]) {
    a[i].observation=result
    const report=run(a,b)
    assert.equal(report.passed,0)
    assert.deepEqual(report.formRuns.map(x=>x.passed),[0,1])
  }
  a[i].observation=hit('2')
  assert.equal(run(a,b).remaining,77)
  a[i].mode='describe'
  assert.throws(()=>run(a,b))
})
test('a compiled privilege test requires the original call and an independently fetched value',()=>{
  const a=samples(v)
  const row=a.find(x=>x.sql.includes("ORA_CHECK_DATA_PRIVILEGE(a,'SELECT',k)"))
  row.observation=hit('True')
  assert.throws(()=>run(a))
  row.compiled.observation=hit('True')
  row.compiled.sql='SELECT ORA_CHECK_DATA_PRIVILEGE("A", \'SELECT\', "K") FROM "REPLAY_ACCESS" "A"'
  assert.equal(run(a).passed,1)
  row.compiled.sql="SELECT TRUE FROM replay_access"
  assert.throws(()=>run(a))
})
test('CLOB setup failures remain explicit, and internal errors still fail the run',()=>{
  const a=samples(v),i=a.findIndex(x=>x.name==='sys_xmllocator_getsval')
  const {name,sql}=a[i]
  a[i]={name,sql,version:v,fixtureError:'No unique CLOB path'}
  const report=run(a)
  assert.equal(report.formRuns[0].blocked,1)
  assert.equal(report.remaining,78)
  a[i].fixtureError='ORA-00600: internal'
  assert.throws(()=>run(a))
  a[i]={...samples(v)[i],observation:{...error,error:'ORA-00600: internal'}}
  assert.throws(()=>run(a))
})

test('leaf and parent CLOB paths are independent and require the exact fetched text',()=>{
  const a=samples(v)
  const [short,long,parent]=a.filter(r=>r.name==='sys_xmllocator_getsval')
  assert.match(short.sql,/doc_no=1$/)
  assert.match(long.sql,/doc_no=2$/)
  assert.match(parent.sql,/doc_no=3$/)
  const i=a.indexOf(short)
  a[i]={name:short.name,sql:short.sql,version:v,fixtureError:'No unique CLOB path: short=0 long=1'}
  parent.observation=hit('nee')
  long.observation=hit('needle')
  const report=run(a)
  assert.equal(report.formRuns[0].blocked,1)
  assert.equal(report.passed,1)
  assert.equal(report.cases.find(t=>t.name===short.name).proof.sql,long.sql)
  for (const value of [null,'need','<a>needle</a>','1']) {
    long.observation=hit(value)
    assert.equal(run(a).passed,0)
  }
  parent.observation=hit('needle')
  assert.equal(run(a).passed,1)
})

test('materialized payloads must match both preselected bytes on the same release',()=>{
  const a=samples(v),b=samples(patch)
  const pair=rows=>rows.filter(r=>r.name==='sys_op_adt2bin' && r.sql.includes('s.octets'))
  const [one,two]=pair(a)
  const raw=s=>({...hit(Buffer.from(s).toString('hex').toUpperCase()),type:'Raw'})
  one.observation=raw('row-seven')
  pair(b)[1].observation=raw('row-eight')
  assert.deepEqual(run(a,b).formRuns.map(x=>x.passed),[0,0])
  two.observation=one.observation
  assert.equal(run(a).passed,0)
  two.observation=raw('row-eight')
  assert.equal(run(a).passed,1)
  assert.equal(run(a).remaining,77)
  two.observation=hit(null)
  assert.equal(run(a).passed,0)
})

test('a detail-level grouping flag alone cannot attest a subtotal',()=>{
  const a=samples(v)
  const pair=a.filter(r=>r.sql.startsWith('SELECT SYS_OP_GROUPING(group_bits,level_bit,1,k)'))
  assert.equal(pair.length,2)
  pair[0].observation=hit('0')
  assert.equal(run(a).passed,0)
  pair[1].observation=hit('1')
  assert.equal(run(a).passed,1)
})

test('each array name is directly projected from persisted inputs',()=>{
  const packed=forms.filter(f=>f.sql.endsWith(' FROM replay_packed'))
  assert.equal(packed.length,27)
  assert.deepEqual(new Set(packed.map(f=>f.name)),
    new Set(forms.map(f=>f.name).filter(n=>n.startsWith('array_'))))
  for (const {name,sql,expected} of packed) {
    assert(sql.startsWith('SELECT '+name.toUpperCase()+'('))
    assert(!sql.includes('JSON('))
    assert(expected)
  }
})

test('a blocked stored row cannot complete a pair or mask another fixture failure',()=>{
  const a=samples(v)
  const pair=a.filter(r=>r.name==='sys_op_adt2bin' && r.sql.includes('s.text_list'))
  const block=({name,version,sql},fixtureError)=>({name,version,sql,fixtureError})
  pair[0].observation=hit('726F772D736576656E')
  const i=a.indexOf(pair[1])
  a[i]=block(pair[1],'ORA-01031: insufficient privileges')
  const report=run(a)
  assert.equal(report.remaining,78)
  assert.equal(report.formRuns[0].blocked,1)
  a[i]=block(pair[1],'ORA-03113: lost connection')
  assert.throws(()=>run(a))
  a[i]=pair[1]
  a[0]=block(a[0],'ORA-01031: insufficient privileges')
  assert.throws(()=>run(a))
})

test('inspect CLOB matches through the validated view without a direct path table query',()=>{
  const live=readFileSync(new URL('./live/OracleNativeForms.cs',import.meta.url),'utf8')
  const check=live.slice(live.indexOf('stage = "check"'),live.indexOf('internal static async Task NativeForms'))
  assert.match(check,/SELECT doc_no FROM replay_clob_keys/)
  assert.doesNotMatch(check,/FROM replay_clob_path/i)
  assert.match(live,/WHERE stream_diff=0 AND locval IS NOT NULL AND leaf_name='a'/)
  assert.match(live,/k JSON, n1 JSON, n2 JSON, n4 JSON/)
})
