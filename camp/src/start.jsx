import React,{useEffect,useState} from 'react'
import {createRoot} from 'react-dom/client'
import {Toaster,toast} from 'sonner'
import {House,HeartPulse,Timer,AlarmClock,Grid2X2,CodeXml,NotebookPen,Trophy,BookOpen,Palette,Briefcase,Cat,Cloud,Target,Settings} from 'lucide-react'
import './base.css'
import './face.css'
import './camp.css'
import './world.css'
import './together.css'
import './expedition.css'
import './lake.css'
import './feedback'
import {autoUpdate,reviewUpdate} from './autoUpdate'
import UpdatePrompt from './UpdatePrompt'
import Practice from './Practice'
import {receiveLectures,lectureNow,chatHold} from './lectures'
import Battle from './Battle'
import Boards,{BoardDriver} from './Boards'
import {SoundRoom} from './Sound'
import {Landing,Profile} from './Landing'
import {Tasks,Rewards} from './Daybook'
import {Quiet,QuietDriver} from './Quiet'
import {Finder,TimerStrip} from './Expedition'
import Together,{DuoDriver,TogetherLink,WindowControls} from './Together'
import Item from './Items'
import {theme} from './Scene'
import {ChevronRight,ArrowLeft} from 'lucide-react'
import {batch,init,useData,get,profile,day,put} from './store'
import {onNative,startBridge,send,phone} from './bridge'
import {useDuo} from './duo'
import {Home,Schedule,Health,Alarms} from './components/Camp'
import {TimerDriver} from './components/Pomodoro'
import {Connect,Vault,Companion} from './Tools'
import Study from './pages/Study'
import Code from './pages/Code'
import Creative from './pages/Creative'
import Career from './pages/Career'
import Awards from './pages/Achievements'
import Distractions from './pages/Focus'
const pages={Practice:[Practice,BookOpen,'One question'],Battle:[Battle,Trophy,'Boss trail'],Camp:[Home,House,'Base camp'],Health:[Health,HeartPulse,'Health & habits'],Focus:[Schedule,Timer,'Focus & schedule'],Alarms:[Alarms,AlarmClock,'Alarms & goals'],More:[More,Grid2X2,'Inventory'],Tasks:[Tasks,Target,'To-do list'],Rest:[Quiet,HeartPulse,'Quiet time'],Profile:[Profile,Settings,'Profile & goals'],Boards:[Boards,BookOpen,'Board practice'],Study:[Study,BookOpen,'Chapter tracker'],Journal:[Vault,NotebookPen,'Private journal'],Miso:[Companion,Cat,'Companions'],Awards:[Awards,Trophy,'Achievements'],Code:[Code,CodeXml,'Code & robotics'],Career:[Career,Briefcase,'Career log'],Creative:[Creative,Palette,'Creative desk'],Distractions:[Distractions,Target,'Focus log'],Sync:[Connect,Cloud,'Sync & backup'],Together:[Together,HeartPulse,'Study room']}
const art={Boards:'crown',Profile:'star',Tasks:'quest',Rest:'moon',Camp:'house',Health:'heart',Focus:'focus',Alarms:'clock',More:'bag',Study:'book',Journal:'quest',Miso:'lotus',Awards:'crown',Code:'gem',Career:'boot',Creative:'sun',Distractions:'moon',Sync:'chest'}
const catalog={Boards:'Questions, guard and review',Health:'Check-ins, water and reminders',Profile:'Daily targets and local sign-in',Tasks:'Plan, prioritize and focus',Rest:'NSDR, yoga nidra and meditation',Study:'Class XII chapters and revision',Journal:'Locked notes and photos',Miso:'Coats, name and offline helper',Awards:'Badges and milestones',Code:'Projects and practice',Career:'Track opportunities',Creative:'Ideas and hobbies',Distractions:'Reflect on interruptions',Sync:'Pair devices and export data'}
function More(){return <div className="inventory">{[['Daily routine','Tasks','Rest','Profile','Health'],['My camp','Miso','Awards','Sync'],['Study tools','Boards','Study','Distractions','Journal'],['Workshop','Code','Creative','Career']].map(([title,...keys])=><section key={title}><small>{title}</small><div className="tiles">{keys.map(k=><a className="tile" href={'#'+k} key={k}><Item name={art[k]} size={40}/><div className="grow"><h3>{k==='Miso'?'Miso’s den':pages[k][2]}</h3><span>{catalog[k]}</span></div><ChevronRight size={18}/></a>)}</div></section>)}</div>}
function current(){let k=location.hash==='#Focus/schedule'?'Focus':location.hash.slice(1);return Object.hasOwn(pages,k)?k:'Camp'}
class Boundary extends React.Component{
 state={bad:false};static getDerivedStateFromError(){return {bad:true}}
 render(){return this.state.bad?<div className="panel">This view could not load. Your other tools are available. <a href="#Camp">Back to camp</a></div>:this.props.children}}
