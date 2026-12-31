import {get,batch,observe} from './store'
import {studyPlan,validPlan,planChanges,planKey} from './studyPlan'
import {onNative,send,win} from './bridge'

const prefix='custom-lecture-'
export const lectureBlock=b=>b?.id?.startsWith(prefix)
export const clockText=t=>String(Math.floor(t/60)).padStart(2,'0')+':'+String(t%60).padStart(2,'0')
export function lectureNow(now=Date.now(),plan=studyPlan()){
 const ist=new Date(now+19800000).toISOString()
 const date=ist.slice(0,10),minute=Number(ist.slice(11,13))*60+Number(ist.slice(14,16))
 const day=plan.find(d=>d.date===date)
 if(!lectureBlock(day?.entries[0]))return null
 const slot=day.entries.find(b=>b.start<=minute&&minute<b.end)
 const next=day.entries.find(b=>b.start>minute)
 const start=Math.floor((now+19800000)/86400000)*86400000-19800000
 const end=slot?start+slot.end*60000:0
 return {day,slot,minute,next,end,date}
}
// Only an explicitly provisioned local file can activate this timetable.
// Preserve the old plan, never replace a later manual import on restart.
export function receiveLectures(){
 if(!win)return
 // Miso reads a separate, replaceable copy. Its original imported file
 // remains the authority for a new import, never for subsequent edits.
 let source=null,last,revision
 function mirror(){
  if(source===null)return
  const days=get(planKey)
  if(last===days&&revision===source)return
  last=days;revision=source
  const body=days&&days===studyPlan()&&(days[0].revision||days.some(d=>d.edited))?JSON.stringify(days):''
  send('timetable-copy',{source,body})
 }
 const stop=observe(mirror)
 const off=onNative(async e=>{
  if(e.type==='timetable-stale'){send('lecture-plan');return}
  if(e.type==='timetable-source'){
   source=e.version;mirror();return
  }
  if(e.type!=='lecture-plan'||!e.days||typeof e.version!=='string')return
  if(get('local/lectureVersion')===e.version){source=e.version;mirror();return}
  source=null
  const days=e.days
  if(!validPlan(days)||!days.every(d=>d.entries.every(lectureBlock)))return
  const changes=[...planChanges(days),['local/lectureVersion',e.version]]
  const t=get('clock/current')
  if(!days[0].pcm&&!t?.id)changes.push(['clock/current',{phase:'focus',minutes:120,end:0,left:7200000,subject:t?.subject||''}])
  await batch(changes)
  source=e.version;mirror()
  if(['#Practice','#Boards'].includes(location.hash)&&!get('local/practice')&&!get('boardlive/sprint'))location.hash='Camp'
 })
 send('lecture-plan')
 return ()=>{off();stop()}
}
