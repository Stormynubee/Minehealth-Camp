import React,{useState,useEffect,useRef} from 'react'
import {get,put,all,day,uid,batch,habits,checked} from './store'
import {stamp,useTick} from './components/Pomodoro'
import {celebrate} from './daily'
import {Play,Pause,Volume2} from 'lucide-react'
import Item from './Items'
import {RestShelf} from './Sound'
import {toast} from 'sonner'
const paths=[
 {name:'NSDR',icon:'moon',mins:10,tag:'Non-sleep deep rest',steps:[
  'Sit back or lie down. Let the surface beneath you do the work.',
  'Notice where your weight settles. Let your jaw and shoulders soften.',
  'Follow the next few breaths without trying to change them.',
  'Listen for a sound far away, then one close to you.',
  'Feel your hands again. Move your toes and open your eyes when you’re ready.']},
 {name:'Yoga nidra',icon:'lotus',mins:20,tag:'A slow body scan',steps:[
  'Get comfortable. Choose one simple intention to return to.',
  'Notice the fingers of your right hand. Move your attention up to the shoulder.',
  'Travel down the left arm to the palm, then each fingertip.',
  'Notice the right foot, knee and hip. Repeat on your left side.',
  'Feel your back against the surface. Rest with the whole body in mind.',
  'Recall your intention. Stretch gently and take your time sitting up.']},
 {name:'Meditation',icon:'sun',mins:5,tag:'One breath at a time',steps:[
  'Sit comfortably and let your gaze settle on a quiet spot.',
  'Notice where one breath feels clearest. Stay with that sensation.',
  'When you notice a thought, let it pass and come back to the next breath.',
  'Widen your attention to the sounds in the room. Take a moment before moving on.']}
]
const cue=(t,left)=>Math.min(t.steps.length-1,Math.max(0,Math.floor((1-left/(60000*t.m))*t.steps.length)))
function speak(text){
 if(!window.speechSynthesis)return
 speechSynthesis.cancel()
 const msg=new SpeechSynthesisUtterance(text)
 msg.rate=.87;msg.lang='en-US'
 speechSynthesis.speak(msg)
}
export function QuietDriver(){
 useTick()
 const writing=useRef(false),last=useRef('')
 useEffect(()=>{
  const t=get('local/calm')
  if(!t?.end){if(last.current)window.speechSynthesis?.cancel();last.current='';return}
  const p=paths[t.index||0],ms=t.end-Date.now(),id=t.id||String(t.end)
  if(ms>0){
   const i=cue({...p,m:t.m},ms),k=id+'-'+i
   if(t.voice&&last.current!==k){last.current=k;speak(p.steps[i])}
   return
  }
  if(writing.current)return
  writing.current=true
  const date=new Date(t.end+19800000).toISOString().slice(0,10)
  const tick=p.name==='Meditation'&&date===day()&&habits().some(([id])=>id==='meditation')&&!checked('meditation')
  const pairs=[['local/calm',null],['calm/'+id,{id,date,duration_mins:t.m,practice:t.id?p.name:'Quiet time'}]]
  if(tick)pairs.push(['tick/'+date+'/meditation',true])
  batch(pairs).then(()=>{
   if(t.voice){last.current='';speak('Your session is complete. Take your time.')}
   celebrate('Welcome back.',2*t.m+(tick?10:0))
  }).catch(()=>toast.error('Couldn’t save your session.')).finally(()=>{writing.current=false})
 })
 return null
}
export function Quiet(){
 useTick()
 const t=get('local/calm'),[index,pick]=useState(t?.index||0),[m,length]=useState(t?.m||10),[voice,read]=useState(t?.voice||false)
 const p=paths[t?.index??index],left=t?.end?Math.max(0,t.end-Date.now()):t?t.left:m*60000
 const i=cue({...p,m:t?.m||m},left),log=all('calm').slice(0,5)
 const pause=()=>put('local/calm',t?{...t,left,end:t.end?0:Date.now()+left}:{id:uid(),index,m,left,voice,end:Date.now()+left})
 return <>{!t&&<RestShelf/>}<div className={t?"restPage inSession":"restPage"}>
  <section className={'lakeView practice'+(t?.index??index)}>
   <div className="quietFocus"><small>{p.name} &nbsp; / &nbsp; {t?'Step '+(i+1)+' of '+p.steps.length:p.tag}</small>
    <div className={'quietClock '+(t?.end?'flow':'')}>{stamp(left)}</div>
    <p aria-live="polite">{p.steps[i]}</p>
    <div className="row center"><button className="primary" onClick={pause}>{t?.end?<Pause size={16}/>:<Play size={16}/>}{t?.end?'Pause':t?'Resume':'Begin '+p.name}</button>
    {t&&<button onClick={()=>{if(confirm('End early without logging minutes?'))put('local/calm',null)}}>End early</button>}</div>
   </div>
  </section>
  <aside className="panel restChoices">
   <h2>Choose a practice</h2>
   {paths.map((x,j)=><button className="practice" aria-label={x.name} key={x.name} disabled={!!t} aria-pressed={p===x} onClick={()=>{pick(j);length(x.mins)}}><Item name={x.icon} size={30}/><div>{x.name}<small>{x.tag}</small></div></button>)}
   <div className="tabs36">{[5,10,15,20,40].map(n=><button disabled={!!t} aria-pressed={(t?.m||m)===n} onClick={()=>length(n)} key={n}>{n}m</button>)}</div>
   {'speechSynthesis' in window&&<label className="lineCheck"><input type="checkbox" checked={voice} disabled={!!t} onChange={e=>read(e.target.checked)}/><Volume2 size={16}/>Read prompts aloud</label>}
   <p>Keep Camp open for cues. Each minute earns 2 XP when you finish.</p>
   {log.length>0&&<><small>Recent visits</small>{log.map(x=><div className="quietLog" key={x.id}>{x.practice||'Quiet time'}<span>{x.duration_mins} min · {x.date===day()?'Today':x.date}</span></div>)}</>}
  </aside>
 </div></>
}
