import React,{useState,useRef,useEffect,useSyncExternalStore} from 'react'
import {Search,X,ArrowUpRight,Cloud,CloudOff,RefreshCw,Play,ChevronRight,Check,Monitor,Smartphone,Plus} from 'lucide-react'
import {toast} from 'sonner'
import {get,put,all,day,days,checked,habits,sum,minToday,profile,add,uid} from './store'
import {watchSync,status,prefs,sync,phone,win,send} from './bridge'
import {useTick,remaining,stamp} from './components/Pomodoro'
import Item from './Items'

const links=[
 ['Boards','Board practice','Questions, corrections and Shorts guard','crown'],
 ['Tasks','To-do list','Personal tasks and priority','quest'],
 ['Rest','Quiet time','NSDR, yoga nidra, meditation','moon'],
 ['Profile','Profile and goals','Login and Command Code sharing','star'],
 ['Focus','Focus timer','25 / 45 / 60 / 90 min','focus'],
 ['Focus/schedule','Study schedule','Timetable, KEEP and + blocks','book'],
 ['Together','Study room','Personal notes and study tasks','lotus'],
 ['Alarms','Alarms','Daily reminders and water breaks','clock'],
 ['Miso',"Miso’s den",'Travel and coats','heart'],
 ['Health','Health','Habits and check-ins','sprout'],
 ['Sync','Connect devices','Sync and encrypted backups','gem'],
 ['Journal','Journal','Private notes and photos','quest'],
 ['Study','Study tracker','Chapters and revision','book'],
 ['Distractions','Focus log','Reflect on interruptions','moon'],
 ['Awards','Achievements','Streak and milestones','crown'],
 ['Creative','Creative desk','Ideas and hobbies','sun'],
 ['Career','Career','Track opportunities','boot'],
 ['Code','Code and robotics','Programming practice','gem'],
 ['Camp','Home','Your base camp','house']
]
export function Finder(){
 const dlg=useRef(),box=useRef()
 const [query,set]=useState(''),[idx,choose]=useState(0)
 const matching=links.filter(x=>x.join(' ').toLowerCase().includes(query.toLowerCase().trim()))
 function open(){if(document.querySelector('dialog[open]'))return;set('');choose(0);dlg.current.showModal();box.current.focus()}
 function close(){dlg.current.close()}
 useEffect(()=>{
  const key=e=>{if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'){e.preventDefault();open()}}
  window.addEventListener('keydown',key);return()=>window.removeEventListener('keydown',key)
 },[])
 useEffect(()=>{if(dlg.current?.open)dlg.current.querySelector('.picked')?.scrollIntoView({block:'nearest'})},[idx,query])
 return <><button className="findBtn flat" aria-label="Search camp" title="Search camp (Ctrl + K)" onClick={open}><Search size={20}/></button>
 <dialog ref={dlg} aria-label="Camp search" className="finder" onClick={e=>{if(e.target===dlg.current)close()}}>
 <section><header><Search size={21}/><input ref={box} aria-label="Find a tool" autoComplete="off" placeholder="Find a tool…" value={query} onChange={e=>{set(e.target.value);choose(0)}} onKeyDown={e=>{
 if(!matching.length)return
 if(e.key==='Enter'){e.preventDefault();e.stopPropagation();close();location.hash=matching[idx][0]}
 if(['ArrowDown','ArrowUp'].includes(e.key)){e.preventDefault();choose((idx+(e.key==='ArrowDown'?1:-1)+matching.length)%matching.length)}
 }}/><button className="flat" aria-label="Close search" onClick={close}><X size={19}/></button></header>
 <div className="searchList">{matching.map(([href,title,detail,icon],i)=><a className={idx===i?'picked':''} onClick={close} key={href} href={'#'+href}><Item name={icon} size={28}/><span>{title}<small>{detail}</small></span><ArrowUpRight size={18}/></a>)}
 {!matching.length&&<p>No matches. Try “alarm” or “study”.</p>}</div></section></dialog></>
}
export function LinkState({detail=false}){
 const s=useSyncExternalStore(watchSync,status),mode=prefs().mode
 const [busy,set]=useState(false)
 const local=mode==='off',Icon=local?(phone?Smartphone:Monitor):s.ok?Cloud:CloudOff
 const label=local?'On device':s.pending?'Saving':s.ok?'Synced':'Pending'
 if(!detail)return <a className={'linkState '+(local?'solo':s.ok?'good':'pending')} href="#Sync" aria-label={'Connection status, '+label} title={s.text}><Icon size={16}/><span>{label}</span></a>
 return <section className="linkReport">
 <div className="row"><Item name="gem" size={38}/><div className="grow"><h2>{local?'Your devices':s.ok?'Camp connected':'Waiting to sync'}</h2>
 <small>{local?phone?'Link your Android phone to your PC.':'Take your camp to Android.':s.last?'Last exchange '+new Date(s.last).toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'}):'No successful exchange this session'}</small></div>
 {!local&&<button disabled={busy} aria-label="Retry sync" onClick={async()=>{set(true);try{await sync()}finally{set(false)}}}><RefreshCw size={18}/></button>}</div>
 {local&&<p>{phone?'On your original PC, choose Minehealth cloud, load your PC code and save. Select the same cloud below and enter your private code.':'To pair, choose Minehealth cloud below. Load your PC code, then save. Use Show connection details to read the code on your Android phone.'}</p>}
 {!local&&<p>Personal sync includes your timer, quests, habits, alarms and Miso. Open the app on your phone to receive changes and schedule phone alerts.</p>}
 </section>
}
export function SkyXP(){
 const p=profile()
 return <a className="skyXP" href="#Awards"><Item name="star" size={21}/><span>Lv. {p.level}</span><i><b style={{width:p.total_xp%500/5+'%'}}/></i><span>{p.total_xp%500} / 500 XP</span></a>
}
export function DayTrail(){
 const [i,choose]=useState(6)
 const week=days(7),d=week[i],focus=all('focus'),goal=get('config/target',90)
 const entries=week.map(x=>sum(focus.filter(t=>t.date===x),'duration_mins'))
 const max=Math.max(...entries,goal),total=entries.reduce((a,b)=>a+b,0)
 const fmt=m=>m>=60?Math.floor(m/60)+'h '+(m%60?m%60+'m':''):m+'m'
 const date=x=>new Date(x+'T12:00:00Z').toLocaleDateString('en-GB',{weekday:'short',timeZone:'UTC'})
 return <section className="panel dayTrail">
 <header><Item name="gem" size={30}/><h2>Focus trail</h2><small>7 days</small></header>
 <div className="weekTop"><strong>{fmt(total)}</strong><span>{entries.filter(x=>x>=goal).length} goal days</span></div>
 <div className="bars">{entries.map((m,n)=><button key={week[n]} className={n===i?'selected':''} onClick={()=>choose(n)} title={week[n]+' · '+m+' min'} aria-label={week[n]+', '+m+' minutes'}><span><i style={{height:Math.max(5,m/max*100)+'%'}}/></span>{date(week[n]).slice(0,2)}</button>)}</div>
 <div className="row trailMeta"><span className="grow">{i===6?'Today':date(d)+' '+d.slice(-2)} · {fmt(entries[i])}</span><label>Goal<select aria-label="Daily focus goal" value={goal} onChange={e=>put('config/target',+e.target.value)}>{[25,45,60,90,120,180,270,360,450].map(m=><option value={m} key={m}>{fmt(m)}</option>)}</select></label></div>
 </section>
}
export function QuestStart({task}){
 async function launch(){
  if(get('clock/current')?.id){toast('Finish or reset your current timer first.');location.hash='Focus';return}
  await put('clock/current',{minutes:90,subject:task.title,phase:'focus',end:0,left:5400000})
  location.hash='Focus'
 }
 return <button onClick={launch} className="flat questPlay" title="Use as focus target" aria-label={'Focus on '+task.title}><Play size={17}/></button>
}
export function TimerStrip({page}){
 useTick()
 const t=get('clock/current')
 if(!t?.id||page==='Focus'||page==='Camp')return null
 return <a className="timerStrip" href="#Focus"><Item name="focus" size={19}/>{t.phase==='rest'?'Break':'Focus'} · {stamp(remaining(t))}{t.end?'':' paused'}<ChevronRight size={15}/></a>
}
export function TravelKit({children}){
 const [choice,pick]=useState('quests')

 const cards=[['quests','Quests','quest'],['habits','Habits','sprout'],['week','Week','gem']]

 return <div className="kit" data-panel={choice}>
 <div className="kitTabs">{cards.map(([key,name,icon])=><button key={key} className={choice===key?'active':''} onClick={()=>{pick(key);requestAnimationFrame(()=>document.querySelector('.kitTabs')?.scrollIntoView({block:'start'}))}}><Item name={icon} size={19}/>{name}</button>)}</div>
 <div className="cols kitPanels">{children}<DayTrail/></div></div>
}
