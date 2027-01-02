import {get,flushWrites} from './store'
import {onNative,send,phone,win} from './bridge'
import {jointEnd} from './duo'

export function version(build){
 return build>=30700&&build<30800?'3.7.'+(build-30700):'Build '+build
}

export function reviewUpdate(){
 window.dispatchEvent(new Event('camp-review-update'))
}

// The web client knows about drafts and sessions. Only the loader and the
// host can stage a verified release and switch to the exact requested build.
export function autoUpdate(service,show){
 if(!service&&!win&&!phone)return
 let native,checking=false,last=Date.now(),nextRequest=0,manual=false
 let previous='',deferred='',resumeAt=0,closed=false,cancelled=0,retry=false
 const edited=new WeakSet()
 const editor='textarea,[contenteditable="true"],input:not([type="checkbox"],[type="radio"],[type="range"],[type="button"])'
 function active(event){
  last=Date.now()
  if(event.type==='input'&&event.target.matches(editor))edited.add(event.target)
  if(event.type==='hashchange'){manual=false;cancelled++;refresh()}
 }
 const events=['pointerdown','keydown','wheel','input','hashchange']
 events.forEach(name=>window.addEventListener(name,active,true))
 function blocked(){
  const now=Date.now()
  if(phone&&(document.hidden||document.querySelector('.callReturn')))return true
  if(get('clock/current')?.end>now||get('local/calm')?.end>now||
     get('boardlive/sprint')?.end>now||jointEnd()>now)return true
  // Our own confirmation must not prevent a scheduled idle update.
  if(document.querySelector('dialog[open]:not(.updatePrompt),[aria-modal="true"]:not(.updatePrompt),.duel,.pagePCM article,.bQuestion,.pQuestion,video,[aria-busy="true"]'))return true
  if(document.activeElement?.matches(editor))return true
  for(const field of document.querySelectorAll(editor)){
   if(edited.has(field)&&(field.isContentEditable?field.textContent:field.value))return true
  }
  return false
 }
 function offer(){
  const {revision,pending}=service?.snapshot()||{}
  const {phase,current,target,auto,manual:install}=native||{}
  if(target>current&&['downloading','ready','permission','postponed'].includes(phase)){
   return {id:'native-'+target,current,target,phase,auto:auto&&phase==='ready',
    command:phone&&install?'native-install':auto?'native-apply':null}
  }
  if(pending>revision&&!['checking','installing','confirm','installed'].includes(phase))
   return {id:'web-'+pending,current:revision,target:pending,phase:'ready',auto:true,command:'reload'}
 }
 function later(id){
  manual=false
  cancelled++
  deferred=id
  resumeAt=Date.now()+600000
  refresh()
 }
 function allowed(id,explicit){
  const update=offer()
  if(closed||!update||update.id!==id||blocked()||update.phase==='downloading')return false
  if(explicit)return !!update.command
  return update.auto&&Date.now()-last>=30000&&(id!==deferred||Date.now()>=resumeAt)
 }
 async function apply(id,explicit){
  if(checking||!allowed(id,explicit)||Date.now()<nextRequest)return
  const token=cancelled
  checking=true
  try{
   await flushWrites()
   if(cancelled!==token||!allowed(id,explicit))return
   const {target,command}=offer()
   if(command==='reload')return location.reload()
   retry=false
   nextRequest=Date.now()+(explicit?5000:15000)
   send(explicit?command:'native-apply',{target,explicit})
  }finally{checking=false;render()}
 }
 function render(){
  const update=offer()
  if(!update){manual=false;show(null);return}
  const {id}=update,unsafe=blocked()
  show({...update,manual,retry,hidden:!manual&&(deferred===id||unsafe||document.hidden),
   blocked:unsafe,applying:checking||Date.now()<nextRequest,
   later:()=>later(id),apply:()=>apply(id,true)})
 }
 function refresh(){
  const update=offer()
  // Give someone already idle on the home screen time to read the notice.
  if(update&&update.id!==previous){previous=update.id;last=Date.now();nextRequest=0;retry=false}
  render()
  if(update)apply(update.id,false)
 }
 const off=onNative(event=>{
  if(event.type==='native-retry'){retry=true;nextRequest=0;render();return}
  if(event.type!=='native-status')return
  try{native=event.status||JSON.parse(event.text)}catch{native=null}
  refresh()
 })
 function review(){manual=true;refresh()}
 window.addEventListener('camp-review-update',review)
 // Status reads are local. Older embedded loaders lack a short timer, so
 // use their public check method without starting a second download.
 let lastWebCheck=Date.now()
 const poll=()=>{
  if(win||phone)send('native-status')
  if(service&&!service.interval&&!document.hidden&&!service.snapshot().pending&&Date.now()-lastWebCheck>=30000){
   lastWebCheck=Date.now()
   service.check?.()
  }
  refresh()
 }
 const timer=service&&setInterval(poll,3000)
 const unsubscribe=service?.subscribe(refresh)
 document.addEventListener('visibilitychange',poll)
 poll()
 return ()=>{
  closed=true
  clearInterval(timer);off();unsubscribe?.()
  document.removeEventListener('visibilitychange',poll)
  window.removeEventListener('camp-review-update',review)
  events.forEach(name=>window.removeEventListener(name,active,true))
 }
}
