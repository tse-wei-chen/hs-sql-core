import {attachNativeQueries,attachMultivalueIndex,native88} from './check-native-88.mjs'
import {review89,attachPublic} from "./check-followup.mjs"
import {attachOracleResults,attachPg74,attachRotations,nativeResults,recoveryReport} from './check-native-execution.mjs'
import {checkRecovery,summarizeChecks,plans} from './check-recovery.mjs'
import {checkReplay,attachEvidence,summarizeReplay,attachSqliteBuild} from './check-replay.mjs'
import {attachForms,native41} from './check-oracle-forms.mjs'
import {native78} from './check-native-78.mjs'
import {appendFileSync,readFileSync,writeFileSync,mkdirSync} from 'node:fs'
import assert from 'node:assert/strict'
import {reviewOracle} from './review-oracle.mjs'
import {reviewMySql} from './review-mysql.mjs'
import {reviewPostgres} from './review-postgres.mjs'
const read = file => readFileSync(file,'utf8').replace(/^\uFEFF/,'').trim().split(/\r?\n/).map(JSON.parse)
const sources = JSON.parse(readFileSync(new URL('sources.json',import.meta.url)))
const input = 'artifacts/native-inventory/'
const out = 'artifacts/native-comparison/'
mkdirSync(out,{recursive:true})
const matrices = read('docs/capabilities.jsonl').filter(row=>row.status)
const summary = []
const rules = {
  'select.basic':['selectstmt','select_stmt','select','selectstatement','select_statement'],
  'select.cte_scope':['with_clause','withclause'],
  'window.basic':['window_clause','windowclause','window_specification'],
  'select.tablesample':['tablesample_clause','opt_tablesample_clause','tablesampleclause','sample_clause'],
  'select.pivot':['pivotedtablereference','pivot_clause'],
  'select.unpivot':['unpivotedtablereference','unpivot_clause'],
  'ddl.truncate_table':['truncatestmt','truncate_stmt','truncatetablestatement','truncate_table'],
  'transaction.savepoint':['savepoint','set_savepoint','savepoint_statement']
}
function candidate(row) {
  const name=row.name ?? row.fields?.proname ?? row.fields?.NAME ?? row.fields?.name
  if (row.kind==='production')
    return Object.keys(rules).find(id=>rules[id].includes(name.toLowerCase()))
  if (['probe','translation','compiled'].includes(row.kind)) return row.id
  if (['function','routine'].includes(row.kind) && /^[a-z][\w$]*$/i.test(name ?? ''))
    return 'function.'+name.toLowerCase()
}
const fixtures = new Map(Object.keys(sources).map(provider => [
  provider, JSON.parse(readFileSync(new URL('./cases/'+provider+'.json',import.meta.url)))
]))
const fixtureNames = new Set([...fixtures.values()].flatMap(Object.keys))
for (const [provider,[base]] of Object.entries(sources)) {
  const source = read(input+provider+'.jsonl')
  const live = read('artifacts/ci-live/live-'+provider+'/'+provider+'.jsonl')
  const matrix = new Map(matrices.filter(r=>r.provider===provider).map(r=>[r.id,r]))
  assert(matrix.size>0 && live.length>0 && source.length>0)
  assert.equal(new Set(live.map(r=>r.version)).size,1)
  const evidence = new Map()
  const probes = new Map(live.filter(row=>row.kind==='probe').map(row=>[row.id,row]))
  const translations = new Map(live.filter(row=>row.kind==='translation').map(row=>[row.id,row]))
  const compiled = new Map(live.filter(row=>row.kind==='compiled').map(row=>[row.id,row]))
  const expected = new Map([['sign',-1],['power',8]])
  const add = entries => entries.forEach(([name,value])=>expected.set(name,value))
  if (provider!=='MsSqlServer') add([['atan2',Math.PI/4],['ln',0],['mod',1]])
  if (provider!=='Oracle') add([['pi',Math.PI],['log10',2]])
  if (!['Oracle','Firebird'].includes(provider)) add([['degrees',0],['radians',0]])
  if (['Postgres','Firebird','Sqlite','Oracle'].includes(provider)) add([['cosh',1],['sinh',0],['tanh',0]])
  if (['Postgres','Firebird','Sqlite'].includes(provider)) add([['acosh',0],['asinh',0],['atanh',0]])
  if (['Postgres','Firebird','MySQL','Oracle'].includes(provider)) add([['lpad','xxa'],['rpad','axx']])
  if (['Postgres','Firebird','MySQL','MsSqlServer'].includes(provider)) add([['reverse','cba']])
  if (!['Sqlite','Oracle'].includes(provider)) add([['cot',1/Math.tan(1)]])
  add([['log',3]])
  if (['Postgres','Oracle','Firebird','Sqlite'].includes(provider)) add([['trunc',1]])
  if (['Postgres','MySQL','Sqlite'].includes(provider)) add([['pow',8]])
  if (['MySQL','Sqlite'].includes(provider)) add([['log2',3],['hex','616263']])
  if (['Sqlite','MsSqlServer'].includes(provider)) add([['unicode',65]])
  if (['Postgres','MySQL','Oracle','MsSqlServer'].includes(provider)) add([['ascii',65]])
  if (['Postgres','Oracle'].includes(provider)) add([['chr','A'],['initcap','Abc']])
  if (['Postgres','Oracle','MsSqlServer'].includes(provider)) add([['translate','xbc']])
  if (['Postgres','Firebird','MySQL'].includes(provider)) add([['bit_length',24]])
  if (['Postgres','Firebird','MySQL','Sqlite'].includes(provider)) add([['octet_length',3]])
  if (['Postgres','MySQL'].includes(provider)) add([['md5','900150983cd24fb0d6963f7d28e17f72']])
  if (['Oracle','MySQL','MsSqlServer'].includes(provider)) add([['soundex','R163']])
  if (['MySQL','MsSqlServer'].includes(provider)) add([['space','   ']])
  if (provider==='MsSqlServer') add([['datalength',3],['stdev',Math.SQRT2],['stdevp',1],['var',2],['varp',1]])
  if (['Postgres','MySQL','Oracle','Firebird'].includes(provider))
    add([['stddev_pop',1],['stddev_samp',Math.SQRT2],['var_pop',1],['var_samp',2]])
  if (['Postgres','Oracle'].includes(provider)) add([['stddev',Math.SQRT2],['variance',2]])
  if (['Postgres','MySQL'].includes(provider)) add([['bit_and',1],['bit_or',3],['bit_xor',2]])
  if (provider==='MySQL') add([['stddev',1],['variance',1],['std',1]])
  if (provider==='Oracle') add([['median',2],['bit_and_agg',1],['bit_or_agg',3],['bit_xor_agg',2]])
  if (provider==='Sqlite') add([['total',4]])
  if (provider==='Postgres') add([['bool_and','True'],['bool_or','True'],['every','True'],['array_agg','1|1']])
  if (['Postgres','Oracle','Firebird'].includes(provider))
    add([['corr',1],['covar_pop',2],['covar_samp',4],['regr_avgx',2],['regr_avgy',5],
      ['regr_count',2],['regr_intercept',1],['regr_r2',1],['regr_slope',2],['regr_sxx',2],['regr_sxy',4],['regr_syy',8]])
  const forms = JSON.parse(readFileSync(new URL('./translated.json',import.meta.url)))[provider] ?? {}
  const cases = fixtures.get(provider)
  for (const name of fixtureNames) {
    const entry = matrix.get('function.' + name.toLowerCase())
    assert(entry, provider+' missing '+name)
    assert.equal(Object.hasOwn(cases,name) || Object.hasOwn(forms,name.toLowerCase()), entry.profiledStatus === 'Supported', provider+' fixture coverage '+name)
  }
  for (const [key,[input,value]] of Object.entries(forms)) {
    assert.equal(compiled.get('function.'+key)?.input,input)
    assert(!expected.has(key))
    expected.set(key,value)
  }
  for (const [name,[args,value,wrapper]] of Object.entries(cases)) {
    const key = name.toLowerCase()
    assert(!expected.has(key))
    const call = key+'('+args+')'
    assert.equal(compiled.get('function.'+key)?.input, 'SELECT '+(wrapper ? wrapper+'('+call+')' : call), provider+' '+name)
    expected.set(key,value)
  }
  const baseline = ['floor','replace','acos','asin','atan','cos','exp','sin','sqrt','tan']
  assert.deepEqual([...compiled.keys()].sort(),[...baseline,...expected.keys()].map(n=>'function.'+n).sort(),provider+' compiled probe set')
  for (const [name,value] of expected) {
    const actual=compiled.get('function.'+name).value
    assert(actual != null && (actual !== "" || value === ""),provider+" "+name)
    const tolerance=provider==='MySQL' && name==='pi' ? 0.5e-6 : 1e-9
    if (typeof value==='string') assert.equal(actual,value,provider+' '+name)
    else assert(Number.isFinite(Number(actual)) && Math.abs(Number(actual)-value)<tolerance,provider+' '+name+' returned '+actual)
  }
  assert.equal(Number(compiled.get('function.floor').value),-2)
  assert.equal(compiled.get('function.replace').value,'axc')
  for (const id of compiled.keys()) assert(matrix.has(id) || Object.hasOwn(forms,id.slice(9)),provider+' missing '+id)
  assert.equal(translations.size,provider==='Firebird' ? 2 : 0)
  if (provider!=='MsSqlServer') assert.equal(Number(probes.get('function.nth_value').value),1)
  assert.equal(probes.size,8)
  if (provider==='MsSqlServer') assert.equal(Number(probes.get('function.round').value),2)
  const unmatched = []
  for (const [origin,rows] of Object.entries({source,live})) {
    for (const [i,row] of rows.entries()) {
      assert.equal(row.provider,provider)
      const id=candidate(row)
      const ref=origin+':'+(i+1)
      if (!id) { unmatched.push({ref,kind:row.kind}); continue }
      if (!evidence.has(id)) evidence.set(id,[])
      evidence.get(id).push(ref)
    }
  }
  const ids = [...new Set([...matrix.keys(),...evidence.keys()])].sort()
  const exclusions = new Map()
  for (const {reason,names} of JSON.parse(readFileSync(new URL('./exclusions.json',import.meta.url)))[provider] ?? []) {
    for (const name of names) {
      const id = 'function.'+name
      assert(reason && evidence.has(id) && !compiled.has(id) && !exclusions.has(id), provider+' invalid exclusion '+id)
      exclusions.set(id,reason)
    }
  }
  const results = ids.map(id=>{
    const m=matrix.get(id)
    const refs=evidence.get(id) ?? []
    const review = !m && provider === 'Postgres' ? reviewPostgres(refs, source, live)
      : !m && provider === 'MySQL' ? reviewMySql(refs, source)
      : !m && provider === 'Oracle' ? reviewOracle(refs, live) : undefined
    // An unsupported spelling in one dialect must not disappear just because
    // another dialect added the same matrix ID.
    const rejectedName = id.startsWith('function.') && m?.profiledStatus === 'Rejected' &&
      !compiled.has(id) && refs.some(ref => {
        const [origin,line] = ref.split(':')
        return ['routine','function'].includes((origin==='live'?live:source)[Number(line)-1].kind)
      })
    const exclusion = exclusions.get(id)
    if (exclusion) assert(!m || rejectedName, provider+id)
    const state = exclusion ? "ExcludedSideEffect" : compiled.has(id) && !m ? 'VerifiedForm' : m && !rejectedName ? (refs.length ? 'NameOverlap' : 'NoMappedEvidence')
      : review ? 'ReviewedCatalogRole' : 'ReviewCandidate'
    const probe = probes.get(id)
    return {provider,id,state,review,exclusion,compiler:m?.status,profile:m?.serverVersion,profiled:m?.profiledStatus,
      example:probe && {sql:probe.sql,value:probe.value,error:probe.error},translation:translations.get(id),compiled:compiled.get(id),refs}
  })
  const counts = Object.fromEntries(['ReviewCandidate','ReviewedCatalogRole','VerifiedForm','ExcludedSideEffect','NameOverlap','NoMappedEvidence'].map(key=>
    [key, results.filter(r=>r.state===key).length]))
  assert.equal(unmatched.length+results.reduce((n,r)=>n+r.refs.length,0),source.length+live.length)
  for (const [file,rows] of Object.entries({results,unmapped:unmatched}))
    writeFileSync(out+provider+'.'+file+'.jsonl',rows.map(r=>JSON.stringify(r)+'\n').join(''))
  const grammar=source.filter(r=>r.kind==='production')
  summary.push({provider,base,version:live[0].version,source:source.length,
    rules:new Set(grammar.map(r=>r.name)).size,alternatives:grammar.length,
    catalog:live.length-probes.size-translations.size-compiled.size,probes:probes.size+translations.size+compiled.size,unmapped:unmatched.length,...counts})
}
console.table(summary.map(({base,...rest})=>rest))
writeFileSync(out+'summary.json',JSON.stringify(summary,null,2)+'\n')

