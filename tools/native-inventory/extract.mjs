import { readFileSync as read, writeFileSync as write, mkdirSync, existsSync } from 'node:fs'
import { createHash } from 'node:crypto'
import assert from 'node:assert/strict'
import { basename } from 'node:path'
import { fileURLToPath } from 'node:url'

const here = fileURLToPath(new URL('.', import.meta.url))
const sources = JSON.parse(read(here + 'sources.json'))
const hashes = JSON.parse(read(here + 'sha256.json'))
const cache = 'artifacts/native-src/'
const out = 'artifacts/native-inventory/'
for (const path of [cache, out]) mkdirSync(path, {recursive:true})

// Preserve offsets while hiding comments and nested semantic actions.
// Quoted punctuation belongs to the grammar, including literal ';' and '|'.
function mask(text, antlr) {
  const tokens = /\/\*[\s\S]*?\*\/|\/\/[^\n]*|'(?:\\.|[^'\\\n])*'|"(?:\\.|[^"\\\n])*"|[{}]/g
  let depth = 0, start = 0
  const chars = text.split('')
  function blank(a,b) {
    for (let i=a;i<b;i++) if (chars[i] !== '\n') chars[i] = ' '
  }
  for (const m of text.matchAll(tokens)) {
    const t = m[0]
    if (t === '{') {
      if (!depth++) start = m.index
    } else if (t === '}' && depth) {
      if (!--depth) blank(start,m.index+1)
    } else if (!depth && t.startsWith('/')) blank(m.index,m.index+t.length)
  }
  if (depth) throw Error('Unclosed action at '+text.slice(start,start+70))
  const result = chars.join('')
  return antlr ? result.replace(/'(?:\\.|[^'\\\n])*'|\[[^\]]*\]/g, s=>s.startsWith("'") ? s : s.replace(/[^\n]/g,' ')) : result
}

function grammar(p, text, add) {
  const bison = ['Postgres','MySQL','Firebird'].includes(p)
  const lemon = p === 'Sqlite'
  let raw = text
  if (bison) {
    const markers = [...text.matchAll(/^%%/gm)]
    if (!markers.length) throw Error('Missing grammar delimiter')
    const first = markers[0].index+2
    raw = text.slice(0,first).replace(/[^\n]/g,' ') + text.slice(first,markers[1]?.index)
  }
  const clean = mask(raw,!bison && !lemon)
  const header = lemon ? /^[ \t]*(\w+)(?:\(\w+\))?\s*::=/gm :
    bison ? /^(\w+)(?:\([^)\n]*\))?\s*:/gm :
    /^(?:(?:public|protected|private)\s+)?(\w+)\s*(?:returns\s*)?(?:options\s*)?:(?!:)/gm
  const rules = [...clean.matchAll(header)]
  for (const [i,m] of rules.entries()) {
    const begin = m.index + m[0].length
    const body = clean.slice(begin,rules[i+1]?.index) + (bison ? ';' : '')
    const tokens = /'(?:\\.|[^'\\\n])*'|"(?:\\.|[^"\\\n])*"|[().;|]/g
    let level=0, from=0, branch=0, ended=false
    for (const t of body.matchAll(tokens)) {
      const c=t[0]
      if (c==='(') level++
      if (c===')') level--
      const end = c === (lemon ? '.' : ';')
      if (level || !(end || (!lemon && c==='|'))) continue
      const rhs=body.slice(from,t.index).trim().replace(/\s+/g,' ')
      add('production',m[1],m.index,{branch:++branch,rhs})
      if (end) { ended=true; break }
      from=t.index+1
    }
    if (!ended) throw Error(p+' missing terminator '+m[1]+' '+body.trim().slice(-90))
  }
}

