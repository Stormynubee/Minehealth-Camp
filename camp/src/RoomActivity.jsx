import React,{useRef,useState} from 'react'
import {CircleUserRound,X} from 'lucide-react'
import {useDuo,setActivity,activities,activityText} from './duo'
import './roomActivity.css'

function description(entry){
 const text=activityText(entry)
 return !text?'No status':text+(entry.until?' · until '+new Date(entry.until).toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'}):'')
}

export default function RoomActivity({compact=false}){
 const d=useDuo(),dialog=useRef()
 const [label,choose]=useState(''),[minutes,setMinutes]=useState(120),[error,tell]=useState('')
 const blocked=d.guestPaused&&d.side==='guest'
 function save(value){
  try{setActivity(value,value?minutes:0);dialog.current.close()}
  catch(e){tell(e.message)}
 }
 const open=()=>{
  const current=activityText(d.mine)
  choose(blocked&&!activities.includes(current)?'':current)
  setMinutes(current&&!d.mine.until?0:120);tell('');dialog.current.showModal()
 }
 return <>
  {compact?<button aria-label="Room status" onClick={open}><CircleUserRound size={21}/></button>:
   <section className="activityStrip" aria-label="Room status">
    <div><small>Partner</small><b dir="auto">{description(d.partner)}</b></div>
    <div><small>You</small><b dir="auto">{description(d.mine)}</b></div>
    <button onClick={open}>Set status</button>
   </section>}
  <dialog ref={dialog} className="activityEditor" aria-label="Set room status" onCancel={e=>e.stopPropagation()}>
   <form onSubmit={e=>{e.preventDefault();save(label.trim())}}>
    <div className="activityTop"><strong>My status</strong><button type="button" aria-label="Close status" onClick={()=>dialog.current.close()}><X size={18}/></button></div>
    <small>Partner · {description(d.partner)}</small>
    <div className="activityChoices">{activities.map(value=><button key={value} type="button" aria-pressed={value===label} onClick={()=>choose(value)}>{value}</button>)}</div>
    {!blocked&&<input maxLength={60} aria-label="Custom status" autoComplete="off" placeholder="Or write your own…" value={label} onChange={e=>choose(e.target.value)}/>}
    <label>Clear after <select aria-label="Clear after" value={minutes} onChange={e=>setMinutes(Number(e.target.value))}>
     <option value="30">30 minutes</option><option value="60">1 hour</option><option value="120">2 hours</option><option value="240">4 hours</option><option value="0">Until cleared</option>
    </select></label>
    <small>Shared with your room. {d.online?'':'Offline · changes will sync when connected.'}</small>
    {error&&<small role="alert">{error}</small>}
    <div className="activityTop"><button type="button" onClick={()=>save('')}>Clear status</button><button disabled={!label.trim()} type="submit">Share status</button></div>
   </form>
  </dialog>
 </>
}
