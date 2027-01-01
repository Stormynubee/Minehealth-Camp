import React,{useEffect,useState} from 'react'
import {toast} from 'sonner'
import {all,batch,day as today,get,put,uid} from './store'
import {progress} from './boardEngine'
import {studyPlan} from './studyPlan'
import {isPreboard,pcmId} from './preboard'
import {clockText,lectureNow} from './lectures'
import {useTick} from './components/Pomodoro'
import {roundOptions} from './pcmRounds.mjs'
import './pcm.css'

const marksLabel=q=>q.marks+(q.marks===1?' mark':' marks')
export function PackLink(){
 return studyPlan()[0].pcm?<a className="pcmLink" href="#PCM">PCM 300 · papers & guides →</a>:null
}
function Today({seen}){
 useTick()
 const view=lectureNow()
 if(!view)return null
 const blocks=view.day.entries.filter(b=>b.kind==='study')
 if(!blocks.length)return null
 const minutes=blocks.reduce((n,b)=>n+b.credit,0)
 return <details key={view.date} className="pcmDay">
  <summary>Today in order · {Math.floor(minutes/60)} h {minutes%60} min planned</summary>
  <p>{view.day.brief}</p>
  {blocks.map(b=><div key={b.id} aria-current={view.slot===b?'time':undefined}>
   <b>{clockText(b.start)} · {b.shortName}</b> {get('plan/'+b.id)?'✓ Done':view.slot===b?'· Now':''}
   {!!b.questions.length&&<div className="pcmLinks">{b.questions.map(code=>
    <a key={code} href={'#PCM/'+code}>{code}{seen.has(pcmId(code))?' · attempted':''}</a>
   )}</div>}
  </div>)}
  <small>IST · Active study includes timed practice. Leave optional work for spare time.</small>
 </details>
}
function Starter({item}){
 return <details className="pcmText"><summary>{item.title}</summary><p>{item.body}</p>
  <details><summary>Check after attempting</summary><p>{item.check}</p></details></details>
}
function Papers({papers,phase}){
 return papers.map(p=><div className="pcmLinks" key={p.subject}><strong>{p.subject}</strong>
  {phase!=='Mark'&&<a href={p.paper} target="_blank" rel="noreferrer">Sample paper ↗</a>}
  {phase!=='Mock'&&<a href={p.scheme} target="_blank" rel="noreferrer">Marking scheme ↗</a>}
  {!phase&&<a href={p.syllabus} target="_blank" rel="noreferrer">Syllabus ↗</a>}</div>)
}
function Mark({day}){
 const key='mock/'+day.date,saved=get(key)
 return <details><summary>{saved?'Marked · '+saved.score+' / '+saved.possible:'Record mock score and repairs'}</summary>
  <form className="pcmForm" key={key} onSubmit={async e=>{
   e.preventDefault()
   const data=Object.fromEntries(new FormData(e.currentTarget))
   if(+data.score + +data.blank>+data.possible)return toast.error('Earned and blank marks exceed the paper total.')
   await put(key,{...data,subject:day.mock,possible:+data.possible})
   toast.success('Mock saved')
  }}>
   <label>Maximum for the paper or section<input name="possible" type="number" min="1" max={day.maximum} required defaultValue={saved?.possible||day.maximum}/></label>
   {['score','blank'].map(k=><label key={k}>{k==='score'?'Earned':'Blank marks'}<input type="number" name={k} min="0" max={day.maximum} step=".5" required defaultValue={saved?.[k]}/></label>)}
   <label>Timing, two repairs and cold retry<textarea name="notes" maxLength="1500" defaultValue={saved?.notes}/></label>
   <button>Save mock</button>
  </form></details>
}
// Choose at most two unresolved losses in the tracker's own retry windows.
// The original practice queue and the private bank keep independent card IDs.
function Recovery({slot,pack,links}){
 const attempts=all('boardtry').filter(a=>typeof a.qid==='string'&&a.qid.startsWith('PB-')).sort((a,b)=>b.at-a.at)
 const losses=(slot.retryCodes||[]).map(code=>attempts.find(a=>a.qid===pcmId(code)))
  .filter(a=>a&&a.result!=='clean')
  .sort((a,b)=>(b.possible-b.marks)-(a.possible-a.marks)).slice(0,2)
 const first=pack.bank.find(q=>q.code===slot.questions[0])
 const times=first?attempts.filter(a=>a.subject===first.subject&&a.possible===first.marks&&a.secs>0)
  .slice(0,3).map(a=>(a.secs+a.fixSecs)/60).sort((a,b)=>a-b):[]
 const typical=times.length>=2?Math.ceil(times.length===2?(times[0]+times[1])/2:times[1]):0
 const practice=slot.steps.filter(s=>s.practice===true)
 const budget=practice.length?practice.reduce((n,s)=>n+s.end-s.start,0):Math.round(({Learn:35,Short:40,Repair:60,Split:25}[slot.phase]||0)*
  (slot.end-slot.start)/({Short:90,Split:90}[slot.phase]||120))
 return <>
  {!!losses.length&&<div>Cold retry · pick one loss within recall time. Skip if it would displace the next task.
   {links(losses.map(a=>a.qid.slice(3)))}</div>}
  {!!typical&&budget&&<small>Recent {first.marks}-mark work took about {typical} min including fixes.
   {' '}{budget} min for attempts and corrections together. {typical>budget?'Choose one subpart and mark it.':'Keep time for NCERT. Stop when the window ends.'}</small>}
 </>
}
export function BlockTools({slot,day,minute}){
 const pack=studyPlan()[0].pcm
 if(!pack||!isPreboard(slot)||slot.kind!=='study')return null
 const {phase,steps,questions,extras}=slot
 // Older packs placed both later diagnostics in one split block.
 const starters=pack.starters.filter((item,i)=>item.blockId?item.blockId===slot.id:
  i===0?questions.includes('P61'):phase==='Split')
 const step=steps.find(s=>s.start<=minute&&minute<s.end)
 const links=codes=><div className="pcmLinks">{codes.map(code=>{
  const q=pack.bank.find(x=>x.code===code)
  return <a key={code} href={'#PCM/'+code}>{code} · {q.topic} · {marksLabel(q)}</a>
 })}</div>
 return <div className="pcmTools">
  {day.edited&&!!starters.length&&<small>Use the updated times above. The guide keeps the original timings.</small>}
  {step&&<strong>Now · {step.label} · until {clockText(step.end)}</strong>}
  {!!steps.length&&<details><summary>{slot.credit} active minutes · see pacing</summary>
   {steps.map(s=><div key={s.start}><b>{clockText(s.start)}–{clockText(s.end)}</b> {s.label}</div>)}</details>}
  {starters.map(item=><Starter key={item.title} item={item}/>)}
  {(!!slot.retryCodes.length||!!questions.length)&&<Recovery slot={slot} pack={pack} links={links}/>}
  {!!questions.length&&<div>After NCERT and a model{links(questions)}</div>}
  {!!extras.length&&<details><summary>Optional · replace repetition only</summary>{links(extras)}</details>}
  {['Mock','Mark'].includes(phase)&&<Papers phase={phase} papers={pack.papers.filter(p=>p.subject.startsWith(day.mock==='Maths'?'Mathematics':day.mock))}/>}
  {phase==='Mark'&&<Mark day={day}/>}
  {step&&<details><summary>If behind</summary>{day.note}</details>}
 </div>
}