function extract(p,file,text,add) {
  const scan = (re,kind,details=()=>({})) => {
    for (const m of text.matchAll(re)) add(kind,m[1],m.index,details(m))
  }
  if (/\.(y|yy|g|g4)$/.test(file) && !file.includes('Lexer')) return grammar(p,text,add)
  if (file.endsWith('.dat')) {
    const [kind,key] = {
      'pg_proc.dat':['routine','proname'], 'pg_type.dat':['type','typname'],
      'pg_cast.dat':['cast','castsource'], 'pg_operator.dat':['operator','oprname']
    }[file]
    for (const m of text.matchAll(/^\{([\s\S]*?)\},\s*$/gm)) {
      const fields = Object.fromEntries([...m[1].matchAll(/(\w+)\s*=>\s*'((?:\\.|[^'\\])*)'/g)].map(x=>[x[1],x[2]]))
      if (!fields[key]) throw Error(file+' missing '+key+' '+m[0].slice(0,80))
      // pg_proc.dat reserves missing descriptions for operator implementations.
      // Keep only the role metadata, not the full upstream descriptions.
      if (kind === 'routine') {
        const desc = fields.descr
        if (!/\bdescr\s*=>/.test(m[1])) fields.roleHint = 'operator'
        else if (/^I\/O( typmod)?$/.test(desc)) fields.roleHint = 'type-io'
        else if (/^aggregate .* function$/.test(desc)) fields.roleHint = 'aggregate-support'
        else if (/^(less-equal-greater|hash|sort support|.*(?:GiST|GIN|BRIN|SP-GiST).* support)$/.test(desc))
          fields.roleHint = 'access-method'
      }
      delete fields.descr
      add(kind,fields[key],m.index,{fields})
    }
  } else if (file==='kwlist.h') scan(/^PG_KEYWORD\("([^"]+)"/gm,'keyword')
  else if (file==='Ast.xml') scan(/<Class\s+Name="(\w+)"/g,'ast')
  else if (file.endsWith('Lexer.g4')) scan(/^([A-Z]\w*)\s*:/gm,'token')
  else if (file==='lex.h') {
    scan(/^[ \t]*\{SYM_FN\("([^"]+)"/gm,'function')
    scan(/^[ \t]*\{SYM(?!_FN)\w*\("([^"]+)"/gm,'token')
  } else if (p==='Sqlite') {
    scan(/^[ \t]*([A-Z_]*(?:FUNCTION2?|FUNC|FUNCALL|FUNCNOOP|FUNCX)|PURE_DATE|WAGGREGATE)\(\s*([\w>_-]+),\s*(-?\d+)/gm,'function',m=>({name:m[2],arity:+m[3],macro:m[1]}))
  } else if (file==='item_create.cc') {
    scan(/^[ \t]*\{\s*"(\w+)",\s*([^}]+)\}/gm,'function',m=>({factory:m[2].replace(/\s+/g,' ')}))
  } else if (file==='SysFunction.cpp') {
    scan(/^[ \t]*\{\s*"([\w$]+)",\s*(-?\w+),\s*(-?\w+),/gm,'function',m=>({min:m[2],max:m[3]}))
  } else throw Error(file)
}

const summary={}
for (const [provider,[base,...files]] of Object.entries(sources)) {
  const rows=[]
  summary[provider]={}
  for (const file of files) {
    const key=provider+'-'+basename(file)
    const url='https://raw.githubusercontent.com/'+base+'/'+file
    if (!existsSync(cache+key)) {
      const response=await fetch(url,{signal:AbortSignal.timeout(60000)})
      if (!response.ok) throw Error(url+' '+response.status)
      write(cache+key,new Uint8Array(await response.arrayBuffer()))
    }
    const bytes=read(cache+key)
    if (createHash('sha256').update(bytes).digest('hex')!==hashes[key]) throw Error('Source mismatch '+key)
    const text=bytes.toString().replace(/\r\n/g,'\n')
    const starts=[0]
    for (const m of text.matchAll(/\n/g)) starts.push(m.index+1)
    const first=rows.length
    extract(provider,basename(file),text,(kind,name,offset,extra)=>{
      let lo=0,hi=starts.length
      while (lo+1<hi) {
        const mid=(lo+hi)>>1
        if (starts[mid]<=offset) lo=mid
        else hi=mid
      }
      rows.push({provider,kind,name,file,line:lo+1,...extra})
    })
    if (rows.length===first) throw Error('Empty extraction '+key)
    summary[provider][file]=rows.length-first
  }
  write(out+provider+'.jsonl',rows.map(r=>JSON.stringify(r)+'\n').join(''))
  console.log(provider,summary[provider])
}
write(out+'summary.json',JSON.stringify(summary,null,2)+'\n')
assert.deepEqual(summary, JSON.parse(read(here+'expected.json')), 'Review per-file extraction count changes')
