import {get,batch} from './store'
import {studyPlan,validPlan,planKey} from './studyPlan'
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
export function chatHold(now=Date.now()){
 const current=lectureNow(now)
 if(!current)return ''
 const {slot,minute,day}=current
 const first=day.entries[0],last=day.entries.at(-1)
 if(minute<first.start||minute>=last.end)return ''
 const t=get('clock/current')
 if(t?.id&&t.phase==='focus'&&t.end>now)return 'Chat opens after focus.'
 if(slot?.kind==='break'&&(!day.exam||minute>=day.entries.find(b=>b.kind==='exam')?.start&&
    !day.entries.some(b=>b.kind==='exam'&&b.end>minute)))return ''
 const next=day.entries.find(b=>b.start>minute&&b.kind==='break'&&!day.entries.some(x=>x.kind==='exam'&&x.end>b.start))
 return 'Chat opens at '+clockText(next?.start??last.end)+' IST.'
}
// Only an explicitly provisioned local file can activate this timetable.
// Preserve the old plan, never replace a later manual import on restart.
export function receiveLectures(){
 if(!win)return
 const off=onNative(async e=>{
  if(e.type!=='lecture-plan'||!e.days||typeof e.version!=='string'||get('local/lectureVersion')===e.version)return
  const days=e.days
  if(!validPlan(days)||!days.every(d=>d.entries.every(lectureBlock)))return
  const changes=[[planKey,days],['local/lectureVersion',e.version],['local/previousPlan',get(planKey)]]
  const t=get('clock/current')
  if(!t?.id)changes.push(['clock/current',{phase:'focus',minutes:120,end:0,left:7200000,subject:t?.subject||''}])
  await batch(changes)
  if(['#Practice','#Boards'].includes(location.hash)&&!get('local/practice')&&!get('boardlive/sprint'))location.hash='Camp'
 })
 send('lecture-plan')
 return off
}
