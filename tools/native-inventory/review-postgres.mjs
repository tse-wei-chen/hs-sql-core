// A catalog role routes a routine out of scalar discovery, not out of the
// inventory. Some support routines can also be called directly from SQL.
const roles = {
  operator: 'operator_oids',
  'type-io': 'type_oids',
  'aggregate-support': 'aggregate_oids',
  'access-method': 'amproc_oids'
}
const callbacks = new Set(['trigger','event_trigger','fdw_handler','index_am_handler',
  'table_am_handler','language_handler','tsm_handler'])

function classify(source, live) {
  if (source.proname !== live.proname || live.prokind !== 'f' ||
      source.proargtypes !== live.argtypes || source.prorettype !== live.rettype ||
      !live.rettype || typeof live.argtypes !== 'string') return
  const hint = source.roleHint
  const links = Object.hasOwn(roles, hint) && live[roles[hint]]
  if (links && /^[1-9]\d*(,[1-9]\d*)*$/.test(links))
    return {role:hint, catalogField:roles[hint], linkedOids:links.split(',')}
  if (callbacks.has(live.rettype)) return {role:'callback', pseudoType:live.rettype}
  if ([...live.argtypes.split(' '),live.rettype].includes('internal'))
    return {role:'internal-signature', pseudoType:'internal'}
}

// Require a one-to-one match for every overload in both snapshots. No
// classification by name prefix, and no inference across version drift.
export function reviewPostgres(refs, source, live) {
  const pinned = new Map(), observed = new Map()
  for (const ref of refs) {
    const [origin, line] = ref.split(':')
    const fromSource = origin === 'source'
    if (!fromSource && origin !== 'live') return
    const row = (fromSource ? source : live)[Number(line)-1]
    const oid = row?.fields?.oid
    const entries = fromSource ? pinned : observed
    if (row?.kind !== 'routine' || !/^[1-9]\d*$/.test(oid) || entries.has(oid)) return
    entries.set(oid, row.fields)
  }
  if (!pinned.size || pinned.size !== observed.size) return
  const review = []
  for (const [oid, fields] of pinned) {
    const match = observed.get(oid)
    const evidence = match && classify(fields, match)
    if (!evidence) return
    review.push({oid, args:match.argtypes, result:match.rettype, ...evidence})
  }
  return review
}
