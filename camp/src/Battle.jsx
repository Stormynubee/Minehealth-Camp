import React,{useEffect,useRef,useState,useSyncExternalStore} from 'react'
import {ArrowLeft,ArrowRight,Shield,Swords,Sparkles,Lock,Check,RotateCcw} from 'lucide-react'
import {toast} from 'sonner'
import {prefs,status,sync,watchBattleSync,watchSync} from './bridge'
import {batch,battleKey,day,get,uid,useData} from './store'
import {board} from './boardState'
import {BattleDeck,StudyTurn,studyDeck} from './BattleStudy.jsx'
import {shuffled} from './boardEngine'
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
const medals=[
 ['streak','flame','3 in a row',r=>r.best>=3],
 ['perfect','heart','No misses',r=>!r.hp&&r.solved===r.turn],
 ['paper','book','PCM victory',r=>!r.hp&&r.study]
]
function Medals({stage}){
 return <div className="trailMedals" aria-label="Stage medals">{medals.map(([id,icon,name])=>{
  const earned=!!get('trailmedal/'+stage+'-'+id)
  return <span key={id} className={earned?'earnedMedal':''} title={earned?'Earned':'Challenge'}>
   <Item name={icon} size={17}/>{name}{earned&&<Check size={14} aria-label="Earned"/>}
  </span>
 })}</div>
}
const fullBank={scope:'All',priority:'',chapter:''}
function studyDeal(run,code){
 return {...run,code,used:[...(run.used||[]),code],started:Date.now(),result:null,move:0,confidence:'',revealed:0}
}
export default function Battle(){
 useData()
 const saved=get(battleKey),run=saved?.run,m=board(),wins=bosses.map((_,i)=>!!get('victory/'+i))
 const frontier=wins.indexOf(false)
 const [selected,select]=useState(frontier<0?0:frontier)
 const [choice,filter]=useState(m.settings.filter),subject=run?.subject||choice
 const [study,setStudy]=useState(null)
 const config=run?run.study:study
 const deck=studyDeck(subject,config)
 const move=run?.move||0,busy=useRef(false)
 const stage=run?.stage??selected,foe=bosses[stage]
 const outcome=run?.result,won=run?.hp===0
 const available=m.deck.filter(q=>q.choices.length&&!q.hidden&&(subject==='Mix'||q.subject===subject)).length
 const canStart=config?deck.cards.length>0:available>0
 const first=deck.cards[0]
 const unused=q=>!run.used.includes(q.code)
 const nextCode=run?.study&&deck.cards.find(unused)?.code
 const setComplete=!!(outcome&&run.study&&!run.ended&&!nextCode)
 const more=setComplete&&studyDeck(subject,fullBank).cards.find(unused)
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
  if(!canStart)return
  const fresh={id:uid(),origin:Date.now(),stage,subject,hp:foe.hp,hearts:3,turn:1,energy:0,combo:0,best:0,solved:0}
  if(config)return save(studyDeal({...fresh,study:config},deck.next()))
  const q=question(m,subject)
  if(q)save(deal(fresh,q))
 }
 function answer(index){
  const right=run.order[index].correct,at=Date.now(),id=run.id+'-'+run.turn
  submit({id,at,date:day(),qid:run.q.id,subject:run.q.subject,secs:Math.max(1,Math.round((at-run.started)/1000)),
   result:right?'clean':'missed',clue:'',tag:'',battle:stage},index)
 }
 function submit(event,index=null){
  if(outcome||get(battleKey)!==saved)return
  const next=resolveTurn(run,move,event.result==='clean')
  const reward=!next.hp&&!wins[stage]
  const writes=[['boardtry/'+event.id,event],['local/lastAttempt',event.at]]
  const earned=[]
  for(const [id,,name,qualifies] of medals){
   const key='trailmedal/'+stage+'-'+id
   if(qualifies(next)&&!get(key)){
    earned.push(name)
    writes.push([key,{stage,date:event.date}])
   }
  }
  next.result={...next.result,index,reward,earned}
  if(reward)writes.push(['victory/'+stage,{date:event.date,stage}])
  save(next,writes)
 }
 function advance(){
  const next={...run,turn:run.turn+1}
  if(run.study){
   if(nextCode)save(studyDeal(next,nextCode))
   return
  }
  const q=question(m,subject,run.q.id)
  if(!q){toast('No quick checks left in this subject. Return to the map to switch.');return}
  save(deal(next,q))
 }
 function leave(){
  if(!run.ended&&!setComplete&&!confirm('End this battle on all paired devices? Your answers and reviews will stay saved.'))return
  select(won?Math.min(stage+1,3):stage)
  setStudy(run.study&&deck.bank.length?run.study:null)
  filter(run.subject)
  save(null)
 }
 return <div className="bDesk duel">
 <header><a href="#Boards"><ArrowLeft size={16}/> Boards</a><span>Boss trail</span><b><Item name="crown" size={24}/>{wins.filter(Boolean).length} / 4</b></header>
 <BattleSync/>
 {!run?<section className="trail">
 <div className="trailVista">
 <h1>{frontier<0?'You conquered the trail!':'Take back the answer key'}</h1>
 <p>Defeat each boss with Miso to unlock the next duel.</p>
 <div className="trailMap">
 <svg className="trailRoad" aria-hidden="true" viewBox="0 0 800 200" preserveAspectRatio="none">
  <path d="M100 120 C200 120 190 50 300 50 S410 120 500 120 S610 50 700 50"/>
 </svg>
 <svg className="trailRoad compact" aria-hidden="true" viewBox="0 0 400 320" preserveAspectRatio="none">
  <path d="M100 50 Q200 10 300 50 C420 95 420 165 300 210 Q200 170 100 210"/>
 </svg>
 {bosses.map((b,i)=>{
  const locked=frontier>=0&&i>frontier
  return <button key={i} disabled={locked} aria-pressed={selected===i} onClick={()=>select(i)}>
   <span className="trailToken">
    <span className="duelPortrait" style={portrait(i)}/>
    <small>{locked?<Lock size={12} aria-label="Locked"/>:wins[i]?<Check size={13} aria-label="Cleared"/>:<Swords size={13}/>} 0{i+1}</small>
   </span>
   <span className="trailPlate"><b>{b.name}</b><span>{b.place}<span> · {b.hp} HP</span></span></span>
  </button>
 })}</div>
 </div>
 <div className="trailPrep">
 <div className="trailBrief" aria-live="polite">
 <div className="trailBanner" style={{backgroundImage:'url('+foe.art+'.png)'}}>
 <span className="duelPortrait" style={portrait(stage)}/>
 <div><small>Stage 0{stage+1} · {foe.hp} HP</small><h2>{foe.name}</h2><p>“{foe.line}”</p></div>
 </div>
 <p>Correct answers deal damage and charge powers. A miss costs one heart. {foe.period>0&&<strong>Misses cost two hearts {foe.period===3?'every third turn':'every other turn'}{stage===3?' and whenever the boss is below 5 HP':''}.</strong>}</p>
 <Medals stage={stage}/>
 <div className="trailLoot"><Item name={wins[stage]?'crown':'chest'} size={23}/>{wins[stage]?'First win claimed':'+50 XP on first win'}<span>No timer</span></div>
 {study&&first&&<div className="trailPreview">
 <small>First question · {first.code} · {first.marks} {first.marks===1?'mark':'marks'}</small>
 <b>{first.topic}</b>
 <span>{first.subject} · {first.chapter} · {first.priority}</span>
 </div>}
 </div>
 <div className="trailLoadout"><BattleDeck {...{study,setStudy,subject,filter,deck,available}}/>
 <button className="bAction" onClick={start} disabled={!canStart}><Swords size={19}/> Start battle</button></div>
 </div>
 </section>:<>
 <div className={'duelScene '+(outcome?(outcome.right?'duelHit':outcome.lost?'duelHurt':'duelBlock'):'')} style={{backgroundImage:'url('+foe.art+'.png)'}} key={run.turn+'-'+!!outcome}>
 <div className="duelHero"><b>Miso</b><div role="img" aria-label={run.hearts+' hearts left'}>{[0,1,2].map(i=><span key={i} className={i<run.hearts?'':i<run.hearts+(outcome?.lost||0)?'broken':'spent'}><Item name="heart" size={23}/></span>)}</div></div>
 <div className="duelEnemy"><b>{foe.name}</b>
 <meter className="sr-only" aria-label="Boss health" min="0" max={foe.hp} value={run.hp}/>
 <div className="duelHealth" aria-hidden="true">
 {Array.from({length:foe.hp},(_,i)=><i key={i} className={i<run.hp?'full':i<run.hp+(outcome?.damage||0)?'broken':''}/>)}
 </div><span>{run.hp} / {foe.hp} HP</span></div>
 <div className="duelFighter">
 <span className="sprite" style={{backgroundImage:'url(cat'+get('config/coat',0)+'.png)',backgroundPositionY:won?'50%':'0%'}}/>
 </div>
 <div className="duelRival"><span className="duelPortrait" style={portrait(stage)}/></div>
 {outcome?<><i className="duelBolt" aria-hidden="true"><Item name={outcome.right?(outcome.move===2?'star':'gem'):'flame'} size={outcome.move===2?54:34}/></i>
 <strong>{outcome.right?'−'+outcome.damage+' HP':outcome.lost?'−'+outcome.lost+' ♥':'Blocked!'}</strong></>:
 <span className="duelVs" aria-hidden="true">VS</span>}
 </div>
 <div className="duelStatus" aria-live="polite"><b>Turn {run.turn} <span><Item name="flame" size={17}/>{run.combo} combo</span></b>
 {outcome?<span>{won?'Victory!':run.ended?'Campfire break':outcome.right?moves[outcome.move].name+' landed!':outcome.lost?'Miso took a hit':'Shield held!'}</span>:
 <span className={move===1?'guarded':danger(run)>1?'heavy':''}>{danger(run)>1?foe.move:'Paw swipe'} · {move===1?'Shielded':'Miss costs '+danger(run)+' ♥'}</span>}</div>
 <section className="bPanel">
 {!outcome&&<div className="duelSkills"><div><b>Power {run.energy}/2</b><span aria-hidden="true">{[0,1].map(i=><i key={i} className={i<run.energy?'charged':''}><Item name="gem" size={21}/></i>)}</span><small>+1 per solve</small></div>
 {moves.map(({name,cost,detail},i)=>{const Icon=icons[i];return <button key={i} disabled={!!run.revealed||cost>run.energy} aria-pressed={move===i} onClick={()=>save({...run,move:i},[],false)}>
 <Icon size={19}/><span>{name}{cost?' · '+cost:''}<small>{detail}</small></span></button>})}</div>}
 <div className="bQuestion">
 {run.study?<StudyTurn key={run.id+'-'+run.turn} run={run} q={deck.bank.find(q=>q.code===run.code)}
  onReveal={confidence=>save({...run,confidence,revealed:Date.now()},[],false)}
  onSubmit={event=>submit(event)}/>:<>
 <div className="bMeta"><b>{run.q.subject}</b>{run.q.chapter}</div>
 <h2 className="bPrompt"><Text value={run.q.prompt}/></h2>
 {!outcome?<div className="bChoices">{run.order.map((o,i)=><button key={i} onClick={()=>answer(i)}><b>{'ABCD'[i]}</b><span>{o.label}</span></button>)}</div>:<>
 <div className={'bKey '+(outcome.right?'':'retry')} role="status">
 <b>{outcome.right?'Correct':'Saved for review'} · {run.q.choices[0]}</b>
 {!outcome.right&&<p>You picked {run.order[outcome.index].label}.</p>}
 <p><Text value={run.q.answer}/></p></div>
 </>}</>}
 {outcome?.earned?.length>0&&<div className="earnedBanner" role="status"><Item name="star" size={22}/>Medal earned · {outcome.earned.join(' · ')}</div>}
 {outcome&&<div className={'duelFinish'+(won?' victory':'')}>
 {setComplete?<><span>Set complete · {run.solved} / {run.turn} clean. {more&&'Keep your HP and power to play more questions.'}</span>
 {more&&<button onClick={()=>save(studyDeal({...run,turn:run.turn+1,study:fullBank},more.code))}>Continue · Full bank</button>}
 <button className="bAction" onClick={leave}>Trail map <ArrowRight size={16}/></button></>:run.ended?<><div>{won&&<Item name="crown" size={44}/>}<h2>{won?foe.name+' defeated!':'Regroup with Miso'}</h2>
 <p>{outcome.reward?'+50 XP · ':''}{run.solved} solved · Best combo {run.best}</p></div>
 <button onClick={leave} className={won?'bAction':''}>Trail map <ArrowRight size={16}/></button>
 {!won&&canStart&&<button className="bAction" onClick={start}><RotateCcw size={16}/> Try again</button>}</>:
 <><span>{outcome.right?(run.energy===2?'Starburst ready':'Shield ready'):'Recall the method before moving on.'}</span>
 <button className="bAction" onClick={advance}>Next turn <ArrowRight size={16}/></button></>}
 </div>}
 </div></section>
 {!run.ended&&!setComplete&&<footer><a href="#Boards">Save & leave</a><button onClick={leave}>End battle</button></footer>}
 </>}
 </div>
}
