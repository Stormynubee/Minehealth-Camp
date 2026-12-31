// Live, reciprocal PC study sessions. No grants, pending requests or control
// messages survive a disconnect. Only completed pictures enter the chat log.
const id=s=>typeof s==='string'&&/^[a-f0-9]{32}$/.test(s)
// Only an unmatched invitation expires. Once paired, both live peers must keep checking in.
const joinWindow=30*60*1000, heartbeat=2500, timeout=9000, fresh=5000, cooldown=15000
export function moonpeek(live,online,now=Date.now){
 let local='',peer='',joinBy=0,tick=0,ping=0,lastPeer=0,lastAsk=0,lastShot=0,request=null
 function send(type,to=''){
  if(local&&live.ready)live.signal('moon:'+type+':'+local+':'+to)
 }
 function stop(){
  if(peer)send('bye',peer)
  local=peer=''
  request=null
  joinBy=tick=ping=lastPeer=lastAsk=lastShot=0
 }
 function active(){
  const t=now()
  if(!local)return false
  const peerExpired=peer?t-lastPeer>timeout:t>=joinBy
  if(!live.ready||!online()||t<tick||t-tick>timeout||peerExpired)stop()
  return !!local
 }
 live.onMoon=(text,time)=>{
  if(!active()||!Number.isSafeInteger(time)||Math.abs(now()-time)>fresh)return
  const fields=text.split(':')
  const [,type,from,to]=fields
  if(fields.length!==4||!id(from)||from===local||peer&&peer!==from)return
  if(type==='hello'&&!to){send('ready',from);return}
  if(to!==local)return
  if(type==='ready'){
   if(!peer)send('ready',from)
   peer=from;lastPeer=now()
  }else if(peer===from){
   if(type==='bye')stop()
   if(type==='ask'&&now()-lastShot>=cooldown){
    lastShot=now()
    request={until:now()+fresh,taken:false}
   }
  }
 }
 live.onDisconnect=stop
 const fail=error=>({error})
 function control(op,session){
  if(!id(session))return fail('Invalid study session.')
  if(op==='moon-start'){
   if(active()||!live.ready||!online())return fail('Connect both PCs to Moonrise and try again.')
   local=session;tick=now();joinBy=tick+joinWindow
  }
  if(!active()||local!==session)return fail('Sharing ended. Start a new session to share again.')
  if(op==='moon-stop'){stop();return {accepted:true}}
  if(op==='moon-ask'){
   if(!peer)return fail('Waiting for the other PC to turn on Moonpeek.')
   if(now()-lastAsk<cooldown)return fail('Wait a moment before another shot.')
   lastAsk=now();send('ask',peer)
   return {accepted:true}
  }
  tick=now()
  if(tick-ping>=heartbeat){send('hello');ping=tick}
  const shot=!!(peer&&request&&!request.taken&&tick<request.until)
  if(shot)request.taken=true
  return {accepted:true,mutual:!!peer,shot}
 }
 // Recheck after asynchronous image encryption, just before committing.
 function consume(session){
  if(!active()||session!==local||!peer||!request?.taken||now()>=request.until)return false
  request=null
  return true
 }
 return {control,consume}
}
