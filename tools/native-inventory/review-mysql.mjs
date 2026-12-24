// Keep mixed evidence pending, including any callable overload in the live catalog.
export function reviewMySql(refs, source) {
  if (!refs.length) return
  const decisions = []
  for (const ref of refs) {
    const match = /^source:([1-9][0-9]*)$/.exec(ref)
    if (!match) return
    const row = source[Number(match[1])-1]
    if (row?.kind !== 'function' || row.file !== 'sql/item_create.cc' ||
        !/^SQL_FN_(?:LIST_)?INTERNAL(?:_V)?\(/.test(row.factory)) return
    const {file,line,name,factory} = row
    decisions.push({role:'internal-factory',ref,file,line,name,factory})
  }
  return decisions
}
