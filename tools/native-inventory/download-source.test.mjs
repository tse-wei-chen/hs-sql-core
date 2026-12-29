import test from 'node:test'
import assert from 'node:assert/strict'
import { downloadSource } from './download-source.mjs'

test('final attempt uses the same repository, path and tag via the contents API', async () => {
  let calls = 0
  const bytes = await downloadSource('https://raw.githubusercontent.com/postgres/postgres/REL_17_0/src/backend/parser/gram.y',
    async (url,options) => {
      if (++calls < 4) return new Response(null,{status:503})
      assert.equal(url,'https://api.github.com/repos/postgres/postgres/contents/src/backend/parser/gram.y?ref=REL_17_0')
      assert.equal(options.headers.Accept,'application/vnd.github.raw+json')
      return new Response('grammar')
    }, () => {})
  assert.equal(new TextDecoder().decode(bytes),'grammar')
})

test('retries a 503 and a dropped connection, preserving source bytes', async () => {
  const waits = []
  let calls = 0
  const result = await downloadSource('gram.y', async () => {
    calls++
    if (calls === 1) return new Response(null, {status:503})
    if (calls === 2) throw new TypeError('fetch failed')
    return new Response(Uint8Array.of(0,255))
  }, ms => waits.push(ms))
  assert.deepEqual(waits,[1000,2000])
  assert.deepEqual(result,Uint8Array.of(0,255))
})

for (const [status,expected] of [[404,1],[503,4]]) {
  test('HTTP '+status+' fails after '+expected+' request(s)', async () => {
    let calls = 0
    await assert.rejects(downloadSource('gram.y', async () => {
      calls++
      return new Response(null,{status})
    }, () => {}), {message:'gram.y '+status})
    assert.equal(calls,expected)
  })
}
