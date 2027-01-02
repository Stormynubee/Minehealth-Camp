import React,{useEffect,useRef,useSyncExternalStore} from 'react'
import {phoneCallInbox} from './duo'
import {onNative,send} from './bridge'
import {mountCall} from './call'

let badgeText=''
const subscribers=new Set()
function subscribe(fn){
 subscribers.add(fn)
 return ()=>subscribers.delete(fn)
}
function setBadge(text){
 if(text===badgeText)return
 badgeText=text
 subscribers.forEach(fn=>fn())
}
export const useCallLabel=()=>useSyncExternalStore(subscribe,()=>badgeText)

export function startPhoneCall(mode){
 window.dispatchEvent(new CustomEvent('moon-call-start',{detail:mode}))
}

// This component lives above the conversation. Closing the chat or switching
// pages cannot tear down an active connection.
export function PhoneCall(){
 const cancel=useRef(),dialog=useRef(),root=useRef()
 const badge=useCallLabel()
 useEffect(()=>{
  let call,caption='',inbox
  const panel=dialog.current
  function view(open){
   if(open&&!panel.open)panel.showModal()
   else if(!open&&panel.open)panel.close()
   setBadge(open?'':caption)
   send('call-view',{open})
  }
  function close(){
   const old=call
   call=null;caption=''
   old?.dispose()
   view(false)
  }
  function minimize(){if(call)view(false)}
  cancel.current=minimize
  function start(mode){
   if(call){view(true);return}
   if(mode==='return')return
   inbox=phoneCallInbox()
   if(!inbox)return
   view(true)
   call=mountCall(root.current,{
    start:mode,minimize,close,
    active:(active,video)=>send('call-active',{active,video}),
    label:(text,muted)=>{
     caption=text+(muted?' · Mic off':'')
     if(!panel.open)setBadge(caption)
    },
    send:packet=>{
     const owner=call
     inbox.send(packet).catch(()=>{if(call&&owner===call)call.receive({type:'error'})})
    }
   })
  }
  function incoming(){
   const current=phoneCallInbox()
   if(call&&current!==inbox)close()
   if(!current)return
   if(!call&&current.ringing&&!document.hidden)start('incoming')
   if(call&&inbox===current)for(const p of current.poll())call.receive(p)
  }
  const open=e=>start(e.detail)
  const off=onNative(e=>{
   if(e.type==='call-end')close()
   if(e.type==='call-back'&&call)minimize()
  })
  window.addEventListener('moon-call-start',open)
  window.addEventListener('moon-call-packet',incoming)
  document.addEventListener('visibilitychange',incoming)
  window.addEventListener('pagehide',close)
  incoming()
  return ()=>{
   off();close()
   window.removeEventListener('moon-call-start',open)
   window.removeEventListener('moon-call-packet',incoming)
   document.removeEventListener('visibilitychange',incoming)
   window.removeEventListener('pagehide',close)
  }
 },[])
 return <>
  <dialog ref={dialog} className="moonCall" aria-label="Moonrise call" onCancel={e=>{e.preventDefault();cancel.current?.()}}><div ref={root}/></dialog>
  {badge&&<button className="callReturn" aria-label="Return to call" onClick={()=>startPhoneCall('return')}>● {badge} · Return</button>}
 </>
}
