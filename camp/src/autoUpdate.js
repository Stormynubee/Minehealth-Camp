import {get,flushWrites} from './store'
import {onNative,send,phone,win} from './bridge'
import {jointEnd} from './duo'

// Verified releases are staged by the host. Only the UI knows when a
// restart would interrupt a draft, a question, a timer or a pairing flow.
export function autoUpdate(service){
 if(!service)return
 let native,checking=false,last=Date.now(),nextRequest=0
 const edited=new WeakSet()
 const editor='textarea,[contenteditable="true"],input:not([type="checkbox"],[type="radio"],[type="range"],[type="button"])'
 function active(event){
  last=Date.now()
  if(event.type==='input'&&event.target.matches(editor))edited.add(event.target)
 }
 const events=['pointerdown','keydown','wheel','input','hashchange']
 events.forEach(name=>window.addEventListener(name,active,true))
 function idle(){
  const now=Date.now()
  if(now-last<30000||phone&&document.hidden)return false
  if(get('clock/current')?.end>now||get('local/calm')?.end>now||
     get('boardlive/sprint')?.end>now||jointEnd()>now)return false
  if(document.querySelector('dialog[open],[aria-modal="true"],.duel,.bQuestion,video,[aria-busy="true"]'))return false
  if(document.activeElement?.matches(editor))return false
  for(const field of document.querySelectorAll(editor)){
   if(edited.has(field)&&(field.isContentEditable?field.textContent:field.value))return false
  }
  return true
 }
 const off=onNative(event=>{
  if(event.type!=='native-status')return
  try{native=event.status||JSON.parse(event.text)}catch{native=null}
 })
 async function apply(){
  if(checking)return
  const pending=service.snapshot().pending
  const ready=native?.auto&&native.phase==='ready'&&native.target>native.current
  if(!(ready||pending)||!idle())return
  checking=true
  try{
   await flushWrites()
   if(!idle())return
   if(ready&&native?.phase==='ready'){
    if(Date.now()>=nextRequest){
     nextRequest=Date.now()+15000
     send('native-apply',{target:native.target})
    }
   }else if(pending&&!['checking','downloading','installing','confirm'].includes(native?.phase)){
    location.reload()
   }
  }finally{checking=false}
 }
 // Polling also recovers a ready event missed while the WebView was suspended.
 const poll=()=>{
  if(win||phone)send('native-status')
  apply()
 }
 const timer=setInterval(poll,5000)
 const unsubscribe=service.subscribe(apply)
 return ()=>{
  clearInterval(timer);off();unsubscribe()
  events.forEach(name=>window.removeEventListener(name,active,true))
 }
}
