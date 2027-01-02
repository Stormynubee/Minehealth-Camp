import {sealChat,readChat,sealEnvelope,openEnvelope} from './roomChat'
import {uid} from './store'

// Encrypted relay hints, shared pauses, typing and read-only device status requests.
// The socket never carries drafts, room credentials, messages or media.
export function roomLive(cloud,session,digest,wake){
 const {secret,side}=session
 const other=side==='host'?'guest':'host',signalKey='room-live/v1:'+secret
 const callKey='moonrise-call/v1:'+secret
 let socket,topic,beat,retry,closed=false,ready=false,delay=1000,ref=0,lastReply=0
 let until=0,lastSignal=0,lastSent=0
 function send(event,payload,channel=topic){
  if(socket?.readyState===1)socket.send(JSON.stringify({topic:channel,event,payload,ref:String(++ref)}))
 }
 function reconnect(){
  clearInterval(beat)
  ready=false
  transport.onDisconnect?.()
  until=0
  if(closed)return
  retry=setTimeout(connect,delay)
  delay=Math.min(30000,delay*2)
 }
 function connect(){
  if(closed)return
  try{
   socket=new WebSocket(cloud.url.replace(/^https:/,'wss:')+'/realtime/v1/websocket?apikey='+encodeURIComponent(cloud.publishableKey)+'&vsn=1.0.0')
  }catch{return reconnect()}
  socket.onopen=()=>{
   lastReply=Date.now()
   send('phx_join',{config:{broadcast:{ack:false,self:false},presence:{enabled:false},postgres_changes:[],private:false}})
   beat=setInterval(()=>{
    if(!ready||Date.now()-lastReply>55000)socket.close()
    else send('heartbeat',{},'phoenix')
   },24000)
  }
  socket.onclose=reconnect
  socket.onmessage=async e=>{
   if(closed||typeof e.data!=='string'||e.data.length>65536)return
   try{
    const msg=JSON.parse(e.data)
    if(msg.event==='phx_reply'&&msg.payload.status==='ok'){
     lastReply=Date.now()
     if(msg.topic===topic){ready=true;delay=1000}
     return
    }
    if(msg.topic!==topic)return
    if(['phx_error','phx_close'].includes(msg.event)){socket.close();return}
    if(!ready||msg.event!=='broadcast')return
    const m=msg.payload.payload
    if((m.by!==other&&m.by!==side)||!Number.isSafeInteger(m.time)||Math.abs(Date.now()-m.time)>30000||!m.body)return
    if(msg.payload.event==='call'&&m.by===other){
     const packet=await openEnvelope(m,callKey)
     if(!closed)transport.onCall?.(packet)
     return
    }
    if(msg.payload.event!=='signal'||e.data.length>1800)return
    const {text}=await readChat(m,signalKey)
    if(closed)return
    if(text.startsWith('devices:'))return await transport.onDevices?.(text,m.by)
    // A linked phone and its own PC share a side. Both need refresh hints.
    if(text==='refresh')return wake()
    if(m.by!==other)return
    if(text.startsWith('gift:')){
     const match=/^gift:(hearts|flowers):([a-f0-9]{32}):(\d{13})$/.exec(text)
     if(match)transport.onGift?.({by:m.by,kind:match[1],id:match[2],time:Number(match[3])})
     return
    }
    if(text.startsWith('breathe:')){
     const match=/^breathe:([a-f0-9]{32}):(\d{13})$/.exec(text)
     if(match)transport.onBreathe?.({by:m.by,id:match[1],time:Number(match[2])})
     return
    }
    if(text.startsWith('moon:'))return transport.onMoon?.(text,m.time)
    if(m.time>lastSignal&&['typing','stop'].includes(text)){
     lastSignal=m.time
     until=text==='typing'?Date.now()+4500:0
    }
   }catch{} // Ignore malformed and unauthenticated broadcasts.
  }
 }
 digest('camp-room-live:'+secret).then(value=>{topic='realtime:'+value;connect()}).catch(()=>{})
 const transport={
  get ready(){return ready&&!closed},
  get typing(){return until>Date.now()},
  async call(packet){
   if(!ready||closed)return false
   const payload=await sealEnvelope({id:uid(),by:side,time:Date.now()},callKey,packet)
   if(!ready||closed||socket?.readyState!==1||payload.body.length>64000)return false
   send('broadcast',{type:'broadcast',event:'call',payload})
   return true
  },
  async signal(text){
   if(!ready||closed)return
   try{
    lastSent=Math.max(lastSent+1,Date.now())
    const payload=await sealChat({id:uid(),by:side,time:lastSent,text},signalKey)
    if(ready&&!closed)send('broadcast',{type:'broadcast',event:'signal',payload})
   }catch{} // Live hints are optional. The durable queue always works independently.
  },
  close(){closed=true;clearTimeout(retry);clearInterval(beat);socket?.close()}
 }
 return transport
}