// Keep opt-in probes separate from the original reviewed translation fixtures.
// A successful read, checked cardinality and checked scalar are distinct proofs.
const baseline = JSON.parse(readFileSync('docs/native-inventory/live-replay.json','utf8'))
const replayFixtures = JSON.parse(readFileSync(new URL('./replay.json',import.meta.url)))
const replaySummary = {}, recoverySummary = {}, checks = {}
const followups = [], checkedRows = []
for (const [provider, snapshot] of Object.entries(baseline.providers)) {
  const rows = read('artifacts/ci-live/live-'+provider+'/'+provider+'.replay.jsonl')
  checkReplay(provider,snapshot.results,replayFixtures[provider],rows)
  const file = {Oracle:'Oracle.context',Postgres:'Postgres.callbacks'}[provider]
  attachEvidence(provider,rows,file ? read('artifacts/ci-live/live-'+provider+'/'+file+'.jsonl') : [])
  const coverage = summarizeReplay(provider,rows)
  replaySummary[provider] = coverage
  if (provider==='Sqlite') {
    const alternate = JSON.parse(readFileSync('artifacts/ci-live/live-Sqlite/Sqlite.soundex.json'))
    const soundex = rows.find(row=>row.name==='soundex')
    assert.equal(alternate.sql,soundex.sql)
    assert.deepEqual(alternate.results,[
      {input:'Robert',value:'R163'}, {input:'Rupert',value:'R163'},
      {input:'Ashcraft',value:'A226'}, {input:'',value:'?000'}
    ])
    soundex.alternateBuild = alternate
    attachSqliteBuild(rows,JSON.parse(readFileSync('artifacts/ci-live/live-Sqlite/Sqlite.optional.json')))
  }
  const observations = read('artifacts/ci-live/live-'+provider+'/'+provider+'.recovery.jsonl')
  recoverySummary[provider] = checkRecovery(provider,replayFixtures[provider],rows,observations)
  if (provider==='Oracle') attachOracleResults(rows,read('artifacts/ci-live/live-Oracle/Oracle.execution.jsonl'))
  if (provider==='Oracle') attachNativeQueries(rows,read('artifacts/ci-live/live-Oracle/Oracle.queries.jsonl'))
  if (provider==='Oracle') attachMultivalueIndex(rows,JSON.parse(readFileSync('artifacts/ci-live/live-Oracle/Oracle.mvi.json')))
  if (provider==='Postgres') attachPg74(rows,JSON.parse(readFileSync('artifacts/ci-live/live-Postgres/Postgres.acl.json')))
  if (provider==='Firebird') attachRotations(rows,JSON.parse(readFileSync('artifacts/ci-live/live-Firebird/Firebird.rotations.json')))
  followups.push(...nativeResults(rows))
  checks[provider] = summarizeChecks(rows)
  checkedRows.push(...rows)
  console.log(provider,'recovery',recoverySummary[provider])
  console.log(provider,'replay coverage',coverage)
  writeFileSync(out+provider+'.replay.jsonl',rows.map(row=>JSON.stringify(row)).join('\n')+'\n')
}