function SettingsLink({ready}){
 const {star}=useDuo()
 const [quiet,mute]=useState(()=>!!chatHold())
 useEffect(()=>{
  if(!phone)return
  const update=()=>mute(!!chatHold())
  update()
  const timer=setInterval(update,1000)
  return ()=>clearInterval(timer)
 },[])
 useEffect(()=>{
  if(phone)send('room-star',{lit:!!star&&!quiet})
 },[star,quiet])
 return <div className="settings"><a href="#Sync" title="Sync and backups" aria-label="Sync and backups">
  <Settings size={21}/>{phone&&!quiet&&star&&<i className="moonStar" aria-label="New activity"/>}</a>
  {ready&&<button type="button" className="updateMark" aria-label="Review update" onClick={reviewUpdate}>↑</button>}</div>
}
function Main(){
 const [update,show]=useState(null)
 useEffect(()=>{window.campReady?.();return autoUpdate(window.campUpdates,show)},[])
 const [entered,enter]=useState(()=>!!get('local/arrived')&&!get('local/signin'))
 useData();let [key,go]=useState(current),[refresh,bump]=useState(0),[date,change]=useState(day())
 useEffect(()=>{let nav=()=>{go(current());window.scrollTo(0,0)},imported=e=>{if(['Study','Awards','Creative','Career','Code','Distractions'].includes(current())&&!/INPUT|TEXTAREA/.test(document.activeElement?.tagName))bump(n=>n+1);toast(e.detail+' changes synced')}
 window.addEventListener('hashchange',nav);window.addEventListener('camp-import',imported)
 let ticker=setInterval(()=>change(day()),15000)
 let off=onNative(d=>{
 if(d.type==='pair-ready')location.hash='Sync'
 if(d.type==='feedback')toast(d.text);if(d.type==='open')location.hash='Alarms';if(d.type==='route'&&['#Boards','#Focus','#Together','#Alarms','#Camp'].includes(d.text))location.hash=d.text})
 send('pair-check')
 return ()=>{off();clearInterval(ticker);window.removeEventListener('hashchange',nav);window.removeEventListener('camp-import',imported)}},[])
 let [View,,name]=pages[key],p=profile(),t=theme(),sub=!!catalog[key]
 React.useLayoutEffect(()=>{document.documentElement.dataset.accent=t.accent;document.documentElement.dataset.motion=String(t.motion);document.title='Minehealth | '+name},[t.accent,t.motion,key])
 useEffect(()=>{if(entered)return receiveLectures()},[entered])
 if(!entered)return <><Landing enter={()=>{window.scrollTo(0,0);enter(true)}}/><div className="welcomeWindow"><WindowControls/></div></>
 return <SoundRoom><BoardDriver/><Rewards/><QuietDriver/><Toaster theme="dark" position="top-center"/><TimerDriver/><DuoDriver/>
 <div className="skybar"><div className="bar"><a className="brand" href="#Camp"><Item name="grass" size={40}/><span>Mine<b>health</b></span></a>
 <nav aria-label="Main">{['Camp','Boards','Focus','Alarms','More'].map(k=>{let active=key===k||k==='Boards'&&['Battle','Practice'].includes(key)||k==='More'&&sub&&key!=='Boards';return <a key={k} aria-current={active?'page':undefined} className={active?'here':''} href={'#'+k}><Item name={art[k]} size={24}/>{k}</a>})}</nav>
 <Finder/><TogetherLink/><a className="level" href="#Awards" title={p.total_xp+' XP total'}><Item name="star" size={28}/><div><div>Lv. {p.level}<span>{p.total_xp%500} / 500 XP</span></div><div className="track"><i style={{width:(p.total_xp%500)/5+'%'}}/></div></div></a>
 <WindowControls/><SettingsLink ready={!!update}/></div></div>
 {update&&!update.hidden&&(key==='Camp'||update.manual)&&<UpdatePrompt update={update}/>}
 <TimerStrip page={key}/><main key={key+date} className={'page'+key}>{key!=='Camp'&&key!=='Together'&&key!=='Boards'&&key!=='Battle'&&key!=='Practice'&&<div className="heading"><Item name={art[key]} size={36}/><h2>{key==='Miso'?'Companions':name}</h2><a href={sub?'#More':'#Camp'}><ArrowLeft size={16}/>{sub?'More':'Camp'}</a></div>}
 <Boundary key={key+refresh}><View/></Boundary></main></SoundRoom>
}
window.addEventListener('unhandledrejection',()=>toast.error('Could not finish that action. Check storage and try again.'))
document.addEventListener('click',e=>{const a=e.target.closest('a');if(a&&a.target==='_blank'&&(window.chrome?.webview||window.CampAndroid)){e.preventDefault();if(/^https?:\/\//i.test(a.href))send('link',{url:a.href})}})
init().then(async()=>{
 if(!location.hash&&lectureNow())location.replace('#Camp')
 else if(!location.hash&&get('local/openPractice',false))location.replace('#Practice')
 else if(!location.hash&&get('local/openBoards',false))location.replace('#Boards')
 if(get('local/timer')&&!get('clock/current'))await batch([['clock/current',get('local/timer')],['local/timer',null]])
 createRoot(document.getElementById('root')).render(<Main/>);startBridge()}).catch(()=>{window.campReady?.(true);document.getElementById('root').textContent='Device storage is unavailable. Reopen Minehealth without clearing its data.'})
