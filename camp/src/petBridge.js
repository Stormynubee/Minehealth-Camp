import {useEffect,useState} from 'react'
import {pcmCode} from './preboard'
import {requestTimetable,studyPlan} from './studyPlan'
import {openPractice} from './practiceLink'
import {daily} from './daily'
import {all,get,put,uid,day} from './store'
import {send,onNative,win} from './bridge'

// A minimal local view. Deliberately excludes notes, targets, account details and app activity.
export function usePetBridge(d,g,shared,pulse){
 const solo=get('clock/current')
 const jointRest=!shared&&!solo?.id&&d.focus?.end&&d.focus.end<=Date.now()&&d.focus.end+1200000>Date.now()
 const joint=!!(shared||jointRest)
 const t=joint?d.focus:solo?.id?solo:null
 const phase=joint?(shared?'focus':'rest'):t?.phase||'idle'
 const session=t?.id||''
 const watch=phase==='focus'&&g.id===session
 const trees=all('focus').filter(x=>Number.isInteger(x.tree))
 // Only coarse local state goes to the companion. No prompt, target,
 // subject, answer or score is needed to suppress an interruption.
 const [,tick]=useState(0)
 useEffect(()=>{
  if(!win)return
  const id=setInterval(()=>tick(n=>n+1),15000)
  return ()=>clearInterval(id)
 },[])
 const now=Date.now(),minute=Math.floor((now+19800000)%86400000/60000)
 const slot=win&&studyPlan().find(d=>d.date===day())?.entries.find(b=>b.id.startsWith('custom-')&&b.start<=minute&&minute<b.end)
 const run=get('local/practice')
 const writing=location.hash==='#Practice'&&run&&!run.done&&run.paper&&now-run.at<1800000
 const quietStudy=!!(writing||slot?.phase==='Mock'||get('local/calm')?.end>now||slot?.kind==='break'||slot?.kind==='exam')
 const latest=get('local/lastAttempt',0)
 const model=JSON.stringify({
  recovery:true,quietStudy,working:location.hash.startsWith('#PCM')||['#Practice','#Boards','#Battle','#Study'].includes(location.hash),
  blockEnd:!quietStudy&&slot?.kind==='study'&&!slot.optional&&!get('plan/'+slot.id)?Math.floor(now/60000)*60000+(slot.end-minute)*60000:0,
  attemptAt:now-latest<300000?latest:0,
  totals:win&&get('local/sendTotals')?daily().wire:undefined,
  session,joint,phase,paired:!!d.paired,online:!!d.online,requestInbox:!!d.paired&&d.side==='host',
  invited:!!(d.focus&&!d.focus.end&&d.focus.by!==d.side&&Date.now()<d.focus.time+900000),
  minutes:t?.minutes||90,end:jointRest?t.end+1200000:t?.end||0,left:t?.left||0,
  watch,share:!!(watch&&joint&&g.share),tree:t?.tree??get('config/seed',0),
  total:trees.length,recent:trees.slice(0,12).map(x=>x.tree)
 })
 useEffect(()=>{if(win)send('forest-frame',{model})},[model])
 useEffect(()=>{
  if(!win)return
  return onNative(async e=>{
   if(e.type!=='forest-command'||!e.action)return
   const r=e.action
   if(r.session!==session)return
   if(r.cmd==='edit-plan'){send('board-open');requestTimetable();return}
   if(r.cmd==='boss-trail'){send('board-open');location.hash='Battle';return}
   if(r.cmd==='pcm-load'){send('lecture-plan');return}
   if(typeof r.cmd==='string'&&r.cmd.startsWith('pcm-')&&pcmCode.test(r.cmd.slice(4))){
    send('board-open')
    location.hash='PCM/'+r.cmd.slice(4)
    return
   }
   if(['practice','practice-recall','practice-example','practice-paper'].includes(r.cmd)){
    send('board-open');openPractice(r.cmd.split('-')[1]);return
   }
   const now=Date.now(),active=phase==='focus'&&t?.end>now
   if(r.cmd==='leaf'&&active&&joint){pulse(d,'leaf');return}
   if(r.cmd==='start'&&!t&&[25,45,60,90,120].includes(r.minutes)&&[0,1,2,3].includes(r.tree)){
    const left=r.minutes*60000
    await put('clock/current',{minutes:r.minutes,tree:r.tree,phase:'focus',end:now+left,left,id:uid(),subject:solo?.subject||'Miso'})
    return
   }
   if(!joint&&t){
    if(r.cmd==='pause'&&t.end>now)await put('clock/current',{...t,left:t.end-now,end:0})
    if(r.cmd==='resume'&&!t.end&&t.left>0)await put('clock/current',{...t,end:now+t.left})
    if(r.cmd==='reset')await put('clock/current',{phase:'focus',minutes:t.minutes,end:0,left:t.minutes*60000,subject:t.subject})
   }
   if(r.cmd==='off'&&watch)await put('local/forestGuard',{...g,id:'',share:false})
   if(r.cmd==='watch'&&active&&!watch)await put('local/forestGuard',{...g,id:session,share:false})
   if(r.cmd==='share'&&active&&watch&&joint)await put('local/forestGuard',{...g,share:true})
   if(r.cmd==='private'&&watch)await put('local/forestGuard',{...g,share:false})
  })
 },[model,d,g,t])
}
