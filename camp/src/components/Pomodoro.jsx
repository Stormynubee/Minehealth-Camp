import {ForLater,PlannedStart,lengths} from './FocusAids'
import React,{useState,useRef,useEffect} from 'react'
import {get,put,batch,day,uid} from '../store'
import {lectureNow} from '../lectures'
import {celebrate} from '../daily'
import {toast} from 'sonner'
import {send,phone,status} from '../bridge'
import {Grove,SeedPicker,GuardPanel} from '../Grove'
import {Pet,Motes} from '../Scene'
import {Pause,Play,RotateCcw,Maximize2,X} from 'lucide-react'
export function useTick(){let [,s]=useState(0);useEffect(()=>{let t=setInterval(()=>s(Date.now()),1000);return()=>clearInterval(t)},[])}
const initial={minutes:90,phase:'focus',end:0,left:5400000}
export function TimerDriver(){
 useTick()
 const processing=useRef(false)
 useEffect(()=>{let t=get('clock/current')
 if(processing.current||!t?.end||t.end>Date.now())return
 let rest=t.phase==='focus',end=t.end+1200000
 let changes=[['clock/current',rest&&end>Date.now()?{...t,phase:'rest',end,left:1200000}:{...initial,minutes:t.minutes,left:t.minutes*60000}]]
 if(rest)changes.push(['focus/'+t.id,{id:t.id,date:new Date(t.end+19800000).toISOString().slice(0,10),tree:t.tree??0,subject:t.subject||'Study',duration_mins:t.minutes}])
 processing.current=true;batch(changes).then(()=>{if(rest)celebrate('Tree grown. Time to rest!',t.minutes);else toast('Break complete.');if(!phone||!status().notify)send('chime')}).finally(()=>processing.current=false)
 })
 return null
}
export const stamp=left=>{const n=Math.max(0,Math.ceil(left/1000));return String(Math.floor(n/60)).padStart(2,'0')+':'+String(n%60).padStart(2,'0')}
export const remaining=t=>t.end?Math.max(0,t.end-Date.now()):t.left
export default function Pomodoro(){
 useTick();const ref=useRef(),t=get('clock/current',lectureNow()?{...initial,minutes:120,left:7200000}:initial),left=remaining(t),rest=t.phase==='rest'
 let save=x=>put('clock/current',x),reset=m=>{if(t.id&&!confirm('Reset this timer? The unfinished round will not count.'))return;save({...initial,left:m*60000,minutes:m,subject:t.subject})}
 let play=(plan)=>{
  if(phone&&!t.end&&!status().notify&&!get('local/askedFocus')){put('local/askedFocus',true);send('notify')}
  save({...t,...plan,tree:t.id?t.tree:get('config/seed',0),id:t.id||uid(),left:plan?.left??left,end:t.end?0:Date.now()+(plan?.left??left)})
 }
 const face=<><small>{rest?'Personal break':'Personal focus'}</small><b className="digits">{stamp(left)}</b><div className="track"><i style={{width:Math.max(0,100-100*left/((rest?20:t.minutes)*60000))+'%'}}/></div></>
 const controls=<div className="row center controls"><button data-feedback="focus" className="primary" onClick={()=>play()}>{t.end?<Pause size={17}/>:<Play fill="currentColor" size={16}/>}{t.end?'Pause':t.id?'Resume':'Start'}</button><button title="Reset timer" aria-label="Reset timer" onClick={()=>reset(t.minutes)}><RotateCcw size={17}/></button></div>
 const forest=<Grove progress={rest?1:Math.max(0,1-left/(t.minutes*60000))} kind={t.id?t.tree??0:get('config/seed',0)} running={!!t.id} rest={rest}/>
 return <div className="timer">{forest}{!t.id&&<SeedPicker/>}{face}
 <div className="row center lengths">{lengths.map(m=><button className={!rest&&t.minutes===m?'chosen':''} disabled={!!t.end} key={m} onClick={()=>reset(m)}>{m}m</button>)}</div>
 <input maxLength={180} aria-label="Focus target" placeholder="One task to finish" value={t.subject||''} onChange={e=>save({...t,subject:e.target.value})}/>
 {controls}
 {!t.id&&!t.subject?.trim()&&<PlannedStart start={play}/>}
 <ForLater active={!!t.id} rest={rest}/>
 {lectureNow()?<a href="#Camp" className="linkBtn">Today’s lesson →</a>:!rest&&<a href="#Practice" className="linkBtn"><Play size={15}/>Study one question</a>}
 <button className="linkBtn" onClick={()=>ref.current.showModal()}><Maximize2 size={16}/>Enter focus room</button>
 <p>20 min rest follows. Your chart stays unchanged.</p><GuardPanel solo/>
 <dialog ref={ref} className="room" aria-label="Focus room">
 <img src="lake.png" alt=""/><Motes/><button className="roomExit" aria-label="Exit focus room" onClick={()=>ref.current.close()}><X size={24}/></button>
 <div className="roomMain">{forest}{face}<div className="roomTask">{rest?'Time to stretch and rest.':t.subject||'One task at a time'}</div>{controls}<ForLater active={!!t.id} rest={rest}/>{lectureNow()?<a href="#Camp" className="linkBtn">Today’s lesson →</a>:!rest&&<a href="#Practice" className="linkBtn">Study one question →</a>}</div><Pet pose={rest?3:1}/></dialog></div>
}
