import React,{useState,useEffect} from 'react'
import {Plus,Trash2,Check,Star,Droplets,ChevronRight,AlarmClock,HeartPulse,Timer,BookOpen,Flame,Leaf} from 'lucide-react'
import {useData,batch,day,time,get,put,add,uid,all,waterTimes,checked,tick,habits,alarms,profile,minToday,days,checks,sum} from '../store'
import {Shortcuts} from '../Daybook'
import {celebrate,targets} from '../daily'
import {TravelKit,QuestStart} from '../Expedition'
import {Woodland} from '../Grove'
import Scene,{Pet} from '../Scene'
import Item from '../Items'
import {stamp,remaining} from './Pomodoro'
import {toast} from 'sonner'
import Pomodoro,{useTick} from './Pomodoro'
import {api} from '../lib/api'
import Timetable from '../Timetable.jsx'
import {PackLink,BlockTools} from '../Pcm'
import {studyPlan,validPlan,planKey,planChanges} from '../studyPlan'
import {send,phone,onNative,watchSync,status} from '../bridge'
export function Card({name,action,children,icon:Icon=Leaf}){return <section className="panel"><header><Item name={({Quests:'quest','Daily habits':'sprout','Focus timer':'focus','Pre-Board 2':'book','Daily alarms':'clock','Medication reminders':'heart','Water breaks':'water','Quiet time':'moon','Skin log':'lotus','Morning goals':'sun','On this device':'gem','Check-ins this week':'star','Private journal':'book',"Miso's den":'heart'})[name]||'chest'} size={30}/><h2>{name}</h2>{action}</header>{children}</section>}
export function Empty({children}){return <p className="empty">{children}</p>}
export function Remove({k}){return <button className="flat" aria-label="Remove" onClick={()=>{if(confirm('Remove this entry from your camp?'))put(k,null)}}><Trash2 size={16}/></button>}
function Tick({done,label,on}){return <button className={'tick '+(done?'done':'')} aria-label={label} aria-pressed={done} onClick={on}>{done&&<Check size={17}/>}</button>}
export function QuestList(){
 let [draft,set]=useState(''),[show,toggle]=useState(false),tasks=all('task'),boss=get('config/boss'),pending=tasks.filter(t=>!t.completed)
 const filtered=tasks.filter(t=>!!t.completed===show).sort((a,b)=>Number(b.id===boss)-Number(a.id===boss))
 return <Card name="Quests" icon={Star} action={<button className="textbtn" onClick={()=>toggle(!show)}>{show?'Open · '+pending.length:'Done · '+(tasks.length-pending.length)}</button>}>
 <form className="row" onSubmit={async e=>{e.preventDefault();if(draft.trim()){await api.post('/tasks',{title:draft.trim(),xp:25,category:'study'});set('');toggle(false)}}}><input placeholder="Add one clear task" maxLength="180" value={draft} onChange={e=>set(e.target.value)}/><button className="primary" aria-label="Add quest"><Plus size={20}/></button></form>
 <div className="scroll">{filtered.map(t=><div className="line" key={t.id}>
 <Tick done={t.completed} label={'Complete '+t.title} on={async()=>{let r=await api.patch('/tasks/'+t.id+'/toggle');if(r.data.xp_awarded>0)celebrate('One less thing!',r.data.xp_awarded);else toast('Task reopened · XP adjusted')}}/>
 <div className="grow">{t.title}<small>{t.category} · {t.xp} XP {t.id===boss?' · PRIORITY':''}</small></div>
 {!show&&<QuestStart task={t}/>}{!show&&<button className="flat" aria-label="Mark priority" onClick={()=>put('config/boss',boss===t.id?null:t.id)}><Star size={16} fill={boss===t.id?'#fbc969':'none'}/></button>}<Remove k={'task/'+t.id}/></div>)}</div>
 {!filtered.length&&<Empty><Item name="chest" size={52}/><b>{show?'No completed quests yet':tasks.length?'All quests complete!':'Your quest log is empty'}</b>{show?'Check off a quest to see it here.':tasks.length?'Enjoy the break, or add a new quest.':'Add a task above to earn 25 XP.'}</Empty>}</Card>
}
function Water({stat=false}){
 const list=all('water').filter(v=>v.date===day())
 const id='liquid'+React.useId().replace(/[^a-z0-9]/gi,'')
 const goal=targets().water,level=list.length?Math.max(3,Math.min(9,Math.round(9*list.length/(goal||1)))):0
 async function pour(){
  await add('water',{})
  if(list.length+1===goal)toast.success('Water goal reached for today.')
 }
 const size=stat?40:28
 const count=<><small>Water</small><strong aria-live="polite">{list.length}<span className="units"> {list.length===1?'glass':'glasses'}</span><span className="sr-only"> today</span></strong>
  {goal>0&&<span className="glassTrack" aria-hidden="true"><span style={{width:Math.min(100,list.length/goal*100)+'%'}}/></span>}</>
 return <div data-hydration="" className={stat?'waterStat':'line'}>
  <button type="button" className="pourBottle" aria-label="Log a glass" title="Add a glass of water" onClick={pour}>
   <svg className="item" data-item="water" aria-hidden="true" shapeRendering="crispEdges" viewBox="0 0 16 16" width={size} height={size}>
    <defs><clipPath id={id}><path d="M6 5h4v2h1v1h1v1h1v4h-1v1H4v-1H3V9h1V8h1V7h1z"/></clipPath></defs>
    <path fill="#10172e" d="M5 0h6v3h1v2h-1v1h1v1h1v1h1v6h-1v1h-2v1H5v-1H3v-1H2V8h1V7h1V6h1V5H4V3h1z"/>
    <path fill="#a96a42" d="M6 1h4v2H6z"/><path fill="#ffc272" d="M6 1h3v1H6z"/>
    <path fill="#80cef1" d="M5 3h6v2H5zM5 14h6v1H5z"/><path fill="#e1ffff" d="M5 3h5v1H5z"/>
    <g clipPath={'url(#'+id+')'}>
     <rect width="16" height="16" fill="#385889"/>
     <g className="liquid" style={{transform:'translateY('+(9-level)+'px)'}}>
      <path d="M2 5h12v10H2z" fill="#34bafb"/><path d="M2 9h12v6H2z" fill="#2478f4"/>
      <path d="M2 12h12v3H2z" fill="#385bc6"/>
     </g>
     <path className="meniscus" style={{transform:'translateY('+(9-level)+'px)'}} fill="#8affff" d="M1 5h6v1h3V5h5v1h-4v1H6V6H1z"/>
     {[5,8,10].map((x,i)=><rect key={i} x={x} y={11+i} width="1" height="1" className="bubbleBit" fill="#e2ffff"/>)}
    </g>
    <path fill="#c0faff" d="M6 5h1v2H6zM5 7h1v1H5zM4 8h1v2H4zM3 10h1v2H3zM6 14h3v1H6z"/>
   </svg>
  </button>
  {stat?<a className="grow waterCount" href="#Health" title="Today’s water log">{count}</a>:<div className="grow">{count}</div>}
  <button data-pour="out" aria-label="Undo water" disabled={!list.length} onClick={()=>put('water/'+list[0].id,null)}>-</button>
  <button className="glassAdd" aria-label="Add water" title="Log a glass" onClick={pour}>+</button>
 </div>
}
function WaterLog(){
 const logs=all('water').filter(row=>row.date===day())
 return <details className="waterLog"><summary>Today’s water log · {logs.length}</summary>
  {logs.length?<ol>{logs.map((row,i)=><li key={row.id}>Glass {logs.length-i} · {row.created_at?.slice(11,16)||'Today'}</li>)}</ol>:<p>Tap the bottle or + after a drink.</p>}
 </details>
}
export function Habits({edit=false}){
 let [name,set]=useState(''),list=habits()
 return <Card name="Daily habits" icon={HeartPulse} action={!edit?<a href="#Health">Manage →</a>:null}>{edit&&<><Water/><WaterLog/></>}
 {list.map(([id,n])=><div key={id} className="line"><Tick done={checked(id)} label={n} on={async()=>{await tick(id);if(checked(id))celebrate("Habit checked",10)}}/><Item name={({walk:'boot',meditation:'lotus',sunlight:'sun',tidy:'book'})[id]||'star'} size={24}/><span className={'grow '+(checked(id)?'crossed':'')}>{n}</span>{edit?<button aria-label="Archive habit" className="flat" onClick={()=>{if(confirm('Archive this habit?'))put('config/habits',list.filter(h=>h[0]!==id))}}><Trash2 size={16}/></button>:<small className="gain">{checked(id)?'Done':'+10 XP'}</small>}</div>)}
 {edit&&<form className="row" onSubmit={e=>{e.preventDefault();if(name.trim()){put('config/habits',[...list,[uid(),name.trim()]]);set('')}}}><input value={name} maxLength="65" onChange={e=>set(e.target.value)} placeholder="New habit"/><button>Add</button></form>}</Card>}
