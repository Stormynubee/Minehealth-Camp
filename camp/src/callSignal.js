// No call data enters Room history, local storage or the offline queue.
// The phone and PC on a side share a key but use separate endpoint IDs.
const token=s=>typeof s==='string'&&/^[a-f0-9]{32}$/.test(s)
const kinds=['ring','accept','decline','bye','offer','answer','ice','status','ping','restart','chosen','ack']
export function validCall(p){
 return p&&token(p.id)&&token(p.from)&&(p.to===''||token(p.to))&&kinds.includes(p.type)&&
  (p.type==='ring'?typeof p.video==='boolean'&&!p.to:!!p.to||p.type==='bye'||p.type==='chosen')&&
  (!['offer','answer'].includes(p.type)||typeof p.sdp==='string'&&p.sdp.length<40000)&&
  (p.type!=='ice'||p.candidate&&typeof p.candidate.candidate==='string'&&p.candidate.candidate.length<4096)
}
export function callInbox(live,notify,muted,relay){
 let queue=[],accepted,provision,ring,expires=0,closed=false
 const ended=new Map()
 function prune(){
  const t=Date.now()
  for(const [id,until] of ended)if(t>until)ended.delete(id)
  queue=queue.filter(item=>item.until>t)
  if(t>expires)ring=null
 }
 function finish(id){
  if(accepted?.id===id)accepted=null
  ended.set(id,Date.now()+60000)
  if(ring?.id===id)ring=null
  queue=queue.filter(item=>item.packet.id!==id)
 }
 function push(packet){
  if(queue.length>=96)queue.shift()
  queue.push({packet,until:Date.now()+(packet.type==='ring'?6000:15000)})
  notify()
 }
 live.onCall=p=>{
  prune()
  if(closed||!validCall(p)||ended.has(p.id))return
  if(p.type==='ring'){
   if(accepted?.id===p.id||muted()||ring&&ring.id!==p.id)return
   ring=p;expires=Date.now()+6000
   queue=queue.filter(item=>item.packet.type!=='ring')
  }
  if(p.type==='bye'&&!p.to)finish(p.id)
  if(p.type==='chosen'&&!(accepted?.id===p.id&&accepted.from===p.winner))finish(p.id)
  push(p)
 }
 return {
  get ringing(){prune();return !!ring},
  poll(){
   prune()
   const result=queue.map(item=>item.packet)
   queue=[]
   return result
  },
  async send(p){
   prune()
   if(closed||!validCall(p))throw Error('Call unavailable.')
   if(p.type==='bye'||p.type==='decline')finish(p.id)
   if(p.type==='accept'){
    accepted=p
    if(ring?.id===p.id)ring=null
   }
   if(relay&&(p.type==='ring'||p.type==='accept')){
    if(provision?.id!==p.id){
     provision={id:p.id,ready:relay().then(servers=>{
      if(!closed&&!ended.has(p.id)&&servers.length)push({type:'relay',id:p.id,servers})
     }).catch(()=>{})}
    }
    await provision.ready
    if(closed||ended.has(p.id))return
   }
   if(!await live.call(p))throw Error('Reconnect to Moonrise and try again.')
  },
  close(){closed=true;queue=[];ring=null;live.onCall=null}
 }
}

// Only the configured Room backend may supply ICE servers. Peer packets
// cannot set relay URLs or see the locally issued TURN credentials.
export async function turnServers(cloud,session){
 const controller=new AbortController(),timeout=setTimeout(()=>controller.abort(),1500)
 try{
  const response=await fetch(cloud.url+'/functions/v1/moonrise-turn',{
   method:'POST',redirect:'error',signal:controller.signal,cache:'no-store',
   headers:{apikey:cloud.publishableKey,'Content-Type':'application/json'},
   body:JSON.stringify({authkey:session.auth,mobile:!!session.mobile,expected:session.rev})
  })
  if(!response.ok)return []
  const {iceServers}=await response.json()
  return iceServers.filter(s=>s.username&&s.credential&&[s.urls].flat().every(url=>/^turns?:/.test(url)))
 }finally{clearTimeout(timeout)}
}
