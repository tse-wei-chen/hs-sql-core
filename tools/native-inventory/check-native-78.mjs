import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'

export const values = JSON.parse(readFileSync(new URL('./oracle-values.json',import.meta.url)))
// Retain the failed call as history. Never synthesize a current observation.
const priorIncident = Object.freeze({
  sql:'SELECT SYS_XMLLOCATOR_GETSVAL(index_id,column_id,doc_rid,locval) FROM replay_xml_keys',
  version:'23.26.3.0.0',error:'ORA-00600 [16608]',run:52223572754
})

// Freeze names independently of the candidate list and the current outcomes.
const names = `
array_agg array_append array_cat array_compact array_compare array_construct
array_construct_compact array_contains array_distinct array_except array_flatten
array_generate_range array_insert array_intersect array_max array_min array_overlap
array_position array_prepend array_remove array_remove_at array_size array_slice array_sort
array_to_object array_to_string array_union hier_column hier_listagg json_cast json_mkmvi
lobnvl optcnvtlab optterr ora_check_data_privilege ora_concat_rwkey ora_is_column_authorized
ora_search_rwkey shd$col$map sys_ctxinfopk sys_et_blob_to_image sys_extpdtxt
sys_extract_binxml sys_get_aclids sys_get_col_aclids sys_getxtival sys_op_adt2bin
sys_op_cume_distm sys_op_dense_rankm sys_op_firstm sys_op_grouping sys_op_itr
sys_op_percent_rankm sys_op_pivot sys_op_rankm sys_op_vector_pos_get sys_op_xpthidx
sys_op_xpthop sys_op_xtrowidtoobj sys_row_delta sys_xmllocator_getsval sys_xmltype2sql
sys_xq_asqlcnv sys_xqerr sys_xqinsert sys_xqlang sys_xqmknoderef sys_xqreplace
sys_xqryenvpget sys_xqryvarget sys_xqseqtypmatch sys_xqxform to_time to_time_tz
with_expression
`.trim().split(/\s+/)
const postgres = ['shell_in','shell_out','xmlvalidate']

// An executed DDL or CASE checking for nullness alone does not prove a
// value-producing SELECT. Only accept the named projection with a pinned
// result, a single non-null row and the exact reviewed statement.
export function native78(report, observations) {
  assert.equal(report.base,'cd3424b')
  assert.equal(report.cases.length,88)
  assert.equal(names.length,75)
  const cases = []
  for (const [provider,group] of [['Oracle',names],['Postgres',postgres]]) {
    for (const name of group) {
      const matches=report.cases.filter(c=>c.provider===provider && c.name===name)
      assert.equal(matches.length,1,name)
      const {version,status,attempts,otherRelease,nativeExecution}=matches[0]
      if (provider==='Oracle') assert.equal(version,'23.26.3.0.0')
      else assert.match(version,/^17\.12(?: |$)/)
      assert(attempts.length>0,name)
      const item = {provider,name,version,attempts,otherRelease,observations:[]}
      if (name==='sys_xmllocator_getsval') item.priorIncident=priorIncident
      if (name==='json_mkmvi') {
        assert.equal(status,'ExecutedDDL')
        item.index=nativeExecution
      } else if (name==='sys_xqseqtypmatch') {
        assert.equal(nativeExecution?.nullCheck,true)
        item.nullCheck=nativeExecution
      }
      cases.push(item)
    }
  }
  assert.equal(new Set(cases.map(c=>c.provider+'.'+c.name)).size,78)
  assert(!values.some(v=>v.sql===priorIncident.sql),'Unsafe XMLIndex locator query')
  assert.equal(observations.length,values.length)
  assert.equal(new Set(values.map(x=>x.sql)).size,values.length)
  for (const [i,{name,sql,expected}] of values.entries()) {
    const item=cases.find(c=>c.name===name && c.provider==='Oracle')
    assert(item && sql.startsWith('SELECT '+name.toUpperCase()+'('),name)
    assert(sql.includes(') FROM replay_') && !/;|--|\/\*|\b(?:INSERT|UPDATE|DELETE|MERGE|EXECUTE|UNION|NEXTVAL|INTO)\b/i.test(sql),name)
    const {provider,version,mode,observation,...input}=observations[i]
    assert.deepEqual(input,{name,sql})
    assert(provider==='Oracle' && version===item.version && mode==='fetch',name)
    const {count,value,type,error}=observation
    assert(Number.isSafeInteger(count) && count>=0,name)
    if (error!==null) {
      assert.match(error,/^ORA-\d+:/)
      assert.doesNotMatch(error,/^ORA-(?:00600|03113|03114|01013|07445|00942|04063):/,name+' '+sql+' '+error)
      assert(count===0 && value===null && type===null,name)
    } else {
      assert(typeof type==='string' && type && (value===null || typeof value==='string'),name)
      if (!count) assert.equal(value,null)
    }
    const verified=error===null && count===1 && typeof expected==='string' &&
      expected.length>0 && value===expected
    item.observations.push({sql,expected,count,value,type,error,verified})
    if (verified && !item.proof) item.proof={sql,count,value}
  }
  const passed=cases.filter(c=>c.proof).length
  return {base:'93fa2be',total:cases.length,passed,remaining:cases.length-passed,cases}
}
