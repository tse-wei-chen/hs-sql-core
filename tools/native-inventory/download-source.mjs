import { setTimeout as delay } from 'node:timers/promises'

export async function downloadSource(url, request = fetch, wait = delay) {
  const raw = /^https:\/\/raw\.githubusercontent\.com\/([^/]+\/[^/]+)\/([^/]+)\/(.+)$/.exec(url)
  for (let attempt = 1; ; attempt++) {
    try {
      const options = {signal: AbortSignal.timeout(60000)}
      let endpoint = url
      if (raw && attempt === 4) {
        endpoint = 'https://api.github.com/repos/'+raw[1]+'/contents/'+raw[3]+'?ref='+encodeURIComponent(raw[2])
        options.headers = {Accept:'application/vnd.github.raw+json'}
      }
      const response = await request(endpoint, options)
      if (response.ok) return new Uint8Array(await response.arrayBuffer())
      await response.body?.cancel()
      const error = new Error(endpoint+' '+response.status)
      if (![408,429,500,502,503,504].includes(response.status)) throw error
      if (attempt === 4) throw error
      console.warn(error.message)
    } catch (error) {
      // Fetch reports network failures and interrupted body reads as TypeError.
      if (attempt === 4 || !(error instanceof TypeError || error.name === 'TimeoutError')) throw error
      console.warn(url, error.message)
    }
    await wait(1000 * 2 ** (attempt - 1))
  }
}
