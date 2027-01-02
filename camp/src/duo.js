import {useSyncExternalStore} from 'react'
import {seal,openBox,send,onNative,win,phone} from './bridge'
import {uid,day} from './store'
import {encode,decode} from './morse'
import {emoteFor,validCoat} from './emoteCatalog'
import {isChat,isNote,validImage,sealChat,readChat,appendChat,validThread,thread,migrateChat,requestDetails} from './roomChat'
import {chatLinks,previewDetails} from './chatLinks'
import cloud from './roomConfig'
import {deviceChannel} from './deviceReports'
import {moonpeek} from './moonpeek'
import {archiveFor,savedPage,recentMessage} from './chatArchive'
import {restoreFor,validCursor} from './chatRestore'
import {callInbox,turnServers} from './callSignal'
import {roomLive} from './roomLive'

// A separate local store and separate endpoint. Never read the personal snapshot.
const key='camp.together.1'
const meowKey='camp.meow.1'
export function meowAt(){
 const note=state.data.messages.filter(m=>m.by===state.side&&m.emote==='meow').at(-1)
 return Math.max(Number(localStorage.getItem(meowKey))||0,note?.time||0,state.data.chimes?.[state.side]?.time||0)
}
export function meowLeft(){return Math.max(0,meowAt()+600000-Date.now())}
const reactionSet=['❤️','😹','😭','🙀','🐾','✨']
const privateOp=op=>isChat(op)||['chime','reaction','opened','breathe','shower'].includes(op.kind)
const empty=()=>({messages:[],tasks:[],focus:null})
const blank=()=>({rev:-1,data:empty(),queue:[],seen:[],muted:false,watch:false})
const listeners=new Set()
const emit=()=>listeners.forEach(f=>f())
let state=blank()
try{state=JSON.parse(localStorage.getItem(key))||blank()}catch{}
if(!!(state.mobile&&!state.linkedPC||state.direct)!==phone&&state.auth)state=blank()
const hostKey=key+'.android'
let phoneAuth=phone?localStorage.getItem(hostKey):null
let active=false,timer,info={text:state.auth?'Connecting…':'',online:false}
let roomVersion=0
let view
const errorText={busy:'Another device has an active invitation or room. Finish there first.',denied:'Invite unavailable. Check the code or ask for a fresh invitation.',paired:'You already have a room. Link your other device from that room instead.',size:'Room is full. Clear old messages before sending more.',conflict:'Room changed. Refresh and try again.',unpaired:'The room is no longer paired.'}
const requestLimit=24,requestBodyLimit=4400
const requestFull='The request inbox is full. Ask the host to resolve a request.'
const canFile=(data,id)=>{const rows=data.requests||[];return rows.length<requestLimit||rows.some(r=>r.id===id||r.done)}
function apply(base,op){
 const d={...base}
 const x=op.value
 switch(op.kind){
 case 'shower':
  if(!d.showers?.[x.by]||d.showers[x.by].time<x.time)d.showers={...d.showers,[x.by]:x}
  break
 case 'breathe':
  if(!d.breathe||d.breathe.time<x.time)d.breathe=x
  break
 case 'daily-goals': {
  const current=d.goals?.[x.by]
  if(x.day===day()&&(!current||current.day<x.day||current.day===x.day&&current.time<=x.time))
   d.goals={...d.goals,[x.by]:x}
  break
 }
 case 'presence':
  // A reconnecting phone must not replace a more recent PC status.
  if(!(d.presence?.[x.by]?.time>x.time))d.presence={...d.presence,[x.by]:x}
  break
 case 'chat':
  if(op.request){
   const rows=d.requests||[]
   if(rows.some(r=>r.id===x.id)||!canFile(d,x.id))break
   const oldest=rows.filter(r=>r.done).sort((a,b)=>a.time-b.time||a.id.localeCompare(b.id))[0]
   d.requests=[...rows.filter(r=>rows.length<requestLimit||r!==oldest),{...x,done:false}]
  }
  d.thread=appendChat(d.thread,x)
  break
 case 'request-done':
  d.requests=(d.requests||[]).map(r=>r.id===x.id&&(!r.edit||r.edit<x.edit)?{...r,done:x.done,edit:x.edit}:r)
  break
 case 'reaction':
  d.thread=(d.thread||[]).map(m=>m.id===x.id?{...m,[x.by+'Reaction']:x.glyph}:m)
  break
 case 'opened':
  // A bounded, room-encrypted notice per side. Never evict a photo or ring the unread star.
  d.opened={...d.opened,[x.by]:x}
  break
 case 'chime':
  d.chimes={...d.chimes,[x.by]:x}
  break
 case 'message':
  if(!d.messages.some(a=>a.id===x.id)){
   // Until migration finishes, neither history should evict the other.
   const notes=d.messages.filter(isNote),old=d.messages.filter(m=>!isNote(m))
   if(isNote(x))notes.push(x)
   else old.push(x)
   d.messages=[...notes.slice(-60),...old]
  }
  break
 case 'clear': d.messages=d.messages.filter(m=>!isNote(m)||!x.includes(m.id));break
 case 'add':
  if(!d.tasks.some(a=>a.id===x.id)&&d.tasks.length<100)d.tasks=[...d.tasks,x]
  break
 case 'check': d.tasks=d.tasks.map(t=>t.id===x.id?{...t,done:x.done}:t);break
 case 'remove': d.tasks=d.tasks.filter(t=>t.id!==x);break
 case 'offer':
  if(!d.focus||d.focus.end&&d.focus.end+1200000<=x.time||!d.focus.end&&d.focus.time+900000<=x.time)d.focus=x
  break
 case 'join':
  if(d.focus?.id===x.id&&!d.focus.end&&d.focus.by!==x.by&&x.time<d.focus.time+900000)d.focus={...d.focus,end:x.time+d.focus.minutes*60000}
  break
 case 'pulse':
  if(d.focus?.id===x.session&&d.focus.end>x.time&&Date.now()-x.time<=90000)
   d.focus={...d.focus,[x.by==='host'?'hostPulse':'guestPulse']:x}
  break
 case 'stop': if(d.focus?.id===x)d.focus=null;break
 }
 return d
}
// A shared session already shows a local capture receipt. Leave the unread
// marker for ordinary messages alone, including any earlier unread message.
const incomingChat=()=>thread(state.data).filter(m=>recentMessage(m)&&m.by!==state.side&&m.moonpeek!==true).at(-1)?.id||''
// Existing rooms have no preference until someone toggles the switch.
const sharesUpdates=()=>!!state.paired&&state.shareVersions!==false
const isAdmin=()=>state.paired&&state.side==='host'&&!state.mobile
const paused=()=>state.data.guestPaused===true
const blocked=()=>state.side==='guest'&&paused()
const pauseNotice='The room admin paused your messages.'
// Keep pre-existing offline sends on this device. Other changes, including
// sharing receipts, must still sync while ordinary messages are paused.
const held=op=>blocked()&&(op.kind==='breathe'||(isChat(op)&&!op.value.moonpeek)||(op.kind==='message'&&!op.value.emote)||
 (op.kind==='daily-goals'&&op.value.items.length>0)||
 (op.kind==='presence'&&op.value.label&&!activities.includes(op.value.label)))
