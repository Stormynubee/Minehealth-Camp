// On-demand, read-only status over the existing encrypted room socket.
// Reports never enter the chat queue, shared tasks, or personal backups.
import {uid} from './store'
import {send,onNative,phone,win} from './bridge'

const phases=['current','ready','checking','downloading','idle','permission','postponed','installing','confirm','installed','error']
const build=n=>Number.isSafeInteger(n)&&n>0&&n<10000000?n:0
function clean(data){
 const current=build(data.current)
 const phase=phases.includes(data.phase)?data.phase:'idle'
 return {current,phase,target:build(data.target)>current?data.target:0,
  web:build(data.web),pending:build(data.pending),miso:build(data.miso),
  checked:Number.isSafeInteger(data.checked)&&data.checked>0&&data.checked<=Date.now()+30000?data.checked:0}
}
export function readDevice(){
 return new Promise(resolve=>{
  let native,miso=0,companionRead=false,done=false
  function finish(){
   if(done)return
   done=true
   clearTimeout(timer)
   off()
   const web=window.campUpdates?.snapshot()
   resolve(clean({...native,miso,web:web?.revision,pending:web?.pending}))
  }
  const off=onNative(event=>{
   if(event.type==='companion-version'){miso=build(event.current);companionRead=true}
   else if(event.type==='native-status'){
    try{native=event.status||JSON.parse(event.text)}catch{return}
   }else return
   if(native&&(phone||companionRead))finish()
  })
  const timer=setTimeout(finish,900)
  send('native-status')
  if(win)send('companion-version')
 })
}

const listeners=new Set()
let results={},request,channel
export const reportSnapshot=()=>results
export function watchReports(fn){listeners.add(fn);return ()=>listeners.delete(fn)}
function publish(next){results=next;listeners.forEach(fn=>fn())}
export function checkDevices(){
 if(!win)return
 const id=uid(),started=Date.now()
 request={id,started}
 publish({...results,waiting:true,started,checkId:id,expired:false})
 readDevice().then(data=>{
  if(request?.id===id)publish({...results,local:{...data,received:Date.now(),id}})
 })
 // Give the socket time to join when Sync opens just after launch.
 function ask(){
  if(request?.id!==id||!channel)return
  if(channel.ready())channel.ask(id)
  else if(Date.now()-started<5000)setTimeout(ask,400)
 }
 ask()
 setTimeout(()=>{
  if(results.checkId===id)publish({...results,expired:true})
 },60000)
 setTimeout(()=>{
  if(request?.id!==id)return
  request=null
  publish({...results,waiting:false})
 },8000)
}

// A room change cancels pending checks and drops the previous room's reports.
export function deviceChannel(transport,side,canShare){
 channel=null
 request=null
 publish({})
 if(!transport)return
 let lastReply=0
 const current={ready:()=>transport.ready,ask:id=>transport.signal('devices:'+id)}
 channel=current
 return async function receive(text,by){
  if(channel!==current)return
  const match=/^devices:([a-f0-9]{32})(?::(.+))?$/.exec(text)
  if(!match)return
  const [,id,body]=match
  if(!body){
   // A PC asks for the opposite PC and the phone linked to its own side.
   if((by===side)!==phone||!canShare()||Date.now()-lastReply<1500)return
   lastReply=Date.now()
   const report=await readDevice()
   if(channel===current&&canShare()&&report.current)
    transport.signal('devices:'+id+':'+JSON.stringify({...report,kind:phone?'phone':'pc'}))
   return
  }
  if(!win||id!==request?.id||Date.now()-request.started>8000)return
  const data=JSON.parse(body),slot=by===side?'phone':'partner'
  if(data?.kind!==(slot==='phone'?'phone':'pc')||!build(data.current)||results[slot]?.id===id)return
  publish({...results,[slot]:{...clean(data),received:Date.now(),id}})
 }
}