import Lecture from '../Lecture'
import {lectureNow} from '../lectures'
import {PracticeStart} from '../Practice'
import RequestInbox from './RequestInbox'
import {BoardLink} from '../Boards'
export function Home(){
 useTick()
 let d=studyPlan().find(d=>d.date===day()),now=new Date(Date.now()+19800000),n=now.getUTCHours()*60+now.getUTCMinutes(),slot=d?.entries.find(x=>x.start<=n&&x.end>n)
 let a=alarms(),next=a.find(x=>x.time>time())||a[0],p=profile()
 let part=n<360?'night':n<720?'morning':n<1020?'afternoon':n<1320?'evening':'night',t=get('clock/current')
 const greeting='Good '+part+(p.name?', '+p.name:'')+'!'
 return <><RequestInbox/>{lectureNow()?<Lecture/>:studyPlan()[0].pcm?<PackLink/>:<PracticeStart/>}<Scene><small><Item name={part==='night'?'moon':'sun'} size={22}/>{now.toLocaleDateString('en-GB',{weekday:'long',day:'numeric',month:'short',timeZone:'UTC'})} <span>·</span> {time()} IST</small>
 <h1 className={greeting.length>22?'long':''}>{greeting}</h1>
 <p>{t?.id?(t.phase==='rest'?'Break':t.subject||'Focus')+' · '+stamp(remaining(t))+(t.end?' left':' paused'):slot?.id.startsWith('example-')&&!d.edited?'Example schedule · Use your own study plan':slot?<><b>{slot.shortName}</b> <span>·</span> {slot.end-n} min left{slot.keep?' · KEEP':slot.optional?' · Optional +':''}</>:'Ready for your next quest?'}</p>
 {!t?.id&&slot?.ref&&(!slot.id.startsWith('example-')||d.edited)&&<div className="reference">{slot.ref}</div>}
 <a className="primary" href={!t?.id&&slot?'#Focus/schedule':'#Focus'}>{t?.id?'Return to timer':slot?'Open schedule':'Open focus timer'} <ChevronRight size={17}/></a></Scene>
 <div className="meterrow">{[['focus','Focus today',minToday()+' min','Focus'],['flame','Streak',p.streak+(p.streak===1?' day':' days'),'Awards'],['clock','Next alarm',next?next.time:'Set alarm','Alarms']].map(([icon,label,value,dest])=><a key={label} href={'#'+dest}><Item name={icon} size={40}/><div className="grow"><small>{label}</small><strong>{value}</strong></div><ChevronRight size={17}/></a>)}<Water stat/></div>
 <BoardLink/><Shortcuts/><TravelKit><QuestList/><Habits/></TravelKit></>}