assert.equal(Object.values(checks).flatMap(Object.values).reduce((a,b)=>a+b,0),834)
assert.equal(new Set(followups.map(r=>r.provider+'.'+r.name)).size,205)
assert.equal(followups.length,205)
writeFileSync(out+'native-execution.json',JSON.stringify(followups,null,2)+'\n')
console.table(checks)
for (const status of ['Executed','ExecutedDDL','ExecutedOtherVersion','EngineOnly','ExcludedSideEffect','Unresolved']) {
  const group = followups.filter(row=>row.status===status)
  console.log('Native SQL',status,group.length)
  if (status==='Unresolved' && group.length)
    console.warn('::warning::Native SQL still unresolved for '+group.map(r=>r.provider+'.'+r.name).join(', '))
}
const cohort = recoveryReport(checkedRows,plans)
console.log('Follow-ups on the 199 rejected projections',cohort.counts)
writeFileSync(out+'recovery-199.json',JSON.stringify(cohort,null,2)+'\n')
const remaining=review89(cohort,{
  Oracle:read('artifacts/ci-live/live-Oracle/Oracle.followup.jsonl'),
  Postgres:read('artifacts/ci-live/live-Postgres/Postgres.followup.jsonl')
},read('artifacts/ci-live/live-Oracle/Oracle.arrays.jsonl'))
const direct=native88(remaining,checkedRows,read('artifacts/ci-live/live-OracleArrays/Oracle.native-arrays.jsonl'))
writeFileSync(out+'native-88.json',JSON.stringify(direct,null,2)+'\n')
console.log('cd3424b cohort',direct.executed-direct.nullChecks,'scalar,',direct.nullChecks,'null only,',direct.ddl,'DDL,',direct.unresolved,'unresolved')
const strict=native78(direct,read('artifacts/ci-live/live-Oracle/Oracle.values.jsonl'))
attachForms(strict,read('artifacts/ci-live/live-Oracle/Oracle.forms.jsonl'),
  read('artifacts/ci-live/live-OracleArrays/Oracle.forms.jsonl'))
