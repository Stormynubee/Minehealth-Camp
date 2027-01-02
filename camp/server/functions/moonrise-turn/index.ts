// Optional Supabase Edge Function. Authorize with the same Room RPC as the
// client. The provider key stays here. No request or credential logging.
const headers = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Headers': 'apikey, content-type',
  'Access-Control-Allow-Methods': 'POST, OPTIONS',
  'Cache-Control': 'no-store'
}
const reply = (status: number) => new Response(null, {status, headers})
const issued = new Map<string, number>()

Deno.serve(async request => {
  if (request.method === 'OPTIONS') return reply(204)
  if (request.method !== 'POST') return reply(405)
  if (Number(request.headers.get('content-length')) > 512) return reply(413)
  const env = Deno.env
  const key = env.get('TURN_KEY_ID'), token = env.get('TURN_API_TOKEN')
  if (!key || !token) return reply(503)
  try {
    const {authkey, mobile, expected} = await request.json()
    if (typeof authkey !== 'string' || !/^[a-f0-9]{64}$/.test(authkey) ||
        typeof mobile !== 'boolean' || !Number.isSafeInteger(expected)) return reply(400)
    const rpc = mobile ? 'camp_pocket' : 'camp_duo'
    const check = await fetch(env.get('SUPABASE_URL') + '/rest/v1/rpc/' + rpc, {
      method: 'POST', redirect: 'error',
      headers: {apikey: env.get('SUPABASE_ANON_KEY')!, 'Content-Type': 'application/json'},
      body: JSON.stringify({op: 'read', authkey, expected})
    })
    if (!check.ok || (await check.json()).paired !== true) return reply(403)
    // Per-isolate burst guard in addition to deployment quotas.
    const fingerprint = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(authkey))
    const id = new Uint8Array(fingerprint).join('-')
    const now = Date.now()
    for (const [k, until] of issued) if (until <= now) issued.delete(k)
    if (issued.has(id)) return reply(429)
    issued.set(id, now + 5000)
    const result = await fetch('https://rtc.live.cloudflare.com/v1/turn/keys/' +
      encodeURIComponent(key) + '/credentials/generate-ice-servers', {
      method: 'POST', redirect: 'error',
      headers: {Authorization: 'Bearer ' + token, 'Content-Type': 'application/json'},
      body: JSON.stringify({ttl: 14400})
    })
    if (!result.ok) return reply(502)
    const {iceServers} = await result.json()
    return Response.json({iceServers}, {headers})
  } catch {
    return reply(400)
  }
})
