import {locationOf,travel} from './travel'
import {uid,alarms,get,put,snapshot,syncVersion,merge,observe,day} from './store'
export const win=!!window.chrome?.webview, phone=!!window.CampAndroid
const listeners=new Set()
export const onNative=f=>{listeners.add(f);return ()=>listeners.delete(f)}
window.campEvent=d=>listeners.forEach(fn=>fn(d))
if(win)window.chrome.webview.addEventListener('message',e=>window.campEvent(e.data))
export function send(cmd,data={}){
 let msg={cmd,...data}
 if(win)window.chrome.webview.postMessage(msg)
 if(phone)window.CampAndroid.post(JSON.stringify(msg))
}
const enc=new TextEncoder(),dec=new TextDecoder()
function b64(buf){let a=new Uint8Array(buf),s='';for(let i=0;i<a.length;i+=8192)s+=String.fromCharCode(...a.subarray(i,i+8192));return btoa(s)}
const bytes=s=>Uint8Array.from(atob(s),c=>c.charCodeAt(0))
async function key(pass,salt){const raw=await crypto.subtle.importKey('raw',enc.encode(pass),'PBKDF2',false,['deriveKey'])
 return crypto.subtle.deriveKey({name:'PBKDF2',hash:'SHA-256',salt,iterations:600000},raw,{name:'AES-GCM',length:256},false,['encrypt','decrypt'])}
