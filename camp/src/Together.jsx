import React,{useEffect,useRef,useState} from 'react'
import {Maximize,Minimize,Copy,Check,Trash2,Send,Plus,Bell,BellOff,RefreshCw,X,ArrowRight} from 'lucide-react'
import {EmoteDesk,EmoteButton,EmoteCard} from './Emotes'
import {emoteFor} from './emoteCatalog'
import {toast} from 'sonner'
import {GuardPanel,Grove,ForestDriver,pulse} from './Grove'
import {uid,get} from './store'
import {send,onNative,win,phone} from './bridge'
import {activateHost,issueHostCode,phoneLink,claimPhone,useDuo,startDuo,canHost,connect,disconnect,change,preference,markSeen,syncRoom} from './duo'
import {encode,decode} from './morse'
import {useTick,stamp} from './components/Pomodoro'
import Item from './Items'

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
 return <a className="duoLink" aria-current={location.hash==='#Together'?'page':undefined} href="#Together" aria-label={alert?'Study room, unread note':offer?'Study room, invitation':'Study room'} title={offer?'Study invitation':'Study room'}><Item name="gem" size={23}/><span>Room</span>{alert?<i/>:offer?<i className="focusDot"/>:null}</a>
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
 return <><ForestDriver/><EmoteDesk d={d} quiet={focus}/></>
}
function run(fn){return async()=>{try{await fn()}catch(e){toast.error(e.message)}}}
function edit(kind,value){try{change(kind,value);return true}catch(e){toast.error(e.message);return false}}
function Leave({pending=false}){
 const {mobile}=useDuo()
 return <button className="textbtn" onClick={run(async()=>{
  if(confirm(mobile?'Unlink this phone and clear its room cache? Both PCs will stay connected.':pending?'Cancel this invite?':'Disconnect both people and erase the shared tasks and messages? Offline copies clear when they reconnect. Personal records stay on each device.'))await disconnect()
 })}>{mobile?'Unlink phone':pending?'Cancel invite':'Disconnect'}</button>
}
function Cover({paired=false}){
 return <div className={'duoCover '+(paired?'paired':'')}>
  <img src="panorama.png" alt=""/><div className="duoShade"/>
  <div className="duoIntro"><small><Item name="book" size={20}/>STUDY ROOM</small>
  <h1>{paired?'Shared desk':'Study together'}</h1>
  {!paired&&<p>Make a list together, send Morse notes and settle into the same focus session.</p>}</div>
  <div className="duoPets" aria-hidden="true"><i className="sprite" style={{backgroundImage:'url(cat0.png)'}}/><i className="sprite" style={{backgroundImage:'url(cat4.png)'}}/></div>
 </div>
}
function PhoneJoin({d}){
 const [code,set]=useState(''),[busy,wait]=useState(false)
 return <><Cover/><section className="panel linkMobile">
 <header><Item name="gem"/><h2>Invite from this phone</h2></header>
 {d.hostReady?<><p>Send your partner a one-time DUO code. They have 15 minutes to join from Room on their PC.</p>
 <button className="primary" disabled={busy} onClick={run(async()=>{
  wait(true);try{await connect('',true)}finally{wait(false)}
 })}>Create invite</button></>:<>
 <p>Enter your private HOST code once. You can then invite your partner without your PC. Only share the DUO code you create next.</p>
 <form className="stack" onSubmit={async e=>{
  e.preventDefault();wait(true)
  try{await activateHost(code);set('')}catch(e){toast.error(e.message)}finally{wait(false)}
 }}>
 <input type="password" aria-label="Host setup code" autoComplete="off" placeholder="HOST-…" maxLength={48} value={code} onChange={e=>set(e.target.value)}/>
 <button className="primary" disabled={busy||!/^host-/i.test(code.trim())}>Enable hosting</button></form>
 <p>Need a code? On the original host PC, open Room → Set up Android host.</p></>}
 <p role="status">{d.text}</p></section><PhoneCompanion busy={busy} wait={wait}/></>
}
function PhoneCompanion({busy,wait}){
 const [code,set]=useState('')
 return <section className="panel linkMobile">
 <h3>Already connected on two PCs?</h3>
 <p>To link this phone instead, use Room → My phone on the host PC. Enter the PHONE code within 10 minutes.</p>
 <form className="stack" onSubmit={async e=>{
  e.preventDefault();wait(true)
  try{await claimPhone(code);set('')}catch(e){toast.error(e.message)}finally{wait(false)}
 }}><input aria-label="Phone invitation" value={code} autoComplete="off" autoCapitalize="none" placeholder="PHONE-..." onChange={e=>set(e.target.value)}/>
 <button className="primary" disabled={busy||!/^phone-/i.test(code.trim())}>{busy?'Linking...':'Link this phone'}</button></form>
 <a href="#Sync">Looking for personal sync?</a>
 </section>
}
function PocketLink(){
 const [status,set]=useState(null),[busy,wait]=useState(false)
 const modal=useRef()
 useTick()
 const request=async op=>{
  wait(true)
  try{set(await phoneLink(op))}catch(e){toast.error(e.message);set({error:e.message})}finally{wait(false)}
 }
 const valid=status?.code&&Date.parse(status.expires)>Date.now()
 return <><button className="phoneLink" onClick={()=>{modal.current.showModal();request('status')}}>My phone</button>
 <dialog className="prefs pocket" ref={modal}><section><header><Item name="gem"/><h2>My phone</h2><button aria-label="Close phone link" className="flat" onClick={()=>{modal.current.close();set(null)}}><X size={19}/></button></header>
 {busy?<p>Checking your room...</p>:status?.error?<p>{status.error}</p>:status?.linked?<><p>One phone is linked to your side of this room. Unlinking stops updates on that device and keeps both PCs connected.</p>
 <button onClick={()=>{if(confirm('Unlink this phone? Its offline copy clears when it reconnects.'))request('revoke')}}>Unlink phone</button></>:valid?<><p>In Together on your Android phone, enter this one-time code. Keep it private.</p><code className="invite">{status.code}</code>
 <div className="row"><small>Expires in {stamp(Date.parse(status.expires)-Date.now())}</small><button onClick={()=>request('status')}>Check link</button><button onClick={()=>request('revoke')}>Cancel code</button></div></>:<>
 <p>Use your Android phone for tasks, focus and Morse notes. The link is separate from personal sync. Each code expires in ten minutes.</p>
 <button className="primary" onClick={()=>request('issue')}>Create phone code</button></>}
 </section></dialog></>
}
function HostSetup(){
 const [code,set]=useState(''),[busy,wait]=useState(false)
 return <div className="hostSetup">{code?<><p>Enter this private code on your Android phone in Room within 24 hours. Activation replaces the previous Android host.</p>
 <code className="invite">{code}</code><button onClick={()=>set('')}>Hide code</button></>:
 <button className="textbtn" disabled={busy} onClick={run(async()=>{
  wait(true);try{set(await issueHostCode())}finally{wait(false)}
 })}>Set up Android host</button>}</div>
}
function Pair({d}){
 const [code,set]=useState(''),[busy,wait]=useState(false)
 useTick()
 const [host,setHost]=useState(null)
 useEffect(()=>{
  let mounted=true
  canHost().then(value=>{if(mounted)setHost(value)})
  return()=>{mounted=false}
 },[])
 const expired=d.expires&&Date.parse(d.expires)<=Date.now()
 const call=async make=>{
  wait(true)
  try{await connect(code,make);set('')}catch(e){toast.error(e.message)}finally{wait(false)}
 }
 const display=d.code?'DUO-'+d.code.match(/.{4}/g).join('-'):''
 return <><Cover/><div className="cols pairCols">
 {host===null&&!d.login?<section className="panel" role="status">Checking this PC…</section>:host||d.login?<section className="panel"><header><Item name="house"/><h2>{d.login?'Your invite':'Start a room'}</h2></header>
 {d.login?<>{expired?<p>Invite expired. Create a fresh one.</p>:<>
 <p>Send this once to your teammate through a private channel. Expires in {stamp(Date.parse(d.expires)-Date.now())}.</p>
 <code className="invite">{display}</code><button className="primary" onClick={run(async()=>{try{await navigator.clipboard.writeText(display);toast('Invite copied')}catch{toast('Press and hold the DUO code to copy it.')}})}><Copy size={17}/>Copy invite</button></>}
 <div className="row"><small>{d.text}</small><Leave pending/></div></>:<><p>Create a private DUO code. Your partner has 15 minutes to enter it in Room on their PC.</p>
 <button className="primary" disabled={busy} onClick={()=>call(true)}><Plus size={17}/>Create invite</button><HostSetup/></>}
 {expired&&<button onClick={()=>call(true)} disabled={busy}>Create new invite</button>}
 </section>:<section className="panel"><header><Item name="gem"/><h2>Join your teammate</h2></header>
 <p>Paste the DUO code your partner created on their PC. Keep your personal sync code private.</p>
 <form className="stack" onSubmit={e=>{e.preventDefault();call(false)}}>
 <input autoComplete="off" disabled={busy||d.login} value={code} onChange={e=>set(e.target.value)} aria-label="Team invitation" placeholder="DUO-…" maxLength={56}/>
 <button className="primary" disabled={busy||d.login||!d.configured||!/^duo-(?:[a-f0-9]{4}-?){7}[a-f0-9]{4}$/i.test(code.trim())}>Join room <ArrowRight size={17}/></button></form>
 {!d.login&&d.text&&<p>{d.text}</p>}</section>}
 <section className="panel duoGuide"><header><Item name="book"/><h2>Inside the room</h2></header>
 <div><Item name="quest"/><span><b>Shared quests</b>Make a list and check things off together.</span></div>
 <div><Item name="book"/><span><b>Morse notes</b>Type normally. Tap a message to decode it.</span></div>
 <div><Item name="focus"/><span><b>Quiet focus</b>Join the same timer and pause message alerts.</span></div></section></div>
 <p className="privacyLine">Both people can read and change the room. Your journals, personal quests, health logs and app activity stay separate.</p></>
}
function Tasks({d}){
 const [draft,set]=useState('')
 const done=d.tasks.filter(t=>t.done).length
 return <section className="panel sharedList">
 <header><Item name="quest"/><h2>Shared quests</h2><small>{done} / {d.tasks.length}</small></header>
 <form className="row" onSubmit={e=>{e.preventDefault();if(draft.trim()&&edit('add',draft))set('')}}>
 <input maxLength={140} aria-label="Shared task" placeholder="Add something for us" value={draft} onChange={e=>set(e.target.value)}/>
 <button aria-label="Add shared task" disabled={!draft.trim()||d.tasks.length>=100} className="primary"><Plus size={19}/></button></form>
 <div className="scroll">{d.tasks.map(t=><div className="line" key={t.id}>
 <button className={'tick '+(t.done?'done':'')} aria-pressed={t.done} aria-label={'Check '+t.title} onClick={()=>edit('check',{id:t.id,done:!t.done})}>{t.done&&<Check size={16}/>}</button>
 <div className="grow"><span className={t.done?'crossed':''}>{t.title}</span><small>{t.by===d.side?'You':'Teammate'}</small></div>
 <button aria-label={'Remove '+t.title} className="flat" onClick={()=>{if(confirm('Remove this shared task from both PCs?'))edit('remove',t.id)}}><Trash2 size={16}/></button>
 </div>)}</div>{!d.tasks.length&&<p className="empty">Add the first task. Either of you can tick it off.</p>}
 </section>
}
function Round({d}){
 useTick()
 const [mins,choose]=useState(90),phase=currentRound(d),t=d.focus,here=t?.by===d.side
 const [count,log]=useState(0)
 const stop=()=>edit('stop',t.id)
 return <section className="panel duoRound">
 <header><Item name="focus"/><h2>Focus together</h2></header>
 {(phase==='active'||phase==='rest')&&<Grove mini running kind={get('config/seed',0)} progress={1-Math.max(0,t.end-Date.now())/(t.minutes*60000)} rest={phase==='rest'}/>}
 {!phase?<><div className="row lengths">{[25,45,60,90].map(m=><button key={m} className={mins===m?'chosen':''} onClick={()=>choose(m)}>{m}m</button>)}</div>
 <p>Starts when your teammate joins. Includes a 20-minute break.</p>
 <button className="primary" onClick={()=>edit('offer',{id:uid(),minutes:mins,by:d.side,time:Date.now()})}>Invite to focus</button></>:phase==='offer'?<>
 <p>{here?'Waiting for your teammate':"Your teammate invited you"} · {t.minutes} min</p>
 <div className="row">{!here&&<button className="primary" onClick={()=>edit('join',{id:t.id,by:d.side,time:Date.now()})}>Join focus</button>}
 <button onClick={stop}>{here?'Cancel':'Decline'}</button></div></>:<>
 <small>{phase==='active'?'Quiet focus · message alerts paused':'Rest together'}</small>
 <div className="togetherClock">{stamp(t.end+(phase==='rest'?1200000:0)-Date.now())}</div>
 <div className="row">{phase==='active'&&<button onClick={()=>log(n=>n+1)}>Refocus · {count}</button>}
 <button onClick={()=>{if(confirm('End the shared session for you both?'))stop()}}>End session</button></div></>}
 <GuardPanel d={d}/>
 {phase==='active'&&<button className="leafBtn" onClick={()=>{pulse(d,'leaf');toast('Leaf sent')}}><Item name="sprout" size={20}/>Send encouragement</button>}
 </section>
}
function Bubble({m,mine,pending}){
 const [show,toggle]=useState(false)
 useEffect(()=>{
  if(!show)return
  const cover=()=>toggle(false),timer=setTimeout(cover,20000)
  document.addEventListener('visibilitychange',cover)
  window.addEventListener('blur',cover)
  return()=>{clearTimeout(timer);document.removeEventListener('visibilitychange',cover);window.removeEventListener('blur',cover)}
 },[show])
 return <article className={mine?'outgoing':'incoming'}>
 <small>{mine?'You':'Teammate'} · {new Date(m.time).toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'})}</small>
 {emoteFor(m.emote)?<EmoteCard m={m} mine={mine} pending={pending}/>:<button className={'noteText '+(show?'plain':'')} onClick={()=>toggle(!show)}><span>{show?decode(m.code):m.code}</span><small>{show?'Show Morse':'Decode'}</small></button>}
 </article>
}
function Messages({d}){
 const [text,set]=useState(''),log=useRef(),[hidden,hide]=useState(false)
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
 <header><Item name="book"/><h2>Notes</h2><EmoteButton/>
 <button className="flat" title={d.muted?'Enable Miso alerts':'Mute Miso alerts'} aria-label="Toggle Miso alerts" onClick={()=>preference({muted:!d.muted})}>{d.muted?<BellOff size={19}/>:<Bell size={19}/>}</button>
 <button className="textbtn" onClick={()=>hide(!hidden)}>{hidden?'Show':'Fold'}</button></header>
 {hidden||quiet?<div className="quietLetters"><Item name="moon" size={52}/><p>{quiet?'Notes will be here after focus.':'Notes folded.'}</p></div>:<>
 <div className="letterLog" ref={log}>{d.messages.map(m=><Bubble key={m.id} m={m} mine={m.by===d.side} pending={d.pendingEmotes.includes(m.id)}/>)}{!d.messages.length&&<div className="quietLetters"><Item name="book" size={48}/><b>.... ..</b><p>That’s HI. Send Morse or pick a Miso emote.</p></div>}</div>
 <form onSubmit={e=>{e.preventDefault();if(text.trim()&&edit('message',text))set('')}}>
 <div className="liveCode">{text?encode(text):'Text → Morse automatically'}</div>
 <div className="row"><input aria-label="Message" autoComplete="off" spellCheck={false} autoCorrect="off" value={text} maxLength={240} placeholder="Type normally · sends Morse" onChange={e=>set(e.target.value)}/>
 <button className="primary" disabled={!text.trim()} aria-label="Send Morse note"><Send size={18}/></button></div></form>
 <div className="row footnote"><small>Last 60 notes &amp; emotes</small>
 {d.messages.length>0&&<button className="textbtn" onClick={()=>{if(confirm('Clear the current notes and emotes for both people?'))edit('clear',d.messages.map(m=>m.id))}}>Clear notes</button>}</div></>}
 </section>
}
export default function Together(){
 const d=useDuo()
 useTick()
 if(!d.configured)return <><Cover/><section className="panel linkMobile"><h2>Room unavailable</h2><p>The room server is not configured for this build. Use the same room-enabled edition as your partner.</p></section></>
 if(!d.paired)return phone&&!d.login?<PhoneJoin d={d}/>:<Pair d={d}/>
 return <><Cover paired/><div className="roomStatus"><i className={d.online?'lit':''}/><span>{d.text}{d.pending?' · '+d.pending+' pending':''}</span>
 <button className="flat" aria-label="Refresh room" onClick={syncRoom}><RefreshCw size={15}/></button>
 {win&&d.side==='host'&&<PocketLink/>}<Leave/></div>
 <div className={currentRound(d)==='active'?'duoGrid working':'duoGrid'}><div className="stack"><Tasks d={d}/><Round key={d.focus?.id} d={d}/></div><Messages d={d}/></div></>
}
