import React,{useEffect,useRef,useState} from 'react'
import {Send,SmilePlus,X} from 'lucide-react'
import {toast} from 'sonner'
import {useDuo,change,meowLeft} from './duo'
import {get} from './store'
import {onNative} from './bridge'
import {emotes,emoteFor,validCoat} from './emoteCatalog'
import Item from './Items'
import './emotes.css'

function Miso({e,coat,small=false}){
 return <span className={'misoStamp '+(small?'stampMini':'')} data-move={e.motion} aria-hidden="true">
  <span className="stampActor"><i className="sprite" style={{backgroundImage:'url(cat'+coat+'.png)',backgroundPositionY:e.pose*12.5+'%'}}/></span>
  <span className="stampCharm"><Item name={e.icon} size={small?16:24}/></span>
 </span>
}

export function EmoteCard({m,mine,pending}){
 const e=emoteFor(m.emote)
 const [replay,again]=useState(0)
 return <div className="stampMessage">
  <button type="button" aria-label={'Replay '+e.label} title="Play again" onClick={()=>again(n=>n+1)}>
   <Miso key={replay} e={e} coat={m.coat}/>
   <span><strong>{e.label}</strong><small>{e.caption}</small></span>
  </button>
  {mine?<small>{pending?'Queued':'Sent'}</small>:<button className="textbtn" onClick={()=>openEmotes(e.id)}>Reply with an emote</button>}
 </div>
}

function openEmotes(id){window.dispatchEvent(new CustomEvent('miso-emotes',{detail:id}))}
export function EmoteButton({initial,den=false}){
 return <button type="button" className={'stampOpen'+(den?' denEmotes':'')} onClick={()=>openEmotes(initial)}>
  <SmilePlus size={18}/>{den?'More emotes':'Emotes'}
 </button>
}

export function EmoteDesk({d,quiet}){
const dialog=useRef(null),last=useRef(),lock=useRef(false)
const [pick,choose]=useState(emotes[0]),[take,replay]=useState(0),[arrival,setArrival]=useState(null)
const [,tick]=useState(0)
const coat=get('config/coat',0)
const [wasPaired,setWasPaired]=useState(false)
const wait=pick.id==='meow'?meowLeft():0
const leftText=ms=>{const s=Math.ceil(ms/1000);return Math.floor(s/60)+':'+String(s%60).padStart(2,'0')}
useEffect(()=>{
 if(pick.id!=='meow')return
 const t=setInterval(()=>tick(n=>n+1),1000)
 return()=>clearInterval(t)
},[pick])
function preview(e){choose(e);replay(n=>n+1)}
 useEffect(()=>{
  const show=id=>{
   if(dialog.current.open)return
   preview(emoteFor(id)||emotes[0])
   setWasPaired(!!d.paired)
   dialog.current.showModal()
   dialog.current.scrollTop=0
  }
  const open=ev=>show(ev.detail)
  const off=onNative(ev=>{if(ev.type==='emotes')show()})
  window.addEventListener('miso-emotes',open)
  return()=>{off();window.removeEventListener('miso-emotes',open)}
 },[d.paired])
 useEffect(()=>{
  if(!d.paired&&wasPaired)dialog.current.close()
  if(!d.paired||quiet||d.muted)setArrival(null)
 },[d.paired,wasPaired,quiet,d.muted])
 // A refresh, a history clear or a return from quiet focus must not replay old alerts.
 useEffect(()=>{
  const before=last.current
  last.current=new Set(d.messages.map(m=>m.id))
  if(!before||!d.paired||quiet||d.muted||document.hidden||dialog.current.open)return
  const m=d.messages.filter(x=>x.by!==d.side&&!before.has(x.id)&&emoteFor(x.emote)).at(-1)
  if(!m||Math.abs(Date.now()-m.time)>90000)return
  setArrival(m)
 },[d.messages,d.side,d.paired,d.muted,quiet])
 useEffect(()=>{
  if(!arrival)return
  const timer=setTimeout(()=>setArrival(null),4900)
  return()=>clearTimeout(timer)
 },[arrival])
 function sendPick(){
  if(lock.current||!d.paired)return
  try{
   lock.current=true
   change('emote',{id:pick.id,coat:validCoat(coat)?coat:0})
   dialog.current.close()
   toast(d.online?pick.label+' added to Together':pick.label+' queued for reconnect')
  }catch(err){toast.error(err.message)}
  finally{lock.current=false}
 }
 return <>
  {arrival&&d.paired&&!quiet&&!d.muted&&<aside className="stampArrival" role="status">
   <Miso key={arrival.id} e={emoteFor(arrival.emote)} coat={arrival.coat}/>
   <div><small>From your teammate</small><strong>{emoteFor(arrival.emote).caption}</strong>
    <button className="textbtn" onClick={()=>{openEmotes(arrival.emote);setArrival(null)}}>Reply with an emote</button></div>
   <button className="flat" aria-label="Dismiss emote" onClick={()=>setArrival(null)}><X size={16}/></button>
  </aside>}
  <dialog ref={dialog} className="stampBook" aria-labelledby="stampTitle" onClick={ev=>{if(ev.target===dialog.current)dialog.current.close()}}>
   <div>
    <header><h2 id="stampTitle">Miso emotes</h2><button className="flat" onClick={()=>dialog.current.close()} aria-label="Close emotes"><X size={20}/></button></header>
    <div className="stampStage">
     <Miso key={take} e={pick} coat={validCoat(coat)?coat:0}/>
     <div aria-live="polite"><small>PRIVATE PREVIEW</small><b>{pick.label}</b><span>{pick.caption}</span></div>
    </div>
    <div className="stampChoices" role="group" aria-label="Choose a Miso emote">
     {emotes.map(e=><button key={e.id} aria-pressed={pick.id===e.id} onClick={()=>preview(e)}>
      <Miso small e={e} coat={validCoat(coat)?coat:0}/><span>{e.label}</span>
     </button>)}
    </div>
    <footer>
     <small>{wait>0?'Meow is resting for '+leftText(wait)+'.':!d.paired?'Pair in Together to send emotes.':!d.online?'Offline. Emotes will wait for a connection.':quiet?'Quiet focus is on. Your teammate can see this after the round.':'Only your teammate can see what you send.'}</small>
     {d.paired?<button className="primary" disabled={pick.id==='meow'&&wait>0} onClick={sendPick}><Send size={16}/>Send to partner</button>:
      <button className="primary" onClick={()=>{dialog.current.close();location.hash='Together'}}>Open Together</button>}
    </footer>
   </div>
  </dialog>
 </>
}
