import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {forms,attachForms,native41} from './check-oracle-forms.mjs'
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
const samples=version=>forms.map(({name,sql,compile,externalTable,grantTable})=>({name,version,sql,mode:'fetch',observation:error,
  ...(externalTable?{objectId:externalTable==='replay_xt_one'?'20001':'20002'}:{}),
  ...(grantTable?{grantId:grantTable==='replay_acl'?'0000000080002778':'000000008000277C'}:{}),
  compiled:compile?{sql,observation:error}:null}))
const run=(a=samples(v),b=samples(patch))=>attachForms(baseline(),a,b)
test('the checked-in manifest covers all 75 Oracle names without the incident or private callbacks',()=>{
  const report=run()
  assert.equal(report.remaining,78)
  assert.equal(report.cases.filter(x=>x.forms?.length).length,75)
  const live=readFileSync(new URL('./live/OracleNativeForms.cs',import.meta.url),'utf8')
  for (const {sql,measure} of forms) {
    assert(!sql.includes('index_id') && !sql.includes('HIER_COLUMN(replay_h)'))
    assert.doesNotMatch(sql,/\b(?:OVER|PIVOT|WITHIN)\b|\bCASE\b|\bIS NULL\b/i)
    if (measure) assert(live.includes('"'+measure+'"'),sql)
    else assert(live.includes(sql.match(/ FROM (replay_\w+)/)[1]),sql)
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

test('short and long CLOB paths are independent and require the exact fetched text',()=>{
  const a=samples(v)
  const [short,long]=a.filter(r=>r.name==='sys_xmllocator_getsval')
  assert.match(short.sql,/doc_no=1$/)
  assert.match(long.sql,/doc_no=2$/)
  const i=a.indexOf(short)
  a[i]={name:short.name,sql:short.sql,version:v,fixtureError:'No unique CLOB path: short=0 long=1'}
  long.observation=hit('needle')
  const report=run(a)
  assert.equal(report.formRuns[0].blocked,1)
  assert.equal(report.passed,1)
  assert.equal(report.cases.find(t=>t.name===short.name).proof.sql,long.sql)
  for (const value of [null,'need','<a>needle</a>','1']) {
    long.observation=hit(value)
    assert.equal(run(a).passed,0)
  }
})

test('the parent incident is history only and cannot be dispatched or count as a pass',()=>{
  const report=run()
  const target=report.cases.find(t=>t.name==='sys_xmllocator_getsval')
  const incident=target.priorParentIncident
  assert.equal(incident.run,52328952987)
  assert.match(incident.target.error,/Lost connection/)
  assert.match(incident.secondary.error,/ORA-00600/)
  assert.match(incident.sql,/doc_no=3$/)
  assert(!forms.some(plan=>plan.sql===incident.sql))
  assert.equal(target.proof,undefined)
  assert.equal(target.secondProof,undefined)
  assert.equal(report.remaining,78)
  const live=readFileSync(new URL('./live/OracleNativeForms.cs',import.meta.url),'utf8')
  assert(live.includes('WHERE doc_no=[12]\\z'))
  assert(!live.includes('<b>nee</b><c>dle</c>'))
  const rows=samples(v)
  rows.find(r=>r.name===target.name).sql=incident.sql
  assert.throws(()=>run(rows))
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

test('the 41-name result uses only the target release and keeps every unresolved name',()=>{
  const a=samples(v),b=samples(patch)
  const find=(rows,name)=>rows.find(r=>r.name===name)
  find(a,'array_size').observation=hit('2')
  find(b,'json_cast').observation=hit('7')
  const initial=native41(run(a,b))
  assert.equal(initial.remaining,41)
  assert.equal(initial.passed,0)
  assert.equal(initial.cases.find(c=>c.name==='json_cast').secondProof.value,'7')
  find(a,'json_cast').observation=hit('7')
  const report=run(a,b)
  assert.equal(report.remaining,76)
  assert.equal(native41(report).remaining,40)
  const cases=report.cases.filter(c=>c.name!=='json_mkmvi')
  assert.throws(()=>native41({cases}))
})

test('both end-user columns must return the actual complementary Booleans, directly and compiled',()=>{
  const a=samples(v)
  for (const name of ['ora_check_data_privilege','ora_is_column_authorized']) {
    const [open,restricted]=a.filter(r=>r.name===name && r.sql.includes('replay_app.'))
    open.observation=open.compiled.observation=hit('True')
    restricted.observation=restricted.compiled.observation=hit('True')
    assert.equal(native41(run(a)).passed,0)
    restricted.observation=restricted.compiled.observation=error
    assert.equal(native41(run(a)).passed,0)
    restricted.observation=hit('False')
    assert.throws(()=>run(a))
    restricted.compiled.observation=hit('False')
    assert.equal(native41(run(a)).passed,1)
    open.observation=open.compiled.observation=error
  }
})

test('each ACL signature must return both distinct dictionary grant IDs as raw bytes',()=>{
  for (const label of ['select','row','column']) {
    const a=samples(v), b=samples(patch)
    const pair=rows=>rows.filter((_,i)=>forms[i].grantTable && forms[i].pair===label)
    const [one,two]=pair(a)
    assert.equal(pair(a).length,2)
    const raw=value=>({...hit(value),type:'Raw'})
    one.observation=one.compiled.observation=raw(one.grantId)
    const other=pair(b)[1]
    other.observation=other.compiled.observation=raw(other.grantId)
    assert.equal(run(a,b).passed,0)
    two.observation=two.compiled.observation=raw(one.grantId)
    assert.equal(run(a).passed,0)
    two.observation=raw(two.grantId)
    assert.throws(()=>run(a),/Different direct and compiled/)
    two.compiled.observation=raw(two.grantId)
    assert.equal(native41(run(a)).passed,1)
    two.compiled.observation=hit(two.grantId)
    assert.throws(()=>run(a))
    two.compiled.observation=raw(two.grantId)
    two.compiled.sql="SELECT TO_ACLID('REPLAY_APP.REPLAY_VISIBLE_TWO') FROM dual"
    assert.throws(()=>run(a))
    two.compiled.sql=two.sql
    two.grantId=one.grantId
    assert.throws(()=>run(a))
  }
})

test('two distinct dictionary IDs must match the direct and compiled external ROWID projections',()=>{
  const a=samples(v)
  const [one,two]=a.filter(r=>r.objectId)
  one.observation=one.compiled.observation=hit(one.objectId)
  two.observation=two.compiled.observation=hit(one.objectId)
  assert.equal(native41(run(a)).passed,0)
  two.observation=hit(two.objectId)
  assert.throws(()=>run(a),/Different direct and compiled results/)
  two.compiled.observation=hit(two.objectId)
  two.compiled.sql='SELECT SYS_OP_XTROWIDTOOBJ("A"."ROWID") FROM "REPLAY_XT_TWO" "A"'
  assert.equal(native41(run(a)).passed,1)
  two.compiled.sql=one.sql
  assert.throws(()=>run(a))
  two.compiled.sql=two.sql
  two.objectId=one.objectId
  assert.throws(()=>run(a))
})

test('missing fixture access never supplies a result, and fatal errors propagate',()=>{
  const a=samples(v)
  for (const [i,row] of a.entries()) {
    const {name,version,sql}=row
    if (forms[i].fixture==='endUser')
      a[i]={name,version,sql,fixtureError:'ORA-01031: Deep Sec setup (data grant)'}
    if (forms[i].externalTable)
      a[i]={name,version,sql,fixtureError:'ORA-01031: external table setup'}
  }
  const report=run(a)
  assert.equal(report.formRuns[0].blocked,12)
  assert.equal(native41(report).remaining,41)
  a.find(x=>x.fixtureError).fixtureError='ORA-00600: Deep Sec setup (login)'
  assert.throws(()=>run(a))
})

test('measure results cannot be replaced by a literal or wrapper',()=>{
  const a=samples(v)
  const row=a.find(x=>x.name==='hier_listagg' && x.sql.startsWith('SELECT observed '))
  row.observation=hit('7')
  assert.equal(native41(run(a)).passed,1)
  row.sql=row.sql.replace('SELECT observed','SELECT 7')
  assert.throws(()=>run(a))
})

test('the native XML projection must read the two distinct stored values',()=>{
  const a=samples(v)
  const pair=a.filter(x=>x.sql.startsWith('SELECT SYS_XMLTYPE2SQL(SYS_XQSEQ2CON('))
  assert.equal(pair.length,2)
  pair[0].observation=pair[1].observation=hit('7')
  assert.equal(native41(run(a)).passed,0)
  pair[1].observation=hit('8')
  assert.equal(native41(run(a)).passed,1)
})

test('the node-reference probe stays in the report and a lost session fails comparison',()=>{
  const rows=samples(v)
  const target=rows.find(r=>r.name==='sys_xqmknoderef')
  const live=readFileSync(new URL('./live/OracleNativeForms.cs',import.meta.url),'utf8')
  assert(live.includes('sql!="'+target.sql+'"'))
  assert.equal(native41(run(rows)).cases.find(t=>t.name===target.name).proof,undefined)
  target.observation={...error,error:'ORA-03113: end-of-file on communication channel'}
  assert.throws(()=>run(rows),/ORA-03113/)
})

test('the unsafe hierarchy measures are history and the original name stays unresolved',()=>{
  const t=native41(run()).cases.find(c=>c.name==='hier_column')
  assert.equal(t.proof,undefined)
  assert.equal(t.priorMeasureIncident.run,52338954462)
  assert.equal(t.priorMeasureIncident.statements.length,2)
  assert(t.forms.length>0 && t.forms.every(x=>x.sql.startsWith('SELECT HIER_COLUMN(')))
  assert(!forms.some(p=>p.name==='hier_column' && p.measure))
  const live=readFileSync(new URL('./live/OracleNativeForms.cs',import.meta.url),'utf8')
  assert(live.includes('name!="hier_listagg"'))
  const rows=samples(v)
  rows.find(x=>x.name==='hier_column').observation={...error,error:'ORA-00600: internal error'}
  assert.throws(()=>run(rows),/ORA-00600/)
})
