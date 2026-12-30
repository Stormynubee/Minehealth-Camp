import React,{useEffect,useRef,useState} from 'react'
import {ArrowRight,Lightbulb,RotateCcw,BookOpen,ChevronRight} from 'lucide-react'
import {toast} from 'sonner'
import {batch,day,get,put,uid,useData} from './store'
import {board,exam,signal,sprint} from './boardState'
import {shuffled,subjects} from './boardEngine'
import {pickPractice,setSize,usable,transfer,pcm} from './practiceEngine'
import {takeMethod} from './practiceLink'
import paperBank from './pcmPaper.json'
import {firstStep} from './firstSteps'
import Text from './QuestionText'
import './practice.css'

const key='local/practice'
const activeBoard=()=>signal()||sprint()?.end>Date.now()
function recommend(m,opts){
 const timer=get('clock/current')
 return pickPractice(m,{target:timer?.id&&timer.phase==='focus'?timer.subject||'':'',
  minute:Math.floor((Date.now()+19800000)%86400000/60000),exam:exam()?.[1],...opts})
}
function current(m,method){
 const saved=get(key)
 const q=saved?.date===day()&&m.deck.find(c=>c.id===saved.qid&&usable(c))
 if(q&&JSON.stringify(q)===saved.card)return {q,run:saved}
 const pick=recommend(m)
 if(method==='paper'&&pick)return transfer(m,pick.q)||recommend(m,{paper:true})||pick
 return pick&&{...pick,run:null}
}
function start(m,{q,reason},subject='',results=[]){
 return {date:day(),id:uid(),at:Date.now(),qid:q.id,card:JSON.stringify(q),seed:m.log.length,
  subject,reason,results,paper:!q.choices.length,help:0,assisted:false,compare:false,done:null}
}
export async function startLessonQuestion(id){
 const m=board(),q=m.deck.find(c=>c.id===id&&usable(c))
 if(!q){toast('That question is hidden or unavailable. Use the example from your lesson.');return}
 if(activeBoard()){location.hash='Boards';return}
 const pending=get(key)
 if(pending?.qid===id&&!pending.done&&pending.date===day()){location.hash='Practice';return}
 if(pending&&!pending.done&&pending.date===day()&&!confirm('Replace the unfinished practice question with this lesson?'))return
 await put(key,start(m,{q,reason:'Today’s lesson'},q.subject))
 location.hash='Practice'
}
function submission(run,q,right,index=null,marks){
 const at=Date.now(),result=!right?'missed':run.assisted?'guided':run.guess?'guessed':'clean'
 const event={id:run.id,at,date:day(),qid:q.id,subject:q.subject,secs:Math.max(1,Math.round((at-run.at)/1000)),
  result,tag:'',clue:'',practice:true}
 if(marks!=null)Object.assign(event,{marks,possible:q.marks,assisted:run.assisted||!!run.guess})
 return [{...run,done:{result,index,marks},results:[...run.results,result]},[['boardtry/'+event.id,event],['local/lastAttempt',at]]]
}

function Instant({model,pick}){
 const {q}=pick
 const [run]=useState(()=>start(model,pick))
 const busy=useRef(false)
 async function answer(right,index){
  if(busy.current)return
  busy.current=true
  try{
   const [next,extra]=submission(run,q,right,index)
   await batch([[key,next],...extra])
  }catch{busy.current=false;toast.error('Could not save this answer. Try again.')}
 }
 return <div className="pInstant" aria-label="Answer from memory">
  {shuffled(q,run.seed).map((v,i)=><button key={i} onClick={()=>answer(v.correct,i)}>{v.label}</button>)}
 </div>
}

