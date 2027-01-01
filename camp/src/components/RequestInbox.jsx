import React,{useEffect,useRef,useState} from 'react'
import {ChevronDown,Inbox} from 'lucide-react'
import {readRequests,useDuo,setRequestDone} from '../duo'
import {requestKinds} from '../roomChat'
import './requestInbox.css'

export default function RequestInbox(){
 const d=useDuo()
 return d.paired&&d.side==='host'
  ? <InboxPanel key={d.roomVersion} version={d.roomVersion} requests={d.requests}/>
  : null
}

const empty=[]
function InboxPanel({version,requests=empty}){
 const shortcut=()=>location.hash==='#Camp/requests'
 const [expanded,expand]=useState(shortcut)
 const [done,filter]=useState(false)
 const [error,tell]=useState('')
 const [loaded,load]=useState(null)
 const toggle=useRef()
 useEffect(()=>{
  const open=()=>{if(shortcut()){expand(true);filter(false);toggle.current?.focus()}}
  open()
  window.addEventListener('hashchange',open)
  return ()=>window.removeEventListener('hashchange',open)
 },[])
 useEffect(()=>{
  if(!expanded){load(null);return}
  let current=true
  readRequests(version,requests).then(items=>{if(current)load({requests,items})})
  return ()=>{current=false}
 },[expanded,requests,version])
 const count=requests.filter(r=>!r.done).length
 const loading=loaded?.requests!==requests&&requests.length>0
 const unreadable=!loading&&loaded&&loaded.items.length!==requests.length
 const items=(loading?[]:loaded?.items||[]).filter(r=>r.done===done).sort((a,b)=>b.time-a.time)
 function update(id){
  try{setRequestDone(version,id,!done);tell('')}
  catch(e){tell(e.message)}
 }
 return <div className="requestInbox">
  <button ref={toggle} className="requestToggle" aria-label={`Request inbox ${count} open`} aria-expanded={expanded} onClick={()=>{if(expanded&&shortcut())history.replaceState(null,'','#Camp');expand(!expanded);filter(false);tell('')}}>
   <Inbox aria-hidden="true" size={22}/>Request inbox
   <span aria-live="polite">{count} open</span>
   <ChevronDown aria-hidden="true" size={18}/>
  </button>
  {expanded&&<section aria-label="Requests">
   <div className="requestFilters">
    <button aria-pressed={!done} onClick={()=>{filter(false);tell('')}}>Open</button>
    <button aria-pressed={done} onClick={()=>{filter(true);tell('')}}>Done</button>
   </div>
   {error&&<p role="alert">{error}</p>}
   {loading&&<p role="status">Opening requests…</p>}
   {unreadable&&<p role="alert">Some requests could not be read.</p>}
   {!loading&&!items.length&&<p role="status">{done?'No completed requests yet.':'No open requests. Type /request in Moonrise to send one.'}</p>}
   {items.map(r=><article key={r.id}>
    <strong>{requestKinds[r.kind]}</strong>
    <small>From <bdi>{r.by==='host'?'You':r.by==='guest'?'Guest':r.by}</bdi> · <time>{new Date(r.time).toLocaleString()}</time></small>
    <p dir="auto">{r.text}</p>
    <button onClick={()=>update(r.id)}>{done?'Reopen':'Resolve'}</button>
   </article>)}
  </section>}
 </div>
}
