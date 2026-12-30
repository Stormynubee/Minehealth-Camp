import {useEffect} from 'react'
import {openPractice} from './practiceLink'
import {daily} from './daily'
import {all,get,put,uid} from './store'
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
 const model=JSON.stringify({
  totals:win&&get('local/sendTotals')?daily().wire:undefined,
  session,joint,phase,paired:!!d.paired,online:!!d.online,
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
   if(r.cmd==='practice'){send('board-open');openPractice();return}
   const now=Date.now(),active=phase==='focus'&&t?.end>now
   if(r.cmd==='leaf'&&active&&joint){pulse(d,'leaf');return}
   if(r.cmd==='start'&&!t&&[25,45,60,90].includes(r.minutes)&&[0,1,2,3].includes(r.tree)){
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
