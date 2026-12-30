import React,{useState,useEffect,useRef,useSyncExternalStore} from 'react'
import {get,all,put,day,uid} from './store'
import {phone,win,onNative,send,status,watchSync} from './bridge'
import {useDuo,change,syncRoom} from './duo'
import Item from './Items'
import {openPractice} from './practiceLink'
import {usePetBridge} from './petBridge'
import {celebrate} from './daily'
import {toast} from 'sonner'
import {X,Leaf,ArrowRight} from 'lucide-react'
const kinds=['Emerald','Sakura','Honey','Frost']
const leaves=[['#15524e','#1f8262','#60ba61','#b3ed73','#edffad'],['#633f65','#a64e79','#e27996','#ffb8bd','#fff2ea'],['#683e45','#bd5933','#ed8a36','#ffd36c','#fff4ab'],['#283967','#32619a','#45a5b8','#81e2e4','#f4fff8']]
function Crown({x,y,r,c}){
 return <g transform={'translate('+x+' '+y+') scale('+r+')'}><path fill={c[0]} d="M-8 -11H5V-9H10V-6H13V-2H15V5H12V9H7V11H-7V9H-12V5H-15V-2H-13V-7H-8Z"/>
 <path fill={c[1]} d="M-8 -10H6V-8H10V-5H12V-1H14V4H9V7H4V5H0V8H-6V5H-12V2H-14V-2H-12V-6H-8Z"/>
 <path fill={c[2]} d="M-7 -11H4V-9H9V-5H11V-2H6V2H3V0H-1V4H-7V2H-12V-2H-13V-6H-8Z"/>
 <path fill={c[3]} d="M-7 -11H4V-9H7V-7H2V-5H-2V-3H-5V-5H-9V-2H-12V-6H-8Z"/>
 <path fill={c[4]} d="M-7 -10H-3V-8H-7ZM-10 -7H-8V-5H-10ZM3 -4H5V-2H3Z"/>
 <path fill={c[2]} d="M10 2H12V4H10ZM-6 5H-3V7H-6Z"/></g>
}
function Tree({kind=0,growth=1}){
 const c=leaves[kind]||leaves[0]
 const step=Math.min(4,Math.max(0,Math.floor(growth*4.3)))
 return <g className="treeBreathe"><g key={step} className="growTree">
 {step===0?<><path fill={c[1]} d="M-1 0V-8H1V0Z"/><path fill={c[2]} d="M-1 -5H-5V-7H-8V-11H-3V-9H-1ZM1 -6V-11H3V-13H9V-9H6V-6Z"/><path fill={c[4]} d="M-8 -11H-4V-9H-8ZM4 -13H8V-11H4Z"/></>:<g transform={'scale('+(0.31+step*.17)+')'}>
 <path fill="#43273c" d="M-10 0V-3H-6V-6H-4V-17H-8V-20H-12V-27H-8V-24H-5V-22H-3V-38H4V-24H8V-27H11V-31H14V-23H11V-20H8V-17H5V-6H7V-3H11V0Z"/>
 <path fill="#98543c" d="M-7 -1V-3H-4V-6H-3V-18H-6V-22H-2V-30H2V-18H4V-5H6V-2H2V-5H-1V-1Z"/>
 <path fill="#e69b58" d="M-3 -6V-17H-1V-7H-2V-4H-5V-6Z"/>
 <g className="canopy">
 <Crown x={-12} y={-28} r={.92} c={c}/><Crown x={12} y={-32} r={1.04} c={c}/>
 <Crown x={0} y={-31} r={.88} c={c}/><Crown x={-2} y={-43} r={1.1} c={c}/>
 {step===4&&<path className="fruit" fill={kind===1?'#fff7f3':'#ffdf71'} d="M-16 -29h3v3h-3zM4 -41h3v3H4zM16 -33h3v3h-3zM-4 -24h3v3h-3z"/>}
 </g></g>}
 </g></g>
}
function Sparkles({count=16}){
 return <div className="sparkles" aria-hidden="true">{Array.from({length:count},(_,i)=><i key={i} style={{left:((i*79+4)%98)+'%',top:((i*53+6)%91)+'%',animationDelay:(-i*.73)+'s',animationDuration:3.6+i%4+'s'}}/>)}</div>
}
export function Grove({progress=0,kind=0,running=false,rest=false,mini=false}){
 const step=Math.min(4,Math.floor(progress*4.3))
 return <div className={'grove '+(mini?'mini ':'')+(rest?'mature':'')} role="img" aria-label={kinds[kind]+' tree, stage '+(step+1)+' of 5'}>
 <div className="groveSky"/><div className="groveFog"/><Sparkles/>
 <svg viewBox="0 0 200 84" className="isle" shapeRendering="crispEdges" aria-hidden="true">
 <g className="bobIsland">
 <path fill="#231c40" d="M59 55H141V63H136V68H130V72H117V76H106V80H91V77H83V73H71V68H65V64H59Z"/>
 <path fill="#633955" d="M61 57H139V62H135V66H125V69H116V74H104V78H95V73H85V70H74V66H67V62H61Z"/>
 <path fill="#9e5a47" d="M62 57H133V61H125V64H111V68H96V72H90V68H82V65H73V62H62Z"/>
 <path fill="#39435a" d="M121 64H128V68H121ZM105 70H113V74H105ZM75 63H81V67H75Z"/>
 <path fill="#29926e" d="M59 54H141V60H134V63H129V60H119V62H114V59H90V63H84V60H74V65H71V59H59Z"/>
 <path fill="#7aba62" d="M59 54H63V51H73V49H83V47H118V49H129V51H137V54H141V57H133V59H70V57H59Z"/>
 <path fill="#d6f68e" d="M60 54H64V52H75V54H67V56H60ZM75 58V56H86V58ZM118 53H128V55H118ZM119 57H133V59H119Z"/>
 <path fill="#246450" d="M83 54H92V52H111V54H117V57H83Z"/>
 <path fill="#5ee6cf" d="M104 69H108V73H104ZM120 65H123V68H120Z"/>
 {[-30,-23,21,31].map((x,i)=><g transform={'translate('+(100+x)+' '+(i%2?56:53)+')'} key={i}><path fill="#2b8051" d="M0 0v-5h1v5zm1-3h3v2H1Z"/><path fill={i%2?'#fffcc3':'#ff9db3'} d="M-1 -6h3v3h-3Z"/></g>)}
 <g transform="translate(100 54)"><Tree kind={kind} growth={progress}/></g>
 </g></svg>
 <div className="leafFall" aria-hidden="true">{[0,1,2,3,4,5].map(i=><i key={i} style={{left:36+i*5+'%',animationDelay:-1.1*i+'s',background:leaves[kind]?.[3]}}/>)}</div>
 <div className="bloomRing" aria-hidden="true" key={step}>{Array.from({length:18},(_,i)=><i key={i} style={{'--angle':i*20+'deg','--speed':(1.2+i%4*.22)+'s',background:leaves[kind]?.[i%2+3]}}/>)}</div>
 <span className="groveTag">{rest?'Fully grown':running?['Sprout','Sapling','Growing','Blooming','Canopy'][step]:kinds[kind]+' seed'}</span>
 </div>
}
export function SeedPicker(){
 const value=get('config/seed',0)
 return <div className="seedPicker">{kinds.map((k,i)=><button key={k} onClick={()=>put('config/seed',i)} className={value===i?'picked':''}><i style={{background:leaves[i][3],color:leaves[i][1]}}/>{k}</button>)}</div>
}
export function Woodland(){
 const sessions=all('focus').filter(t=>t.tree!==undefined)
 const [pick,choose]=useState(0),list=sessions.slice(0,16),t=list[pick]
 return <section className="panel woodland"><header><Item name="sprout"/><h2>My forest</h2><small>{sessions.length} {sessions.length===1?'tree':'trees'}</small></header>
 <div className="woodGrid">{Array.from({length:16},(_,n)=>list[n]?<button className={pick===n?'selected':''} aria-label={'Tree '+(n+1)} onClick={()=>choose(n)} key={n}><svg viewBox="-30 -55 60 59" shapeRendering="crispEdges"><Tree kind={list[n].tree}/></svg></button>:<i key={n}/>)}</div>
 <p>{t?kinds[t.tree]+' · '+t.duration_mins+' min · '+t.date+' · '+(t.subject||'Focus'):'Finish a focus session to plant your first tree. Your latest 16 grow here.'}</p></section>
}
const guardKey='local/forestGuard'
const empty={id:'',share:false,extra:'',browsers:false}
function activeSession(d){return d.focus?.end>Date.now()?d.focus:null}
function soloRound(){
 const t=get('clock/current')
 return t?.id&&t.phase==='focus'&&t.end>Date.now()?t:null
}
export function GuardPanel({d,solo=false}){
 const room=useDuo()
 if(!d)d=room
 const s=useSyncExternalStore(watchSync,status),f=solo?soloRound():activeSession(d)
 const pref=get(guardKey,empty),watch=!!f&&pref.id===f.id
 function update(patch){put(guardKey,{...pref,...patch})}
 if(!f||(!phone&&!win)||(solo&&activeSession(d)))return null
 return <div className="guardPrefs">
 <div className="row guardHead"><Item name="sprout" size={24}/><b>{solo?'Private focus':'Focus reminders'}</b><button className="textbtn" onClick={()=>window.dispatchEvent(new Event('preview-leaf'))}>Preview nudge</button></div>
 <details><summary>Distraction settings</summary>
 <p>{phone?'YouTube, Instagram, Discord, Reddit, Snapchat, TikTok and Roblox. Android sees the foreground app, not the page inside a browser.':'Visible YouTube window titles, Discord, Steam, Telegram, TikTok, Instagram, Reddit and Roblox. Videos can be study material, too. Turn reminders off whenever you need to.'}</p>
 <label>{phone?'Extra Android package names':'Extra process names'}<input disabled={watch} placeholder={phone?'com.example.app':'game.exe, chat.exe'} defaultValue={pref.extra} maxLength={300} onBlur={e=>update({extra:e.target.value.toLowerCase().split(',').map(x=>x.trim()).filter(x=>/^[a-z0-9_.-]+$/.test(x)).join(',')})}/></label>
 <button disabled={watch} className="switch" aria-pressed={pref.browsers} onClick={()=>update({browsers:!pref.browsers})}><i/>Include common browsers on every site</button>
 {watch&&<small>Stop reminders to change the list.</small>}
 </details>
 {phone&&!s.notify&&<button onClick={()=>send('notify')}>Allow notifications</button>}
 {phone&&!s.usage&&<button onClick={()=>send('usage')}>Open usage access</button>}
 <button className="switch" disabled={!watch&&phone&&(!s.usage||!s.notify)} aria-pressed={watch} onClick={()=>update({id:watch?'':f.id,share:false})}><i/>Miso reminders on this {phone?'phone':'PC'}</button>
 <small>Only for this session. After 30 seconds in a selected app, Miso nudges you. Checks stay on this device.</small>
 {watch&&!solo&&<><button className="switch" aria-pressed={pref.share} onClick={()=>update({share:!pref.share})}><i/>Notify my teammate this session</button>
 <small>Send a distraction signal at most every five minutes. No app name, title or URL is sent.</small></>}
 </div>
}
export function pulse(d,kind){
 const f=activeSession(d)
 if(!f)return
 try{change('pulse',{id:uid(),session:f.id,time:Date.now(),by:d.side,kind})}catch(e){toast.error(e.message)}
}
export function ForestDriver(){
 const d=useDuo(),shared=activeSession(d),f=shared||soloRound(),g=get(guardKey,empty)
 usePetBridge(d,g,shared,pulse)
 const [flash,show]=useState(null),last=useRef('')
 const active=!!f&&g.id===f.id,motion=get('local/look',{}).motion!==false
 useEffect(()=>{
  send('guard',{joint:!!shared,session:active?f.id:'',until:active?f.end:0,motion,extra:g.extra||'',browsers:!!g.browsers})
 },[active,f?.id,f?.end,motion,g.extra,g.browsers])
 useEffect(()=>onNative(e=>{
  if(!active||e.text!==f.id)return
  if(e.type==='guard-stopped'){put(guardKey,{...g,id:'',share:false});return}
  if(e.type==='guard-poll'&&shared){syncRoom();return}
  if(e.type!=='drift')return
  if(!e.delivered)show({kind:'local',id:uid()})
  if(g.share&&shared&&Date.now()<f.end)pulse(d,'drift')
 }),[active,g,f,d])
 useEffect(()=>{
  const test=()=>show({kind:'local',id:uid()})
  window.addEventListener('preview-leaf',test)
  return()=>window.removeEventListener('preview-leaf',test)
 },[])
 const incoming=shared?.[d.side==='host'?'guestPulse':'hostPulse']
 useEffect(()=>{
  if(!incoming||last.current===incoming.id)return
  last.current=incoming.id
  const saved='camp.lastPulse'
  if(localStorage.getItem(saved)===incoming.id)return
  localStorage.setItem(saved,incoming.id)
  if(d.muted||Date.now()-incoming.time>90000||incoming.time>Date.now()+30000)return
  show(incoming)
  if(document.hidden||!document.hasFocus())send('leaf',{cheer:incoming.kind==='leaf'})
  else if(win)send('forest-react')
 },[incoming?.id,d.muted])
 useEffect(()=>{if(!flash)return;const t=setTimeout(()=>show(null),10500);return()=>clearTimeout(t)},[flash])
 useEffect(()=>{
  const t=d.focus
  if(t?.end&&t.end<=Date.now()&&!get('focus/'+t.id)){
   put('focus/'+t.id,{id:t.id,date:new Date(t.end+19800000).toISOString().slice(0,10),subject:'Together',tree:get('config/seed',0),duration_mins:t.minutes}).then(()=>celebrate('A tree for two!',t.minutes))
  }
 },[d.focus?.id,d.focus?.end,!!shared])
 if(!flash||!f||(!shared&&flash.kind!=='local'))return null
 const local=flash.kind==='local',cheer=flash.kind==='leaf'
 return <aside className="forestToast" role="status" key={flash.id}>
 <Sparkles count={14}/><div className="miniMiso"><i className="sprite" style={{backgroundImage:'url(cat'+get('config/coat',0)+'.png)'}}/><Item name={cheer?'heart':'sprout'} size={23}/></div>
 <div><strong>{local?'Your tree is waiting':cheer?'A leaf for you':'A little boost?'}</strong>
 <small>{local?'Take a breath. Pick up where you left off.':cheer?'Your teammate is cheering you on.':'Your teammate got distracted.'}</small>
 {local&&<button className="textbtn" onClick={()=>{show(null);openPractice()}}>Study one question →</button>}
 {!local&&!cheer&&<button className="textbtn" onClick={()=>{pulse(d,'leaf');show(null);toast('Leaf sent')}}>Send a leaf <Leaf size={14}/></button>}</div>
 <button className="flat" aria-label="Dismiss nudge" onClick={()=>show(null)}><X size={16}/></button></aside>
}
