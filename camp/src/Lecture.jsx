import React from 'react'
import {get,put,uid} from './store'
import {lectureNow,clockText} from './lectures'
import {stamp,useTick} from './components/Pomodoro'
import {studyPlan,requestTimetable} from './studyPlan'
import {startLessonQuestion} from './Practice'
import {BlockTools,PackLink} from './Pcm'
import paper from './pcmPaper.json'
import Item from './Items'
import './lecture.css'

const labels=['Watch the lecture','Follow a worked example','Try it on paper','Check and correct']
const actions=['Lecture watched','Example followed','I tried it','I checked my work']
const cues=['Pause at each new idea. Draw or explain it before continuing.','Pause before the next line. Predict it, then compare.','Cover the solution. Attempt one fresh question without help.','Mark the first wrong step. Write a corrected line and a retry for tomorrow.']
function Guided({slot,left}){
 const key='lesson/'+slot.id
 const stage=[0,1,2,3,4].includes(get(key))?get(key):0
 const targets=Array.isArray(slot.questions)?slot.questions.map(id=>paper.find(q=>q.id===id&&q.subject===slot.subject)).filter(Boolean):[]
 const span=slot.end-slot.start,start=[0,50,80,110,120].map(t=>Math.round(t*span/120))
 return <>
  <div className="lessonSteps" aria-label={stage+' of 4 steps complete'}>{['Lecture','Example','Attempt','Correct'].map((s,i)=><span key={s} className={i<stage?'passed':i===stage?'doing':''}>{i<stage?'✓ ':''}{s}</span>)}</div>
  {stage<4?<><strong>{labels[stage]} · {clockText(slot.start+start[stage])}–{clockText(slot.start+start[stage+1])}</strong>
   <p>{left<(span-start[stage+1])*60000?'Short on time? Cover one idea and one example. Save the rest and keep your break. ':''}{cues[stage]}</p>
   <div className="row"><button className="primary" onClick={()=>put(key,stage+1)}>{actions[stage]}</button>
   {stage>=2&&targets.map(q=><button key={q.id} onClick={()=>startLessonQuestion(q.id)}>{q.chapter} · {q.marks} marks</button>)}</div></>:<strong>Steps finished. Save one weak point for your next review.</strong>}
  {stage>0&&<button className="textbtn" onClick={()=>put(key,stage-1)}>Undo last step</button>}
 </>
}
const meditation=slot=>slot.phase==='Routine'&&/meditation/i.test(slot.name)
function Rest({slot,left}){
 const index=meditation(slot)?2:/yoga nidra/i.test(slot.name)?1:0
 const mins=Math.min(index===2?5:10,Math.floor(left/60000))
 async function go(){
  if(!get('local/calm')&&mins>0)await put('local/calm',{id:uid(),index,m:mins,left:mins*60000,voice:false,end:Date.now()+mins*60000})
  location.hash='Rest'
 }
 return <>{mins>0&&<button className="primary" onClick={go}>{get('local/calm')?'Return to quiet time':['NSDR','Yoga nidra','Meditation'][index]+' · '+mins+' min'}</button>}</>
}
export default function Lecture(){
 useTick()
 const view=lectureNow()
 if(!view)return null
 const {day,slot,end,next,date}=view
 const left=end-Date.now(),study=slot?.kind==='study'
 const done=day.entries.filter(b=>b.kind==='study'&&get('plan/'+b.id)).length
 const later=next||studyPlan().find(d=>d.date>date)?.entries[0]
 return <section className="lessonCard" aria-label="Study plan now">
  <div className="lessonTop"><Item name={study?'book':'moon'} size={28}/><strong>{slot?.subject||'Study plan'} · {slot?clockText(slot.start)+'–'+clockText(slot.end):date} IST</strong>{slot&&<b>{stamp(left)}</b>}</div>
  <h2>{slot?.name||(!next?'Finished for today':day.entries[0]===next?'Before your first block':'Free time until '+clockText(next.start))}</h2>
  <p>{slot?.task||day.note}</p>
  {slot&&<BlockTools key={slot.id} slot={slot} day={day} minute={view.minute}/>}
  {study&&slot.phase==='learn'&&<Guided key={slot.id} slot={slot} left={left}/>}
  {study&&<div className="row"><button onClick={()=>put('plan/'+slot.id,!get('plan/'+slot.id))}>{get('plan/'+slot.id)?'★ Done · undo':'☆ Mark block done'}</button><small>{done} of {day.entries.filter(b=>b.kind==='study').length} blocks done</small></div>}
  {slot?.kind==='break'&&(!studyPlan()[0].pcm||meditation(slot)||['Lunch','Recovery','Break'].includes(slot.phase))&&<Rest slot={slot} left={left}/>}
  <div className="lessonFoot"><PackLink/>{slot?.phase!=='Sleep'&&!location.hash.startsWith('#Focus')&&<button className="textbtn" onClick={requestTimetable}>Adjust schedule</button>}<a href="#Focus/schedule">{later?'Next · '+clockText(later.start)+' '+later.shortName:'View schedule'} →</a></div>
 </section>
}