export function Schedule(){
 useTick()
 const plan=studyPlan(),today=plan.find(x=>x.date===day())
 const [picked,select]=useState(null)
 const d=plan.find(x=>x.date===picked)||today||plan[0],date=d.date
 async function loadPlan(file){
  if(!file)return
  try{
   if(file.size>1048576)throw Error()
   const days=JSON.parse(await file.text())
   if(!validPlan(days))throw Error()
   if(!confirm('Use this schedule from '+days[0].date+' to '+days[days.length-1].date+'? It replaces your current timetable and syncs to paired devices. Past ticks stay saved.'))return
   await batch(planChanges(days))
   select(null)
   toast.success('Study plan loaded')
  }catch{toast.error('Could not load this Camp schedule. Check the JSON file and available storage.')}
 }
 const fmt=n=>String(Math.floor(n/60)).padStart(2,'0')+':'+String(n%60).padStart(2,'0')
 const [chart,show]=useState(location.hash==='#Focus/schedule')
 useEffect(()=>{const route=()=>show(location.hash==='#Focus/schedule');window.addEventListener('hashchange',route);return()=>window.removeEventListener('hashchange',route)},[])
 const active=d===today&&d.entries.find(b=>time()>=fmt(b.start)&&time()<fmt(b.end))
 const ix=plan.indexOf(d),dateLabel=x=>new Date(x.date+'T00:00:00Z').toLocaleDateString('en-GB',{weekday:'short',day:'numeric',month:'short',year:'numeric',timeZone:'UTC'})
 return <><div className="switcher"><a className={chart?'chosen':''} href="#Focus/schedule"><Item name="book" size={21}/>Schedule</a><a className={!chart?'chosen':''} href="#Focus"><Item name="focus" size={21}/>Timer</a></div>
 {d===today&&lectureNow()&&<Lecture/>}
 <div className={'cols planner '+(chart?'chart':'round')}><Card name="Pre-Board 2" icon={BookOpen} action={<small>Day {ix+1} of {plan.length}</small>}>
 <div className="planDate"><button aria-label="Previous day" disabled={!ix} onClick={()=>select(plan[ix-1].date)}>←</button>
 <select aria-label="Plan date" value={date} onChange={e=>select(e.target.value)}>{plan.map(x=><option key={x.date} value={x.date}>{dateLabel(x)}</option>)}</select>
 <button aria-label="Next day" disabled={ix===plan.length-1} onClick={()=>select(plan[ix+1].date)}>→</button></div>
 {today&&d!==today&&<button className="textbtn" onClick={()=>select(today.date)}>Back to today</button>}
 <Timetable plan={plan} date={date} active={active} select={select}/>
 <details><summary>Load study plan</summary>
 <label>Import schedule (.json)<input type="file" style={{maxWidth:'100%'}} aria-label="Import schedule" accept=".json,application/json" onChange={e=>{loadPlan(e.target.files[0]);e.target.value=''}}/></label>
 {validPlan(get('local/previousPlan'))&&<button onClick={async()=>{if(confirm('Restore the plan saved before the lecture schedule?')){await put(planKey,get('local/previousPlan'));select(null)}}}>Restore previous plan</button>}
 {get(planKey)&&<button onClick={async()=>{if(confirm('Restore the bundled schedule on paired devices? Previous ticks stay saved.')){await put(planKey,null);select(null)}}}>Restore bundled schedule</button>}</details>
 <PackLink/><p><strong>{d.brief}</strong></p><p>{d.note}</p>
 {active&&<button className="jumpTo" onClick={()=>{let row=document.querySelector('.activeSlot');if(row){row.open=true;row.scrollIntoView({block:'center'})}}}>Now · {active.shortName} ↓</button>}
 {d.entries.map(b=><details key={b.id} className={b===active?'activeSlot':''}><summary><small>{fmt(b.start)}–{fmt(b.end)} IST</small><span className={'kind '+(b.keep?'keep':b.kind)}>{b.keep?'KEEP':b.optional?'+':b.kind}</span><span>{b.name}{get('plan/'+b.id)?' ✓':''}</span></summary><p>{b.task} {b.ref}</p><button className="textbtn" onClick={()=>window.dispatchEvent(new CustomEvent("edit-block",{detail:b.id}))}>Edit this block</button><BlockTools slot={b} day={d}/>{b.kind==='break'&&(!plan[0].pcm||['Break','Lunch','Recovery'].includes(b.phase))&&<a href="#Rest">Open quiet time →</a>}{b.kind==='study'&&<button onClick={()=>put('plan/'+b.id,!get('plan/'+b.id))}>{get('plan/'+b.id)?'Reopen':'Mark done'}</button>}</details>)}
 {plan[0].pcm?<p>Drop optional work first. Protect meals, breaks and sleep. School notices override provisional times.</p>:<p>On short days, do KEEP first. Use + for one missed task. Focusdesk has separate ticks.</p>}
 {d.check?.length===2&&<div className="quiz" key={date}><small>Quick check</small><p>{d.check[0]}</p><details><summary>Reveal answer</summary><p>{d.check[1]}</p></details></div>}</Card>
 <div className="stack"><Card name="Focus timer" icon={Timer}><Pomodoro/></Card><a className="tile respite" href="#Rest"><Item name="moon"/>Quiet time · NSDR, yoga nidra or meditation →</a><Woodland/><a className="tile" href="#Study"><Item name="book"/>Class XII chapter tracker →</a><a className="tile" href="#Distractions"><Item name="moon"/>Distraction log →</a></div></div></>}
