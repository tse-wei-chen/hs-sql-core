import test from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {basename} from 'node:path'

// Local preflight for the source links that tools/inventory.fsx generates.
// A line shift in the compiler must not delay the database jobs.
test('compiler matrix diagnostic links point to the named SQL capability',()=>{
  const root=new URL('../../',import.meta.url)
  const lines=path=>readFileSync(new URL(path,root),'utf8').split(/\r?\n/)
  const doc=lines('docs/compiler-matrix.md')
  const start=doc.indexOf('## Diagnostic IDs outside the matrix')
  assert(start>0)
  const sources=new Map()
  let checked=0
  for (const line of doc.slice(start+1)) {
    if (line.startsWith('## ')) break
    if (!line.startsWith('- ')) continue
    const [,id,refs]=line.match(/^- `([a-z_.0-9]+)` (.+)$/)??[]
    assert(id && refs,line)
    for (const ref of refs.split(', ')) {
      const [,file,label,path,anchor]=ref.match(/^\[([^\]]+\.fs) L(\d+)\]\(\.\.\/(src\/HsSqlCore\.Compiler\/[\w./-]+\.fs)#L(\d+)\)$/)??[]
      assert(path && file===basename(path) && label===anchor,ref)
      if (!sources.has(path)) sources.set(path,lines(path))
      const source=sources.get(path)[Number(anchor)-1]
      assert(source?.includes("SQL capability '"+id+"'"),id+' '+ref+' needs dotnet fsi tools/inventory.fsx --write')
      checked++
    }
  }
  assert(checked>0)
})
