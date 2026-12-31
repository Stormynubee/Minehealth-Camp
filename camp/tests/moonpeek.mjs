import assert from 'node:assert/strict'
import test from 'node:test'
import {moonpeek} from '../src/moonpeek.js'

const local='1'.repeat(32), peer='2'.repeat(32), other='3'.repeat(32)
function session(){
 let now=1_800_000_000_000
 const live={ready:true,signal(){}}
 const {control,consume}=moonpeek(live,()=>true,()=>now)
 const run=(op='tick',key=local)=>control('moon-'+op,key)
 const signal=(op,age=0,from=peer,to=local)=>live.onMoon('moon:'+op+':'+from+':'+to,now-age)
 assert.ok(run('start').accepted)
 signal('ready')
 assert.ok(run().mutual)
 return {live,run,signal,consume:()=>consume(local),advance:ms=>now+=ms}
}

test('a live grant permits one response to a recent matching request',()=>{
 const {run,signal,consume,advance}=session()
 signal('ask',5001)
 signal('ask',0,other)
 signal('ask',0,peer,other)
 assert.equal(run().shot,false)
 assert.ok(run('tick',other).error)
 signal('ask')
 assert.equal(consume(),false)
 assert.ok(run().shot)
 assert.ok(consume())
 assert.equal(consume(),false)
 for(let i=0;i<5;i++){
  advance(3000)
  signal('ready')
  signal('ask')
  assert.equal(run().shot,i===4)
 }
 advance(5000)
 assert.equal(consume(),false)
})
test('pending pictures are revoked on stop, loss of either client or clock rollback',()=>{
 for(const revoke of [
  s=>s.run('stop'),s=>s.signal('bye'),s=>s.live.onDisconnect(),
  s=>s.advance(9001),s=>s.advance(-1),s=>{s.live.ready=false},
  s=>{for(let i=0;i<3;i++){s.advance(3000);s.run()}s.advance(1)}
 ]){
  const s=session()
  s.signal('ask')
  assert.ok(s.run().shot)
  revoke(s)
  assert.equal(s.consume(),false)
  s.live.ready=true
  assert.ok(s.run().error)
 }
})
test('heartbeats cannot extend a session past 30 minutes or renew consent',()=>{
 const {run,signal,advance}=session()
 for(let i=0;i<599;i++){
  advance(3000)
  signal('ready')
  assert.ok(run().mutual)
 }
 advance(3000)
 signal('ready')
 assert.ok(run().error)
 assert.ok(run('start',other).accepted)
 signal('ask')
 assert.equal(run('tick',other).shot,false)
})