function MarkPaper({q,run,write,attempt}){
 const checks=run.checks||[]
 return <div className="pMarks">
  <b>Tick only the steps on your page</b>
  {q.answer.split('//').map((line,i)=><label key={i}>
   <input type="checkbox" checked={checks.includes(i)} onChange={e=>write({...run,checks:e.target.checked?[...checks,i]:checks.filter(n=>n!==i)})}/>
   <span>{line}</span>
  </label>)}
  <button className="pMain" onClick={()=>attempt(checks.length===q.marks,null,checks.length)}>Save {checks.length} of {q.marks} marks</button>
 </div>
}
export function PracticeStart(){
 const version=useData()
 const minute=Math.floor(Date.now()/60000)
 const [model,pick]=React.useMemo(()=>{
  const m=board()
  return [m,current(m)]
 },[version,minute])
 const {q,run,reason}=pick||{}
 const timer=get('clock/current')
 if(!q||activeBoard()||timer?.phase==='rest'&&timer.id||get('local/calm')?.end>Date.now())return null
 const {today,damage}=model.bossState
 const feedback=run?.done&&({clean:'Correct on your own. ',missed:'Check this step. ',guided:'With help. ',guessed:'Good guess. '}[run.done.result]+q.answer.replaceAll('//',' '))
 const direct=!run&&q.choices.length===4&&pcm.includes(q.subject)
 return <section className={'pStart'+(direct?' direct':'')}><a className="tryNow" href="#Practice">
  <div><small>{run?'Pick up here':reason} · {q.subject} · {q.chapter}</small>
   <strong>{feedback||q.prompt.replaceAll('//',' ')}</strong>
   <span>{today?today+' tried today · '+damage+' solved without help':'Try one from memory. Get a hint if you need it.'}</span>
  </div><b>{feedback?'Next step':run?'Resume':'Study one question'} <ArrowRight size={18}/></b>
 </a>
 {direct&&<Instant key={JSON.stringify(q)+day()+model.log.length} model={model} pick={pick}/>}
 </section>
}

// Keep recovery cues and unfinished work off the sync bus. Returning to the
// tab offers a cue without presuming that a trip to a textbook was a lapse.
function Reset({hint,onHint}){
 const [mode,set]=useState('')
 useEffect(()=>{
  let away=0
  const offer=setTimeout(()=>{
   if(!document.hidden&&document.hasFocus()&&!hint)set(m=>m||'stalled')
  },75000)
  function back(){set(m=>m||'back')}
  function visibility(){
   if(document.hidden)away=Date.now()
   else if(away&&Date.now()-away>=30000)back()
  }
  document.addEventListener('visibilitychange',visibility)
  window.addEventListener('practice-return',back)
  return ()=>{
   clearTimeout(offer)
   document.removeEventListener('visibilitychange',visibility)
   window.removeEventListener('practice-return',back)
  }
 },[hint])
 const actions={
  'Too much': 'Leave the rest of the syllabus for later. Read the last sentence. Say what you need to find, even if you can’t solve it yet.',
  'I keep scrolling': 'Put the distracting screen out of reach or close that tab. If you reach for it again, read the question aloud and write one thing you know.',
  'I’m tired': 'Look away and rest your eyes. Get water or take a proper break if you need one. This question will be here when you return.'
 }
 if(!mode)return <button className="pPlain" onClick={()=>set('choose')}><RotateCcw size={15}/>I lost focus</button>
 return <div className="pReset">
  <b>{mode==='stalled'?'Still thinking? Try writing just the given values.':mode==='back'?'Welcome back. Try one step.':mode==='choose'?'What’s in the way?':mode}</b>
  {actions[mode]&&<p>{actions[mode]}</p>}
  {mode==='choose'&&<div className="pRow">{Object.keys(actions).map(k=><button key={k} onClick={()=>set(k)}>{k}</button>)}</div>}
  <div className="pRow">{!hint&&<button onClick={()=>{onHint();set('')}}>Give me a first step</button>}
   <button className="pPlain" onClick={()=>set('')}>Back to question</button></div>
 </div>
}

