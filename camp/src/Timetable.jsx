import React,{useEffect,useRef,useState} from 'react'
import {CalendarClock,Clock3,Plus,ArrowDown,ArrowUp,LockKeyhole,Undo2,X,Check,Pencil} from 'lucide-react'
import {toast} from 'sonner'
import {get,time,day,uid} from './store'
import {saveSchedule,checkSchedule,editHistory,undoCount,studyPlan,takeTimetableRequest} from './studyPlan'
import {subjects} from './boardEngine'
import {clock,minute,fixed,lengthOf,removable,protectedTime,revise} from './timetable.js'
import './timetable.css'

const range=b=>b?clock(b.start)+'–'+clock(b.end):'—'
const label=d=>new Date(d+'T00:00:00Z').toLocaleDateString('en-GB',{weekday:'short',day:'numeric',month:'short',timeZone:'UTC'})
const modes=[['edit',Pencil,'Edit block'],['add',Plus,'Add block'],['start',Clock3,'Day start']]
function initial(d,b,type){
 const first=d.entries.find(x=>x.kind==='study')
 const start=type==='start'?first?.start??540:type==='add'?(b.phase==='Sleep'&&b.end===1440?b.start:b.end):b.start
 return {type,id:type==='add'?uid():b.id,at:clock(start>=1440?Math.max(0,b.start-30):start),
  duration:type==='add'?'30':String(lengthOf(b)),name:type==='add'?'':b.name,
  kind:type==='add'?'study':b.kind,subject:type==='add'?'':b.subject,task:type==='add'?'':b.task,
  ref:type==='add'?'':b.ref,priority:type==='add'?'normal':b.keep?'keep':b.optional?'optional':'normal',
  newDate:d.date,future:false,pinned:type!=='add'&&!!b.pinned,compress:false,unlock:false,target:d.date}
}
function diff(before,after){
 return after.flatMap(d=>{
  const prev=before.find(x=>x.date===d.date)
  if(d.entries===prev?.entries)return []
  const old=prev?.entries||[]
  const rows=d.entries.map(b=>[old.find(x=>x.id===b.id),b])
  for(const b of old)if(!d.entries.some(x=>x.id===b.id))rows.push([b,null])
  return rows.filter(([a,b])=>a!==b).map(([a,b])=>({date:d.date,a,b}))
 })
}
function Preview({changes}){
 const dates=new Set(changes.map(c=>c.date))
 return <div className="ttPreview">
 <div className="ttCaption">Preview · {changes.length} {changes.length===1?'block':'blocks'} across {dates.size} {dates.size===1?'day':'days'}</div>
 {changes.map(({date,a,b},i)=><React.Fragment key={date+(b||a).id}>
 {changes[i-1]?.date!==date&&<h4>{label(date)}</h4>}
 <div className="ttChange"><strong>{a&&b&&a.name!==b.name?a.name+' → ':''}{(b||a).name}</strong>
 {a&&b&&a.subject!==b.subject&&<small>{b.subject||'General'}</small>}
 {a&&b&&(a.keep!==b.keep||a.optional!==b.optional)&&<small> · {b.keep?'Keep':b.optional?'Optional':'Normal'}</small>}
 {a&&b&&a.ref!==b.ref&&<p>{b.ref||'Reference cleared'}</p>}
 {b?.pinned?<small> · Pinned</small>:a?.pinned&&b&&<small> · Unpinned</small>}
 {a&&b&&a.task!==b.task&&<p>{b.task||'Task cleared'}</p>}
 <span>{a?range(a):'New'} → <b>{b?range(b):'Removed'}</b>
 {a&&b&&lengthOf(a)!==lengthOf(b)&&<em>{lengthOf(b)>lengthOf(a)?'+':''}{lengthOf(b)-lengthOf(a)} min</em>}</span>
 {b?.steps?.length>0&&<details><summary>Updated pacing</summary>
 {b.steps.map(s=><div key={s.start}>{range(s)} · {s.label}</div>)}</details>}
 </div></React.Fragment>)}
 </div>
}
function Editor({base,date,chosen,close,select}){
 const d=base.find(x=>x.date===date)
 const [id,choose]=useState(chosen),b=d.entries.find(x=>x.id===id)
 const [form,set]=useState(()=>initial(d,b,'edit'))
 const [error,report]=useState(''),[preview,show]=useState(null),[saving,busy]=useState(false)
 const dlg=useRef(null),body=useRef(null)
 useEffect(()=>{
  const el=dlg.current
  el.showModal()
  return ()=>el.close()
 },[])
 const patch=data=>{set({...form,...data});report('')}
 const field=k=>({value:form[k],onChange:e=>patch({[k]:e.target.value})})
 const flag=k=>({type:'checkbox',checked:form[k],onChange:e=>patch({[k]:e.target.checked})})
 const scroll=()=>body.current.scrollTop=0
 const mode=(type,x=b)=>{set(initial(d,x,type));choose(x.id);report('');scroll()}
 const edit=form.type==='edit',add=form.type==='add',shift=form.type==='start'
 const transfer=edit&&form.target!==date
 const locked=edit&&fixed(b)&&!form.unlock
 const external=base!==studyPlan()
 function review(action={}){
  const start=minute(form.at)
  if(add&&!form.newDate){report('Choose a date.');return}
  const fields={name:form.name.trim(),task:form.task,ref:form.ref,subject:form.subject,
   shortName:edit&&form.name===b.name?b.shortName:form.name.trim(),keep:form.priority==='keep',optional:form.priority==='optional',pinned:form.pinned}
  const op={type:transfer?'transfer':form.type,date,id:form.id,start,duration:Number(form.duration),
   compress:form.compress,kind:form.kind,target:form.target,newDate:form.newDate,unlock:form.unlock,future:form.future,...action}
  if(!shift)op.fields=fields
  if(edit&&!transfer&&form.steps)op.steps=form.steps
  try{
   const next=revise(base,op)
   const changes=diff(base,next)
   if(!changes.length)throw Error('No changes yet. Pick a different time or edit the details.')
   checkSchedule(next)
   show({next,changes,target:op.type==='transfer'?op.target:add?form.newDate:date})
   report('');scroll()
  }catch(e){report(e.message)}
 }
 async function commit(){
  if(saving||external)return
  busy(true)
  try{
   await saveSchedule(base,preview.next)
   select(preview.target)
   toast.success('Timetable saved · '+preview.changes.length+' blocks updated')
   close()
  }catch(e){report(e.message);busy(false)}
 }
 const which=d.entries.indexOf(b)
 const dayStart=d.entries.find(x=>x.kind==='study')
 const end=minute(form.at)+Number(form.duration)
 const finish=Number.isInteger(end)&&end>=0&&end<=1440?clock(end%1440):''
 const steps=form.steps||b.steps?.map(s=>({label:s.label,minutes:String(lengthOf(s))}))||[]
 const stepChange=(i,change)=>patch({steps:steps.map((s,n)=>n===i?{...s,...change}:s)})
 return <dialog ref={dlg} className="ttDialog" aria-labelledby="ttTitle" onCancel={e=>{e.preventDefault();if(!saving)close()}}>
 <header><div><div className="ttCaption">{label(date)} · IST</div><h2 id="ttTitle">{preview?'Review changes':'Edit timetable'}</h2></div>
 <button aria-label="Close timetable editor" disabled={saving} onClick={close}><X size={19}/></button></header>
 <div className="ttScroll" ref={body}>
 {preview?<><p>Your timers and saved answers stay as they are. Changes sync to your paired Camp devices.</p>
 {preview.changes.some(({a,b})=>a&&b&&a.kind==='study'&&lengthOf(b)<lengthOf(a))&&<p className="ttWarning">Some study blocks are shorter. Check their pacing before saving.</p>}
 <Preview changes={preview.changes}/></>:<>
 <div className="ttTabs">{modes.map(([key,Icon,name])=><button key={key} aria-pressed={key===form.type} onClick={()=>mode(key)}><Icon size={16}/>{name}</button>)}</div>
 {edit&&<label>Block<select value={id} onChange={e=>mode('edit',d.entries.find(x=>x.id===e.target.value))}>
 {d.entries.map(x=><option value={x.id} key={x.id}>{range(x)} · {x.name}{fixed(x)?' · Fixed':''}</option>)}
 </select></label>}
 {add&&<><label>Block type<select value={form.kind} onChange={e=>patch({kind:e.target.value,subject:'',priority:'normal'})}><option value="study">Study</option><option value="break">Break / personal time</option></select></label>
 <label>Calendar date<input type="date" {...field('newDate')}/></label>
 <p>{form.newDate!==date?'Starts a new day. For an existing day, select its date on the schedule.':'Insert at a boundary or inside a block. A split keeps the original questions and progress on the second part.'}</p></>}
 {shift&&<><p>Move the first study block and the rest of the day. School exam days are skipped.</p>
 <label>Apply to<select value={form.future?'future':'day'} onChange={e=>patch({future:e.target.value==='future'})}>
 <option value="day">This date only</option><option value="future">This and later study days</option></select></label></>}
 {edit&&fixed(b)&&<label className="ttOption"><input {...flag('unlock')}/><LockKeyhole size={15}/> Unlock {protectedTime(b)?'protected':'pinned'} time for this edit</label>}
 {edit&&!fixed(b)&&!['Mock','Mark'].includes(b.phase)&&base.length>1&&<label>Move to<select {...field('target')}>
 {base.map(x=><option key={x.date} value={x.date}>{x.date===date?'Same day':label(x.date)}</option>)}</select></label>}
 {!shift&&!transfer&&<label>Block name<input {...field('name')} maxLength={180} placeholder={add&&form.kind==='break'?'e.g. Lunch with family':'e.g. Optics practice'}/></label>}
 <div className={shift?"ttPair":"ttTimes"}><label>{shift?'First study start':'Starts at'}<input type="time" {...field('at')} disabled={locked}/></label>
 {!shift&&<label>Minutes<input type="number" min="1" max="1440" inputMode="numeric" {...field('duration')} disabled={locked||transfer}/></label>}
 {!shift&&<label>Ends at<input type="time" value={finish} disabled={locked||transfer} onChange={e=>{
  const n=minute(e.target.value)
  patch({duration:Number.isInteger(n)?String((n===0?1440:n)-minute(form.at)):''})
 }}/></label>}
 </div>
 <div className="ttNudge">
 {[-15,15,30].map(step=><button key={step} disabled={locked||!Number.isInteger(minute(form.at)+step)||minute(form.at)+step<0||minute(form.at)+step>=1440}
 onClick={()=>patch({at:clock(minute(form.at)+step)})}>{step>0?'+':''}{step}m</button>)}
 {(add?form.newDate:form.target)===day()&&!locked&&<button onClick={()=>patch({at:time()})}>Now</button>}
 {!shift&&end===1440&&<span>Midnight</span>}</div>
 {shift&&dayStart&&<small>Current start · {clock(dayStart.start)}</small>}
 {transfer&&<p>Move the original block with its duration, progress and assignments. Edit details separately.</p>}
 {edit&&!transfer&&b.steps?.length>0&&<details className="ttFields">
 <summary>Study steps · {steps.length}</summary>
 <p>Times scale automatically. To set your own pace, edit the names or minutes below.</p>
 {steps.map((s,i)=><div className="ttStep" key={i}>
 <label>Step {i+1}<input value={s.label} maxLength={500} onChange={e=>stepChange(i,{label:e.target.value})}/></label>
 <label>Min<input type="number" min="1" max="1440" aria-label={'Step '+(i+1)+' minutes'} value={s.minutes} onChange={e=>stepChange(i,{minutes:e.target.value})}/></label>
 </div>)}
 {form.steps&&<><p>{steps.reduce((n,x)=>n+Number(x.minutes),0)} of {form.duration} min allocated</p><button onClick={()=>patch({steps:null})}>Use automatic pacing</button></>}
 </details>}
 {!shift&&!transfer&&<details className="ttFields"><summary>Details, priority & pin</summary>
 {form.kind==='study'&&<>
 <div className="ttPair"><label>Subject<select {...field('subject')} disabled={edit&&!!(b.questions?.length||b.extras?.length||['Mock','Mark','Split'].includes(b.phase))}>
 <option value="">General</option>{[...new Set([...subjects,form.subject])].filter(Boolean).map(s=><option key={s}>{s}</option>)}</select></label>
 <label>Priority<select {...field('priority')}><option value="normal">Normal</option><option value="keep">Keep</option><option value="optional">Optional</option></select></label></div></>}
 <label>Task or notes<textarea {...field('task')} rows={3} maxLength={1000}/></label>
 <label>Reference<input {...field('ref')} maxLength={1000}/></label>
 {(!edit||!protectedTime(b))&&<label className="ttOption"><input {...flag('pinned')}/>Pin time against other shifts</label>}
 </details>}
 <label className="ttOption"><input {...flag('compress')}/>Allow shorter study blocks if needed</label>
 <p>Gaps and spare minutes go first. Pinned times, exams, travel and sleep stop automatic shifts. No changes until you save.</p>
 {edit&&!transfer&&<div className="ttOrder">
 <button disabled={!which||fixed(b)} onClick={()=>review({type:'swap',direction:-1})}><ArrowUp size={15}/> Earlier</button>
 <button disabled={which===d.entries.length-1||fixed(b)} onClick={()=>review({type:'swap',direction:1})}><ArrowDown size={15}/> Later</button>
 {removable(b)&&<button className="ttRemove" onClick={()=>review({type:'remove'})}>Remove block</button>}
 </div>}
 </>}
 </div>
 <footer>
 {(error||external)&&<p role="alert" className="ttWarning">{external?'This timetable changed elsewhere. Close and reopen to load the latest plan.':error}</p>}
 {!external&&!form.compress&&error.includes('Allow shorter')&&<button className="ttFit" onClick={()=>{patch({compress:true});review({compress:true})}}>Preview with shorter study blocks</button>}
 <div><button disabled={saving} onClick={()=>{if(preview){show(null);report('');scroll()}else close()}}>{preview?'Back':'Cancel'}</button>
 <button className="primary" disabled={saving||external} onClick={()=>preview?commit():review()}>{preview?<><Check size={17}/> Save timetable</>:'Preview changes →'}</button></div>
 </footer>
 </dialog>
}
export default function Timetable({plan,date,active,select}){
 const [editor,open]=useState(null)
 const d=plan.find(x=>x.date===date)
 const start=()=>open({base:plan,date,chosen:(active||d.entries.find(x=>x.kind==='study')||d.entries[0]).id})
 useEffect(()=>{
  function click(e){
   if(takeTimetableRequest()){if(!editor)start();return}
   if(d.entries.some(x=>x.id===e?.detail))open({base:plan,date,chosen:e.detail})
  }
  window.addEventListener('edit-block',click)
  click()
  return ()=>window.removeEventListener('edit-block',click)
 },[d,plan,date,active,editor])
 async function undo(){
  if(!confirm('Undo your last timetable edit on paired devices? Answers, ticks and timers stay saved.'))return
  try{await saveSchedule(plan,get(editHistory)[0],true);toast.success('Timetable restored')}
  catch(e){toast.error(e.message)}
 }
 return <><div className="ttLaunch"><button onClick={start}><CalendarClock size={19}/>Edit timetable</button>
 {undoCount()>0&&<button onClick={undo}><Undo2 size={16}/>Undo edit</button>}</div>
 {editor&&<Editor {...editor} close={()=>open(null)} select={select}/>}</>
}
