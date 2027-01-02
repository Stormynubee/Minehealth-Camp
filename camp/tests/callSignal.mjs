import test from 'node:test'
import assert from 'node:assert/strict'
import {callInbox,validCall} from '../src/callSignal.js'

const id='a'.repeat(32),from='b'.repeat(32),me='c'.repeat(32)
const ring={type:'ring',video:true,id,from,to:''}
const accept={type:'accept',id,from:me,to:from}
function setup(relay){
 const sent=[]
 const live={call:async p=>!!sent.push(p)}
 const inbox=callInbox(live,()=>{},()=>false,relay)
 return {sent,inbox,receive:live.onCall}
}

test('a delayed ring cannot dismiss the selected device or restart an ended call',async()=>{
 const {inbox,receive}=setup()
 receive(ring)
 assert.ok(inbox.ringing)
 inbox.poll()
 await inbox.send(accept)
 receive(ring)
 assert.ok(!inbox.ringing)
 receive({...ring,type:'chosen',winner:me})
 receive({...ring,type:'offer',sdp:'fixture',to:me})
 assert.deepEqual(inbox.poll().map(p=>p.type),['chosen','offer'])
 await inbox.send({...accept,type:'bye'})
 receive(ring)
 assert.ok(!inbox.ringing)
})

test('answering on a different endpoint dismisses this invitation',()=>{
 const {inbox,receive}=setup()
 receive(ring)
 receive({...ring,type:'chosen',winner:'d'.repeat(32)})
 receive(ring)
 assert.ok(!inbox.ringing)
 assert.deepEqual(inbox.poll().map(p=>p.type),['chosen'])
})

test('TURN stays local and is fetched only once across retries',async()=>{
 let fetched=0
 const {inbox,sent,receive}=setup(async()=>{fetched++;return [{urls:'turn:local'}]})
 assert.ok(!validCall({...ring,type:'relay',to:me}))
 receive({...ring,type:'relay',to:me})
 assert.deepEqual(inbox.poll(),[])
 await Promise.all([inbox.send(ring),inbox.send(ring)])
 assert.equal(fetched,1)
 assert.deepEqual(sent,[ring,ring])
 assert.deepEqual(inbox.poll().map(p=>p.type),['relay'])
})

test('hanging up during credential lookup cancels the pending invitation',async()=>{
 let done
 const {inbox,sent}=setup(()=>new Promise(resolve=>done=resolve))
 const attempt=inbox.send(ring)
 await inbox.send({...ring,type:'bye'})
 done([])
 await attempt
 assert.deepEqual(sent.map(p=>p.type),['bye'])
})
