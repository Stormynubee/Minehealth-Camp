import React,{useState} from 'react'
import {BookOpen,Eye,Swords} from 'lucide-react'
import {all,day,get} from './store'
import {studyPlan} from './studyPlan'
import {subjects} from './boardEngine'
import {moves} from './battleEngine'
import {confidenceLevels,gradeStudy,selectStudy,studyAttempt,studySubjects} from './battleStudy.js'
import './battleStudy.css'

export function studyDeck(subject,config){
 return selectStudy(studyPlan(),config?all('boardtry'):[],day(),subject,config)
}

export function BattleDeck({study,setStudy,subject,filter,deck,available}){
 const count=study?deck.cards.length:available
 return <div className="battleDeck">
 {!!deck.bank.length&&<div className="studySwitch" role="group" aria-label="Battle deck">
  <button aria-pressed={!study} onClick={()=>setStudy(null)}><Swords size={16}/> Quick</button>
  <button aria-pressed={!!study} onClick={()=>{
   if(study)return
   const chosen=studySubjects.includes(subject)?subject:'Mix'
   filter(chosen)
   const today={scope:'Today',priority:'',chapter:''}
   setStudy(studyDeck(chosen,today).cards.length?today:{...today,scope:'All'})
  }}><BookOpen size={16}/> PCM 300</button>
 </div>}
 <label>{study?'Study on paper':'Quick checks'} · {count} {count===1?'card':'cards'}
 <select value={subject} onChange={e=>{
  filter(e.target.value)
  if(study)setStudy({...study,chapter:''})
 }}><option value="Mix">Mixed subjects</option>
 {(study?studySubjects:subjects).map(s=><option key={s}>{s}</option>)}</select></label>
 {study&&<>
 <label>Question set<select value={study.scope} onChange={e=>setStudy({...study,scope:e.target.value})}>
 <option value="All">Full bank</option><option value="Today">Today’s work</option><option value="Retry">Retry mistakes</option></select></label>
 <label>Priority<select value={study.priority} onChange={e=>setStudy({...study,priority:e.target.value})}>
 <option value="">All priorities</option>{['Essential','Optional','Deferred'].map(p=><option key={p}>{p}</option>)}</select></label>
 <label>Chapter<select value={study.chapter} onChange={e=>setStudy({...study,chapter:e.target.value})}>
 <option value="">All chapters</option>{deck.chapters.map(c=><option key={c}>{c}</option>)}</select></label>
 <small role="status">{count?'Only full marks without help or guessing land a hit.':
 study.scope==='Retry'?'No unresolved attempts here. Try the full bank.':
 study.scope==='Today'?'No matching work today. Try the full bank.':'No matches. Clear a filter.'}</small>
 </>}
 </div>
}

function Solution({q,open}){
 return <details className="studySolution" open={open}>
 <summary>Worked solution · p. {q.keyPage}</summary>
 <p>{q.answer}</p>
 {q.plot&&<img src={'data:image/png;base64,'+q.plot} alt={q.topic+' · solution diagram'}/>}
 </details>
}

export function StudyTurn({run,q,onSubmit,onReveal}){
 const [choice,rate]=useState(''),[score,mark]=useState('')
 const confidence=run.confidence||choice,revealed=run.revealed
 const outcome=run.result,event=outcome&&get('boardtry/'+run.id+'-'+run.turn)
 if(!q)return <div className="bKey retry">This card needs the original PCM 300 pack. Sync your study plan to resume.</div>
 const result=score===''?null:gradeStudy(confidence,+score,q.marks)
 const power=moves[run.move||0].name
 function record(e){
  e.preventDefault()
  if(!result||outcome)return
  const data=new FormData(e.currentTarget)
  onSubmit(studyAttempt(run,q,confidence,+score,data.get('tag'),data.get('clue'),revealed,Date.now(),day()))
 }
 return <article className="studyTurn">
 <div className="bMeta"><b>{q.code} · {q.subject}</b>{q.chapter}<span>{q.priority} · {q.marks} {q.marks===1?'mark':'marks'}</span></div>
 <h2 className="bPrompt">{q.topic}</h2>
 <small>{q.session} · {q.meta} · p. {q.qPage}</small>
 {q.note&&<strong>{q.note}</strong>}
 <p>{q.prompt}</p>
 {outcome?<><div role="status" className={'bKey'+(outcome.right?'':' retry')}>
 <b>{outcome.right?'Clean solve':'Saved for retry'}{event&&' · '+event.marks+' / '+event.possible+' · '+event.confidence}</b>
 {event?.clue&&<p>{event.clue}</p>}
 {!outcome.right&&q.retry&&<p>{q.retry}</p>}</div>
 <Solution q={q} open={false}/></>:!revealed?<>
 <b>Solve on paper first. How did it go?</b>
 <div className="studyRatings" role="group" aria-label="Confidence">
 {confidenceLevels.map(c=><button key={c} aria-pressed={confidence===c} onClick={()=>rate(c)}>{c}</button>)}
 </div>
 <small>Full marks on your own land a hit. Guessed or assisted work goes to retry.</small>
 <button className="bAction" disabled={!confidence} onClick={()=>onReveal(confidence)}><Eye size={17}/> Reveal worked solution</button>
 </>:<>
 <small>Confidence locked · {confidence}</small>
 <Solution q={q} open/>
 <form onSubmit={record}>
 <label>Marks earned out of {q.marks}<select required value={score} onChange={e=>mark(e.target.value)}>
 <option value="">Choose marks</option>
 {Array.from({length:q.marks*2+1},(_,i)=><option key={i} value={i/2}>{i/2}</option>)}</select></label>
 {result&&result!=='clean'&&<strong>Cover the solution and redo the first wrong step. {q.retry}</strong>}
 <label>Cause<input name="tag" placeholder="Sign, setup, units…" maxLength={80}/></label>
 <label>Correction or recall cue<textarea name="clue" maxLength={600} rows={2} placeholder="What will you do differently next time?"/></label>
 <small role="status">{!result?'Choose marks to check your attack.':result==='clean'?'Clean solve · '+power+' will hit.':'Saved for retry on submit · '+(run.move===1?'Shield blocks the miss.':'No damage to the boss.')}</small>
 <button className="bAction" disabled={!result}><Swords size={17}/> Save attempt · {power}</button>
 </form></>}
 </article>
}