export function AlarmList({med=false}){
 let [name,set]=useState(''),[value,at]=useState('07:00'),[id,edit]=useState(''),kind=med?'med':'alarm',rows=all(kind).sort((a,b)=>a.time.localeCompare(b.time))
 return <Card name={med?'Medication reminders':'Daily alarms'} icon={AlarmClock}>
 <form className="stack" onSubmit={async e=>{e.preventDefault();if(!name.trim()||!value)return
 let key=id||uid();await put(kind+'/'+key,{...get(kind+'/'+key,{}),kind,id:key,time:value,on:true,name:name.trim()});edit('');set('');toast('Saved for '+value+' IST');if(phone&&!status().notify)send('notify')}}>
 <input required maxLength="64" placeholder={med?'Reminder name':'Alarm name'} value={name} onChange={e=>set(e.target.value)}/>
 <div className="row"><input type="time" required aria-label="Time in IST" value={value} onChange={e=>at(e.target.value)}/><button className="primary" data-feedback="clock">{id?'Save changes':'Add reminder'}</button>{id&&<button type="button" onClick={()=>{edit('');set('')}}>Cancel</button>}</div></form>
 {rows.map(r=><div className="line" key={r.id}>{med&&<Tick done={checked('med-'+r.id)} label="Taken today" on={()=>tick('med-'+r.id)}/>}<div className="grow"><strong>{r.time}</strong> {r.name}<small>{r.on===false?'Off':'Daily · IST'}{med&&checked('med-'+r.id)?' · Taken today':''}</small></div><button className="flat" onClick={()=>{edit(r.id);set(r.name);at(r.time)}}>Edit</button><button data-feedback="clock" aria-label={'Toggle '+r.name} aria-pressed={r.on!==false} onClick={()=>put(kind+'/'+r.id,{...r,on:r.on===false})}>{r.on===false?'Off':'On'}</button><Remove k={kind+'/'+r.id}/></div>)}
 {!rows.length&&<Empty>No reminders yet. Times repeat daily in India.</Empty>}</Card>}