writeFileSync(out+'native-78.json',JSON.stringify(strict,null,2)+'\n')
const focus=native41(strict)
writeFileSync(out+'native-41.json',JSON.stringify(focus,null,2)+'\n')
const result='Oracle 23.26.3 (171371c) — '+focus.passed+' of 41 verified, '+focus.remaining+' remaining.'+
  '\n\nNative SQL on the 93fa2be cohort — '+strict.passed+' of '+strict.total+' verified, '+strict.remaining+' remaining.'+
  '\n\n'+strict.formRuns.map(r=>'Oracle '+r.version+' paired-release suite — '+r.executed+' direct queries, '+
    r.blocked+' blocked, '+r.passed+' of 75 names verified.').join('\n\n')+
  '\n\nPrior SYS_XMLLOCATOR_GETSVAL (runs 52223572754 and 52328952987) and HIER_COLUMN (run 52338954462) incident queries are excluded from dispatch and earn no credit.'
console.log(result)
if (process.env.GITHUB_STEP_SUMMARY)
  appendFileSync(process.env.GITHUB_STEP_SUMMARY,'## '+result+'\n\nOnly direct non-null scalar results count. See `native-78.json` for each query and server response.\n')
attachPublic(remaining,read("artifacts/ci-live/live-Oracle/Oracle.public.jsonl"),plans)
writeFileSync(out+'followup-89.json',JSON.stringify(remaining,null,2)+'\n')
console.log('29efd6f cohort',remaining.executed,'native,',remaining.translated,'with separate SQL/JSON checks')
writeFileSync(out+'checks.json',JSON.stringify(checks,null,2)+'\n')
writeFileSync(out+'recovery-summary.json',JSON.stringify(recoverySummary,null,2)+'\n')
writeFileSync(out+'replay-summary.json',JSON.stringify(replaySummary,null,2)+'\n')

