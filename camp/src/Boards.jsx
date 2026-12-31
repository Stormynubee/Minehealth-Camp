import Text from './QuestionText'
import React,{useEffect,useMemo,useRef,useState} from 'react'
import {Swords,BookOpen,Shield,Settings2,Volume2,Pencil,Check,ArrowRight,Clock3,ChevronRight,Timer,NotebookPen,Pause} from 'lucide-react'
import {toast} from 'sonner'
import {useTick} from './components/Pomodoro'
import {get,put,uid,day,batch,update,useData,battleKey} from './store'
import {phone,win,send,sync,status} from './bridge'
import {subjects,shuffled} from './boardEngine'
import {board,begin,finish,sprint,shortCard,signal,release,guard,devices,boardNative,exam,options} from './boardState'
import {Drawer} from './BoardTools'
import {AudioShelf} from './Sound'
import './boards.css'
const cats=[
 ['Sir Cramsalot','“I ate the answer key.”','“Wait. You showed your working?”','“Fine. Keep the crown.”'],
 ['The Scroll Goblin','“Just one more video.”','“My Wi-Fi is fading.”','“Tell my algorithm I tried.”'],
 ['Professor Smug','“The proof is obvious.”','“I was hoping you wouldn’t check.”','“I’ll be in the appendix.”'],
 ['The Red Pen','“Where are your units?”','“Partial credit? In this economy?”','“Full marks. Don’t tell anyone.”']
]
const stamp=ms=>{const s=Math.max(0,Math.ceil(ms/1000));return String(Math.floor(s/60)).padStart(2,'0')+':'+String(s%60).padStart(2,'0')}
const todayCat=()=>Math.abs(Math.floor((Date.parse(day())-Date.parse('2026-12-26'))/86400000))%4
const label=q=>q.custom?'My card':q.id.startsWith('Q')?'Quick check':q.id
function Boss({m,settings}){
 const {left,damage,healed,goal,today,won,blocked}=m.bossState,idx=todayCat(),cat=cats[idx]
 const [old,set]=useState(left),[hit,pop]=useState('')
 useEffect(()=>{if(old!==left){set(left);pop((left>old?'+':'−')+Math.abs(left-old)+' HP');const t=setTimeout(()=>pop(''),1200);return()=>clearTimeout(t)}},[left])
 return <section className={'bBoss boss'+idx+(won?' defeated':'')}>
 <div className="bFace" role="img" aria-label={'Meme cat boss, '+cat[0]}><span className="bBadge">{won?'Defeated':'Daily boss'}</span>{hit&&<strong key={damage+'-'+healed}>{hit}</strong>}</div>
 <div className="bBio"><div className="bRow"><h2>{cat[0]}</h2><button className="bIcon" aria-label="Edit target" onClick={settings}><Settings2 size={17}/></button></div>
 <p>{hit&&hit.startsWith('+')?'“My fourth nap just kicked in.”':cat[won?3:left<=(goal+healed)/2?2:1]}</p>
 <div className="bHP" role="progressbar" aria-label="Boss HP" aria-valuenow={left} aria-valuemin="0" aria-valuemax={goal+healed}><i style={{width:left/(goal+healed)*100+'%'}}/></div>
 <div className="bRow bTiny"><b>{left} / {goal+healed} HP</b><span>{won?'Victory':healed?'+'+healed+' recovered':damage+' correct'}</span></div>
 <div className="bStats"><div><b>{today}</b>tried</div><div><b>{damage}</b>solved</div><div><b>{blocked}</b>blocks*</div></div>
 <small className="bFoot">*Shorts counted once per 2 min. Up to 3 HP restored a day.</small>
 </div></section>
}
export function BoardDriver(){
 useData();useTick()
 const r=sprint(),t=signal(),g=guard()
 const before=useRef(''),noticed=useRef('')
 useEffect(()=>boardNative(),[])
 useEffect(()=>{
  const id=t?.id||((r?.end>Date.now()&&r?.from==='phone')?r.id:'')
  if(id&&before.current!==id){
   before.current=id
   if(!phone&&win)send('board-open')
   location.hash='Boards'
  }
 },[t?.id,r?.id,r?.end])
 useEffect(()=>{
  if(!phone||!g.pending)return
  const ack=get('release/'+g.pending)
  if(ack){
   send('board-config',{release:g.pending})
   if(ack.why==='solved'&&noticed.current!==g.pending){noticed.current=g.pending;toast.success('Solved on your PC. Break unlocked.')}
  }
 },[g.pending,t?.id])
 const current=location.hash==='#Boards'
 if(!current&&(t||r?.end>Date.now()))return <a className="bReturn" href="#Boards">{t?'Return to scroll toll':'90-second start · '+stamp(r.end-Date.now())} →</a>
 return null
}
export function BoardLink(){
 return <div className="trailLinks"><a href="#Boards" className="bCampLink"><i aria-hidden="true"/><span><b>Board practice</b><small>One question · 90 seconds</small></span><ChevronRight size={19}/></a><TrailLink/></div>
}
function TrailLink(){
 return <a className="trailLink" href="#Battle"><Swords size={19}/>{get(battleKey)?.run?'Resume boss trail':'Boss trail'}<ChevronRight size={16}/></a>
}
function Clock({start,ended}){
 useTick()
 return <small className="bClock"><Clock3 size={14}/>{stamp((ended||Date.now())-start)}</small>
}
function Answer({learn,learning,skip,q,m,advance,toll,edit,run,paused,pausedTotal}){
 const [opened]=useState(()=>Date.now()-pausedTotal),started=opened+pausedTotal,[done,mark]=useState(null),[work,type]=useState(''),[shown,reveal]=useState(false)
 const [guessed,guess]=useState(false),[tag,setTag]=useState(''),[clue,note]=useState('')
 const [prior]=useState(()=>m.seen.get(q.id)?.review)
 const [order]=useState(()=>shuffled(q,m.log.length)),pending=useRef(false),[until,rest]=useState(0),[saved,save]=useState(false)
 const [choice,pick]=useState(null),[hold,freeze]=useState(null)
 const [guided,assist]=useState(false)
 const automatic=order.length>0
 useTick()
 async function submit(right,index){
  if(pending.current||done)return
  pending.current=true
  const at=Date.now(),secs=Math.max(1,Math.round(((hold||at)-started)/1000))
  const result=!right?'missed':guided?'guided':guessed?'guessed':secs>q.secs*1.5?'slow':'clean'
  const id=run&&!run.answered?run.id:uid()
  const event={id,at,secs,date:day(),qid:q.id,subject:q.subject,result,tag:'',clue:''}
  try{
   const pairs=[['boardtry/'+id,event],['local/lastAttempt',at],['local/boardPage',null]]
   if(run&&!run.answered&&sprint()?.id===run.id)pairs.push(['boardlive/sprint',{...run,answered:true}])
   await batch(pairs)
   mark(event);pick(index);reveal(true)
   if(toll&&right&&!guessed){await release(toll.id,'solved');toast.success('Toll cleared. Back to your own queue.')}
   else if(m.settings.pauses&&!toll&&(m.bossState.today+1)%5===0)rest(at+10000)
  }catch{toast.error('Could not save. Check storage and try again.')}finally{pending.current=false}
 }
 async function commitClue(next){
  if(done&&done.result!=='clean'){
   await put('boardtry/'+done.id,{...done,tag,clue:clue.trim()})
   save(true)
  }
  if(next)advance(q)
 }
 const pause=Math.ceil((until-Date.now())/1000)
 const correct=done&&['slow','clean'].includes(done.result)
 return <div className="bQuestion" hidden={!!paused||learning}>
 <div className="bRow"><div className="bMeta"><b>{q.subject}</b><span>{label(q)} · {q.marks} {q.marks===1?'mark':'marks'}</span>{prior&&<span className="bReview">Retry</span>}</div>
 <Clock start={started} ended={hold||done?.at||paused}/></div>
 <div className="bRow"><span className="bTopic">{q.chapter}</span>{!toll&&!done&&!run&&<button className="bIcon" aria-label="Edit this question" onClick={()=>edit(q)}><Pencil size={15}/></button>}</div>
 <h2 className="bPrompt"><Text value={q.prompt}/></h2>
 {!done&&!toll&&!run&&!shown&&<div className="bHelp"><button onClick={()=>{assist(true);learn()}}><BookOpen size={16}/> Learn first</button><button onClick={skip}>Skip ungraded <ArrowRight size={15}/></button></div>}
 {guided&&!done&&<small>Guided try · Saved for later recall without help.</small>}
 {automatic?<div className="bChoices">{order.map((v,i)=><button key={i} disabled={!!done} className={done?(v.correct?'right':choice===i?'wrong':'dim'):''} onClick={()=>submit(v.correct,i)}>
 <b>{'ABCD'[i]}</b><span>{v.label}</span>{done&&v.correct&&<Check size={17}/>}</button>)}</div>:
 <><textarea readOnly={shown} aria-label="Working" rows="3" placeholder="Work on paper or jot down a first step here…" value={work} onChange={e=>type(e.target.value)} maxLength="2400"/>
 {!shown&&<button className="bAction" onClick={()=>{freeze(Date.now());reveal(true)}}>Compare my answer <ArrowRight size={17}/></button>}</>}
 {!done&&<div className="bRow bUnder"><label className="bCheck"><input type="checkbox" checked={guessed} onChange={e=>guess(e.target.checked)}/>I’m guessing</label>
 {!toll&&(run||shown)&&<button className="bText" onClick={()=>advance(q)}>Skip for now →</button>}</div>}
 {shown&&<section className={'bKey '+(done&&!correct?'retry':'')}>
 <div className="bRow"><b>{done?(correct?'Correct · −1 HP':done.result==='guided'?'Correct with help · saved for review':done.result==='guessed'?'Guess saved for review':'Try this again later'):'Worked answer'}</b>
 {done&&<small>{done.result==='slow'?'Slow · ':''}{done.secs}s</small>}</div>
 <p><Text value={q.answer}/></p>
 {prior?.clue&&<p>Your clue · {prior.clue}</p>}
 {!done&&<div className="bInline"><button className="bAction" onClick={()=>submit(true)}>I got it</button><button onClick={()=>submit(false)}>Missed a step</button></div>}
 </section>}
 {done&&done.result!=='clean'&&<section className="bMistake">
 <div className="bRow"><small>What tripped you up?</small><small>Auto-saved · {done.result}</small></div>
 <div className="bInline">{['Strategy','Concept','Memory','Execution'].map(s=><button key={s} aria-pressed={tag===s} onClick={()=>{setTag(s);save(false)}}>{s}</button>)}</div>
 <div className="bRow"><input placeholder="Next time I see … I’ll …" aria-label="Trigger clue" maxLength="180" value={clue} onChange={e=>{note(e.target.value);save(false)}}/><button disabled={saved} onClick={()=>commitClue(false)}>{saved?'Saved':'Save'}</button></div>
 </section>}
 {done&&<div className="bRow bNext">{pause>0?<><span>Look away for {pause}s</span><button onClick={()=>rest(0)}>Skip rest</button></>:<>
 <span>{m.bossState.won?'Round won. You can stop here.':toll?'Solve a fresh one to clear the toll.':m.bossState.left+' more to beat '+cats[todayCat()][0]}</span>
 <button className="bAction" onClick={()=>commitClue(true)}>Next question <ArrowRight size={17}/></button></>}</div>}
 </div>
}
function PhoneRest({r}){
 const left=Math.max(0,r.end-Date.now())
 return <div className="bBlank"><small>90-second start</small>
 <strong>{stamp(left)}</strong><h2>{left?(r.answered?'Answer saved. Take a breath.':'Put the phone face down.'):'You did the 90 seconds.'}</h2>
 <p>{left?'Work on the question at your desk.':'Stop here or do one more. Both choices count.'}</p>
 <button className="bAction" disabled={left>0} onClick={async()=>{await finish();location.hash='Camp'}}>Quit with zero guilt</button>
 <button className="bText" onClick={()=>finish()}>{left?'PC offline? Continue on phone':'Keep going'}</button></div>
}
function TollNotice({t}){
 const seconds=Math.max(0,Math.ceil((t.at+10000-Date.now())/1000))
 return <div className="bToll"><div className="bRow"><b>Scroll toll · one answer</b><small>{stamp(t.at+600000-Date.now())}</small></div>
 <p>{phone&&devices()?'Solve the question on your paired PC. Keep both apps open.':'Answer correctly to clear the social app pause.'}</p>
 {phone&&<div className="bInline">{devices()&&<button onClick={()=>sync()}>Sync again</button>}<button disabled={!!seconds} onClick={()=>release(t.id,'exit')}>{seconds?'Exit in '+seconds+'s':'Exit pause'}</button></div>}</div>
}
export default function Boards(){
 useTick()
 const dataVersion=useData(),boardDate=day()
 const m=useMemo(()=>board(),[dataVersion,boardDate]),s=m.settings,t=signal(),g=guard(),r=sprint(),examNext=exam()
 const [tab,open]=useState(''),[editing,card]=useState(null)
 const [selected,choose]=useState(()=>get('local/boardPage')?.date===day()?get('local/boardPage').qid:'')
 const [version,restart]=useState(0),[blockStart,reset]=useState(Date.now),[breakEnd,take]=useState(0)
 const [retry,setRetry]=useState(null)
 const [breakStart,setBreak]=useState(0),[pausedTotal,extend]=useState(0)
 const endBreak=()=>{
  const now=Date.now()
  if(breakStart)extend(n=>n+Math.min(now-breakStart,900000))
  setBreak(0);take(0);reset(now)
 }
 useEffect(()=>{if(breakEnd&&(Date.now()>=breakEnd||t||r))endBreak()},[breakEnd,Math.ceil((breakEnd-Date.now())/1000),t?.id,r?.id])
 useEffect(()=>{if(t){open('');card(null)}},[t?.id])
 const initial=useRef(null)
 const nav=useRef(0)
 const [learn,study]=useState(false)
 useEffect(()=>{if(t||r)study(false)},[t?.id,r?.id])
 const topics=[...new Set(m.deck.filter(x=>!x.hidden&&(s.filter==='Mix'||x.subject===s.filter)).map(x=>x.chapter))].sort()
 const signature=[s.filter,s.chapter,s.mode,t?.id,r?.id,version].join('|')
 if(initial.current?.signature!==signature){
  const id=t?(retry?.id===t.id?retry.qid:shortCard(t).id):r&&!r.answered?r.qid:selected
  const q=(t&&retry?.id!==t.id?shortCard(t):m.deck.find(x=>x.id===id&&!x.hidden&&(!t||x.choices.length)))||(t?shortCard(t):m.next())
  initial.current={signature,q}
 }
 const q=initial.current.q
 const chooseCard=async q=>{
  const token=++nav.current
  study(false)
  await put('local/boardPage',q?{date:day(),qid:q.id}:null)
  if(token!==nav.current)return
  open('');choose(q?.id||'');restart(n=>n+1)
  window.scrollTo(0,0)
 }
 const change=async data=>{
  nav.current++
  if('filter' in data)data.chapter=''
  study(false)
  choose('');await update('config/boards',()=>({...options(),...data}),[['local/boardPage',null]])
  restart(n=>n+1)
 }
 const advance=async old=>{
  if(t){const next=m.next({short:true,mode:'Quick',omit:old.id,offset:version%6})||shortCard(t);setRetry({id:t.id,qid:next.id})}
  if(r&&!r.answered)await put('boardlive/sprint',{...r,answered:true})
  const next=m.next({omit:old.id,offset:m.log[0]?.qid===old.id?0:version+1})
  chooseCard(next)
 }
 const edit=q=>{card(q);open('new')}
 const blank=phone&&r&&devices()&&!t
 const left=r?Math.max(0,r.end-Date.now()):0
 const timeLeft=breakEnd-Date.now()
 const dayCount=examNext?Math.round((Date.parse(examNext[0])-Date.parse(day()))/86400000):0
 const due=m.due.length
 if(blank)return <PhoneRest r={r}/>
 if(t&&phone&&devices())return <div className="bBlank"><TollNotice t={t}/><p>{status().text}</p><a href="#Sync">Check pairing</a></div>
 return <div className="bDesk">
 <div className="bTop"><div className="bTitle"><small>CLASS XII &nbsp; / &nbsp; BOARD PRACTICE</small>
 <h1>{examNext?(dayCount===0?examNext[1]+' today':dayCount+' day'+(dayCount===1?'':'s')+' to '+examNext[1]):'Practice at your pace'}</h1></div>
 <div className="bBar">
 <button disabled={!!t} onClick={()=>open('bank')}><BookOpen size={17}/> Bank</button>
 <button disabled={!!t} onClick={()=>open('review')}><NotebookPen size={17}/> Review {due>0&&<b>{due}</b>}</button>
 <button onClick={()=>open('guard')} className={phone&&g.running&&g.enabled?'isOn':''}><Shield size={17}/> Guard{phone?(g.running&&g.enabled?' on':' off'):''}</button>
 <button onClick={()=>open('sound')} aria-label="Sound and guided rest"><Volume2 size={18}/></button>
 </div></div>
 {!t&&!r&&!breakStart&&<div className="pBoardLinks"><a href="#Practice">Study one question <ArrowRight size={16}/></a><TrailLink/></div>}
 <div className="bArena">
 <Boss m={m} settings={()=>open('goal')}/>
 <section className="bPanel">
 {t?<TollNotice t={t}/>:r?<div className="bSprint"><b>{left?stamp(left)+' · Just start':'90 seconds done'}</b>
 <button disabled={left>0} onClick={async()=>{await finish();location.hash='Camp'}}>Quit with zero guilt</button>
 <button onClick={()=>finish()}>{left?'End timer':'Keep going'}</button></div>:
 <div className="bFilters">
 <select aria-label="Subject" value={s.filter} onChange={e=>change({filter:e.target.value})}><option value="Mix">Mixed subjects</option>{subjects.map(n=><option key={n}>{n}</option>)}</select>
 <select aria-label="Chapter" value={s.chapter||''} onChange={e=>change({chapter:e.target.value,mode:'Mixed'})}><option value="">All chapters</option>{topics.map(c=><option key={c}>{c}</option>)}</select>
 <select aria-label="Question type" value={s.mode} onChange={e=>change({mode:e.target.value})}><option value="Mixed">All formats</option><option value="Quick">Quick checks</option><option value="Paper">On paper</option><option value="Due">Due now</option><option value="Mine">My questions</option></select>
 <button className="bAction" disabled={!!breakStart||!q} onClick={()=>{study(false);begin(selected&&m.log[0]?.qid===q?.id?m.next({omit:q?.id}):q)}}><Timer size={17}/> Start 90s</button>
 </div>}
 {!t&&timeLeft>0?<div className="bBreak"><h2>{stamp(timeLeft)}</h2><p>Stand up or look outside. Your question will be waiting.</p><button onClick={endBreak}>Back to practice</button></div>:null}
 {
 q&&learn&&!r&&!t&&!breakStart?<article className="bQuestion bLearn">
 <small>WORKED EXAMPLE · UNGRADED</small><h2>{q.chapter}</h2>
 <p><Text value={q.prompt}/></p>
 <div className="bMethod"><b>How to solve it</b><Text value={q.answer}/>{q.choices.length>0&&<strong>Answer · {q.choices[0]}</strong>}</div>
 <p>Cover the steps and explain the first one from memory.</p>
 <div className="bInline"><button className="bAction" onClick={()=>study(false)}>Try it myself</button>
 <button onClick={()=>{study(false);advance(q)}}>Skip without scoring</button></div>
 </article>:null}
 {q?<Answer learning={learn} learn={()=>study(true)} skip={()=>advance(q)} paused={breakStart} pausedTotal={pausedTotal} key={signature+q.id} q={q} m={m} run={r} advance={advance} toll={t} edit={edit}/>:<div className="bQuestion"><h2>{s.mode==='Due'?'No reviews due in this selection.':'No questions in this selection.'}</h2><div className="bInline"><button className="bAction" onClick={()=>change({filter:'Mix',mode:'Mixed'})}>Mixed practice</button><button onClick={()=>edit(null)}>Add a question</button></div></div>}
 </section>
 <div className="bSide"><AudioShelf compact/></div>
 <div className="bBase"><div><small>{m.scene?'On your schedule':'Your pace'}</small><p>{m.scene?.brief||'Work on paper. Check the method. Retry what you miss.'}</p><a href="#Focus/schedule">Timetable →</a></div>
 <div className="bButtons"><a href="#Rest">Guided rest</a><button disabled={!!(r||t||breakEnd)} onClick={()=>{setBreak(Date.now());take(Date.now()+900000);window.scrollTo(0,0)}}><Pause size={14}/>15 min away</button></div></div>
 </div>
 {Date.now()-blockStart>=3600000&&timeLeft<=0&&!t&&<div className="bInfo">An hour at the desk. Take a screen-free break when you’re ready.</div>}
 {tab&&<Drawer tab={tab} m={m} close={()=>open('')} card={editing} edit={edit} onDone={chooseCard} select={chooseCard}/>}
 </div>
}