function Recall({q,onClose}){
 const [show,reveal]=useState(false)
 return <div className="pResult"><b>From memory</b>
  <p>Cover your notes. Explain the first step, then give your answer out loud or on paper.</p>
  {show?<><Solution q={q}/><button onClick={onClose}>Back to feedback</button></>:
   <button onClick={()=>reveal(true)}>Check my recall</button>}
  <small>Practice only · Your first attempt stays saved.</small>
 </div>
}
function Solution({q}){
 return <div className="pSolution">{q.choices.length>0&&<strong>{q.choices[0]}</strong>}<Text value={q.answer}/></div>
}
function nextDate(d){
 if(d===day())return 'After two other questions or on another day'
 return 'Next review · '+new Date(d+'T00:00:00Z').toLocaleDateString('en-GB',{day:'numeric',month:'short',timeZone:'UTC'})
}
export default function Practice(){
 useData()
 const m=board()
 const [run,set]=useState(()=>{
  const method=takeMethod(),pick=current(m,method)
  if(!pick||pick.run)return pick?.run
  const fresh=start(m,pick)
  return method==='example'?{...fresh,help:2,assisted:true}:fresh
 })
 const busy=useRef(false)
 const [recall,cover]=useState(false)
 const q=run&&m.deck.find(q=>q.id===run.qid&&usable(q)&&JSON.stringify(q)===run.card)
 // Persist the exact order before a switch to another page, even on the first question.
 useEffect(()=>{if(run&&get(key)!==run)put(key,run)},[])
 useEffect(()=>{window.scrollTo(0,0)},[run?.id,recall,run?.done,run?.compare])
 useEffect(()=>{
  if(run?.help)document.querySelector('.pHint')?.scrollIntoView({block:'nearest'})
 },[run?.help])
 async function write(next,extra=[]){
  if(busy.current)return
  busy.current=true
  try{
   await batch([[key,next],...extra])
   if(!next){if(location.hash==='#Practice')location.hash='Camp';return}
   if(next.id!==run?.id){cover(false)}
   set(next)
  }catch{toast.error('Could not save this step. Check storage and try again.')}
  finally{busy.current=false}
 }
 if(activeBoard())return <a className="tryNow" href="#Boards">Return to your active Boards question →</a>
 if(!q)return <div className="oneDesk"><h1>{run?'The question changed on another device.':'No questions ready in the bank.'}</h1>
  <p>Check your questions in Boards or come back after a break.</p>
  <div className="pRow">{recommend(m)&&<button onClick={()=>write(start(m,recommend(m)))}>Pick a new question</button>}<a href="#Boards">Open Boards</a></div></div>
 const {help,done,results,assisted,compare}=run
 const order=shuffled(q,run.seed)
 const original=paperBank.find(p=>p.id===q.id&&JSON.stringify(p)===JSON.stringify(q))
 const {hint,example}=original||firstStep(q)
 const attempt=(...args)=>{
  if(!done&&!busy.current)write(...submission(run,q,...args))
 }
 const advance=(pick,subject=run.subject,history=results)=>write(start(m,pick,subject,history))
 const next=done&&recommend(m,{subject:run.subject,omit:q.id})
 const linked=done&&q.choices.length>0&&transfer(m,q)
 const paper=linked||done&&recommend(m,{subject:q.subject,omit:q.id,paper:true})
 const finished=results.length>=setSize
 const due=m.seen.get(q.id)?.review?.due
 const assist=n=>write({...run,help:n,assisted:true})
 const total=results.filter(r=>r==='clean').length
 const scores=m.log.filter(a=>a.date===day()&&Number.isInteger(a.marks)&&Number.isInteger(a.possible)&&a.possible>0&&!a.assisted&&pcm.includes(a.subject))
 const tally=k=>scores.reduce((sum,a)=>sum+a[k],0)
 const pin=get('local/openPractice',false)
 return <div className="oneDesk">
  <div className="pRow pHead"><small><BookOpen size={16}/> One question</small>
   <a href="#Camp">{done?'Back to Camp':'Save for later'} <ChevronRight size={15}/></a></div>
  <article className="pQuestion">
   <div className="pRow pHead">
    <small>{run.reason} · {q.subject}</small>
    {!done&&!compare&&<select aria-label="Practice subject" value={run.subject} onChange={e=>{
     const subject=e.target.value,pick=recommend(m,{subject})
     if(pick)pick.q.id===q.id?write({...run,subject,reason:pick.reason}):advance(pick,subject)
     else toast('Nothing ready in this subject. Try another or check the bank.')
    }}><option value="">Pick for me</option>{subjects.map(s=><option key={s}>{s}</option>)}</select>}
   </div>
   <div className="pTopic">{q.chapter}</div>
   <h1><Text value={q.prompt}/></h1>
   {recall?<Recall q={q} onClose={()=>cover(false)}/>:done?<div className="pResult" role="status">
    <b>{{clean:'Correct on your own',guided:'Correct with help',guessed:'Good guess. Try it later from memory.',missed:'Here’s how to work it out.'}[done.result]}</b>
    {done.result==='missed'&&done.index!==null&&<p>Your answer · {order[done.index]?.label}</p>}
    {done.marks!=null&&<p>{done.marks} / {q.marks} self-marked · {assisted||run.guess?'With support':'Independent'}
     {done.marks<q.marks&&' · Cover the solution and redo step '+(q.answer.split('//').findIndex((_,i)=>!run.checks?.includes(i))+1)}</p>}
    <Solution q={q}/>
    {due&&<small>{nextDate(due)}</small>}
    <div className="pRow">
     {done.result!=='clean'&&<button className="pMain" onClick={()=>cover(true)}>Cover and recall</button>}
     {!finished&&linked&&<button className={done.result==='clean'?'pMain':''} onClick={()=>advance(linked,run.subject,[])}>Write it out · {linked.q.marks} marks</button>}
     {!finished&&next&&<button className={!linked&&done.result==='clean'?'pMain':''} onClick={()=>advance(next)}>One more <ArrowRight size={16}/></button>}
     <button onClick={()=>write(null)}>Finish here</button>
    </div>
    {finished&&<div className="pFinish"><b>Three attempts · {total} correct on your own</b>
     <p>{paper?'Try '+paper.q.chapter+' on paper, or take a break. Show the steps you’d want the examiner to see.':'Take a break. When you return, explain one answer without looking.'}</p>
     <div className="pRow">
      {paper&&<button onClick={()=>advance(paper,run.subject,[])}>Try a written question</button>}
      {next&&<button onClick={()=>advance(next,run.subject,[])}>Another short set</button>}
     </div></div>}
   </div>:compare?<div className="pResult">
    {original?<MarkPaper q={q} run={run} write={write} attempt={attempt}/>:<><b>Compare with your work</b><Solution q={q}/>
    <div className="pRow"><button onClick={()=>attempt(true)}>I got it</button><button onClick={()=>attempt(false)}>Missed a step</button></div></>}
   </div>:<>
    {help>0&&<div className="pHint" role="status"><b>{help===1?'First step':'A different example'}</b>
     <p>{help===1?hint:example}</p>
     <div className="pRow">{help===1?<button onClick={()=>assist(2)}>Show an example</button>:
       <button onClick={()=>attempt(false)}>I don’t know · show me</button>}
      <button onClick={()=>assist(0)}>Cover and try</button></div>
    </div>}
    {order.length?<div className="pAnswers">{order.map((v,i)=><button key={i} onClick={()=>attempt(v.correct,i)}>
     <span>{'ABCD'[i]}</span><span>{v.label}</span></button>)}</div>:
     <><p>{q.marks} marks · Write on paper first. Show your reasoning.</p>
      <button className="pMain" onClick={()=>write({...run,compare:true})}>Compare my work</button></>}
    <div className="pRow pTools">{!help&&<button onClick={()=>assist(1)}><Lightbulb size={16}/>First step</button>}
     {assisted?<small>Guided · Try again later without help</small>:<label><input type="checkbox" checked={!!run.guess} onChange={e=>write({...run,guess:e.target.checked})}/> I’m guessing</label>}
    </div>
    {!!order.length&&<Reset key={run.id} hint={help} onHint={()=>assist(1)}/>}
   </>}
  </article>
  {scores.length>0&&<small>Today · {tally('marks')} / {tally('possible')} independent written marks · self-checked</small>}
  <div className="pRow pFoot">
   <small>{results.length?results.length+' tried · '+total+' independent':'No countdown · Stop after one'}</small>
   <label><input type="checkbox" checked={pin} onChange={()=>batch([['local/openPractice',!pin],['local/openBoards',false]])}/> Open here on launch</label>
  </div>
 </div>
}
