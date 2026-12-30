import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {fixtures} from './check-scope.mjs'

export const specs=JSON.parse(readFileSync(new URL('./value-cases.json',import.meta.url)))
const sqliteSource='2025-07-17 13:25:10 3ce993b8657d6d9deda380a93cdd6404a8c8ba1b185b2bc423703e41ae5f2543'
const key=r=>r.provider+'.'+r.name
const fields=(values)=>Array.isArray(values) && values.length>0 &&
  values.every(v=>typeof v==='string' && v.length>0 && !/^(?:System\.|Oracle\.ManagedDataAccess\.)/.test(v))
const same=(a,b)=>a.length===b.length && a.every((v,i)=>v===b[i])

// Inspect the entire outer expression, including nested arguments and quoted
// literals. Never treat a comparison, extra column, cast, or null test as the
// returned value. The server must have executed this exact command text.
export function projects(row,sql) {
  if (!sql || /;|--|\/\*/.test(sql)) return false
  const spec=specs[row.provider]?.[row.name]
  // Clause projections, member accesses and mutations cannot be recognized
  // by a scalar prefix. Pin both complete statements, including qualifiers,
  // clause position, filters and returned columns.
  if (spec?.compiled) {
    const token=row.name.toUpperCase()
    if (![spec.input,spec.compiled].every(s=>s.includes(token))) return false
    return sql===spec.input || sql===spec.compiled || sql===spec.control
  }
  if (spec?.check==='identity')
    return sql===spec.input || sql==='SELECT ORA_END_USER_CONTEXT.USERNAME FROM "DUAL"'
  if (spec?.check==='pattern') {
    const query=spec.input.replace(/\b(?:observed|replay_pattern|pos|v|A)\b/g,word=>'"'+word.toUpperCase()+'"')
      .replace(' > 0',' > :p0').replace(/WHERE "POS"=[12]$/,'WHERE ("POS" = :p1)')
    return sql===spec.input || sql===query
  }
  if (spec?.check==='record') {
    const kind=row.name.startsWith('jsonb')?'JSONB':'JSON'
    const call=row.name.toUpperCase()
    return sql===spec.input || sql==='SELECT "r"."x" FROM '+call+'(CAST(@p0 AS '+kind+')) AS "r"("x" INTEGER)'
  }
  if (spec?.check==='measure') {
    // Pin the whole statement, including the returned alias, hierarchy and
    // filter. A COUNT, CASE, or an unrelated projected measure gets no credit.
    if (!spec.input.includes('ADD MEASURES (observed AS ('+row.name.toUpperCase()+'(')) return false
    const [source,filter]=spec.input.split(' WHERE ')
    const quote=word=>'"'+word.toUpperCase()+'"'
    const statement=source.replace(/\b[a-z_]+\b/g,quote)
    const level=quote(filter.split('.')[0])+'."LEVEL_NAME" = :p0'
    const condition=filter.includes(' AND ') ? '(('+level+') AND ("OBSERVED" IS NOT NULL))' : '('+level+')'
    return sql===spec.input || sql===statement+' WHERE '+condition
  }
  const prefix='SELECT '+row.name.toUpperCase()+'('
  if (['Postgres.varchar','Postgres.time'].includes(key(row))) sql=sql.replace(/^SELECT pg_catalog\./,'SELECT ')
  if (!sql.startsWith(prefix)) return false
  if (key(row)==='Oracle.approx_percentile') {
    const ordered=sql.replace(/ WITHIN GROUP \(ORDER BY (?:kval|"KVAL")\) FROM /,' FROM ')
    if (ordered===sql) return false
    sql=ordered
  }
  let depth=1,quote=null
  for (let i=prefix.length;i<sql.length;i++) {
    const ch=sql[i]
    if (quote) {
      if (ch===quote) {
        if (sql[i+1]===quote) i++
        else quote=null
      }
    } else if (ch==="'" || ch==='"') quote=ch
    else if (ch==='(') depth++
    else if (ch===')' && --depth===0) return i===sql.length-1 || sql.startsWith(' FROM ',i+1)
  }
  return false
}

