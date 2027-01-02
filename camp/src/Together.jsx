import React,{useEffect,useRef,useState} from 'react'
import {Maximize,Minimize,Check,Trash2,Send,Plus,Bell,BellOff,RefreshCw} from 'lucide-react'
import {EmoteDesk,EmoteButton,EmoteCard} from './Emotes'
import {emoteFor} from './emoteCatalog'
import {toast} from 'sonner'
import {GuardPanel,Grove,ForestDriver,pulse} from './Grove'
import {uid,get,put} from './store'
import {send,onNative,win,phone} from './bridge'
import {useDuo,startDuo,disconnect,change,preference,markSeen,syncRoom} from './duo'
import {PhoneCall} from './PhoneCall'
import {GiftSky} from './GiftSky'
import Breathe from './Breathe'

import {useTick,stamp} from './components/Pomodoro'
import RoomConnect,{PocketLink,RoomAdmin} from './RoomConnect'
import Item from './Items'
import DailyGoals from './DailyGoals'
import RoomActivity from './RoomActivity'

function currentRound(d){
 const t=d.focus,now=Date.now()
 if(!t)return ''
 if(!t.end)return now<t.time+900000?'offer':''
 return t.end>now?'active':t.end+1200000>now?'rest':''
}
export function WindowControls(){
 const [full,set]=useState(false)
 const toggle=async()=>{
  if(win){send('fullscreen',{on:!full});return}
  try{if(document.fullscreenElement)await document.exitFullscreen();else await document.documentElement.requestFullscreen()}
  catch{toast('Use your browser’s full screen control.')}
 }
 useEffect(()=>{
  const off=onNative(e=>{if(e.type==='fullscreen')set(e.on);if(e.type==='together'){location.hash='Together';setTimeout(()=>window.dispatchEvent(new Event('open-notes')),180)}})
  if(win)send("fullscreen-state")
  const browser=()=>{if(!win)set(!!document.fullscreenElement)}
  const key=e=>{
   if(e.key==='F11'&&!e.altKey&&!e.ctrlKey&&!e.shiftKey&&!e.metaKey){
    e.preventDefault()
    if(!e.repeat)toggle()
    return
   }
   if(e.repeat)return
   if(e.key==='Escape'&&full&&win&&!document.querySelector('dialog[open]')){e.preventDefault();send('fullscreen',{on:false})}
  }
  document.addEventListener('fullscreenchange',browser)
  document.addEventListener('keydown',key,true)
  return()=>{off();document.removeEventListener('fullscreenchange',browser);document.removeEventListener('keydown',key,true)}
 },[full])
 if(phone)return null
 return <button aria-keyshortcuts="F11" title={full?'Exit full screen (Esc)':'Full screen (F11)'} aria-label={full?'Exit full screen':'Full screen'} className="expand flat" onClick={toggle}>{full?<Minimize size={19}/>:<Maximize size={19}/>}</button>
}
export function TogetherLink(){
 const d=useDuo()
 useTick()
 const offer=currentRound(d)==='offer'&&d.focus.by!==d.side
 const alert=d.unread&&!d.muted&&currentRound(d)!=='active'
 return <a className="duoLink" aria-current={location.hash==='#Together'?'page':undefined} href="#Together" aria-label={alert?'Study room, new emote':offer?'Study room, invitation':'Study room'} title={offer?'Study invitation':'Study room'}><Item name="gem" size={23}/><span>Room</span>{alert?<i/>:offer?<i className="focusDot"/>:null}</a>
}
export function DuoDriver(){
 const d=useDuo()
 useTick()
 const focus=currentRound(d)==='active'
 const signal=!d.muted&&!focus&&d.unread?d.latest:''
 useEffect(()=>{startDuo()},[])
 useEffect(()=>{
  send('duo-signal',{signal,until:'0'})
  document.documentElement.dataset.letter=signal?'yes':'no'
 },[signal])
 return <><ForestDriver/><EmoteDesk d={d} quiet={focus}/>{phone&&<PhoneCall key={'call'+d.roomVersion}/>}{phone&&<GiftSky gift={d.shower} key={'sky'+d.roomVersion}/>}{phone&&<Breathe key={d.roomVersion} session={d.breathe}/>}</>
}
function run(fn){return async()=>{try{await fn()}catch(e){toast.error(e.message)}}}
function edit(kind,value){try{change(kind,value);return true}catch(e){toast.error(e.message);return false}}
function Leave({pending=false}){
 const {mobile}=useDuo()
 return <button className="textbtn" onClick={run(async()=>{
  if(confirm(mobile?'Unlink this device? The other devices stay connected.':pending?'Cancel this invite?':'Close this room and erase shared tasks, stickers and messages? Offline copies clear when they reconnect. Personal records stay on each device.'))await disconnect()
 })}>{mobile?(phone?'Unlink phone':'Unlink PC'):pending?'Cancel invite':'Disconnect'}</button>
}
function Cover({paired=false}){
 return <div className={'duoCover '+(paired?'paired':'')}>
  <img src="panorama.png" alt=""/><div className="duoShade"/>
  <div className="duoIntro"><small><Item name="book" size={20}/>STUDY ROOM</small>
  <h1>{paired?'Study desk':'Study space'}</h1>
  {!paired&&<p>Plan tasks, keep personal notes and start a study session.</p>}</div>
  <div className="duoPets" aria-hidden="true"><i className="sprite" style={{backgroundImage:'url(cat0.png)'}}/><i className="sprite" style={{backgroundImage:'url(cat4.png)'}}/></div>
 </div>
}
function Tasks({d}){
 const [draft,set]=useState('')
 const done=d.tasks.filter(t=>t.done).length
 return <section className="panel sharedList">
 <header><Item name="quest"/><h2>Shared quests</h2><small>{done} / {d.tasks.length}</small></header>
 <form className="row" onSubmit={e=>{e.preventDefault();if(draft.trim()&&edit('add',draft))set('')}}>
 <input maxLength={140} aria-label="Shared task" placeholder="Add a study task" value={draft} onChange={e=>set(e.target.value)}/>
 <button aria-label="Add shared task" disabled={!draft.trim()||d.tasks.length>=100} className="primary"><Plus size={19}/></button></form>
 <div className="scroll">{d.tasks.map(t=><div className="line" key={t.id}>
 <button className={'tick '+(t.done?'done':'')} aria-pressed={t.done} aria-label={'Check '+t.title} onClick={()=>edit('check',{id:t.id,done:!t.done})}>{t.done&&<Check size={16}/>}</button>
 <div className="grow"><span className={t.done?'crossed':''}>{t.title}</span><small>{t.by===d.side?'You':'Teammate'}</small></div>
 <button aria-label={'Remove '+t.title} className="flat" onClick={()=>{if(confirm('Remove this shared task from both PCs?'))edit('remove',t.id)}}><Trash2 size={16}/></button>
 </div>)}</div>{!d.tasks.length&&<p className="empty">Add a task to the study list.</p>}
 </section>
}
function Round({d}){
 useTick()
 const [mins,choose]=useState(90),phase=currentRound(d),t=d.focus,here=t?.by===d.side
 const [count,log]=useState(0)
 const stop=()=>edit('stop',t.id)
 return <section className="panel duoRound">
 <header><Item name="focus"/><h2>Focus timer</h2></header>
 {(phase==='active'||phase==='rest')&&<Grove mini running kind={get('config/seed',0)} progress={1-Math.max(0,t.end-Date.now())/(t.minutes*60000)} rest={phase==='rest'}/>}
 {!phase?<><div className="row lengths">{[25,45,60,90].map(m=><button key={m} className={mins===m?'chosen':''} onClick={()=>choose(m)}>{m}m</button>)}</div>
 <p>Starts when your teammate joins. Includes a 20-minute break.</p>
 <button className="primary" onClick={()=>edit('offer',{id:uid(),minutes:mins,by:d.side,time:Date.now()})}>Invite to focus</button></>:phase==='offer'?<>
 <p>{here?'Waiting for your teammate':"Your teammate invited you"} · {t.minutes} min</p>
 <div className="row">{!here&&<button className="primary" onClick={()=>edit('join',{id:t.id,by:d.side,time:Date.now()})}>Join focus</button>}
 <button onClick={stop}>{here?'Cancel':'Decline'}</button></div></>:<>
 <small>{phase==='active'?'Quiet focus · message alerts paused':'Break'}</small>
 <div className="togetherClock">{stamp(t.end+(phase==='rest'?1200000:0)-Date.now())}</div>
 <div className="row">{phase==='active'&&<button onClick={()=>log(n=>n+1)}>Refocus · {count}</button>}
 <button onClick={()=>{if(confirm('End the room timer?'))stop()}}>End session</button></div></>}
 <GuardPanel d={d}/>
 {phase==='active'&&<button className="leafBtn" onClick={()=>{pulse(d,'leaf');toast('Leaf sent')}}><Item name="sprout" size={20}/>Send encouragement</button>}
 </section>
}
const noteKey='camp.desk.notes.1'
function Notes(){
 const [text,set]=useState(()=>localStorage.getItem(noteKey)||'')
 const [saved,mark]=useState(true)
 function write(value){
  set(value)
  try{localStorage.setItem(noteKey,value);mark(true)}catch{mark(false)}
 }
 return <section className="panel deskNotes">
  <header><Item name="book"/><h2>Notes</h2><small>This device only</small></header>
  <textarea aria-label="Personal notes" placeholder="Jot down a thought…" value={text} onChange={e=>write(e.target.value)}/>
  <small role="status">{saved?(text?'Saved on this device':'Personal scratchpad'):'Storage full · copy your notes before leaving'}</small>
 </section>
}
function AfterExit(){
 if(!win||!get('local/signin'))return null
 return <label className="switch"><input type="checkbox" checked={!!get('local/misoAfterExit')}
  onChange={e=>put('local/misoAfterExit',e.target.checked).catch(()=>toast.error('Could not save this preference.'))}/>
  Allow Miso to access Room without the Camp password after exit</label>
}
function Stickers({d}){
 const log=useRef(),[hidden,hide]=useState(false)
 const quiet=currentRound(d)==='active'
 useEffect(()=>{
  const open=()=>{hide(false);requestAnimationFrame(()=>log.current?.closest('.letters')?.scrollIntoView({block:'center'}))}
  window.addEventListener('open-notes',open)
  return()=>window.removeEventListener('open-notes',open)
 },[])
 useEffect(()=>{
  if(hidden||quiet)return
  const seen=()=>{
   const el=log.current
   if(!el||document.visibilityState!=='visible'||!document.hasFocus())return
   const box=el.getBoundingClientRect()
   if(box.top<innerHeight-55&&box.bottom>0&&el.scrollHeight-el.scrollTop-el.clientHeight<10)markSeen()
  }
  if(log.current)log.current.scrollTop=log.current.scrollHeight
  seen()
  const list=log.current
  list?.addEventListener('scroll',seen)
  window.addEventListener('focus',seen);window.addEventListener('scroll',seen);document.addEventListener('visibilitychange',seen)
  return()=>{list?.removeEventListener('scroll',seen);window.removeEventListener('focus',seen);window.removeEventListener('scroll',seen);document.removeEventListener('visibilitychange',seen)}
 },[d.latest,d.messages.length,hidden,quiet])
 return <section className="panel letters">
 <header><Item name="book"/><h2>Stickers</h2><EmoteButton/>
 <button className="flat" title={d.muted?'Enable Miso alerts':'Mute Miso alerts'} aria-label="Toggle Miso alerts" onClick={()=>preference({muted:!d.muted})}>{d.muted?<BellOff size={19}/>:<Bell size={19}/>}</button>
 <button className="textbtn" onClick={()=>hide(!hidden)}>{hidden?'Show':'Fold'}</button></header>
 {hidden||quiet?<div className="quietLetters"><p>{quiet?'Stickers paused during focus.':'Stickers folded.'}</p></div>:
 <div className="letterLog" ref={log}>{d.messages.filter(m=>emoteFor(m.emote)).map(m=><article className={m.by===d.side?'outgoing':'incoming'} key={m.id}>
  <EmoteCard m={m} mine={m.by===d.side} pending={d.pendingEmotes.includes(m.id)}/>
 </article>)}{!d.messages.some(m=>m.emote)&&<p className="empty">Choose an emote to send to the room.</p>}</div>}
 </section>
}
export default function Together(){
 const d=useDuo()
 useTick()
 if(!d.configured)return <><Cover/><section className="panel linkMobile"><h2>Room unavailable</h2><p>The room server is not configured for this build. Use the same room-enabled edition as your teammate.</p></section></>
 if(!d.paired)return <><Cover/><RoomConnect d={d} Leave={Leave}/><Notes/></>
 return <><Cover paired/><div className="roomStatus"><i className={d.online?'lit':''}/><span role="status">{d.mobile&&phone?'Phone linked · ':''}{d.text}{d.pending?' · '+d.pending+' pending':''}</span>
 <button className="flat" aria-label="Refresh room" onClick={syncRoom}><RefreshCw size={15}/></button>
 {d.admin&&<><RoomAdmin d={d}/><PocketLink/></>}<Leave/></div>
 <RoomActivity/>
 <DailyGoals d={d}/>
 {d.guestPaused&&<p className="roomPause" role="status">{d.side==='guest'?'The room admin paused your Moonrise messages. Queued messages will send when typing resumes.':'Partner typing is blocked in Moonrise.'}</p>}
 <div className={currentRound(d)==='active'?'duoGrid working':'duoGrid'}><div className="stack"><Tasks d={d}/><Round key={d.focus?.id} d={d}/></div><div className="stack"><Notes/><Stickers d={d}/><AfterExit/></div></div></>
}