export async function seal(value,pass){return sealText(JSON.stringify(value),pass)}
async function sealText(text,pass){
 const salt=crypto.getRandomValues(new Uint8Array(16)),iv=crypto.getRandomValues(new Uint8Array(12))
 const ct=await crypto.subtle.encrypt({name:'AES-GCM',iv},await key(pass,salt),enc.encode(text))
 return ['MH2',b64(salt),b64(iv),b64(ct)].join('.')
}
export async function openBox(s,pass){
 const [v,a,b,c]=s.trim().split('.')
 if(v!=='MH2'||!c)throw Error('Not a camp backup')
 return JSON.parse(dec.decode(await crypto.subtle.decrypt({name:'AES-GCM',iv:bytes(b)},await key(pass,bytes(a)),bytes(c))))
}
export function download(s){
 if(win||phone)return send('backup',{body:s})
 const a=document.createElement('a');a.download='Minehealth-'+day()+'.camp';a.href=URL.createObjectURL(new Blob([s]));a.click();setTimeout(()=>URL.revokeObjectURL(a.href),5000)
}
let state={text:'Local only',ip:'',ok:false,exact:false,notify:false},sub=new Set(),busy=false,stamp='',timer,pending=false
export const watchSync=f=>{sub.add(f);return()=>sub.delete(f)}
export const status=()=>state
const report=o=>{state={...state,...o,...(o.ok?{last:Date.now(),pending:false}:o.ok===false?{pending:false}:{})};sub.forEach(f=>f())}
export const prefs=()=>get('local/link',{mode:'off'})
export async function configure(cfg){
 if(busy)throw Error('Sync in progress. Try again in a moment.')
 send('stop');sentVersion=-1;stamp='';cache=cipher=lastInput='';revision=0;await put('local/link',cfg)
 report({text:cfg.mode==='off'?'Local only':'Connecting…',ip:'',ok:false});sync()
}
// Capture the generation before encryption or network awaits. A concurrent
// write must still be sent on the next poll. Always check remote revisions.
let sentVersion=-1,revision=0,cache='',cipher='',lastInput='',lastPlace=''
const side=phone?'phone':'pc'
function place(){
 const {here,waiting}=locationOf(side),p=here?'pc':waiting?'travel':'phone'
 if(win&&lastPlace!==p){lastPlace=p;send('miso',{place:p})}
}
async function accept(body,pass){
 const obj=await openBox(body,pass)
 const old=locationOf(side)
 const n=await merge(obj)
 await travel(side,true)
 const here=locationOf(side).here
 if(!old.here&&here)window.campEvent({type:'feedback',text:'Miso has arrived!'})
 place()
 if(n)window.dispatchEvent(new CustomEvent('camp-import',{detail:n}))
 return obj
}
async function cloud(cfg){
 const url=cfg.url.replace(/\/+$/,'')+'/v1/camp'
 if(!/^https:\/\/[a-z0-9.-]+(:\d+)?(\/[a-z0-9_/-]*)?$/i.test(url))throw Error('Check HTTPS address')
 const call=async(method,body,rev)=>{
 const ctl=new AbortController(),stop=setTimeout(()=>ctl.abort(),15000)
 try{return await fetch(url,{method,body,redirect:'error',credentials:'omit',referrerPolicy:'no-referrer',signal:ctl.signal,headers:{Authorization:'Bearer '+cfg.token,...(rev?{'If-Match':rev}:{})}})}finally{clearTimeout(stop)}}
 const r=await call('GET');if(!r.ok)throw Error('Server not available')
 const rev=r.headers.get('etag');if(!rev)throw Error('Missing version')
 const data=await r.text()
 const remote=data&&revision!==rev?await accept(data,cfg.pass):null
 const generation=syncVersion()
 if(generation===sentVersion&&rev===revision&&!remote)return report({text:'Cloud synced',ok:true})
 const payload = snapshot(),str=JSON.stringify(payload)
 if(remote&&Object.entries(payload.records).every(([k,v])=>remote.records[k]?.id===v.id)){
 revision=rev;stamp=str
 }else if(str!==stamp||revision!==rev){
 const s=await call('PUT',await sealText(str,cfg.pass),rev)
 if(!s.ok)throw Error('Update pending')
 revision=s.headers.get('etag');stamp=str}
 sentVersion=generation
 report({text:'Cloud synced',ok:true})
}
// The publishable API key identifies the project. Only a paired client has
// the secret needed for row access. The encryption password never goes on the wire.
const {url, publishableKey: publicKey, table} = require('./cloud.json')
const base = url + '/rest/v1/' + (table==='camp_boss_sync'?'camp_boss_sync':'camp_sync') + '?slot=eq.1'
export const hasCloud = /^https:\/\/[a-z0-9]+\.supabase\.co$/.test(url) && publicKey.startsWith('sb_publishable_')
async function personalRequest(pass){
 if (!hasCloud) throw Error("Cloud not configured")
 const access=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',enc.encode('camp-cloud-access:'+pass))),v=>v.toString(16).padStart(2,'0')).join('')
 const request=async(query,data)=>{
  const ctl=new AbortController(),stop=setTimeout(()=>ctl.abort(),15000)
  try{
   const r=await fetch(base+query,{signal:ctl.signal,method:data?'PATCH':'GET',redirect:'error',credentials:'omit',referrerPolicy:'no-referrer',cache:'no-store',
     headers:{apikey:publicKey,'x-camp-access':access,...(data?{'Content-Type':'application/json',Prefer:'return=representation'}:{})},
     body:data?JSON.stringify(data):undefined})
   if(!r.ok)throw Error('Cloud unavailable')
   const rows=await r.json()
   if(!Array.isArray(rows)||rows.length!==1||!Number.isSafeInteger(rows[0].revision))throw Error(data?'retry':'code')
   return rows[0]
  }finally{clearTimeout(stop)}
 }
 return request
}
export async function verifyPersonalCode(pass){
 const request=await personalRequest(pass)
 await request('&select=revision')
}
async function paired(cfg){
 const request=await personalRequest(cfg.pass)
 let rev=(await request('&select=revision')).revision
 let remote
 if(rev!==revision&&rev>0){
  const fresh=await request('&select=revision,envelope')
  rev=fresh.revision
  remote=await accept(fresh.envelope,cfg.pass)
 }
 const generation=syncVersion()
 if(generation===sentVersion&&rev===revision&&!remote)return report({text:'Minehealth cloud connected',ok:true})
 const payload = snapshot(),str=JSON.stringify(payload)
 const same=remote&&Object.entries(payload.records).every(([k,v])=>remote.records[k]?.id===v.id)
 if(!same&&(str!==stamp||rev!==revision)&&Object.keys(payload.records).length){
   const envelope=await sealText(str,cfg.pass)
   if(envelope.length>12582912)throw Error('size')
   const saved=await request('&select=revision&revision=eq.'+rev,{revision:rev+1,envelope})
   if(saved.revision!==rev+1)throw Error('retry')
   rev=saved.revision
 }
 revision=rev;stamp=str
 sentVersion=generation
 report({text:'Minehealth cloud connected',ok:true})
}
// Only the receiving client polls on Wi-Fi. Windows serves the latest
// encrypted snapshot and receives phone edits through the native relay.
let battleOpen=false,lastCheck=0
export function watchBattleSync(){
 battleOpen=true
 function refresh(){
  if(!document.hidden&&!busy&&Date.now()-lastCheck>500&&prefs().mode!=='host')sync()
 }
 refresh()
 window.addEventListener('focus',refresh)
 const interval=setInterval(()=>{
  if(document.hidden||busy)return
  const mode=prefs().mode
  if(mode==='off'||mode==='host')return
  // Wi-Fi and private HTTPS transfer the entire save. Slow down large saves.
  const size=mode==='join'?cipher.length:mode==='cloud'?stamp.length:0
  const delay=size>512*1024?9000:size>128*1024?5000:2000
  if(Date.now()-lastCheck>=(state.ok?delay:Math.max(delay,5000)))sync()
 },500)
 return ()=>{
  battleOpen=false
  clearInterval(interval)
  window.removeEventListener('focus',refresh)
 }
}
export async function sync(){
 if(busy){pending=true;return}
 const cfg=prefs();if(cfg.mode==='off')return
 busy=true
 lastCheck=Date.now()
 clearTimeout(timer)
 try{
 if(cfg.mode==='paired')await paired(cfg)
 else if(cfg.mode==='cloud')await cloud(cfg)
 else{
 const generation=syncVersion()
 if(generation!==sentVersion){
  const serialized=JSON.stringify(snapshot())
  if(cache!==serialized){cipher=await sealText(serialized,cfg.pass);cache=serialized}
  sentVersion=generation
 }
 const body=cipher
 const route=Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',enc.encode('camp-route:'+cfg.pass))).slice(0,6),v=>v.toString(16).padStart(2,'0')).join('')
 if(cfg.mode==='host'){send('host',{body,route});return}
 const answer=await new Promise((yes,no)=>{
 const limit=setTimeout(()=>{off();no(Error('PC offline'))},12000)
 const off=onNative(v=>{if(v.type==='response'){off();clearTimeout(limit);v.body?yes(v.body):no(Error('PC offline'))}})
 send('sync',{ip:cfg.ip,route,body})
 })
 if(answer!==lastInput){await accept(answer,cfg.pass);lastInput=answer}report({text:'Synced with PC',ok:true})
 }
 }catch(e){if(e.message==='retry')pending=true
 report({text:cfg.mode==='paired'?(e.message==='code'?'Code rejected. Check the pairing code.':e.message==='size'?'Sync is over 12 MiB. Save a backup.':e.message==='retry'?'Merging changes…':'Cloud pending · check your connection'):cfg.mode==='cloud'?'Cloud pending · check server and keys':'Sync pending · check Wi-Fi and pairing',ok:false})}
 finally{busy=false;if(pending){pending=false;schedule()}}
}
const schedule=()=>{clearTimeout(timer);timer=setTimeout(sync,1200)}
export function startBridge(){
 let prior='',priorTimer=''
 function update(){
 const focus=get('clock/current')
 const reminder={end:focus?.end||0,rest:focus?.phase==='rest'}
 if(phone&&JSON.stringify(reminder)!==priorTimer){priorTimer=JSON.stringify(reminder);send('focus-clock',reminder)}
 place();const data=JSON.stringify(alarms().map(a=>({id:a.id,time:a.time,kind:a.kind||'alarm'})))
 if(data!==prior){send('alarms',{list:JSON.parse(data)});prior=data}}
 onNative(async v=>{
 if(v.type==='duo-poll'&&document.hidden&&win&&!busy&&['paired','cloud'].includes(prefs().mode))sync()
 if(v.type==='host'&&(state.ip!==v.ip||!v.ip))report({ip:v.ip,text:v.ip?'PC listening':'Check private Wi-Fi',ok:!!v.ip})
 if(v.type==='permissions')report({exact:v.exact,notify:v.notify,usage:v.usage})
 if(v.type==='incoming'&&prefs().mode==='host'){
 try{if(v.body!==lastInput){await accept(v.body,prefs().pass);lastInput=v.body;schedule()}report({text:'Phone connected',ok:true})}catch{report({text:'Pairing mismatch',ok:false})}}
 })
 window.addEventListener('online',sync)
 window.addEventListener('offline',()=>{if(['cloud','paired'].includes(prefs().mode))report({ok:false,text:'Offline. Changes stay on this device until sync resumes.'})})
 observe(()=>{update();if(['paired','cloud'].includes(prefs().mode))report({pending:true});schedule()});update();send('status');sync()
 setInterval(()=>{
  const mode=prefs().mode
  if(busy||mode==='off'||(battleOpen&&!document.hidden&&mode!=='host'))return
  if(mode==='host'?!state.ip:(!document.hidden||win))sync()
 },9000)
 document.addEventListener('visibilitychange',()=>{if(!document.hidden){send('status');sync()}})
}
