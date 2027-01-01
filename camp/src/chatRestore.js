// A user-initiated repair goes through the same authenticated, encrypted,
// revision-checked room as chat. Only linked clients can see the request or
// supply a page. No history is sent over the typing socket or personal sync.
import {inventory,missing,fetchRows,storeRows} from './chatArchive'
import {validThread,readChat} from './roomChat'

const roles=['host','guest','mobile']
const validId=id=>typeof id==='string'&&/^[0-9a-f]{32}$/.test(id)
const ids=list=>Array.isArray(list)&&list.length<=192&&list.every(validId)
export const validCursor=c=>c===null||Array.isArray(c)&&c.length===2&&Number.isSafeInteger(c[0])&&validId(c[1])
const active=r=>r&&roles.includes(r.by)&&Array.isArray(r.done)&&r.done.length<=2&&
 r.done.every(x=>roles.includes(x))&&Number.isFinite(r.until)&&r.until>Date.now()&&r.until<Date.now()+300000
const slot=s=>s.mobile?'mobile':s.side
const deadline=()=>Date.now()+90000
const chunk=80000
export function restoreFor(session,archive){
 const me=slot(session),secret=session.secret
 let requested=false,partial=null,status='',interrupted=false
 function begin(r){
  if(active(r)&&r.by!==me)throw Error('Another device is syncing history. Try again shortly.')
  if(active(r))throw Error('History sync in progress.')
  requested=true;interrupted=false;partial=null;status='Looking for linked devices…'
 }
 async function step(r){
  if(requested&&!active(r))return {by:me,done:[],until:deadline()}
  if(!active(r)){
   if(r?.by===me&&r.peer)failed()
   return r?null:undefined
  }
  if(r.by===me){
   if(!r.peer||!r.ids)return
   if(!roles.includes(r.peer)||!validCursor(r.next)||!ids(r.ids))return null
   if(r.want&&!r.rows)return
   const room=await archive.scope
   if(r.rows){
    if(!ids(r.want)||!Array.isArray(r.rows)||!r.rows.length||r.rows.length>32)return null
    let rows=r.rows
    if(r.split){
     const row=rows[0],offset=r.offset||0
     if(rows.length!==1||typeof row?.body!=='string'||row.body.length>chunk)return null
     if(offset&&(partial?.id!==row.id||partial.body.length!==offset)){
      // The requester restarted mid-photo. Ask for the first part again.
      return {...r,rows:null,offset:0,split:false,until:deadline()}
     }
     const body=(offset?partial.body:'')+row.body
     if(body.length>290000)return null
     if(r.split==='more'){
      partial={id:row.id,body}
      return {...r,rows:null,offset:body.length,split:false,until:deadline()}
     }
     rows=[{...row,body}]
    }
    if(!validThread(rows,m=>m&&validId(m.id)&&r.want.includes(m.id)&&['host','guest'].includes(m.by)))return null
    // Authenticate the complete sealed records before adding them. Never
    // overwrite a newer live reaction that arrived while a page was in flight.
    const absent=await missing(room,rows.map(m=>m.id))
    const fresh=rows.filter(m=>absent.includes(m.id))
    await Promise.all(fresh.map(m=>readChat(m,secret)))
    if(fresh.length)await storeRows(room,fresh)
   }
   const want=await missing(room,r.ids)
   if(want.length)return {...r,want,rows:null,offset:0,split:false,until:deadline()}
   const base={by:me,done:r.done,until:deadline()}
   if(r.next)return {...base,peer:r.peer,before:r.next}
   if(r.done.length)return null
   return {...base,done:[r.peer]}
  }
  if(r.done.includes(me)||r.peer&&r.peer!==me)return
  const room=await archive.scope
  if(!r.ids){
   if(!validCursor(r.before??null))return null
   const page=await inventory(room,r.before)
   return {...r,...page,peer:me,until:deadline()}
  }
  if(!r.want||r.rows)return
  if(!ids(r.want)||!r.want.length)return null
  const rows=[]
  let size=0,split=false
  for(const m of await fetchRows(room,r.want.slice(0,32))){
   if(size+m.body.length>chunk){
    if(rows.length)break
    const offset=r.offset||0
    if(!Number.isInteger(offset)||offset<0||offset>=m.body.length)return null
    split=offset+chunk<m.body.length?'more':'end'
    rows.push({...m,body:m.body.slice(offset,offset+chunk)})
    break
   }
   rows.push(m);size+=m.body.length
  }
  return rows.length?{...r,rows,split,until:deadline()}:null
 }
 function failed(){
  interrupted=true;status='Sync interrupted · check storage and retry'
  requested=false;partial=null
 }
 function observe(r,previous){
  if(previous?.by!==me||r?.by===me)return
  if(previous.peer)failed()
  else committed(r,previous)
 }
 function committed(r,previous){
  // A send (especially the opening notice) may already be in flight
  // when Sync is tapped. Its commit must not consume a new request.
  if(!r&&interrupted)return
  if(r?.by===me){
   requested=false
   status=r.peer?'Syncing saved messages…':r.done.length?'Checked one device · waiting for another':'Looking for linked devices…'
  }else if(previous?.by===me){
   status=previous?.done?.length||previous?.peer?'History checked · reopen Older':'No device replied · retry with both apps open'
   partial=null;requested=false
  }
 }
 return {begin,step,committed,observe,failed,get status(){return status}}
}