function Hydration(){
 let w=get('config/water',{from:8,until:20,interval:2,on:false}),[x,set]=useState(w)
 return <Card name="Water breaks" icon={Droplets}><div className="row">
 {['from','until','interval'].map((k,i)=><label key={k}>{['From','Until','Every'][i]}<select value={x[k]} onChange={e=>set({...x,[k]:+e.target.value})}>{(i===2?[1,2,3,4]:Array.from({length:24},(_,n)=>n)).map(v=><option key={v} value={v}>{v}{i===2?' h':':00'}</option>)}</select></label>)}</div>
 {w.on&&w.count>0&&<p>{w.count} reminders from your goals. Updating the controls here switches to hourly intervals.</p>}<p>{w.on?'Alerts at '+waterTimes().map(v=>v.time).join(', ')+' IST.':'Optional daytime reminders, currently off.'}</p>
 <div className="row"><button disabled={x.from>x.until} onClick={()=>{put('config/water',{...x,count:null,on:true});if(phone&&!status().notify)send('notify')}}>{w.on?'Update times':'Turn on'}</button>{w.on&&<button onClick={()=>put('config/water',{...w,on:false})}>Turn off</button>}</div></Card>
}
export function Alarms(){
 let s=React.useSyncExternalStore(watchSync,status)
 return <div className="cols"><div className="stack"><AlarmList/><AlarmList med/><Hydration/></div><div className="stack"><Card name="On this device" icon={AlarmClock}>{phone?<><p>Enable both permissions for scheduled alerts. Check your alarm volume and Do Not Disturb settings.</p><button onClick={()=>send('notify')}>{s.notify?'Notifications enabled':'Allow notifications'}</button> <button onClick={()=>send('exact')}>{s.exact?'Exact timing enabled':'Allow exact alarms'}</button></>:<p>Leave Minehealth running in the tray and the computer awake. Use Android for alarms when the PC is off.</p>}
 <p>Lock-screen messages hide your reminder names. Keep a backup alarm for anything essential.</p><button onClick={()=>{if(!phone||confirm('Play an alarm now? Use Dismiss on its notification to stop.'))send('test')}}>Test alert now</button></Card><Goals/></div></div>}
