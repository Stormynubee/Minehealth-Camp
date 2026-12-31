import {validPack} from './preboard'
import bundled from './plan.json'
import {get,batch,uid} from './store'
import {subjects} from './boardEngine'

export function planChanges(days){
 const previous=get(planKey)
 if(JSON.stringify(previous)===JSON.stringify(days))return []
 return [['local/previousPlan',previous],[planKey,days]]
}
export const planKey='config/studyPlan'
const text=s=>typeof s==='string'&&s.length<=1000
const validDate=s=>text(s)&&/^\d{4}-\d\d-\d\d$/.test(s)&&Number.isFinite(Date.parse(s))&&new Date(s).toISOString().startsWith(s)
export function validPlan(days){
 if(!Array.isArray(days)||!days.length||days.length>90)return false
 const ids=new Set()
 return days.every((d,i)=>{
  if(!validDate(d?.date)||(i&&d.date<=days[i-1].date)||!text(d.note)||!text(d.brief))return false
  if(d.exam!=null&&!subjects.includes(d.exam))return false
  if(d.check!=null&&(!Array.isArray(d.check)||d.check.length!==2||!d.check.every(text)))return false
  return Array.isArray(d.entries)&&d.entries.length>0&&d.entries.length<=48&&d.entries.every((b,j)=>{
   if(!text(b?.id)||!/^(?:custom|example)-[\w-]{1,100}$/.test(b.id)||ids.has(b.id))return false
   ids.add(b.id)
   if(b.pinned!=null&&typeof b.pinned!=='boolean')return false
   if(!days[0].pcm&&b.steps!=null&&(!Array.isArray(b.steps)||b.steps.length>16||
     !b.steps.every((s,i)=>s?.start===(i?b.steps[i-1].end:b.start)&&Number.isInteger(s.end)&&
       s.end>s.start&&s.end<=b.end&&text(s.label))||
     b.steps.length&&b.steps[b.steps.length-1].end!==b.end))return false
   return ['study','break','exam'].includes(b.kind)&&[b.name,b.shortName,b.task,b.ref,b.subject].every(text)&&
    typeof b.optional==='boolean'&&typeof b.keep==='boolean'&&Number.isInteger(b.start)&&Number.isInteger(b.end)&&
    b.start>=(j?d.entries[j-1].end:0)&&b.end>b.start&&b.end<=1440
  })
 })&&validPack(days)
}
let last,active=bundled
export function studyPlan(){
 const days=get(planKey)
 if(days!==last){last=days;active=validPlan(days)?days:bundled}
 return active
}

// A single guarded transaction also covers multi-day shifts. History stays
// device-local so a personal sync never duplicates the bank on the wire.
export const editHistory='local/timetableUndo'
export function checkSchedule(days){
 if(!validPlan(days))throw Error('Check the times, linked questions and study steps before saving.')
 if(new TextEncoder().encode(JSON.stringify(days)).length>1048576)throw Error('This schedule exceeds 1 MB. Shorten the notes or remove unused blocks.')
}
export async function saveSchedule(before,days,undo=false){
 if(days!==null)checkSchedule(days)
 if(studyPlan()!==before)throw Error('The schedule changed. Reopen the editor to use the latest version.')
 const previous=get(planKey)
 // Never offer an undo against an unrelated import or a newer paired edit.
 const stack=undoCount()?get(editHistory):[]
 const revision=uid()
 const next=days&&[{...days[0],revision},...days.slice(1)]
 if(next)checkSchedule(next)
 const writes=[[planKey,next],[editHistory,undo?stack.slice(1):[previous,...stack].slice(0,5)],
  ['local/timetableHead',revision]]
 if(!await batch(writes,undefined,previous))throw Error('Another device changed the schedule. Reopen the editor.')
}
export function undoCount(){
 const head=get('local/timetableHead')
 return head&&head===studyPlan()[0].revision?get(editHistory,[]).length:0
}

// A shortcut can arrive before React mounts the schedule, or while it is
// already visible. Consume it exactly once in either case.
let requested=false
export function requestTimetable(){
 requested=true
 location.hash='Focus/schedule'
 window.dispatchEvent(new Event('edit-block'))
}
export function takeTimetableRequest(){
 const value=requested
 requested=false
 return value
}