function matches(row,r,spec) {
  const a=r.actual,b=r.reference
  if (!fields(a) || !fields(b) || a.length!==b.length) return false
  if (spec.expected && (!same(spec.expected,a) || !same(spec.expected,b))) return false
  if (key(row)==='Oracle.prediction_cost' && !(a.length===1 && Number(a[0])>=0 && Number(a[0])<=1)) return false
  switch (spec.check) {
    case 'build': return row.provider==='Sqlite' && r.enabled===true && same(a,b)
    case 'shard':
      return key(row)==='Oracle.shard_chunk_id' && same(a,b) && fields(r.chunkMap) &&
        same(a,r.chunkMap) && a.every(id=>/^[1-9][0-9]*$/.test(id))
    case 'parents':
      // HIER_HAS_CHILDREN is a condition in a calculated measure.
      // Both leaves must return zero and the parent must return their total.
      return key(row)==='Oracle.hier_has_children' && same(a,b) && same(a,['0','0','21'])
    case 'tokenizer':
      return key(row)==='Sqlite.fts3_tokenizer' && same(a,b) && a.length===1 && /^[0-9A-F]{64}$/.test(a[0])
    case 'migration':
      return key(row)==='Oracle.to_lob' && same(a,b) && same(a,['migration sample'])
    case 'ras':
      return key(row)==='Oracle.xs_sys_context' && same(a,b) && same(a,['REPLAY_XS'])
    case 'clause': {
      const sorted=[...a].sort()
      if (!same(sorted,[...b].sort())) return false
      switch (key(row)) {
        case 'Oracle.powermultiset': return same(sorted,['[1,2]','[1]','[2]'])
        case 'Oracle.powermultiset_by_cardinality': return same(a,['[1,2]'])
        case 'Oracle.prediction_set': return same(sorted,['0','1'])
        case 'Oracle.cluster_set': case 'Oracle.feature_set':
          return new Set(a).size===a.length && a.every(id=>/^[1-9][0-9]*$/.test(id))
        case 'Oracle.prediction_bounds': {
          const [lower,upper]=a.map(Number)
          return a.length===2 && Number.isFinite(lower) && Number.isFinite(upper) &&
            lower<upper && lower>0 && upper<30
        }
        case 'Oracle.sdo_geom_mbr':
          return a.length===1 && /^POINT\s*\(\s*1(?:\.0+)?\s+2(?:\.0+)?\s*\)$/i.test(a[0].trim())
        case 'Oracle.sys_dburigen':
          return a.length===1 && /REPLAY_PK/i.test(a[0]) && /ITEM_ID/i.test(a[0]) && /\b7\b/.test(a[0])
        default: return !!spec.expected && same(a,b)
      }
    }
    case 'identity':
      return key(row)==='Oracle.ora_end_user_context' && same(a,b) && a.length===1 &&
        ['REPLAY_READER','"REPLAY_READER"'].includes(a[0])
    case 'snapshot':
      return key(row)==='Postgres.pg_export_snapshot' && a.length===1 && a[0]!==b[0] &&
        [a[0],b[0]].every(x=>/^[A-F0-9]+-[A-F0-9]+-[0-9]+$/.test(x))
    case 'roundtrip':
      return row.provider==='Firebird' && same(a,b) &&
        same(a,[row.name==='rsa_sign_hash'?'True':'0123456789abcdef'])
    case 'randomVector':
      // VECTOR_RANDOM is constant within a statement. Separate statements
      // may produce the same vector. Keep the per-row control independent.
      return a.length===4 && (row.name==='vector_random' || a[0]!==b[0]) && [a,b].every(values=>
        new Set(values).size===(row.name==='vector_random'?1:4) &&
        values.every(x=>{
          const data=JSON.parse(x)
          return Array.isArray(data) && data.length===3 && data.every(Number.isFinite)
        }))
    case 'identifier':
      return key(row)==='Oracle.json_id' && a.length===1 && a[0]!==b[0] &&
        [a[0],b[0]].every(x=>/^[A-F0-9]{24}$/.test(x))
    case 'event':
      if (row.name.endsWith('_reason') && !same(a,['4'])) return false
      if (!row.name.includes('_rewrite_') && !a.includes('public.replay_event_target')) return false
      break
    case 'rank': case 'pattern': case 'view': case 'measure': case 'record': case 'model': case 'seed': case 'activity': case 'partition': case 'dst': case 'upgrade': case undefined: break
    default: assert.fail('Unknown check '+spec.check)
  }
  // Sets have no guaranteed iteration order. Preserve multiplicity and compare
  // each value. A fixture with a pinned order has already checked it above.
  return same([...a].sort(),[...b].sort())
}

