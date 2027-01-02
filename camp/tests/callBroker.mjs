import test from 'node:test'
import assert from 'node:assert/strict'

test('relay credentials require current Room membership and stay out of client settings',async t=>{
 let handler,paired=false,issued=0
 const settings={TURN_KEY_ID:'test',TURN_API_TOKEN:'provider-secret',SUPABASE_URL:'https://room.invalid',SUPABASE_ANON_KEY:'anon'}
 globalThis.Deno={serve(fn){handler=fn},env:{get:key=>settings[key]}}
 t.after(()=>delete globalThis.Deno)
 await import('../server/functions/moonrise-turn/index.ts')
 const authkey='1'.repeat(64)
 const request=()=>handler(new Request('https://room.invalid/functions/v1/moonrise-turn',{
  method:'POST',body:JSON.stringify({authkey,expected:1,mobile:true})
 }))
 t.mock.method(globalThis,'fetch',async(url,opts)=>{
  if(url.startsWith(settings.SUPABASE_URL)){
   assert.ok(url.endsWith('/rpc/camp_pocket'))
   assert.deepEqual(JSON.parse(opts.body),{op:'read',authkey,expected:1})
   return Response.json({paired})
  }
  assert.equal(opts.headers.Authorization,'Bearer provider-secret')
  assert.ok(!opts.body.includes(authkey))
  issued++
  return Response.json({iceServers:[{urls:['turn:relay.invalid'],credential:'ephemeral'}]})
 })
 assert.equal((await request()).status,403)
 assert.equal(issued,0)
 paired=true
 const result=await request()
 assert.equal(result.status,200)
 assert.equal(result.headers.get('cache-control'),'no-store')
 assert.equal((await result.json()).iceServers[0].credential,'ephemeral')
 assert.equal((await request()).status,429)
 assert.equal(issued,1)
})