export const activities=['Studying','In a lecture','Solving questions','Taking a break','Busy','Free to chat','Away']
export const activityText=entry=>entry&&(!entry.until||entry.until>Date.now())?entry.label:''
function validActivity(x,side){
 return x&&Number.isSafeInteger(x.time)&&x.by===side&&['host','guest'].includes(side)&&typeof x.label==='string'&&x.label.length<=60&&
  !/[\x00-\x1f\x7f\u202a-\u202e\u2066-\u2069]/.test(x.label)&&Number.isSafeInteger(x.until)&&x.until>=0
}
export function setActivity(label,minutes){
 if(!state.paired||typeof label!=='string'||![0,30,60,120,240].includes(minutes))throw Error('Check your room and status.')
 const value={by:state.side,time:Date.now(),label,until:0}
 // Older room envelopes may contain line separators. Reject them on new edits only.
 if(!validActivity(value,state.side)||/[\x80-\x9f\u2028\u2029]/.test(label))throw Error('Use one line of up to 60 characters.')
 value.label=label.trim()
 value.until=value.label&&minutes?value.time+60000*minutes:0
 if(blocked()&&value.label&&!activities.includes(value.label))throw Error(pauseNotice)
 change('presence',value)
}
function validGoals(items){
 return Array.isArray(items)&&items.length<=10&&items.every(item=>item&&typeof item.done==='boolean'&&
  typeof item.text==='string'&&item.text.trim()&&item.text.length<=100&&!/[\x00-\x1f\x7f-\x9f\u2028-\u202e\u2066-\u2069]/.test(item.text))
}
export function dailyGoals(d){
 const goalsDay=day()
 const items=side=>d.goals?.[side]?.day===goalsDay?d.goals[side].items:[]
 return {goalsDay,myGoals:items(d.side),partnerGoals:items(d.side==='host'?'guest':'host')}
}
export function saveGoals(version,edit){
 if(!state.paired||version!==roomVersion)throw Error('Room changed. Check your teammate.')
 if(edit?.day!==day())throw Error('The day changed. Refresh your goals.')
 if(edit.previous!==undefined){
  const current=dailyGoals(view).myGoals
  if(!validGoals(edit.previous)||edit.previous.length!==current.length||
   edit.previous.some((item,i)=>item.text!==current[i].text||item.done!==current[i].done))
   throw Error('Your goals changed on another device. Reopen today’s goals.')
 }
 if(!validGoals(edit.items))throw Error('Use up to 10 goals, each one line of 1–100 characters.')
 if(blocked()&&edit.items.length)throw Error(pauseNotice)
 const items=edit.items.map(({text,done})=>({text:text.trim(),done}))
 change('daily-goals',{by:state.side,time:Date.now(),day:edit.day,items})
}
export function setRequestDone(version,id,done){
 if(!state.paired||state.side!=='host'||version!==roomVersion)throw Error('Room changed. Reopen the inbox.')
 const row=state.queue.reduce(apply,state.data).requests?.find(r=>r.id===id)
 if(!row||typeof done!=='boolean')throw Error('Request unavailable.')
 const time=Math.max(Date.now(),row.edit?Number(row.edit.slice(0,13))+1:0)
 change('request-done',{id,done,edit:String(time).padStart(13,'0')+uid()})
}
export async function readRequests(version,rows){
 if(!state.paired||state.side!=='host'||version!==roomVersion)return []
 const secret=state.secret
 const items=await Promise.all(rows.map(async ({id,body,by,time,done})=>{
  try{const {request}=await readChat({id,body,by,time},secret);return request&&{...request,id,by,time,done}}
  catch{return null}
 }))
 return version===roomVersion?items.filter(Boolean):[]
}
// Only the invitation crosses the room. Dismissing, switching exercises and
// repeating a minute are local, and a late reconnect must never interrupt someone.
let breathe,lastInvite
const recentPause=(time,limit)=>Number.isSafeInteger(time)&&time<=Date.now()+3000&&Date.now()-time<limit
// One short-lived marker per side keeps simultaneous gifts independent.
let shower,lastShower
const giftKind=k=>k==='hearts'||k==='flowers'
const freshGift=time=>recentPause(time,14000)
function receiveGift(g){
 if(!g||!state.paired||g.by===state.side||!freshGift(g.time)||!giftKind(g.kind))return
 if(state.muted||state.data.focus?.end>Date.now()||g.by==='guest'&&paused()||shower&&g.time-shower.time<6000)return
 shower=g
 refresh()
}
function sendGift(kind){
 if(!giftKind(kind)||blocked())return {error:'Screen effects are unavailable.'}
 if(navigator.onLine===false||!(info.online||live?.ready))return {error:'Reconnect to send a screen effect.'}
 if(recentPause(lastShower,6000)||recentPause(state.data.showers?.[state.side]?.time,6000))
  return {error:'Give the last shower a few seconds to settle.'}
 const g={id:uid(),time:Date.now(),by:state.side,kind}
 try{change('shower',g)}catch(e){return {error:e.message}}
 lastShower=g.time
 live?.signal('gift:'+kind+':'+g.id+':'+g.time)
 return {accepted:true}
}
const freshPause=time=>recentPause(time,18000)
const inMinute=time=>recentPause(time,60000)
function receivePause(event){
 if(!event||event.by===state.side||!freshPause(event.time)||inMinute(breathe?.start))return
 if(!state.paired||state.muted||event.by==='guest'&&paused())return
 lastInvite=event.time
 breathe={id:event.id,start:event.time,remote:true,shared:true}
 refresh()
}
function startPause(){
 const id=uid(),time=Date.now()
 const invite={id,time,by:state.side}
 const canShare=navigator.onLine!==false&&(info.online||live?.ready)&&!blocked()&&
  !inMinute(lastInvite)&&!inMinute(state.data.breathe?.time)
 let shared=false
 if(canShare){
  // Send immediately, with one short-lived encrypted Room marker for a peer
  // whose socket is asleep. A full queue or unavailable storage still allows a pause.
  if(live?.ready){live.signal('breathe:'+id+':'+time);shared=true}
  try{change('breathe',invite);shared=true}catch{}
 }
 if(shared)lastInvite=time
 breathe={id,start:time,remote:false,shared}
 refresh()
 return breathe
}
function refresh(){
 const data=state.queue.reduce(apply,state.data)
 const messages=data.messages.filter(isNote)
 const incoming=phone&&state.paired?incomingChat():''
 const unread=messages.filter(m=>m.emote&&m.by!==state.side&&!state.seen.includes(m.id))
 view={roomVersion,breathe,shower,goals:data.goals,messages,star:incoming&&incoming!==localStorage.getItem(key+'.read')?incoming:'',tasks:data.tasks,focus:data.focus,side:state.side,paired:state.paired,expires:state.expires,code:state.paired?'':state.secret,
  unread:unread.length,latest:unread.at(-1)?.id,pending:state.queue.filter(op=>!privateOp(op)).length,muted:state.muted,watch:state.watch,
  pendingEmotes:state.queue.filter(op=>op.kind==='message'&&op.value.emote).map(op=>op.value.id),
  mine:data.presence?.[state.side],partner:data.presence?.[state.side==='host'?'guest':'host'],
  requests:state.side==='host'?state.queue.filter(op=>op.kind==='request-done').reduce(apply,state.data).requests:undefined,
  admin:isAdmin(),guestPaused:paused(),shareVersions:sharesUpdates(),mobile:state.mobile,hostReady:!!phoneAuth,configured:!!cloud.url,login:!!state.auth,...info}
 emit()
}
refresh()
let calls
export const phoneCallInbox=()=>phone&&!blocked()?calls:null
let moon,live,tag='',decoded=new Map(),lastThread=0
let archive,restore,archiveError=false
function resetLive(){
 shower=lastShower=breathe=lastInvite=undefined
 archive=state.paired&&state.secret?archiveFor(state.secret,digest):null
 restore=archive?restoreFor(state,archive):null
 archiveError=false
 calls?.close();calls=null
 live?.close()
 live=(win||phone)&&state.paired&&state.secret&&cloud.url?roomLive(cloud,state,digest,schedule):null
 if(live)calls=callInbox(live,()=>{if(phone)window.dispatchEvent(new Event('moon-call-packet'))},()=>!!state.muted||paused(),cloud.turnEnabled?()=>turnServers(cloud,state):null)
 if(phone)window.dispatchEvent(new Event('moon-call-packet'))
 moon=live&&win&&!phone?moonpeek(live,()=>info.online&&state.paired):null
 const reports=deviceChannel(live,state.side,()=>sharesUpdates()&&info.online)
 if(live){live.onDevices=reports;live.onBreathe=receivePause;live.onGift=receiveGift}
 decoded.clear()
 tag=uid()
}
function save(next){
 const switched=state.auth!==next.auth||state.secret!==next.secret||state.paired!==next.paired
 if(win&&switched&&next.paired)next={...next,petHandle:uid()}
 localStorage.setItem(key,JSON.stringify(next))
 if(switched)petHandle=next.paired&&next.petHandle||uid()
 if(next.data!==state.data||next.queue!==state.queue)tag=uid()
 state=next
 if(switched){roomVersion++;resetLive()}
 refresh()
}
function status(text,online=false){if(text===info.text&&online===info.online)return;info={text,online};refresh()}
const observe=f=>{listeners.add(f);return()=>listeners.delete(f)}
export const jointEnd=()=>view.focus?.end||0
export const useDuo=()=>useSyncExternalStore(observe,()=>view)
export function preference(values){save({...state,...values})}
export function markSeen(){
 if(view.unread)preference({seen:view.messages.filter(m=>m.by!==state.side).map(m=>m.id)})
}
export async function digest(s){
 const data=await crypto.subtle.digest('SHA-256',new TextEncoder().encode(s))
 return Array.from(new Uint8Array(data),v=>v.toString(16).padStart(2,'0')).join('')
}
// A local UI shortcut, never a room credential. Only the verifier is bundled.
async function validEarlierProof(proof){
 return typeof proof==='string'&&/^[0-9a-f]{64}$/.test(proof)&&await digest(proof)==='afc3e2127fbe61f633798094c8ace310236752220347324fde6b63bd80de61d0'
}
export async function earlierProof(value){
 const pair=value.replace(/[\ufe0e\ufe0f]/gu,'')
 if(pair.length!==4||[...pair].length!==2)return ''
 const proof=await digest('moonrise-history/v1:'+pair)
 return await validEarlierProof(proof)?proof:''
}
async function rpc(op,session,extra={}){
 const controller=new AbortController(),timeout=setTimeout(()=>controller.abort(),12000)
 try{
  const r=await fetch(cloud.url+'/rest/v1/rpc/'+(session.mobile?'camp_pocket':'camp_duo'),{
   method:'POST',headers:{'Content-Type':'application/json',apikey:cloud.publishableKey},
   body:JSON.stringify({op,authkey:session.auth,...extra}),redirect:'error',
   credentials:'omit',referrerPolicy:'no-referrer',cache:'no-store',signal:controller.signal})
  if(!r.ok)throw Error('network')
  const result=await r.json()
  if(result.error)throw Error(result.error)
  if(!Number.isSafeInteger(result.rev))throw Error('response')
  return result
 }finally{clearTimeout(timeout)}
}
function getOwner(){
 return new Promise((resolve,reject)=>{
  if(!win)return reject(Error('host'))
  const off=onNative(v=>{
   if(v.type!=='duo-key')return
   off();clearTimeout(timeout)
   v.value?resolve(v.value):reject(Error('host'))
  })
  const timeout=setTimeout(()=>{off();reject(Error('host'))},4500)
  send('duo-key')
 })
}
// The Windows owner authorizes one Android host. Neither host needs personal sync.
export async function issueHostCode(){
 if(!win||cloud.guestOnly||!cloud.url||state.auth)throw Error('Use the original PC before starting a room.')
 const secret=uid()
 try{
  const auth=await digest('camp-duo-owner:'+await getOwner())
  await rpc('setup',{auth},{ticket:await digest('camp-setup:'+secret)})
  return 'HOST-'+secret.match(/.{4}/g).join('-')
 }catch(e){throw Error(explain(e))}
}
export async function activateHost(raw){
 const code=raw.trim().toLowerCase()
 if(!phone||state.auth||active||!cloud.url||cloud.guestOnly||!validRoomCode(code,'HOST'))
  throw Error('Enter a private HOST code on Android.')
 active=true
 try{
  // Save the device credential before claiming so a lost response can be retried.
  const auth=localStorage.getItem(hostKey+'.pending')||await digest('camp-android:'+uid())
  localStorage.setItem(hostKey+'.pending',auth)
  await rpc('activate',{auth},{ticket:await digest('camp-setup:'+roomSecret(code))})
  localStorage.setItem(hostKey,auth)
  phoneAuth=auth
  localStorage.removeItem(hostKey+'.pending')
  status('Phone ready to host.')
 }catch(e){
  if(e.message==='denied')throw Error('Invalid or expired HOST code. Get a new code on the original PC.')
  throw Error(explain(e))
 }finally{active=false}
}
export async function canHost(){
 if(phone)return !!phoneAuth
 if(!win||cloud.guestOnly||!cloud.url)return false
 try{await getOwner();return true}catch{return false}
}
const explain=e=>e.message==='host'?'Create the invitation on the original Windows PC. The other PC can join with a code.':errorText[e.message]||'Can’t reach the room. Check your internet connection and try again.'
async function readData(body,secret){
 const value=await openBox(body,secret)
 const id=v=>typeof v==='string'&&/^[a-f0-9]{32}$/.test(v)
  const valid=m=>m&&id(m.id)&&['host','guest'].includes(m.by)
  const rows=value.requests
  if(rows!==undefined&&(!validThread(rows,valid)||rows.length>requestLimit||new Set(rows.map(r=>r.id)).size!==rows.length||
   rows.some(r=>r.body.length>requestBodyLimit||typeof r.done!=='boolean'||(r.edit!==undefined&&!/^\d{13}[a-f0-9]{32}$/.test(r.edit)))))throw Error('invalid')
 if(!Array.isArray(value.messages)||!Array.isArray(value.tasks)||value.messages.length>60||value.tasks.length>100)throw Error('invalid')
 if(!value.messages.every(m=>valid(m)&&Number.isSafeInteger(m.time)&&typeof m.code==='string'&&m.code.length<=13000&&/^[. \/-]+$/.test(m.code)&&
  (m.text===undefined||(typeof m.text==='string'&&m.text.length<=2000))&&(m.image===undefined||validImage(m.image))))throw Error('invalid')
 if(value.goals!==undefined&&(!value.goals||typeof value.goals!=='object'||Array.isArray(value.goals)||
   !Object.entries(value.goals).every(([side,x])=>['host','guest'].includes(side)&&x?.by===side&&Number.isSafeInteger(x.time)&&
    typeof x.day==='string'&&/^\d{4}-\d{2}-\d{2}$/.test(x.day)&&validGoals(x.items))))throw Error('invalid')
 if(value.presence!==undefined&&(!value.presence||typeof value.presence!=='object'||Array.isArray(value.presence)||
   !Object.entries(value.presence).every(([side,x])=>validActivity(x,side))))throw Error('invalid')
 if(value.guestPaused!==undefined&&typeof value.guestPaused!=='boolean')throw Error('invalid')
 if(value.showers!==undefined&&(!value.showers||typeof value.showers!=='object'||Array.isArray(value.showers)||
  !Object.entries(value.showers).every(([side,g])=>valid(g)&&g.by===side&&giftKind(g.kind)&&Number.isSafeInteger(g.time))))throw Error('invalid')
 if(value.breathe!==undefined&&(!valid(value.breathe)||!Number.isSafeInteger(value.breathe.time)))throw Error('invalid')
 if(value.thread!==undefined&&!validThread(value.thread,valid))throw Error('invalid')
 for(const m of value.thread||[])for(const k of ['hostReaction','guestReaction'])
  if(m[k]!==undefined&&m[k]!==''&&!reactionSet.includes(m[k]))throw Error('invalid')
 for(const [side,m] of Object.entries(value.opened||{}))
  if(!valid(m)||m.by!==side||!Number.isSafeInteger(m.time))throw Error('invalid')
 for(const m of Object.values(value.chimes||{}))if(!valid(m)||!Number.isSafeInteger(m.time)||!validCoat(m.coat))throw Error('invalid')
 // An unknown sticker from a newer client degrades to its ordinary Morse text.
 for(const m of value.messages){
  const e=emoteFor(m.emote)
  if(!e||!validCoat(m.coat)||m.code!==encode(e.caption)){delete m.emote;delete m.coat}
 }
 if(!value.tasks.every(t=>valid(t)&&typeof t.title==='string'&&t.title.length<=140&&typeof t.done==='boolean'))throw Error('invalid')
 const f=value.focus
 for(const p of [f?.hostPulse,f?.guestPulse])if(p&&(!valid(p)||!['leaf','drift'].includes(p.kind)||p.session!==f.id||!Number.isSafeInteger(p.time)))throw Error('invalid')
 if(f&&(!valid(f)||![25,45,60,90].includes(f.minutes)||!Number.isSafeInteger(f.time)||(f.end!==undefined&&(!Number.isSafeInteger(f.end)||f.end>f.time+900000+f.minutes*60000))))throw Error('invalid')
 return value
}
export async function connect(code,create=false){
 if(active)throw Error('Sync in progress. Try again in a moment.')
 active=true
 try{
  if(!cloud.url||(create&&cloud.guestOnly)||(phone&&(!create||!phoneAuth)))throw Error('host')
  if(!create&&!validRoomCode(code,'DUO'))throw Error('denied')
  const secret=create?uid():roomSecret(code)
  if(!/^[a-f0-9]{32}$/.test(secret))throw Error('denied')
  const auth=create?(phone?phoneAuth:await digest('camp-duo-owner:'+await getOwner())):await digest('camp-duo-device:'+uid())
  const session={...blank(),secret,auth,direct:phone,side:create?'host':'guest'}
  // A lost reply can be retried with the claiming device's original credential.
  const retry=JSON.parse(localStorage.getItem(key+'.retry')||'null')
  if(!create&&retry?.secret===secret)session.auth=retry.auth
  if(!create)localStorage.setItem(key+'.retry',JSON.stringify({secret,auth:session.auth}))
  const ticket=await digest('camp-duo-ticket:'+secret)
  let res
  try{res=await rpc(create?'invite':'join',session,{ticket})}
  catch(e){
   // A lost join response may mean this device already claimed the invitation.
   if(create||errorText[e.message]||!navigator.onLine)throw e
   res=await rpc('join',session,{ticket})
  }
  if(res.body)session.data=await readData(res.body,secret)
  save({...session,rev:res.rev,paired:res.paired,expires:res.expires})
  localStorage.removeItem(key+'.retry')
  status(res.paired?'Connected':'Waiting for teammate',true)
 }catch(e){
  if(!create&&e.message==='denied')localStorage.removeItem(key+'.retry')
  if(phone&&create&&e.message==='denied'){
   localStorage.removeItem(hostKey);phoneAuth=null;refresh()
   throw Error('Set up this phone again with a new HOST code.')
  }
  throw Error(explain(e))
 }finally{active=false}
}
export async function disconnect(){
 // Never let a delayed cancel close a room that was joined in the meantime.
 const {auth,paired}=state
 if(syncing)await syncing
 if(!state.auth)return
 if(active||auth!==state.auth||paired!==state.paired)throw Error('Room changed. Check the connection and try again.')
 active=true
 try{
  await rpc(state.mobile?'revoke':'close',state,{expected:state.rev})
  save(blank());status('')
 }catch(e){throw Error(explain(e))}finally{active=false}
}
let wakeAgain=false
function schedule(){
 clearTimeout(timer)
 timer=setTimeout(()=>{if(syncing)wakeAgain=true;else syncRoom()},45)
}
export function change(kind,value){
 if(!state.paired)return
 // Whole-list edits and clears supersede any earlier draft held during a pause.
 const queue=['presence','daily-goals'].includes(kind)?state.queue.filter(op=>op.kind!==kind):state.queue
 if(queue.length>=80)throw Error('Reconnect before making more changes.')
 if(kind==='emote'){
  const e=emoteFor(value.id)
  if(!e||!validCoat(value.coat))throw Error('Choose a Miso emote.')
  if(e.id==='meow'){
   const left=meowLeft()
   if(left>0){const sec=Math.ceil(left/1000);throw Error('Meow is resting for '+Math.floor(sec/60)+':'+String(sec%60).padStart(2,'0')+'.')}
  }
  kind='message'
  value={id:uid(),by:state.side,time:Date.now(),code:encode(e.caption),emote:e.id,coat:value.coat}
  if(e.id==='meow')localStorage.setItem(meowKey,String(value.time))
 }else if(kind==='message')value={id:uid(),by:state.side,time:Date.now(),code:encode(value.trim())}
 if(kind==='add')value={id:uid(),title:value.trim(),done:false,by:state.side}
 save({...state,queue:[...queue,{kind,value}]})
 schedule()
}
let syncing
export function syncRoom(){
 if(!state.auth||active)return syncing
 syncing=exchangeRoom().finally(()=>{
  syncing=null
  if(wakeAgain){wakeAgain=false;schedule()}
 })
 return syncing
}
async function preserve(data){
 if(!archive)return
 try{await archive.save(data);archiveError=false}
 catch{archiveError=true;throw Error('storage')}
}
async function exchangeRoom(){
 active=true
 try{
  // Preserve even an old, offline cache before replacing it with a newer room.
  await preserve(state.data)
  const r=await rpc('read',state,{expected:state.rev})
  if(state.ack){await rpc('ack',state);save({...state,ack:false})}
  if(!r.paired&&!r.expires){
   save(blank());status('The room was closed.');return
  }
  if(r.rev!==state.rev){
   const data=r.body?await readData(r.body,state.secret):empty()
   const oldArchive=archive
   await preserve(data)
   restore?.observe(data.recall,state.data.recall)
   save({...state,data,rev:r.rev,paired:r.paired,expires:r.expires})
   if(oldArchive!==archive)await preserve(data)
  }
  // Also rewrite the previous release's mixed inbox on the next successful
  // exchange, even when this device has no new messages to send.
  if(state.paired){
   receiveGift(state.data.showers?.[state.side==='host'?'guest':'host'])
   receivePause(state.data.breathe)
   const today=day()
   const queue=state.queue.filter(op=>{
    if(op.kind==='shower')return !blocked()&&freshGift(op.value.time)
    if(op.kind==='breathe')return !blocked()&&freshPause(op.value.time)
    return op.kind!=='daily-goals'||op.value.day===today
   })
   if(queue.length!==state.queue.length)save({...state,queue})
    let inbox=state.data
    const batch=new Set(state.queue.filter(op=>{
     if(held(op)||op.request&&!canFile(inbox,op.value.id))return false
     if(op.request||op.kind==='request-done')inbox=apply(inbox,op)
     return true
    }))
   const changed=batch.size||state.data.messages.some(m=>!isNote(m))
   const previous=state.data.recall
   let repair
   if(restore){
    try{repair=await restore.step(previous)}
    catch{restore.failed();repair=null}
   }
   if(changed||repair!==undefined){
    let data=await migrateChat([...batch].reduce(apply,state.data),state.secret)
    if(data.showers)data={...data,showers:Object.fromEntries(Object.entries(data.showers).filter(([,g])=>freshGift(g.time)))}
    if(data.breathe&&!inMinute(data.breathe.time)){data={...data};delete data.breathe}
    // Retire yesterday's lists on the next room write, even if neither
    // partner creates a new list. Keep today's clears to outrank offline edits.
    if(data.goals)data={...data,goals:Object.fromEntries(Object.entries(data.goals).filter(([,x])=>x.day>=today))}
    if(repair!==undefined){
     data={...data}
     if(repair)data.recall=repair
     else delete data.recall
    }
    let payload=await seal(data,state.secret)
    // A repair is optional. It must never crowd out a real send or force
    // compaction of the live thread, even in a room full of large photos.
    if(payload.length>1048576&&data.showers){
     data={...data};delete data.showers
     payload=await seal(data,state.secret)
    }
    if(payload.length>1048576&&data.breathe){
     data={...data};delete data.breathe
     payload=await seal(data,state.secret)
    }
    if(payload.length>1048576&&data.recall){
     restore?.failed()
     data={...data};delete data.recall
     payload=await seal(data,state.secret)
    }
    if(payload.length>1048576)throw Error('size')
    const w=await rpc('write',state,{expected:state.rev,payload})
    // The queue remains durable if this fails. Retry by message ID.
    await preserve(data)
    save({...state,rev:w.rev,data,queue:state.queue.filter(op=>!batch.has(op))})
    restore?.committed(data.recall,previous)
    live?.signal('refresh')
    if(state.queue.some(op=>!held(op)))schedule()
   }
  }
  status(r.paired?'Connected':'Waiting for teammate',true)
 }catch(e){
  if(e.message==='conflict'){status('Merging changes…');schedule()}
  else if(e.message==='denied'){save(blank());status('The room was closed.')}
  else if(e.message==='storage')status('History paused · check device storage')
  else if(e.message==='invalid')status('Room format mismatch. Check both app versions.')
  else status(e.message==='size'?errorText.size:'Offline · retrying')
 }finally{active=false}
}
// Miso uses the same queue as Together. A random UI handle expires on a room
// change. Neither the room secret nor the personal sync key crosses this link.
let petHandle=''
async function petMail(r){
 const paired=!!state.paired
 const quiet=!!(view.focus?.end>Date.now())
 const info={paired,online:view.online,quiet,room:paired?petHandle:'',pending:view.pending,meowAt:meowAt()}
 if(paired&&(r.op==='thread'||r.op==='peek'))info.callRing=!!calls?.ringing
 if(paired&&!state.muted&&(r.op==='thread'||r.op==='peek')&&freshGift(shower?.time))info.shower=shower
 if(paired&&(r.op==='thread'||r.op==='peek')&&freshPause(breathe?.start))info.breathe=breathe
 // Compare the committed incoming ID only. A background peek must never
 // open message bodies, or count a local send, note or meow as new mail.
 if(paired&&(r.op==='peek'||r.op==='thread'||r.op==='chat-list'))
  info.incomingId=incomingChat()
 if(r.op==='thread'||r.op==='chat-list'){
  const pending=new Set(state.queue.filter(op=>isChat(op)||op.kind==='reaction').map(op=>op.value.id))
  lastThread=Date.now()
  Object.assign(info,{tag,myActivity:activityText(view.mine),partnerActivity:activityText(view.partner),typing:!!live?.typing&&(state.side==='guest'||!paused()),typingBlocked:blocked(),pending:pending.size,archiveError,historyStatus:restore?.status||''})
  if(phone)info.chime=state.data.chimes?.[state.side==='host'?'guest':'host']
  if(paired&&r.room===petHandle&&r.value===tag)return {...info,unchanged:true}
  const data=state.queue.reduce(apply,state.data)
   const liveList=paired?thread(data):[]
   const waiting=paired?state.queue.filter(op=>op.request&&!data.requests?.some(r=>r.id===op.value.id)).map(op=>op.value):[]
   const list=[...liveList,...waiting.filter(m=>!liveList.some(x=>x.id===m.id))].filter(recentMessage)
  // Bound the decrypted cache to exactly the visible conversation. Identical
  // ciphertext survives a Room refresh, including reaction-only edits.
  const cache=new Map()
  for(const m of list){
   const hit=decoded.get(m.id)
   const same=m.body&&hit&&hit.body===m.body&&hit.by===m.by&&hit.time===m.time
   cache.set(m.id,{body:m.body,by:m.by,time:m.time,result:same?hit.result:readChat(m,state.secret)})
  }
  const other=state.side==='host'?'guest':'host'
  const chats=await Promise.all(list.map(async m=>({id:m.id,mine:m.by===state.side,...await cache.get(m.id).result,time:m.time,pending:pending.has(m.id),
   mineReaction:m[state.side+'Reaction']||'',otherReaction:m[other+'Reaction']||''})))
  const notice=data.opened?.[other]
  if(paired&&notice&&recentMessage(notice)){
   const index=chats.findIndex(m=>m.time>notice.time)
   chats.splice(index<0?chats.length:index,0,{id:notice.id,system:true,time:notice.time,text:notice.phone?'Moonrise opened on the other phone':'Moonrise opened on the other PC'})
  }
  if(info.room!==petHandle&&paired)return {error:'Room changed.'}
  if(info.tag===tag)decoded=cache
  return {...info,chats}
 }
 if(!paired)return info
 if(r.op==='peek'){
  const note=view.messages.filter(x=>x.by!==state.side&&x.emote==='meow').at(-1)
  const chime=state.data.chimes?.[state.side==='host'?'guest':'host']
  const m=chime&&(!note||chime.time>note.time)?chime:note
  return {...info,meowId:m?m.id:'',meowTime:m?m.time:0,meowCoat:m?m.coat:0}
 }
 if(r.op==='status')return info
 if(r.room!==petHandle)return {...info,error:'Room changed. Check your teammate before sending.'}
 if(r.op==='call-poll')return {...info,accepted:!!calls,callRing:!!calls?.ringing,calls:calls?.poll().map(p=>JSON.stringify(p))||[]}
 if(r.op==='call-send'){
  try{
   if(!calls||r.value?.length>48000||blocked())throw Error('Check the Room connection.')
   await calls.send(JSON.parse(r.value))
   return {...info,accepted:true}
  }catch(e){return {...info,error:e.message}}
 }
 if(r.op==='shower')return {...info,...sendGift(r.value)}
 if(r.op==='breathe')return {...info,accepted:true,breathe:startPause()}
 if(r.op==='daily-goals'){
  try{
   if(r.value!=='')saveGoals(roomVersion,JSON.parse(r.value))
   return {...info,pending:view.pending,accepted:true,...dailyGoals(view)}
  }catch(e){return {...info,error:e instanceof SyntaxError?'Check your daily goals.':e.message}}
 }
 if(['moon-start','moon-tick','moon-stop','moon-ask'].includes(r.op)){
  return moon?moon.control(r.op,r.value):{error:'Open Moonrise on an updated PC.'}
 }
 if(r.op==='edit-activity'||r.op==='set-activity'){
  try{
   // Older companions send a plain preset with a fixed two-hour duration.
   if(r.op==='set-activity'&&r.value!==''&&!activities.includes(r.value))throw Error('Choose a preset status.')
   const edit=r.op==='edit-activity'?JSON.parse(r.value):{label:r.value,minutes:r.value?120:0}
   if(!edit||typeof edit.label!=='string')throw Error('Check your room and status.')
   setActivity(edit.label,edit.minutes)
   return {...info,accepted:true}
  }catch(e){return {...info,error:e instanceof SyntaxError?'Check your room and status.':e.message}}
 }
 if(r.op==='history-sync'){
  if(!restore||!info.online)return {...info,error:'Connect to Room first.'}
  try{restore.begin(state.data.recall);schedule();return {...info,accepted:true}}
  catch(e){return {...info,error:e.message}}
 }
 if(r.op==='history'||r.op==='earlier'){
  if(!archive)return {...info,error:'History unavailable.'}
  const source=archive,secret=state.secret,side=state.side
  try{
   const earlier=r.op==='earlier'
   if(earlier&&(!await validEarlierProof(r.proof)||source!==archive))return {error:'History locked.'}
   const before=r.value?JSON.parse(r.value):null
   const skip=r.replyTo?JSON.parse(r.replyTo):[]
   if(!validCursor(before)||!Array.isArray(skip)||skip.length>200)throw Error()
   // Already saved pages remain readable if the disk fills up.
   try{await preserve(state.data)}catch{}
   const page=await savedPage(await source.scope,before,new Set(skip),earlier)
   const chats=await Promise.all(page.rows.reverse().map(async m=>{
    const mine=m.by===side,other=side==='host'?'guest':'host'
    try{return {id:m.id,mine,time:m.time,...await readChat(m,secret),
     mineReaction:m[side+'Reaction']||'',otherReaction:m[other+'Reaction']||''}}
    catch{return {id:m.id,mine,time:m.time,text:'Unable to read this saved message.',system:true}}
   }))
   if(r.room!==petHandle||source!==archive)return {error:'Room changed.'}
   return {...info,chats,next:page.next?JSON.stringify(page.next):''}
  }catch{return {...info,error:'Could not load history. Check device storage.'}}
 }
 if(r.op==='dismiss'){
  decoded.clear();tag=uid()
  return {...info,accepted:true}
 }
 if(blocked()&&(['write','chat','thread-send','request'].includes(r.op)||r.op==='typing'&&r.value==='1'))
  return {...info,error:pauseNotice}
 if(r.op==='typing'){
  live?.signal(r.value==='1'?'typing':'stop')
  return {...info,accepted:true}
 }
 if(r.op==='opened'||r.op==='reaction'){
  if(state.queue.length>=80)return {...info,error:'Reconnect before sending more.'}
  const value={by:state.side,time:Date.now(),id:uid()}
  if(r.op==='opened'&&phone)value.phone=true
  if(r.op==='reaction'){
   const m=thread(state.queue.reduce(apply,state.data)).find(m=>m.id===r.replyTo)
   if(!m||!reactionSet.includes(r.value))return {...info,error:'Reaction unavailable.'}
   value.id=m.id
   value.glyph=m[state.side+'Reaction']===r.value?'':r.value
  }
  save({...state,queue:[...state.queue,{kind:r.op,value}]})
  schedule()
  return {...info,accepted:true}
 }
 if(r.op==='emote'){
  try{change('emote',{id:r.value,coat:r.coat});return {...info,accepted:true,pending:view.pending,meowAt:meowAt()}}
  catch(e){return {...info,error:e.message}}
 }
 const shot=r.op==='moon-share'
 if(shot||r.op==='chat'||r.op==='thread-send'||r.op==='chime'||r.op==='request'){
  try{
   const sound=r.op==='chime'
   let request
   if(r.op==='request'){
    if(r.image||r.replyTo||typeof r.value!=='string'||r.value.length>4096)throw Error('Check the request description.')
    try{request=requestDetails(JSON.parse(r.value))}catch(e){throw Error(e instanceof SyntaxError?'Check the request description.':e.message)}
   }
   const text=request?.text??r.value
   if(!shot&&!sound&&typeof text==='string'&&await earlierProof(text.trim()))
    return {...info,error:'This shortcut stays on your device.'}
   if(shot&&(!moon||!r.image?.startsWith('data:image/jpeg;base64,')))throw Error('Screenshot unavailable.')
   const linkPreview=r.op==='thread-send'&&typeof r.link?.label==='string'&&typeof text==='string'&&
    chatLinks(text).next().value?.label===r.link.label?previewDetails(r.link.body):undefined
   const meta={id:uid(),by:state.side,time:Date.now()}
   const value=sound?{...meta,coat:r.coat}:await sealChat({...meta,request,linkPreview,text:shot?'Moonpeek · Shared screen':text,image:r.image,replyTo:shot?'':r.replyTo},state.secret)
   if(request&&value.body.length>requestBodyLimit)throw Error('Shorten the request description.')
   if(r.room!==petHandle||!state.paired)throw Error('Room changed.')
   if(state.queue.length>=80)throw Error('Reconnect before sending more.')
   if(!sound&&!shot&&blocked())throw Error(pauseNotice)
   if(request&&!canFile(state.queue.reduce(apply,state.data),value.id))throw Error(requestFull)
   if(!sound){
    const pending=state.queue.filter(op=>op.kind==='chat')
    if(pending.length>=60||pending.reduce((n,op)=>n+op.value.body.length,value.body.length)>620000)
     throw Error('Let queued messages sync before sending more.')
   }
   if(shot){
    if(!moon?.consume(r.value))throw Error('Sharing ended or the request expired.')
    value.moonpeek=true
   }
   if(sound&&(!validCoat(r.coat)||meowLeft()>0))throw Error('Meow is resting.')
   save({...state,queue:[...state.queue,{kind:sound?'chime':'chat',value,...(request?{request:true}:{})}]})
   if(sound)localStorage.setItem(meowKey,String(value.time))
   schedule()
   return {...info,accepted:true,sentId:value.id,meowAt:meowAt()}
  }catch(e){return {...info,error:e.message}}
 }
 if(quiet)return info
 if(r.op==='write'){
  if(typeof r.value!=='string'||!r.value.trim()||r.value.length>240||encode(r.value.trim()).length>13000)
   return {...info,error:'Enter a note up to 240 characters.'}
  change('message',r.value)
  return {...info,accepted:true,pending:view.pending}
 }
 if(r.op==='reveal'){
  const m=view.messages.find(m=>m.id===r.value&&!m.emote)
  return m?{...info,plain:decode(m.code)}:info
 }
 if(r.op==='notes'){
  const pending=new Set(state.queue.filter(op=>op.kind==='message').map(op=>op.value.id))
  const notes=view.messages.map(m=>({id:m.id,mine:m.by===state.side,code:m.code,
   emote:m.emote,coat:m.coat,pending:pending.has(m.id)}))
  return {...info,notes,latest:view.latest}
 }
 if(r.op==='seen'&&r.value&&r.value===view.latest)markSeen()
 return info
}
// The phone uses the same sealed queue and room checks as the desktop client.
// Device sync credentials never grant access to this interface.
export async function phoneChat(op,request={}){
 if(!phone||!state.paired||!petHandle)throw Error('Link this phone in Room first.')
 const result=await petMail({op,room:petHandle,...request})
 if(result.error)throw Error(result.error)
 if(op==='thread'&&!request.browsing&&result.incomingId&&result.incomingId===view.star&&!document.hidden&&document.querySelector('dialog.moonPhone[open]')&&!document.querySelector('.moonBreathe[open]')){
  localStorage.setItem(key+'.read',result.incomingId)
  refresh()
 }
 return result
}
async function petRequest(e){
 if(e.type!=='pet-mail')return
 let reply
 try{reply=await petMail(JSON.parse(e.request))}
 catch{reply={error:'Could not queue that. Check your room and try again.'}}
 send('pet-reply',{ticket:e.ticket,reply:JSON.stringify(reply)})
}