function Goals(){let key='goals/'+day(),[d,set]=useState(get(key,{}));return <Card name="Morning goals"><form className="stack" onSubmit={e=>{e.preventDefault();put(key,{...d,date:day()});toast('Goals saved')}}>{['study','health','work','creative','personal'].map(s=><label key={s}>{s}<input value={d[s+'_goal']||''} onChange={e=>set({...d,[s+'_goal']:e.target.value})}/></label>)}<button>Save goals</button></form></Card>}
export function Health(){
 let [n,set]=useState(3),[txt,write]=useState(''),rows=all('skin')
 return <div className="cols"><div className="stack"><Habits edit/><AlarmList med/><Card name="Check-ins this week"><div className="week">{days(7).map(d=><div key={d}><strong>{checks(d)}</strong><i style={{height:Math.min(checks(d)*10+3,85)}}/>{d.slice(-2)}</div>)}</div></Card></div>
 <div className="stack"><Card name="Skin log" action={<a href="#Journal">Private photos →</a>}><p>Rate today’s symptoms from 1 (mild) to 5 (strong). These notes are for tracking only.</p>
 <div className="row">{[1,2,3,4,5].map(v=><button key={v} className={v===n?'chosen':''} onClick={()=>set(v)}>{v}</button>)}</div>
 <textarea value={txt} placeholder="What did you notice?" onChange={e=>write(e.target.value)}/><button className="primary" onClick={()=>{add('skin',{note:txt,severity:n});write('');toast('Entry saved')}}>Save entry</button>
 {rows.slice(0,10).map(r=><div className="line" key={r.id}><div className="grow"><small>{r.date} · {r.severity}/5</small>{r.note}</div><Remove k={'skin/'+r.id}/></div>)}</Card><Calm/></div></div>}
export function Calm(){return <Card name="Quiet time"><p>{sum(all('calm'),'duration_mins')} min logged · NSDR, yoga nidra and meditation</p><a href="#Rest">{get('local/calm')?'Continue session':'Visit the lake'} →</a></Card>}
