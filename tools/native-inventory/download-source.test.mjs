import test from 'node:test'
import assert from 'node:assert/strict'
import { downloadSource } from './download-source.mjs'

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