export function verifyValues(row,r,spec) {
  const id=key(row)
  assert.equal(row.scope,'Conditional',id)
  assert.equal(key(r),id)
  assert.equal(r.version,['dst','upgrade'].includes(spec.check)?'23.26.0.0.0':row.version,id)
  let input=spec.input??fixtures[row.provider][row.name].Sql
  if (spec.check==='partition') {
    const number=r.input.match(/,([1-9][0-9]*)\) FROM dual$/)?.[1]
    assert(number,id)
    input=input.replace(',1)',','+number+')')
  }
  assert.equal(r.input,input,id)
  assert.equal(r.control,spec.control??input,id)
  assert(projects(row,r.input) && projects(row,r.control),id)
  if (spec.check==='build') {
    assert.equal(r.profile,'bundled',id)
    assert.equal(r.source,sqliteSource,id)
    assert.equal(r.sql,spec.compiled,id)
    assert.equal(r.sql,r.executedSql,id)
    if (r.enabled===false && r.error==="SQLite Error 1: 'no such function: "+row.name.toUpperCase()+"'.")
      return 'MissingEnvironment'
  }
  if (id==='Oracle.shard_chunk_id' && r.sql===spec.compiled && !r.executedSql && !r.chunkMap &&
      r.error==='InvalidDataException: Requires a mapped REPLAY_SHARDS.REPLAY_SHARD_ROOT on a real shard')
    return 'MissingEnvironment'
  if (r.error) return 'ExecutionFailed'
  assert(r.sql && r.sql===r.executedSql && projects(row,r.sql),id)
  if (spec.compiled) assert.equal(r.sql,spec.compiled,id)
  if (!r.actual?.length || !r.reference?.length) return 'EmptyResult'
  if (!fields(r.actual) || !fields(r.reference)) return 'MissingValue'
  return matches(row,r,spec)?'NativeValue':'ValueMismatch'
}

export function applyValues(scope,observations) {
  const pending=new Map(scope.rows.filter(row=>row.scope==='Conditional' && !row.verified)
    .map(row=>[key(row),row]))
  const expected=new Set()
  for (const [provider,table] of Object.entries(specs))
    for (const name of Object.keys(table)) {
      const id=provider+'.'+name
      assert(pending.has(id),id)
      expected.add(id)
    }
  for (const id of pending.keys()) assert(expected.has(id),'Unreviewed case '+id)
  for (const r of observations) {
    const id=key(r)
    assert(expected.delete(id),'Duplicate, excluded or unknown value case '+id)
    const row=pending.get(id)
    const spec=specs[r.provider][r.name]
    const result=verifyValues(row,r,spec)
    row.previousResult=row.result
    if (['dst','upgrade'].includes(spec.check)) {
      row.primaryVersion=row.version
      row.version=r.version
    }
    row.valueProof=r
    row.result=result
    row.verified=result==='NativeValue'
    if (!row.verified) {
      row.blocker=r.error || result
      console.warn(id,result,r.error??'')
    }
    if (spec.required) assert.equal(result,'NativeValue',id)
  }
  assert.deepEqual([...expected],[],'Missing value probes')
  assert.equal(pending.size,328)
  const conditional=scope.summary.find(x=>x.scope==='Conditional')
  conditional.verified=scope.rows.filter(r=>r.scope==='Conditional' && r.verified).length
  conditional.unverified=conditional.total-conditional.verified
  return [...pending.values()]
}

// This evidence belongs only to a build with both opt-in features. It is
// deliberately independent of applyValues and cannot credit the bundled DB.
export function checkSqliteOptions(rows) {
  const results={soundex:['R163','A226'],sqlite_offset:['8183','8170']}
  assert.deepEqual(rows.map(r=>r.name).sort(),Object.keys(results))
  for (const r of rows) {
    assert.equal(r.provider,'Sqlite')
    assert.equal(r.version,'3.50.3')
    assert.equal(r.source,sqliteSource)
    assert.equal(r.profile,'options')
    assert.equal(r.enabled,true)
    const fn=r.name.toUpperCase()
    assert.equal(r.input,'SELECT '+fn+'(v) FROM samples ORDER BY k')
    assert.equal(r.sql,'SELECT '+fn+'("v") FROM "samples" ORDER BY "k" ASC')
    assert.equal(r.executedSql,r.sql)
    assert.deepEqual(r.reference,results[r.name])
    assert.deepEqual(r.actual,results[r.name])
    assert(!r.error)
  }
  return rows
}
