// This database is outside personal Camp sync and backups. Only committed chat
// rows enter it. A room handle, its secret and plaintext never go into the DB.
import {sealChat,thread} from './roomChat'

// Fixed UTC instant, shared by every device. Use the original sent time,
// including after an offline replay, history repair or reinstall.
export const historyStart=1798788937212
export const recentMessage=m=>m.time>=historyStart

let opening
function database(){
 if(!opening)opening=new Promise((resolve,reject)=>{
  const req=indexedDB.open('camp.moonrise',1)
  req.onupgradeneeded=()=>{
   const rows=req.result.createObjectStore('messages',{keyPath:['room','id']})
   rows.createIndex('timeline',['room','time','id'],{unique:true})
  }
  req.onsuccess=()=>{
   const db=req.result
   db.onversionchange=()=>{db.close();opening=null}
   db.onclose=()=>{opening=null}
   resolve(db)
  }
  req.onerror=()=>reject(req.error)
 }).catch(err=>{opening=null;throw err})
 return opening
}
async function transaction(mode,run){
 const db=await database()
 return new Promise((resolve,reject)=>{
  const tx=db.transaction('messages',mode)
  tx.onabort=()=>reject(tx.error||Error('Archive unavailable'))
  const result=run(tx.objectStore('messages'))
  tx.oncomplete=()=>resolve(result)
 })
}
export function storeRows(room,rows){
 return transaction('readwrite',store=>{
  for(const {id,by,time,body,hostReaction,guestReaction,moonpeek} of rows)
   store.put({room,id,by,time,body,hostReaction,guestReaction,moonpeek})
 })
}
export function archiveFor(secret,digest){
 const scope=digest('moonrise/archive/v1:'+secret)
 let recent=new Map(),last,writing=Promise.resolve()
 async function persist(data){
  if(data===last)return
  const room=await scope,rows=thread(data)
  const changed=rows.filter(m=>{
   const old=recent.get(m.id)
   return !old||!m.body||old.body!==m.body||old.by!==m.by||old.time!==m.time||
    old.hostReaction!==m.hostReaction||old.guestReaction!==m.guestReaction||old.moonpeek!==m.moonpeek
  })
  if(changed.length){
   const sealed=await Promise.all(changed.map(m=>m.body?m:sealChat(m,secret)))
   await storeRows(room,sealed)
  }
  recent=new Map(rows.map(m=>[m.id,m]))
  last=data
 }
 return {scope,save(data){
  // A page request can race a refresh. Keep writes in revision order.
  if(last===data)return Promise.resolve()
  writing=writing.catch(()=>{}).then(()=>persist(data))
  return writing
 }}
}
function timeline(room,before){
 return IDBKeyRange.bound([room],before?[room,...before]:[room,[]],false,true)
}
export function savedPage(room,before,skip,earlier=false){
 // Partition the index itself. Even a stale cursor cannot cross the boundary.
 const edge=[room,historyStart]
 const lower=earlier?[room]:edge
 const upper=before?[room,...before]:earlier?edge:[room,[]]
 if(before&&(before[0]<historyStart)!==earlier)throw Error('Wrong history cursor')
 const range=IDBKeyRange.bound(lower,upper,false,true)
 return transaction('readonly',store=>{
  const page={rows:[],next:null}
  let size=0
  const request=store.index('timeline').openCursor(range,'prev')
  request.onsuccess=()=>{
   const cursor=request.result
   if(!cursor)return
   const row=cursor.value
   if(!skip.has(row.id)){
    size+=row.body.length
    // Keep even a page of photos small enough for the desktop mailbox.
    if(page.rows.length>=40||size>560000){
     const last=page.rows.at(-1)
     page.next=[last.time,last.id]
     return
    }
    page.rows.push(row)
   }
   cursor.continue()
  }
  return page
 })
}
// Compare just keys before transferring missed photos between linked devices.
export function inventory(room,before){
 return transaction('readonly',store=>{
  const page={ids:[],next:null}
  const request=store.index('timeline').openKeyCursor(timeline(room,before),'prev')
  request.onsuccess=()=>{
   const cursor=request.result
   if(!cursor)return
   page.ids.push(cursor.key[2])
   if(page.ids.length===192)page.next=cursor.key.slice(1)
   else cursor.continue()
  }
  return page
 })
}
export function missing(room,ids){
 return transaction('readonly',store=>{
  const absent=[]
  for(const id of ids){
   const req=store.getKey([room,id])
   req.onsuccess=()=>{if(!req.result)absent.push(id)}
  }
  return absent
 })
}
export function fetchRows(room,ids){
 return transaction('readonly',store=>{
  const rows=[]
  for(const id of ids){
   const req=store.get([room,id])
   req.onsuccess=()=>{
    if(!req.result)return
    const {room:scope,...row}=req.result
    rows.push(row)
   }
  }
  return rows
 })
}