function RoundPicker({rows,seen,ready,start}){
 const {recall,repairs,mixed}=roundOptions(rows,seen,ready,pcmId)
 const [choice,choose]=useState('')
 const cause=repairs.has(choice)?choice:repairs.keys().next().value
 const fixes=repairs.get(cause)?.slice(0,3)||[]
 const launch=(mode,list)=> <button disabled={!list.length} onClick={()=>start({mode,list,index:0,marks:0})}>
  {list.length?'Start · '+list.length+' Q':'None ready'}</button>
 return <details className="pcmRounds">
  <summary>Practice rounds · recall, repair or mix</summary>
  <small>Uses the filters above. Each saved answer counts in your bank. Stop when your study block ends.</small>
  <div><section><b>Cold recall</b><p>Oldest due first. Write the rule and solve from memory before checking.</p></section>
   {launch('Cold recall',recall)}</div>
  <div><section><b>Repair a mistake</b><p>Retry one cause, largest mark loss first. Compare your old cue after solving.</p>
   {cause&&<select aria-label="Mistake to repair" value={cause} onChange={e=>choose(e.target.value)}>
    {[...repairs].map(([tag,items])=><option key={tag} value={tag}>{tag} · {items.length}</option>)}</select>}
   {!cause&&<small>No ready misses, guesses or assisted answers here.</small>}</section>
   {launch('Repair',fixes)}</div>
  <div><section><b>Mixed set</b><p>Choose the method yourself. Switch subjects or chapters where possible.</p>
   {!!mixed.length&&<small>{mixed.map(q=>q.code).join(' → ')} · {mixed.reduce((sum,q)=>sum+q.marks,0)} marks</small>}</section>
   {launch('Mixed set',mixed)}</div>
 </details>
}
function Round({round,setRound,attempts}){
 const {mode,list,index,marks}=round,q=list[index]
 const history=q?attempts.filter(a=>a.qid===pcmId(q.code)):[]
 const total=list.reduce((sum,item)=>sum+item.marks,0)
 return <div className="pcm">
  <section className="lessonCard pcmRoundHead">
   <div className="pcmLinks"><b>{mode} · {q?('Question '+(index+1)+' of '+list.length):'Complete'}</b>
    <button onClick={()=>setRound(null)}>{q?'End round':'Back to bank'}</button></div>
   <progress aria-label="Questions saved" value={index+Number(!!round.saved)} max={list.length}/>
   {q?<small>{index+Number(!!round.saved)} saved · Ending keeps saved work only.</small>:<strong>{marks} / {total} marks · Review misses when Retry shows them.</strong>}
  </section>
  {q&&<Question key={q.code} q={q} attempts={history} mode={mode} onSaved={()=>setRound(current=>current===round?{...round,saved:true}:current)} onNext={earned=>{
   setRound({...round,saved:false,index:index+1,marks:marks+earned})
   window.scrollTo(0,0)
  }} last={index===list.length-1}/>}
 </div>
}
function Question({q,attempts,mode,onSaved,onNext,last}){
 const [start]=useState(Date.now),[revealed,reveal]=useState(0),[confidence,rate]=useState(''),[saved,finish]=useState(false)
 const [busy,lock]=useState(false)
 const [previous]=useState(attempts[0])
 async function record(e){
  e.preventDefault()
  if(busy||saved)return
  const form=Object.fromEntries(new FormData(e.currentTarget)),marks=Number(form.marks)
  const result=confidence==='Guessed'?'guessed':confidence==='Assisted'?'guided':marks===q.marks?'clean':'missed'
  const at=Date.now(),id=uid(),secs=Math.round(Number(form.attempt)*60)
  const event={id,at,date:today(),qid:pcmId(q.code),subject:q.subject,practice:true,marks,possible:q.marks,
   confidence,assisted:['guided','guessed'].includes(result),result,secs,fixSecs:Math.round(Number(form.fix)*60),tag:form.cause,clue:form.cue}
  lock(true)
  try{
   await batch([['boardtry/'+id,event],['local/lastAttempt',at]])
   finish(event)
   onSaved?.()
  }finally{lock(false)}
 }
 return <article className="lessonCard pcmText">
  {!mode&&<div className="pcmLinks"><a href="#PCM">← Bank</a><a href="#Camp">Current block</a><a href="#Focus/schedule">Schedule</a></div>}
  {mode&&!revealed?<small>{marksLabel(q)} · Write your method first</small>:<><small>{q.subject} · {q.chapter} · {marksLabel(q)}</small>
  <h2>{q.code} · {q.topic}</h2>
  <b>{q.priority} · {q.session}</b>
  <small>{q.meta} · PCM-300 pp. {q.qPage} / {q.keyPage}</small>
  </>}
  {q.note&&<strong>{q.note}</strong>}
  <p>{q.prompt}</p>
  {!revealed?<><p>Try on paper. If stuck after 4–5 minutes, mark it assisted and work through the model.</p>
   <label>Before checking <select value={confidence} onChange={e=>rate(e.target.value)}><option value="">Confidence</option>
    {['Confident','Unsure','Guessed','Assisted'].map(s=><option key={s}>{s}</option>)}</select></label>
   <button className="primary" disabled={!confidence} onClick={()=>reveal(Date.now())}>Reveal worked solution</button></>:<>
   <details open><summary>{q.code} · worked solution</summary><p>{q.answer}</p>
    {q.plot&&<img src={'data:image/png;base64,'+q.plot} alt={q.topic+' · solution diagram'}/>}</details>
   <p>Cover the key and redo the first wrong step. {q.retry&&'If missed · '+q.retry}</p>
   {mode==='Repair'&&previous&&<aside className="pcmCue"><b>Last attempt · {previous.marks}/{previous.possible} · {previous.tag||previous.confidence}</b>
    <p>{previous.clue||'Find the first step that cost marks.'}</p>Did the same slip recur? Write a cue for next time.</aside>}
   {!saved?<form className="pcmForm" onSubmit={record}>
    <label>Marks out of {q.marks}<input name="marks" required type="number" min="0" max={q.marks} step=".5"/></label>
    <div className="pcmLinks"><label>Try min<input name="attempt" type="number" min="0" max="600" step="any" required defaultValue={Math.min(600,Math.round((revealed-start)/6000)/10)}/></label>
     <label>Fix min<input name="fix" type="number" min="0" max="600" step="any" required defaultValue="0"/></label></div>
    <label>Cause<input name="cause" maxLength="80" placeholder="Sign, units, setup…"/></label>
    <label>First wrong step and corrective cue<textarea name="cue" maxLength="600"/></label>
    <button className="primary" disabled={busy}>Save attempt</button>
   </form>:<strong>Attempt saved · {saved.marks} / {q.marks}</strong>}
   {attempts.map(a=><p key={a.id}>{a.date} · {a.confidence} · {a.marks}/{a.possible} · {a.secs}s + {a.fixSecs}s · {a.tag} {a.clue}</p>)}
   {mode?saved&&<button className="primary" onClick={()=>onNext(saved.marks)}>{last?'See round score':'Next question →'}</button>:<a href="#PCM">← Back to bank</a>}
  </>}
 </article>
}
export default function Pcm(){
 const [round,setRound]=useState(null)
 const [hash,route]=useState(location.hash),[query,search]=useState(''),[subject,choose]=useState(''),
  [priority,rank]=useState(''),[state,filter]=useState(''),[chapter,setChapter]=useState('')
 useEffect(()=>{const onHash=()=>{setRound(null);route(location.hash)};window.addEventListener('hashchange',onHash);return()=>window.removeEventListener('hashchange',onHash)},[])
 const pack=studyPlan()[0].pcm
 if(!pack)return <section className="lessonCard">Load the private PCM schedule in Focus → Schedule → Load study plan.<a href="#Focus/schedule">Open schedule →</a></section>
 const attempts=all('boardtry').sort((a,b)=>b.at-a.at)
 const {seen,due}=progress(attempts,today()),ready=new Set(due.filter(r=>r.ready).map(r=>r.id))
 if(round)return <Round round={round} setRound={setRound} attempts={attempts}/>
 const selected=pack.bank.find(q=>q.code===hash.slice(5))
 if(selected)return <Question key={selected.code} q={selected} attempts={attempts.filter(a=>a.qid===pcmId(selected.code))}/>
 const pool=pack.bank.filter(q=>!subject||q.subject===subject)
 const chapters=[...new Set(pool.map(q=>q.chapter))].sort()
 const rows=pool.filter(q=>{
  const id=pcmId(q.code),term=query.trim().toLowerCase()
  return (!chapter||q.chapter===chapter)&&(!priority||q.priority===priority)&&
   (!state||(state==='Retry'?ready.has(id):seen.has(id)===(state==='Attempted')))&&
   (/^[pcm]\d+$/.test(term)?q.code.toLowerCase()===term:[q.code,q.chapter,q.topic,q.prompt].join(' ').toLowerCase().includes(term))
 })
 const count=pack.bank.filter(q=>seen.has(pcmId(q.code))).length
 const options=items=>items.map(s=><option key={s}>{s}</option>)
 return <div className="pcm">
  <section className="lessonCard">
   <div className="pcmLinks"><a href="#Focus/schedule">← Schedule</a><a href="#Camp">Current block</a><b>{count} / 300 attempted</b></div>
   <Today seen={seen}/>
   <p>Follow the scheduled essentials. Optional items can replace repetition. Deferred questions stay here for later. These are practice analogues.</p>
   <details><summary>Study methods, diagnostics and catch-up rules</summary>
    {pack.starters.map(item=><Starter key={item.title} item={item}/>)}
    {studyPlan().some(d=>d.edited)&&<p>Guides show the original times. Follow your edited schedule for live timings.</p>}
    {pack.guide.map(g=><details className="pcmText" key={g.title}><summary>{g.title}</summary><p>{g.body}</p></details>)}
   </details>
   <details><summary>Official papers, marking schemes and syllabuses</summary>
    <p>Use the course on your school notice. Offline copies are in CBSE-mocks.zip. The original plan, tracker, practice PDFs and worked books are in the private folder.</p>
    <Papers papers={pack.papers}/></details>
   <input type="search" aria-label="Search PCM" placeholder="Question ID, topic or text" value={query} onChange={e=>search(e.target.value)}/>
   <div className="pcmFilters">
    <select aria-label="PCM subject" value={subject} onChange={e=>{choose(e.target.value);setChapter('')}}><option value="">All subjects</option>{options(['Physics','Chemistry','Maths'])}</select>
    <select aria-label="Chapter" value={chapter} onChange={e=>setChapter(e.target.value)}><option value="">All chapters</option>{options(chapters)}</select>
    <select aria-label="Priority" value={priority} onChange={e=>rank(e.target.value)}><option value="">All priorities</option>{options(['Essential','Optional','Deferred'])}</select>
    <select aria-label="Attempt status" value={state} onChange={e=>filter(e.target.value)}><option value="">All progress</option>{options(['Unseen','Attempted','Retry'])}</select>
   </div>
   <small>{rows.length} results · Retry shows ready reviews. Use your scheduled review time.</small>
   <RoundPicker rows={rows} seen={seen} ready={ready} start={r=>{setRound(r);window.scrollTo(0,0)}}/>
  </section>
  {rows.map(q=>{
   const id=pcmId(q.code),last=seen.get(id)?.last
   return <a className="pcmRow" key={id} href={'#PCM/'+q.code}>
    <b>{q.code}</b><span>{q.topic}<small>{q.chapter} · {marksLabel(q)}</small></span>
    <span>{q.priority}<small>{last?last.marks+'/'+q.marks+(ready.has(id)?' · Retry':''):q.session}</small></span>
   </a>
  })}
 </div>
}
