import {readFileSync} from 'node:fs'

// V$SQLFN_METADATA.NAME can identify an operation displayed as another SQL
// spelling (e.g. OPTTAD is "+"). Match the reviewed snapshot, never a prefix.
const fields = ['FUNC_ID', 'NAME', 'MINARGS', 'MAXARGS', 'DATATYPE', 'DISP_TYPE', 'DESCR', 'ANALYTIC', 'AGGREGATE']
const signatures = new Set(JSON.parse(readFileSync(new URL('oracle-display-names.json', import.meta.url)))
  .map(row => JSON.stringify(row)))

export function reviewOracle(refs, live) {
  if (refs.length !== 1) return
  const match = /^live:([1-9][0-9]*)$/.exec(refs[0])
  if (!match) return
  const row = live[Number(match[1]) - 1]
  if (row?.provider !== 'Oracle' || row.version !== '23.26.3.0.0' || row.kind !== 'function' || !row.fields) return
  const signature = fields.map(key => row.fields[key])
  if (!signatures.has(JSON.stringify(signature))) return
  return [{role: 'catalog-display-name', ref: refs[0], ...Object.fromEntries(fields.map(key => [key, row.fields[key]]))}]
}
