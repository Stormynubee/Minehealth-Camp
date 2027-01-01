import React,{useRef,useState} from 'react'
import {day,get,put,uid,useData} from '../store'
import {studyPlan} from '../studyPlan'
import {toast} from 'sonner'
import {Check,NotebookPen} from 'lucide-react'

export const lengths=[25,45,60,90,120]

function currentBlock(){
 const today=studyPlan().find(d=>d.date===day())
 const minute=(Date.now()/60000+330)%1440
 const block=today?.entries.find(b=>b.start<=minute&&minute<b.end)
 if(block?.kind!=='study'||(!today.edited&&block.id.startsWith('example-'))||get('plan/'+block.id))return
 const minutes=lengths.filter(m=>m<=block.end-minute).at(-1)
 const subject=block.name.trim().slice(0,180)
 if(minutes&&subject)return {minutes,subject,id:block.id}
}

export function PlannedStart({start}){
 const block=currentBlock()
 if(!block)return null
 function begin(){
  const latest=currentBlock(),timer=get('clock/current')
  if(timer?.id||timer?.subject?.trim()||latest?.id!==block.id||latest.minutes!==block.minutes)return
  start({subject:latest.subject,minutes:latest.minutes,left:latest.minutes*60000})
 }
 return <button className="linkBtn" style={{maxWidth:'100%',whiteSpace:'normal',overflowWrap:'anywhere'}} onClick={begin}>
  Start {block.minutes}m · {block.subject}
 </button>
}

const key='local/focusLater'
export function ForLater({active,rest}){
 useData()
 const dialog=useRef(),[draft,setDraft]=useState(''),[busy,setBusy]=useState(false)
 const notes=get(key,[])
 if((!active||rest)&&!notes.length&&!draft)return null
 async function update(change,close=false){
  setBusy(true)
  try{
   await put(key,change(get(key,[])))
   if(close){
    setDraft('')
    dialog.current?.close()
    toast('Saved for your break.')
   }
  }catch{toast.error('Could not update your list. Try again.')}
  finally{setBusy(false)}
 }
 const capture=active&&!rest
 return <>
  <button className="linkBtn" onClick={()=>dialog.current.showModal()}>
   <NotebookPen size={16}/>{capture?'Save a thought':'For later'}{notes.length?' · '+notes.length:''}
  </button>
  <dialog ref={dialog} aria-label="For later" style={{background:'var(--bg-2)',border:'1px solid var(--edge)',borderRadius:18,padding:18,width:'min(92vw,390px)',maxHeight:'80dvh',overflow:'auto',textAlign:'left'}}>
   <header className="row"><strong className="grow">For later</strong><button onClick={()=>dialog.current.close()}>Back to timer</button></header>
   <small>Only on this device · Review on your break</small>
   {(capture||draft)&&<form onSubmit={e=>{
    e.preventDefault()
    const text=draft.trim()
    if(text&&!busy)update(rows=>[{id:uid(),text},...rows],true)
   }}>
    <input autoFocus aria-label="Thought for later" placeholder="On my next break, I’ll…" maxLength={240} value={draft} disabled={busy} onChange={e=>setDraft(e.target.value)}/>
    <button className="primary" disabled={!draft.trim()||busy}>Save &amp; return</button>
   </form>}
   {notes.map(note=><div className="line" key={note.id}>
    <span className="grow" style={{overflowWrap:'anywhere'}}>{note.text}</span>
    <button aria-label={'Clear '+note.text} disabled={busy} onClick={()=>update(rows=>rows.filter(n=>n.id!==note.id))}><Check size={16}/></button>
   </div>)}
  </dialog>
 </>
}
