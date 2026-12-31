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
test('a joined pair stays live for hours and either side can stop it',()=>{
 for(const stopper of [0,1]){
  let now=1_800_000_000_000
  const keys=[local,peer],queue=[]
  const links=keys.map((_,i)=>({ready:true,signal:text=>queue.push([1-i,text,now])}))
  const pair=links.map(link=>moonpeek(link,()=>true,()=>now))
  function run(i,op='tick'){
   const result=pair[i].control('moon-'+op,keys[i])
   while(queue.length){
    const [to,text,time]=queue.shift()
    links[to].onMoon(text,time)
   }
   return result
  }
  assert.ok(run(0,'start').accepted)
  assert.ok(run(1,'start').accepted)
  for(let i=0;i<8*60*20;i++){
   now+=3000
   assert.ok(run(0).mutual)
   assert.ok(run(1).mutual)
  }
  assert.ok(run(0,'ask').accepted)
  assert.ok(run(1).shot)
  assert.ok(pair[1].consume(peer))
  assert.ok(run(1,'ask').accepted)
  assert.ok(run(0).shot)
  assert.ok(run(stopper,'stop').accepted)
  assert.equal(pair[0].consume(local),false)
  assert.ok(run(0).error)
  assert.ok(run(1).error)
  assert.ok(run(0,'start').accepted)
  assert.equal(run(0).mutual,false)
 }
})
test('waiting alone cannot leave an invitation open indefinitely',()=>{
 let now=1_800_000_000_000
 const live={ready:true,signal(){}}
 const {control}=moonpeek(live,()=>true,()=>now)
 assert.ok(control('moon-start',local).accepted)
 for(let i=0;i<599;i++){
  now+=3000
  assert.equal(control('moon-tick',local).mutual,false)
 }
 now+=3000
 live.onMoon('moon:ready:'+peer+':'+local,now)
 assert.ok(control('moon-tick',local).error)
})
