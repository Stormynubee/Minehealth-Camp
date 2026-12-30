import React,{useEffect,useRef,useState,useSyncExternalStore} from 'react'
import {ArrowLeft,ArrowRight,Shield,Swords,Sparkles,Lock,Check,RotateCcw} from 'lucide-react'
import {toast} from 'sonner'
import {prefs,status,sync,watchBattleSync,watchSync} from './bridge'
import {batch,battleKey,day,get,uid,useData} from './store'
import {board} from './boardState'
import {shuffled,subjects} from './boardEngine'
import {bosses,danger,moves,resolveTurn} from './battleEngine'
import Text from './QuestionText'
import Item from './Items'
import './battle.css'

function BattleSync(){
 const state=useSyncExternalStore(watchSync,status)
 const linked=prefs().mode!=='off'
 useEffect(()=>{if(linked)return watchBattleSync()},[linked])
 return <div className="battleSync">
 <a href="#Sync">{linked?state.text:'Pair my devices'} →</a>
 {linked&&<span role="status" className={state.ok?'connected':''}>
 {state.pending?'Saving…':state.ok?'Auto-sync on':'Retrying automatically'}
 </span>}
 </div>
}
const icons=[Swords,Shield,Sparkles]
const portrait=i=>({backgroundPosition:(i%2*100)+'% '+(i>1?100:0)+'%'})
function question(m,subject,omit=''){
 return m.next({mode:'Quick',filter:subject,chapter:'',omit})
}
function deal(run,q){
 return {...run,q,order:shuffled(q,Math.floor(Math.random()*100000)),started:Date.now(),result:null,move:0}
}
export default function Battle(){
 useData()
 const saved=get(battleKey),run=saved?.run,m=board(),wins=bosses.map((_,i)=>!!get('victory/'+i))
 const frontier=wins.indexOf(false)
 const [selected,select]=useState(frontier<0?0:frontier)
 const [choice,filter]=useState(m.settings.filter),subject=run?.subject||choice
 const move=run?.move||0,busy=useRef(false)
 const stage=run?.stage??selected,foe=bosses[stage]
 const outcome=run?.result,won=run?.hp===0
 const available=m.deck.filter(q=>q.choices.length&&!q.hidden&&(subject==='Mix'||q.subject===subject)).length
 async function save(next,extra=[],scroll=true){
  if(busy.current)return
  busy.current=true
  try{
   const generation=(saved?.generation||0)+(next&&next.id===run?.id?0:1)
   const count=await batch([[battleKey,{generation,run:next}],...extra],saved)
   if(!count)return toast('This fight changed on another device. Check the current turn.')
   if(scroll)window.scrollTo(0,0)
   if(prefs().mode!=='off')sync()
  }
  catch{toast.error('Could not save this turn. Check device storage and try again.')}
  finally{busy.current=false}
 }
 function start(){
  const q=question(m,subject)
  if(!q)return
  save(deal({id:uid(),origin:Date.now(),stage,subject,hp:foe.hp,hearts:3,turn:1,energy:0,combo:0,best:0,solved:0},q))
 }
 function answer(index){
  if(outcome||get(battleKey)!==saved)return
  const right=run.order[index].correct,at=Date.now(),id=run.id+'-'+run.turn
  const next=resolveTurn(run,move,right)
  const event={id,at,date:day(),qid:run.q.id,subject:run.q.subject,secs:Math.max(1,Math.round((at-run.started)/1000)),
   result:right?'clean':'missed',clue:'',tag:'',battle:stage}
  const reward=!next.hp&&!wins[stage]
  next.result={...next.result,index,reward}
  const writes=[['boardtry/'+id,event],['local/lastAttempt',at]]
  if(reward)writes.push(['victory/'+stage,{date:event.date,stage}])
  save(next,writes)
 }
 function advance(){
  const q=question(m,subject,run.q.id)
  if(!q){toast('No quick checks left in this subject. Return to the map to switch.');return}
  save(deal({...run,turn:run.turn+1},q))
 }
 function leave(){
  if(!run.ended&&!confirm('End this battle on all paired devices? Your answers and reviews will stay saved.'))return
  select(won?Math.min(stage+1,3):stage)
  filter(run.subject)
  save(null)
 }
 return <div className="bDesk duel">
 <header><a href="#Boards"><ArrowLeft size={16}/> Boards</a><span>Boss trail</span><b><Item name="crown" size={24}/>{wins.filter(Boolean).length} / 4</b></header>
 <BattleSync/>
 {!run?<section className="trail">
 <h1>{frontier<0?'You conquered the trail!':'Take back the answer key'}</h1>
 <p>Team up with Miso. Win each duel to open the next stop and earn 50 XP on your first victory.</p>
 <div className="trailMap">{bosses.map((b,i)=>{
  const locked=frontier>=0&&i>frontier
  return <button key={i} disabled={locked} aria-pressed={selected===i} onClick={()=>select(i)}>
   <span className="duelPortrait" style={portrait(i)}/>
   <small>{locked?<Lock size={14}/>:wins[i]?<Check size={15}/>:null}{wins[i]?'Cleared':locked?'Locked':'Stage 0'+(i+1)}</small>
   <b>{b.name}</b><span>{b.place} · {b.hp} HP</span>
  </button>
 })}</div>
 <div className="trailPrep">
 <div><h2>{foe.name}</h2><p>“{foe.line}”</p>
 <p>Correct answers hit the boss and charge your powers. Miss and lose a heart. {foe.period===3?'Every third turn costs two hearts on a miss. ':foe.period===2?'Every other turn costs two hearts on a miss. ':''}{stage===3?'Below 5 HP, every attack doubles. ':''}No timer.</p></div>
 <div><label>Quick checks · {available} cards<select value={subject} onChange={e=>filter(e.target.value)}><option value="Mix">Mixed subjects</option>{subjects.map(s=><option key={s}>{s}</option>)}</select></label>
 <button className="bAction" onClick={start} disabled={!available}><Swords size={19}/> Start battle</button></div>
 </div>
 </section>:<>
 <div className={'duelScene '+(outcome?(outcome.right?'duelHit':outcome.lost?'duelHurt':'duelBlock'):'')} style={{backgroundImage:'url('+foe.art+'.png)'}} key={run.turn+'-'+!!outcome}>
  {outcome&&<i className="duelBolt" aria-hidden="true"><Item name={outcome.right?(outcome.move===2?'star':'gem'):'flame'} size={outcome.move===2?54:34}/></i>}
 <div className="duelHero"><b>Miso</b><div aria-label={run.hearts+' hearts left'}>{[0,1,2].map(i=><span key={i} style={{opacity:i<run.hearts?1:.28}}><Item name="heart" size={24}/></span>)}</div></div>
 <div className="duelEnemy"><b>{foe.name}</b><div><meter min="0" max={foe.hp} value={run.hp} aria-label="Boss health"/>{run.hp} / {foe.hp} HP</div></div>
 <span className="sprite" style={{backgroundImage:'url(cat'+get('config/coat',0)+'.png)',backgroundPositionY:won?'50%':'0%'}}/>
 <span className="duelPortrait" style={portrait(stage)}/>
 {outcome&&<strong>{outcome.right?'−'+outcome.damage+' HP':outcome.lost?'−'+outcome.lost+' ♥':'Blocked!'}</strong>}
 </div>
 <div className="duelStatus" aria-live="polite"><b>Turn {run.turn} · {run.combo} combo</b>
 {outcome?<span>{won?'Victory!':run.ended?'Campfire break':outcome.right?moves[outcome.move].name+' landed!':outcome.lost?'Miso took a hit':'Shield held!'}</span>:
 <span className={danger(run)>1?'heavy':''}>{danger(run)>1?foe.move:'Paw swipe'} · Miss costs {move===1?0:danger(run)} ♥</span>}</div>
 <section className="bPanel">
 {!outcome&&<div className="duelSkills"><div><b>Power {run.energy}/2</b><small>+1 per solve</small></div>
 {moves.map(({name,cost,detail},i)=>{const Icon=icons[i];return <button key={i} disabled={cost>run.energy} aria-pressed={move===i} onClick={()=>save({...run,move:i},[],false)}>
 <Icon size={19}/><span>{name}{cost?' · '+cost:''}<small>{detail}</small></span></button>})}</div>}
 <div className="bQuestion">
 <div className="bMeta"><b>{run.q.subject}</b>{run.q.chapter}</div>
 <h2 className="bPrompt"><Text value={run.q.prompt}/></h2>
 {!outcome?<div className="bChoices">{run.order.map((o,i)=><button key={i} onClick={()=>answer(i)}><b>{'ABCD'[i]}</b><span>{o.label}</span></button>)}</div>:<>
 <div className={'bKey '+(outcome.right?'':'retry')} role="status">
 <b>{outcome.right?'Correct':'Saved for review'} · {run.q.choices[0]}</b>
 {!outcome.right&&<p>You picked {run.order[outcome.index].label}.</p>}
 <p><Text value={run.q.answer}/></p></div>
 <div className="duelFinish">
 {run.ended?<><div>{won&&<Item name="crown" size={44}/>}<h2>{won?foe.name+' defeated!':'Regroup with Miso'}</h2>
 <p>{outcome.reward?'+50 XP · ':''}{run.solved} solved · Best combo {run.best}</p></div>
 <button onClick={leave} className={won?'bAction':''}>Trail map <ArrowRight size={16}/></button>
 {!won&&available>0&&<button className="bAction" onClick={start}><RotateCcw size={16}/> Try again</button>}</>:
 <><span>{outcome.right?(run.energy===2?'Starburst ready':'Shield ready'):'Recall the method before moving on.'}</span>
 <button className="bAction" onClick={advance}>Next turn <ArrowRight size={16}/></button></>}
 </div></>}
 </div></section>
 {!run.ended&&<footer><a href="#Boards">Save & leave</a><button onClick={leave}>End battle</button></footer>}
 </>}
 </div>
}
