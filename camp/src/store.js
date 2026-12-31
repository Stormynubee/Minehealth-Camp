import {useSyncExternalStore} from 'react'
import {validStudyTurn} from './battleStudy.js'
import syllabus from './boards.json'
export const uid=()=>Array.from(crypto.getRandomValues(new Uint8Array(16)),n=>n.toString(16).padStart(2,'0')).join('')
export const day=(offset=0)=>new Date(Date.now()+19800000+offset*86400000).toISOString().slice(0,10)
export const time=()=>new Date(Date.now()+19800000).toISOString().slice(11,16)
export const days=n=>Array.from({length:n},(_,i)=>day(i-n+1))
export const sum=(a,k)=>a.reduce((v,b)=>v+(Number(b[k])||0),0)
let db,records=Object.create(null),version=0,listeners=new Set(),writes=Promise.resolve()
export const flushWrites=()=>writes
const changed=()=>{version++;listeners.forEach(fn=>fn())}
export const observe=f=>{listeners.add(f);return ()=>listeners.delete(f)}
export const useData=()=>useSyncExternalStore(observe,()=>version)
export function init(){return new Promise((resolve,reject)=>{
 const op=indexedDB.open('minehealth.camp',1)
 op.onupgradeneeded=()=>op.result.createObjectStore('records')
 op.onerror=()=>reject(op.error)
 op.onsuccess=()=>{
  db=op.result
  const tx=db.transaction('records'),store=tx.objectStore('records')
  tx.onabort=()=>reject(tx.error||Error('Could not load records'))
  tx.oncomplete=()=>migrateBattle().then(resolve,reject)
  // Both requests use the same read transaction and key order. Bound temporary
  // arrays and avoid scheduling a separate browser callback for every row.
  function load(range){
   const keys=store.getAllKeys(range,512),values=store.getAll(range,512)
   values.onsuccess=()=>{
    const ids=keys.result
    for(let i=0;i<ids.length;i++)records[ids[i]]=values.result[i]
    if(ids.length===512)load(IDBKeyRange.lowerBound(ids[511],true))
   }
  }
  if(store.getAllKeys&&store.getAll)load()
  else{
   const c=store.openCursor()
   c.onsuccess=()=>{const row=c.result;if(row){records[row.key]=row.value;row.continue()}}
  }
 }
})}
// Publish cached views only after a successful write. Local preferences never
// change the encrypted snapshot, but still notify React as before.
const lists=new Map()
let tickCounts,sharedVersion=0,profileCache
export const syncVersion=()=>sharedVersion
function invalidate(k){
 for(let i=k.indexOf('/');i>=0;i=k.indexOf('/',i+1))lists.delete(k.slice(0,i))
 if(k.startsWith('tick/'))tickCounts=null
 if(!k.startsWith('local/'))sharedVersion++
}
export const get=(k,f=null)=>records[k]?.v??f
export function all(prefix){
 let rows=lists.get(prefix)
 if(!rows){
  rows=Object.keys(records).filter(k=>k.startsWith(prefix+'/')&&get(k)!==null)
   .sort((a,b)=>records[b].t-records[a].t).map(k=>get(k))
  if(lists.size<128)lists.set(prefix,rows)
 }
 return rows.slice() // Several callers sort or reverse the result.
}
export const snapshot=()=>({schema:'camp.2',records:Object.fromEntries(Object.entries(records).filter(([k])=>!k.startsWith('local/')))})
const validKey=k=>/^[a-z]+\/.{1,250}$/i.test(k)&&!k.startsWith('local/')
function commit(make){
 const run=()=>new Promise((ok,bad)=>{
 let pairs=make()
 if(!pairs.length){ok(0);return}
 const tx=db.transaction('records','readwrite'),s=tx.objectStore('records')
 tx.oncomplete=()=>{for(const [k,r] of pairs){records[k]=r;invalidate(k)}changed();ok(pairs.length)}
 tx.onabort=()=>bad(tx.error||Error('Storage full'))
 try{for(const [k,r] of pairs)s.put(r,k)}catch(e){tx.abort();bad(e)}
 })
 const p=writes.then(run);writes=p.catch(()=>{});return p
}
export const battleKey='battle/current'
async function migrateBattle(){
 const legacy=records['local/battle']
 if(!legacy?.v)return
 const changes=[['local/battle',null]]
 if(!records[battleKey])changes.push([battleKey,{generation:1,run:{...legacy.v,id:legacy.id,origin:legacy.t}}])
 await batch(changes)
}
// Check inside the write queue so a pending import cannot be overwritten by a stale click.
export const batch=(entries,expectedBattle,expectedPlan)=>commit(()=>{
 if(expectedPlan!==undefined&&get('config/studyPlan')!==expectedPlan)return []
 if(expectedBattle!==undefined&&get(battleKey)!==expectedBattle)return []
 const now=Date.now()
 const stamp=k=>Math.max(now,(records[k]?.t||0)+1)
 const shared=expectedBattle===undefined?null:{id:uid(),t:Math.max(...entries.map(([k])=>stamp(k)))}
 return entries.map(([k,v])=>[k,{v,...(shared||{t:stamp(k),id:uid()})}])
})
export const put=(k,v)=>batch([[k,v]])
// Compute the next value inside the write queue so rapid clicks compose.
export const update=(k,fn,extra=[])=>commit(()=>{
 const now=Date.now(),stamp=key=>Math.max(now,(records[key]?.t||0)+1)
 return [[k,{v:fn(get(k)),t:stamp(k),id:uid()}],...extra.map(([key,v])=>[key,{v,t:stamp(key),id:uid()}])]
})
export function merge(data){
 if(data?.schema!=='camp.2'||typeof data.records!=='object'||!data.records)throw Error('Wrong backup format')
 const pairs=Object.entries(data.records)
 for(const [k,r] of pairs)if(!validKey(k)||!Number.isSafeInteger(r?.t)||r.t>Date.now()+86400000||typeof r.id!=='string'||r.v===undefined)throw Error('Invalid record or device clock')
 return commit(()=>pairs.filter(([k,r])=>{
  const prev=records[k]
  if(k===battleKey){
   const {generation,run}=r.v||{}
   if(!Number.isSafeInteger(generation)||generation<1||!(run===null||
     (typeof run?.id==='string'&&Number.isSafeInteger(run.origin)&&Number.isSafeInteger(run.turn)&&run.turn>0&&
      Number.isInteger(run.stage)&&run.stage>=0&&run.stage<4&&
      (run.study?validStudyTurn(run):Array.isArray(run.order)&&Array.isArray(run.q?.choices)&&
       run.order.length===4&&run.q.choices.length===4))))throw Error('Invalid battle')
   const old=prev?.v
   if(generation!==old?.generation)return generation>(old?.generation||0)
   // Starting, retrying and closing increment generation. Within a fight,
   // later turns beat stale saves even when the device clocks disagree.
   if(run&&old.run){
    if(run.id!==old.run.id){
     if(run.origin!==old.run.origin)return run.origin>old.run.origin
     return run.id>old.run.id
    }
    if(run.turn!==old.run.turn)return run.turn>old.run.turn
    if(!!run.result!==!!old.run.result)return !!run.result
    if(!!run.revealed!==!!old.run.revealed)return !!run.revealed
   }
  }
  if(k==='pet/journey'){
   if(!Number.isSafeInteger(r.v?.serial)||r.v.serial<1||!['pc','phone'].includes(r.v.to)||typeof r.v.id!=='string')throw Error('Invalid journey')
   if(prev?.v?.serial!==r.v.serial)return r.v.serial>(prev?.v?.serial||0)
  }
  return !prev||r.t>prev.t||r.t===prev.t&&r.id>prev.id
 }))
}
export const add=(type,data)=>{const id=uid();return put(type+'/'+id,{...data,id,date:day(),created_at:day()+'T'+time()})}
export const habitDefaults=[['walk','Take a walk'],['meditation','Meditation'],['sunlight','Time outside'],['tidy','Reset my desk']]
export const habits=()=>get('config/habits',habitDefaults)
export function waterTimes(){
 const w=get('config/water');if(!w?.on)return []
 if(Number.isInteger(w.count)&&w.count>0&&w.count<=13)return Array.from({length:w.count},(_,i)=>{
  const minutes=8*60+Math.round(i*720/Math.max(1,w.count-1))
  return {id:'water-count-'+i,time:[Math.floor(minutes/60),minutes%60].map(n=>String(n).padStart(2,'0')).join(':'),kind:'water',name:'Water break'}
 })
 let rows=[];for(let h=w.from;h<=w.until&&rows.length<24;h+=w.interval)rows.push({id:'water-'+h,time:String(h).padStart(2,'0')+':00',kind:'water',name:'Water break'})
 return rows
}
export const alarms=()=>[...all('alarm'),...waterTimes(),...all('med').map(m=>({...m,kind:'med',name:'Medication reminder'}))].filter(x=>x.on!==false&&/^([01]\d|2[0-3]):[0-5]\d$/.test(x.time)).sort((a,b)=>a.time.localeCompare(b.time))
export function checks(d){
 if(!tickCounts){
  tickCounts=new Map()
  for(const k of Object.keys(records)){
   if(!k.startsWith('tick/')||!get(k))continue
   const end=k.indexOf('/',5)
   if(end<0)continue
   const date=k.slice(5,end)
   tickCounts.set(date,(tickCounts.get(date)||0)+1)
  }
 }
 return tickCounts.get(d)||0
}
export function profile(){
 const today=day()
 if(profileCache?.version===sharedVersion&&profileCache.today===today)return {...profileCache.value}
 const xp=Math.max(0,50*all('victory').length+sum(all('task').filter(t=>t.completed),'xp')+all('tick').filter(Boolean).length*10+sum(all('focus'),'duration_mins')+2*sum(all('calm'),'duration_mins')+all('ideas').length*25+sum(all('career'),'xp')+all('topic').reduce((s,t)=>s+(t.status===3?30:0)+10*(t.revisions||0),0)+sum(all('distraction'),'xp_penalty'))
 const dates=new Set([...all('focus'),...all('calm'),...all('career'),...all('ideas'),...all('task').filter(t=>t.completed)].map(t=>t.date))
 let streak=0;for(let i=dates.has(day())||checks(day())?0:1;i<3650&&(dates.has(day(-i))||checks(day(-i)));i++)streak++
 const value={...get('config/profile',{}),level:1+Math.floor(xp/500),total_xp:xp,streak}
 profileCache={version:sharedVersion,today,value}
 return {...value}
}
export function topics(){
 let out={},total=0,done=0,mastered=0
 for(let t of syllabus){let x={...t,status:0,...get('topic/'+t.id,{})};((out[t.subject]??={})[t.class]??=[]).push(x);total++;done+=x.status>=2;mastered+=x.status===3}
 return {syllabus:out,total,done,mastered}
}
export const minToday=()=>{const today=day();return sum(all('focus').filter(x=>x.date===today),'duration_mins')}
export function tick(id){let k='tick/'+day()+'/'+id;return put(k,!get(k))}
export const checked=id=>!!get('tick/'+day()+'/'+id)
export function importOld(d){
 if(!Array.isArray(d.tasks)||!Array.isArray(d.profile))throw Error('Choose a Minehealth data export')
 const entries=[]
 const insert=(k,v)=>{if(validKey(k)&&!records[k])entries.push([k,v])}
 for(let [from,to] of Object.entries({tasks:'task',meds:'med',acne_log:'skin',pomodoro:'focus',career:'career',meditation:'calm',distractions:'distraction',ideas_log:'ideas',daily_goals:'goals',jee_progress:'topic'})){
 for(let x of d[from]||[]){const id=from==='jee_progress'?x.topic_id:from==='ideas_log'||from==='daily_goals'?x.date:x.id||uid()
 if(!id||typeof x!=='object')continue
 if(to==='topic'){x.status=Math.max(0,Math.min(3,Math.round(+x.status)||0));x.revisions=Math.max(0,Math.round(+x.revisions)||0)}
 if(to==='med'&&typeof x.time!=='string')continue
 let {user_id,_id,...v}=x;insert(to+'/'+id,{...v,id,...(to==='med'?{on:false}:{})})}}
 for(let x of d.habits||[])insert('tick/'+x.date+'/'+x.habit,!!x.done)
 for(let x of d.meds_taken||[])insert('tick/'+x.date+'/med-'+x.med_id,true)
 if(d.profile[0])insert('config/profile',{name:String(d.profile[0].name||''),linkedin_url:String(d.profile[0].linkedin_url||'')})
 return batch(entries)
}