export function startDuo(){
 if((win||phone)&&!petHandle){
  // Keep a local, random handle across Camp ↔ Miso handoffs. A new pairing
  // always gets a different one. This value never enters the room envelope.
  petHandle=state.paired&&state.petHandle||uid()
  if(state.paired&&!state.petHandle)save({...state,petHandle})
  resetLive();if(win)onNative(petRequest)
 }
 syncRoom()
 setInterval(()=>{
  // Also drop plaintext after a companion crash or handoff with no dismiss event.
  if(decoded.size&&Date.now()-lastThread>10000)decoded.clear()
  if(!document.hidden)syncRoom()
 },5000)
 if(win)onNative(e=>{if(e.type==='duo-poll'&&document.hidden)syncRoom()})
 window.addEventListener('online',syncRoom)
 document.addEventListener('visibilitychange',()=>{if(!document.hidden)syncRoom()})
}

// Only the initiating device can pass the server's pocket status check.
// Commit moderation online against the observed revision. Never replay an
// admin command from the offline queue against a future pairing.
export async function manageRoom(action){
 if(!isAdmin()||!['block','allow','remove','unlink'].includes(action))throw Error('Open the device that started this room.')
 const secret=state.secret
 await syncRoom()
 if(active||!isAdmin()||secret!==state.secret||!info.online)throw Error('Reconnect to this room and try again.')
 active=true
 try{
  const owner={mobile:true,auth:state.auth}
  const current=await rpc('status',owner)
  const expected=state.rev
  if(current.rev!==expected)throw Error('conflict')
  if(action==='unlink'){
   if(!current.linked)throw Error('conflict')
   await rpc('revoke',owner)
  }else if(action==='remove'){
   if(state.queue.length)throw Error('conflict')
   await rpc('close',state,{expected})
   await live?.signal('refresh')
   save(blank());status('')
   return
  }else{
   const data={...state.data,guestPaused:action==='block'}
   const payload=await seal(data,secret)
   if(payload.length>1048576)throw Error('size')
   const result=await rpc('write',state,{expected,payload})
   save({...state,data,rev:result.rev})
  }
  await live?.signal('refresh')
 }catch(e){
  if(e.message==='denied')throw Error('Could not verify the room admin. Refresh on the device that created this room.')
  throw Error(explain(e))
 }finally{active=false;schedule()}
}
// Only the initiating device may wrap the room key for its companion.
export async function phoneLink(op,pcCode){
 if(state.mobile||state.side!=='host'||!state.paired)throw Error('Open the device that started the room.')
 if(phone&&op==='issue'&&!validRoomCode(pcCode,'DESK'))throw Error('Use the QR on your own PC.')
 const secret=op==='issue'?(phone?roomSecret(pcCode):uid()):''
 try{
  const extra=secret?{ticket:await digest((phone?'desk:':'pocket:')+secret),payload:await seal({room:state.secret},secret)}:{}
  const r=await rpc(op,{mobile:true,auth:state.auth},extra)
  return {linked:r.linked,expires:r.expires,code:secret&&!phone?'PHONE-'+secret.match(/.{4}/g).join('-'):''}
 }catch(e){throw Error(e.message==='paired'?'Unlink the previous device first.':explain(e))}
}
export function validRoomCode(value,kind){
 return typeof value==='string'&&value.trim().toUpperCase().startsWith(kind+'-')&&/^[a-f0-9]{32}$/.test(roomSecret(value))
}
function roomSecret(value){
 return value.trim().toLowerCase().slice(value.trim().indexOf('-')+1).replace(/[\s-]/g,'')
}
export async function claimPhone(raw){
 const pc=win&&!phone
 if((!pc&&!phone)||!cloud.url||active||state.auth)throw Error('Cannot link right now.')
 if(!validRoomCode(raw,pc?'DESK':'PHONE'))throw Error('Use a private device code from Room.')
 const secret=roomSecret(raw)
 active=true
 try{
  const retry=JSON.parse(localStorage.getItem(key+'.retry')||'null')
  const auth=retry?.secret===secret?retry.auth:await digest('pocket-device:'+uid())
  const s={...blank(),side:'host',auth,mobile:true,linkedPC:pc}
  localStorage.setItem(key+'.retry',JSON.stringify({secret,auth}))
  const r=pc?await rpc('claim_pc',{mobile:true,auth:await digest('camp-duo-owner:'+await getOwner())},
    {ticket:await digest('desk:'+secret),payload:await digest(auth)}):
   await rpc('claim',s,{ticket:await digest('pocket:'+secret)})
  const {room}=await openBox(r.box,secret)
  if(!/^[a-f0-9]{32}$/.test(room))throw Error('invalid')
  const data=r.body?await readData(r.body,room):empty()
  save({...s,data,paired:true,rev:r.rev,secret:room,ack:true})
  localStorage.removeItem(key+'.retry')
  status('Connected',true)
  schedule()
 }catch(e){
  if(e.message==='denied'){if(!pc)localStorage.removeItem(key+'.retry');throw Error(pc?'On your phone, scan this code in My PC and confirm before finishing here.':'Code expired or already used. Request a new phone link on your PC.')}
  throw Error(explain(e))
 }finally{active=false}
}
