import React,{useState,useEffect} from 'react'
import {createPortal} from 'react-dom'
import {Check,ChevronRight,Pencil,Plus,Star,Trash2} from 'lucide-react'
import {toast} from 'sonner'
import {get,put,all,day,add} from './store'
import {QuestStart} from './Expedition'
import {daily,fields,celebrate} from './daily'
import {api} from './lib/api'
import Item from './Items'

export function Shortcuts(){
 const {values:v,goals:g}=daily(),t=get('local/calm')
 const done=fields.filter(([k])=>g[k]&&v[k]>=g[k]).length,count=fields.filter(([k])=>g[k]).length
 const open=all('task').filter(x=>!x.completed).length
 return <div className="footpath">{[
 ['Tasks','quest','To-do list',open?open+' open':'Add a task'],
 ['Rest','moon','Quiet time',t?'Back to session':v.quiet+' min today'],
 ['Creative','gem','Creative','Open studio'],
 ['Profile','star','My goals',count?done+' of '+count+' reached':'Edit profile']
 ].map(([id,icon,title,sub])=><a href={'#'+id} key={id}><Item name={icon} size={26}/><div>{title}<small>{sub}</small></div><ChevronRight size={16}/></a>)}</div>
}
export function Rewards(){
 const [reward,show]=useState(null)
 useEffect(()=>{
  let id
  function earned({detail:r}){
   clearTimeout(id);show({...r,time:Date.now()});id=setTimeout(()=>show(null),3600)
  }
  window.addEventListener('camp-earned',earned)
  return ()=>{window.removeEventListener('camp-earned',earned);clearTimeout(id)}
 },[])
 if(!reward)return null
 const {xp,title,total}=reward,level=Math.floor(total/500)+1
 return createPortal(<div role="status" className="earned" key={reward.time}>
  <div className="rewardPet"><i className="sprite" style={{backgroundImage:'url(cat0.png)',backgroundPositionY:'50%'}}/></div>
  <div><strong>{total%500<xp?'Level '+level+' unlocked!':title}</strong>
  <div className="track"><i style={{width:(total%500)/5+'%'}}/></div>
  <small>Lv. {level} · {500-total%500} XP to go</small></div>
  <b>+{xp} XP</b>
  {Array.from({length:14},(_,i)=><i className="pixelDust" key={i} style={{'--angle':(360*i/14)+'deg','--dist':(64+21*(i%3))+'px','--hue':['#ffcc77','#aeecaf','#f59fb0'][i%3]}}/>)}
 </div>,document.querySelector('dialog.room[open]')||document.body)
}
const blank=()=>({title:'',category:'Study',due:day()})
export function Tasks(){
 const [draft,write]=useState(blank),[filter,choose]=useState('Open'),[saving,wait]=useState(false)
 const tasks=all('task'),boss=get('config/boss'),n=tasks.filter(t=>t.completed&&t.date===day()).length,goal=daily().goals.tasks
 const groups={Open:t=>!t.completed,Today:t=>!t.completed&&t.due&&t.due<=day(),Done:t=>t.completed}
 const list=tasks.filter(groups[filter]).sort((a,b)=>Number(boss===b.id)-Number(boss===a.id)||(a.due||'z').localeCompare(b.due||'z'))
 async function save(e){
  e.preventDefault()
  if(!draft.title.trim()||saving)return
  wait(true)
  try{
   const data={title:draft.title.trim(),category:draft.category,due:draft.due}
   if(draft.id){
    const current=get('task/'+draft.id)
    if(!current)return toast.error('This task was removed on another device.')
    await put('task/'+draft.id,{...current,...data})
   }else{await add('task',{...data,xp:25,completed:false});choose('Open')}
   write(blank())
  }finally{wait(false)}
 }
 async function remove(t){
  await put('task/'+t.id,null)
  if(t.id===draft.id)write(blank())
  toast('Task removed',{action:{label:'Undo',onClick:()=>{if(!get('task/'+t.id))put('task/'+t.id,t)}}})
 }
 return <div className="daybook">
  <section className="panel draft">
   <div className="bookArt"><small>DAILY QUESTS</small><h2>{n}{!!goal&&' / '+goal} done today</h2>
   {!!goal&&<div className="track"><i style={{width:Math.min(100,100*n/goal)+'%'}}/></div>}</div>
   <form onSubmit={save}>
    <label>{draft.id?'Edit task':'What’s next?'}<input id="todoTitle" maxLength={180} required value={draft.title} onChange={e=>write({...draft,title:e.target.value})} placeholder="e.g. Sketch three ray diagrams"/></label>
    <div className="due"><label>List<select value={draft.category} onChange={e=>write({...draft,category:e.target.value})}>{[...new Set(['Study','Personal','Health','Work',draft.category])].map(x=><option key={x}>{x}</option>)}</select></label>
    <label>Due date<input type="date" value={draft.due||''} onChange={e=>write({...draft,due:e.target.value})}/></label></div>
    <button className="primary" disabled={!draft.title.trim()||saving}><Plus size={18}/>{draft.id?'Save task':'Add to list'}</button>
    {draft.id&&<button type="button" onClick={()=>write(blank())}>Cancel</button>}
   </form>
   <p>Private to you. For a shared task, use <a href="#Together">Together</a>.</p>
  </section>
  <section className="panel taskPage">
   <div className="tabs36">{Object.keys(groups).map(k=><button key={k} aria-pressed={filter===k} onClick={()=>choose(k)}>{k} <span>{tasks.filter(groups[k]).length}</span></button>)}</div>
   {!list.length&&<div className="stillEmpty"><Item name={filter==='Done'?'star':'sprout'} size={55}/><h3>{filter==='Done'?'Your wins will land here.':filter==='Today'?'Nothing due today.':'A clean slate.'}</h3><p>{filter==='Done'?'Check off a task to earn XP.':'Try something small enough to finish in one sitting.'}</p></div>}
   {list.map(t=><div key={t.id} className="todoLine">
    <button className="taskTick" role="checkbox" aria-label={(t.completed?'Reopen ':'Complete ')+t.title} aria-checked={t.completed} onClick={async()=>{let r=await api.patch('/tasks/'+t.id+'/toggle');if(r.data.xp_awarded>0)celebrate('One less thing!',t.xp);else toast('Task reopened · XP adjusted')}}>{t.completed&&<Check size={20}/>}</button>
    <div className="todoText">{t.title}<small>{t.category} · {t.xp} XP {t.due&&!t.completed&&<span className={t.due<day()?'late':''}> · {t.due===day()?'Today':t.due<day()?'Overdue · '+t.due:t.due}</span>}</small></div>
    <div className="todoOps">{!t.completed&&<><QuestStart task={t}/><button aria-label={'Prioritize '+t.title} aria-pressed={boss===t.id} onClick={()=>put('config/boss',boss===t.id?null:t.id)}><Star size={17} fill={boss===t.id?'#ffc573':'none'}/></button></>}
     <button aria-label={'Edit '+t.title} onClick={()=>{write({...t,category:t.category||'Study'});document.querySelector('#todoTitle')?.focus()}}><Pencil size={16}/></button>
     <button aria-label={'Remove '+t.title} onClick={()=>remove(t)}><Trash2 size={16}/></button></div>
   </div>)}
  </section>
 </div>
}
