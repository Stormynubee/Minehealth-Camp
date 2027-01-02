import React,{useEffect,useRef,useState} from 'react'
import {onNative,send} from './bridge'
import {mountBreathe} from './breatheScene'

const seenKey='camp.breathe.seen'
const quietKey='camp.breathe.quietUntil'

// Mounted above Camp so a partner can invite a phone without opening its chat.
// Remember dismissal across reloads and the second copy from regular Room sync.
export default function Breathe({session}){
 const [shown,show]=useState(null)
 const last=useRef()
 useEffect(()=>{
  if(!session){show(null);return}
  function present(){
   if(document.hidden||last.current===session.id||Date.now()-session.start>=18000)return
   last.current=session.id
   try{
    if(localStorage.getItem(seenKey)===session.id)return
    localStorage.setItem(seenKey,session.id)
    if(session.remote&&Number(localStorage.getItem(quietKey))>Date.now())return
   }catch{}
   show(current=>current||session)
  }
  present()
  document.addEventListener('visibilitychange',present)
  return ()=>document.removeEventListener('visibilitychange',present)
 },[session])
 return shown?<PauseScreen session={shown} onDismiss={()=>show(null)}/>:null
}

function PauseScreen({session,onDismiss}){
 const panel=useRef()
 const scene=useRef()
 useEffect(()=>{
  const dialog=panel.current
  const close=()=>dialog.close()
  function quiet(){
   try{localStorage.setItem(quietKey,String(Date.now()+3600000))}catch{}
  }
  dialog.showModal()
  send('breathe-view',{open:true})
  const dispose=mountBreathe(scene.current,{...session,close,quiet})
  const off=onNative(event=>{
   if(event.type==='breathe-close'||event.type==='chat-close'){
    const menu=scene.current.shadowRoot?.querySelector('dialog[open]')
    if(menu)menu.close()
    else close()
   }
  })
  const hide=()=>{if(document.hidden)close()}
  document.addEventListener('visibilitychange',hide)
  return ()=>{
   document.removeEventListener('visibilitychange',hide)
   off()
   dispose()
   dialog.close()
   send('breathe-view',{open:false})
  }
 },[session])
 return <dialog ref={panel} className="moonBreathe" aria-label="Moonrise breathing pause" onClose={onDismiss}>
  <div ref={scene}/>
 </dialog>
}