// The 38 provider/ID pairs removed from review in PR 88.
const reviewed = [
  "Postgres:ddl.truncate_table",
  "MySQL:ddl.truncate_table",
  "MsSqlServer:ddl.truncate_table",
  "Oracle:ddl.truncate_table",
  "Postgres:select.tablesample",
  "MySQL:select.tablesample",
  "MsSqlServer:select.tablesample",
  "Oracle:select.tablesample",
  "Postgres:function.position",
  "MySQL:function.position",
  "Firebird:function.position",
  "Postgres:function.substr",
  "MySQL:function.substr",
  "Oracle:function.substr",
  "MySQL:transaction.savepoint",
  "Firebird:transaction.savepoint",
  "Oracle:transaction.savepoint",
  "Postgres:function.overlay",
  "Firebird:function.overlay",
  "Postgres:function.substring",
  "MySQL:function.substring",
  "MsSqlServer:select.pivot",
  "Oracle:select.pivot",
  "MsSqlServer:select.unpivot",
  "Oracle:select.unpivot",
  "Oracle:function.chartorowid",
  "Oracle:function.from_tz",
  "Oracle:function.nls_collation_id",
  "Oracle:function.nls_collation_name",
  "Oracle:function.nlssort",
  "Postgres:function.querytree",
  "Oracle:function.rowidtochar",
  "Oracle:function.rowidtonchar",
  "Postgres:function.sha224",
  "Postgres:function.sha256",
  "Postgres:function.sha384",
  "Postgres:function.sha512",
  "Postgres:function.xpath"
]
const evidence = []
for (const provider of new Set(reviewed.map(pair=>pair.split(':')[0]))) {
  const prefix = 'artifacts/ci-live/live-'+provider+'/'+provider
  const grammar = read(prefix+'.grammar.jsonl')
  const functions = read(prefix+'.jsonl').filter(row=>row.kind==='compiled')
  for (const pair of reviewed.filter(pair=>pair.startsWith(provider+':'))) {
    const id = pair.split(':')[1]
    const fn = id.startsWith('function.')
    const rows = (fn ? functions : grammar).filter(row=>row.provider===provider && row.id===id)
    assert.equal(rows.length,1,pair)
    const [row] = rows
    if (pair==='MySQL:select.tablesample') assert.equal(row.status,'EnvironmentBlocked')
    else {
      assert(row.sql,pair)
      if (fn) assert(row.value!=null,pair)
      else assert.equal(row.status,'Verified',pair)
    }
    evidence.push({...row,status:row.status ?? 'Verified'})
  }
}
console.log('PR88 evidence',evidence.length,'verified',evidence.filter(row=>row.status==='Verified').length)
writeFileSync(out+'pr88.jsonl',evidence.map(row=>JSON.stringify(row)).join('\n')+'\n')
