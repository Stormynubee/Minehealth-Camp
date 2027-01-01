import React,{useState} from 'react'
import {Check,Pencil,Plus,Trash2,X} from 'lucide-react'
import {toast} from 'sonner'
import {dailyGoals,saveGoals} from './duo'
import './dailyGoals.css'

function List({items,update,edit}){
 return <ul>{items.map(({text,done},i)=><li key={i}>
  <label><input type="checkbox" checked={done} disabled={!update}
   onChange={()=>update(items.map((item,j)=>j===i?{text,done:!done}:item))}/>
   <span dir="auto">{text}</span></label>
  {update&&<>
   <button aria-label={'Edit goal '+(i+1)} onClick={()=>edit(i)}><Pencil size={16}/></button>
   <button aria-label={'Remove goal '+(i+1)} onClick={()=>update(items.filter((_,j)=>j!==i))}><Trash2 size={16}/></button>
  </>}
 </li>)}</ul>
}

function Mine({items,blocked,save}){
 const [index,select]=useState(-1),[text,type]=useState('')
 function edit(i){select(i);type(items[i]?.text||'')}
 function update(next){
  try{save(next);edit(-1)}catch(e){toast.error(e.message)}
 }
 function submit(e){
  e.preventDefault()
  if(index<0)update([...items,{text,done:false}])
  else update(items.map((item,i)=>i===index?{...item,text}:item))
 }
 return <div>
  <strong>You · {items.filter(x=>x.done).length}/{items.length} done</strong>
  <List items={items} update={blocked?null:update} edit={edit}/>
  {blocked?<small>Goal edits are paused by your room admin.</small>:
   (items.length<10||index>=0)&&<form onSubmit={submit}>
    <input aria-label="Daily goal" maxLength={100} value={text} onChange={e=>type(e.target.value)}
     autoComplete="off" placeholder="Add a goal to share…"/>
    <button className="primary" disabled={!text.trim()} aria-label={index<0?'Share goal':'Save goal'}>
     {index<0?<Plus size={18}/>:<Check size={18}/>}</button>
    {index>=0&&<button type="button" aria-label="Cancel goal edit" onClick={()=>edit(-1)}><X size={18}/></button>}
   </form>}
  {items.length>0&&<button className="textbtn" onClick={()=>{if(confirm('Remove all your goals from the room for today?'))update([])}}>Clear my goals</button>}
 </div>
}

export default function DailyGoals({d}){
 const {goalsDay,myGoals,partnerGoals}=dailyGoals(d)
 return <section className="panel dailyGoals" aria-label="Daily goals">
  <header><h2>Daily goals</h2><small>Shared until midnight IST</small></header>
  <div className="goalSides">
   <Mine key={d.roomVersion+goalsDay+JSON.stringify(myGoals)} items={myGoals} blocked={d.guestPaused&&d.side==='guest'}
    save={items=>saveGoals(d.roomVersion,{day:goalsDay,items})}/>
   <div><strong>Partner · {partnerGoals.filter(x=>x.done).length}/{partnerGoals.length} done</strong>
    {partnerGoals.length?<List items={partnerGoals}/>:<small>No goals shared today.</small>}
   </div>
  </div>
 </section>
}
