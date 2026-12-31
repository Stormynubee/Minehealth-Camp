// All ranges are half-open IST minutes within a single calendar day.
export const lengthOf=b=>b.end-b.start
export const clock=n=>String(Math.floor(n/60)).padStart(2,'0')+':'+String(n%60).padStart(2,'0')
export function minute(value){
 if(!/^(?:[01]\d|2[0-3]):[0-5]\d$/.test(value))return NaN
 return Number(value.slice(0,2))*60+Number(value.slice(3))
}
export const protectedTime=b=>b.kind==='exam'||['Sleep','Travel*','Return*'].includes(b.phase)
export const fixed=b=>protectedTime(b)||!!b.pinned
const spare=b=>!fixed(b)&&!linked(b)&&['Free','Buffer'].includes(b.phase)
const minimum=b=>Math.max(1,b.steps?.length||0,b.phase==='learn'?4:1)
const linked=b=>[b.questions,b.extras,b.retryCodes].some(list=>list?.length)
export const removable=b=>!fixed(b)&&!linked(b)&&!['Mock','Mark','Split'].includes(b.phase)
const fail=msg=>{throw Error(msg)}

function retime(b,start,end){
 if(start===b.start&&end===b.end)return b
 const span=end-start,old=lengthOf(b)
 if(span<minimum(b))fail(b.name+' needs at least '+minimum(b)+' minutes for its steps.')
 const next={...b,start,end}
 if(b.credit!=null)next.credit=Math.min(span,Math.round(b.credit*span/old))
 if(b.steps?.length){
  let at=start
  next.steps=b.steps.map((s,i)=>{
   const limit=end-(b.steps.length-1-i)
   const to=Math.min(limit,Math.max(at+1,start+Math.round((s.end-b.start)*span/old)))
   const step={...s,start:at,end:to}
   at=to
   return step
  })
 }
 return next
}

// Fit one side of an edit. Reverse the clock for earlier neighbours so
// the same code handles both directions and respects the nearest pin.
function fit(rows,edge,shift,limit,reverse,compress){
 const lo=b=>reverse?1440-b.end:b.start
 const hi=b=>lo(b)+lengthOf(b)
 const size=rows.map(lengthOf)
 const starts=[]
 function layout(){
  let at=edge,delta=shift
  for(let i=0;i<rows.length;i++){
   const b=rows[i]
   // A gap absorbs a delay. Starting earlier brings the chain forward.
   const start=Math.max(at,lo(b)+Math.min(0,delta))
   starts[i]=start
   at=start+size[i]
   delta=at-hi(b)
  }
  return Math.max(0,at-limit)
 }
 let need=layout()
 for(const [i,b] of rows.entries()){
  if(!need)break
  if(spare(b)){
   const take=Math.min(need,size[i]-minimum(b))
   size[i]-=take
   need=layout()
  }
 }
 if(need&&compress){
  // Share a shortage by capacity, never trimming a meal, break, KEEP,
  // exam, timed mock or marking window. Show every change before saving.
  const capacity=rows.map((b,i)=>b.kind==='study'&&!b.keep&&!['Mock','Mark','Split'].includes(b.phase)
   ?Math.max(0,size[i]-Math.max(minimum(b),25,Math.ceil(size[i]/2))):0)
  let total=capacity.reduce((a,b)=>a+b,0)
  for(const [i,room] of capacity.entries()){
   if(!need||!total)break
   const take=Math.min(room,Math.ceil(need*room/total))
   size[i]-=take
   total-=room
   need=layout()
  }
 }
 if(need)fail('Need '+need+' more min '+(reverse?'after ':'before ')+clock(reverse?1440-limit:limit)+'. '+(compress?'Shorten a block or pick another time.':'Allow shorter study blocks or pick another time.'))
 return rows.map((b,i)=>{
  const start=reverse?1440-starts[i]-size[i]:starts[i]
  return retime(b,start,start+size[i])
 })
}

function place(entries,index,b,oldEnd,compress){
 const before=entries.slice(0,index),after=entries.slice(index)
 const left=before.reduce((last,x,i)=>fixed(x)?i:last,-1)
 const right=after.findIndex(fixed)
 const stop=right<0?after.length:right
 const low=before[left]?.end??0,high=after[stop]?.start??1440
 if(b.start<low||b.end>high)fail('This crosses a fixed block. Choose a time between '+clock(low)+' and '+clock(high)+'.')
 const prior=fit(before.slice(left+1).reverse(),1440-b.start,0,1440-low,true,compress).reverse()
 const later=fit(after.slice(0,stop),b.end,b.end-oldEnd,high,false,compress)
 return [...before.slice(0,left+1),...prior,b,...later,...after.slice(stop)]
}

export function blankBlock(day,id,kind='study'){
 const prefix=day.entries[0].id.startsWith('custom-lecture-pb-')?'custom-lecture-pb-':
  day.entries[0].id.startsWith('custom-lecture-')?'custom-lecture-':'custom-'
 return {id:prefix+id,kind,name:kind==='study'?'Study block':'Break',shortName:kind==='study'?'Study block':'Break',
  task:'',subject:'',ref:'',optional:false,keep:false,phase:kind==='study'?'Study':'Break',
  credit:0,steps:[],questions:[],extras:[],retryCodes:[]}
}
function removeAt(day,index,compress){
 const rows=day.entries.slice(),[b]=rows.splice(index,1)
 if(!rows.length)fail('Keep at least one block on each day.')
 if(rows[index]&&!fixed(rows[index])){
  const next=rows[index]
  rows.splice(index,1)
  return place(rows,index,retime(next,next.start-lengthOf(b),next.end-lengthOf(b)),next.end,compress)
 }
 return rows
}
function insert(day,b,compress){
 const rows=day.entries.slice()
 let index=rows.findIndex(x=>x.end>b.start)
 if(index<0)index=rows.length
 const hit=rows[index]
 if(hit&&spare(hit)&&hit.start===b.start&&b.end<=hit.end){
  rows.splice(index,1,b,...(b.end<hit.end?[retime(hit,b.end,hit.end)]:[]))
  return rows
 }
 if(hit&&hit.start<b.start){
  if(spare(hit)&&b.end<=hit.end){
   const pieces=[retime(hit,hit.start,b.start),b]
   if(b.end<hit.end)pieces.push({...retime(hit,b.end,hit.end),id:blankBlock(day,'gap-'+b.id.slice(-32)).id})
   rows.splice(index,1,...pieces)
   return rows
  }
  if(fixed(hit)||['Mock','Mark'].includes(hit.phase))fail('Choose a time outside '+hit.name+'.')
  // Keep the elapsed part on the clock. The original ID, attempts and
  // questions stay on the continuation. Never clone a question assignment.
  const past=b.start-hit.start,left=hit.end-b.start
  if(left<minimum(hit)&&!spare(hit))fail('Too little time to resume '+hit.name+'. Insert after it instead.')
  const prefix={...blankBlock(day,'part-'+b.id.slice(-32),hit.kind),
   keep:hit.keep,optional:hit.optional,name:hit.name.slice(0,970)+' · first part',shortName:hit.shortName.slice(0,970)+' · first part',
   start:hit.start,end:b.start,subject:hit.subject,task:hit.task,ref:hit.ref,credit:Math.min(past,Math.round((hit.credit||0)*past/lengthOf(hit)))}
  const rest=retime(hit,b.start,hit.end)
  if(hit.steps?.length){
   prefix.steps=hit.steps.filter(s=>s.start<b.start).map(s=>({...s,end:Math.min(s.end,b.start)}))
   rest.steps=hit.steps.filter(s=>s.end>b.start).map(s=>({...s,start:Math.max(s.start,b.start)}))
  }
  rows.splice(index,1,prefix,rest)
  index++
 }
 return place(rows,index,b,b.start,compress)
}
function updateDay(day,entries){
 if(entries.length>48)fail('This day already has 48 blocks.')
 const times=new Map()
 for(const b of entries){
  const before=day.entries.find(x=>x.id===b.id)
  if(!before)continue
  times.set(clock(before.start),clock(b.start))
  times.set(clock(before.end),clock(b.end))
  if(b.steps?.length===before.steps?.length)b.steps?.forEach((s,i)=>times.set(clock(before.steps[i].end),clock(s.end)))
 }
 const refresh=text=>text.replace(/\b\d\d:\d\d\b/g,t=>times.get(t)||t)
 return {...day,edited:true,entries:entries.map(b=>{
  const before=day.entries.find(x=>x.id===b.id)
  if(!before||before.task!==b.task||b.customTask||fixed(b)||!b.id.startsWith("custom-lecture-pb-"))return b
  const task=refresh(b.task)
  return task===b.task?b:{...b,task}
 })}
}
function change(day,op){
 const rows=day.entries.slice(),i=rows.findIndex(x=>x.id===op.id),old=rows[i]
 const {start,duration,compress}=op
 if(op.type!=='add'&&!old)fail('This block is no longer on the selected day.')
 if(op.type==='remove'){
  if(!removable(old))fail('Keep linked questions and timed papers on the plan. Move this block instead.')
  return removeAt(day,i,compress)
 }
 if(op.type==='swap'){
  const j=i+op.direction,other=rows[j]
  if(!other||![-1,1].includes(op.direction)||[old,other].some(x=>fixed(x)||['Mock','Mark'].includes(x.phase)))fail('These blocks cannot trade places.')
  const n=Math.min(i,j),a=rows[n],b=rows[n+1]
  rows.splice(n,2,retime(b,a.start,a.start+lengthOf(b)),retime(a,b.end-lengthOf(a),b.end))
  return rows
 }
 if(!Number.isInteger(start)||!Number.isInteger(duration)||start<0||duration<1||start+duration>1440)
  fail('Enter a start and duration that fit before midnight.')
 const end=start+duration
 if(op.type==='add'){
  const b={...blankBlock(day,op.id,op.kind),...op.fields,customTask:true,start,end,credit:op.kind==='study'?duration:0}
  if(!b.name.trim())fail('Give the block a name.')
  return op.standalone?[b]:insert(day,b,compress)
 }
 if(fixed(old)&&!op.unlock&&(old.start!==start||old.end!==end))fail('Unlock the fixed time to move this block.')
 const b={...retime(old,start,end),...op.fields}
 if(b.task!==old.task)b.customTask=true
 if(op.steps){
  let at=start
  b.steps=op.steps.map(s=>{
   const label=s.label.trim(),n=Number(s.minutes)
   if(!label||!Number.isInteger(n)||n<=0)fail('Each study step needs a name and at least one minute.')
   const step={label,start:at,end:at+n}
   at+=n
   return step
  })
  if(b.steps.length&&at!==end)fail('Study steps need to total '+duration+' min. Currently '+(at-start)+' min.')
 }
 if(!b.name.trim())fail('Give the block a name.')
 rows.splice(i,1)
 return place(rows,i,b,old.end,compress)
}

export function revise(days,op){
 const index=days.findIndex(d=>d.date===op.date)
 if(index<0)fail('Choose a day on this timetable.')
 const next=days.slice()
 if(op.type==='add'&&op.newDate&&op.newDate!==op.date){
  if(days.length>=90)fail('A timetable can hold 90 days.')
  if(!/^\d{4}-\d\d-\d\d$/.test(op.newDate)||!Number.isFinite(Date.parse(op.newDate))||new Date(op.newDate).toISOString().slice(0,10)!==op.newDate)fail('Choose a calendar date.')
  if(days.some(d=>d.date===op.newDate))fail('That day already exists. Select it from the schedule.')
  const entries=change(days[index],{...op,start:op.start,type:'add',standalone:true})
  const newDay={date:op.newDate,brief:op.fields.name,note:'',edited:true,entries}
  next.push(newDay)
  next.sort((a,b)=>a.date.localeCompare(b.date))
  if(next[0]===newDay&&days[0].pcm){
   const {pcm,...rest}=days[0]
   next[1]=rest
   newDay.pcm=pcm
  }
  return next
 }
 const apply=(day,i,operation)=>{
  try{
   const entries=change(day,operation)
   if(JSON.stringify(entries)!==JSON.stringify(day.entries))next[i]=updateDay(day,entries)
  }catch(e){fail(day.date+' · '+e.message)}
 }
 if(op.type==='start'){
  days.forEach((d,i)=>{
   if(i<index||(!op.future&&i!==index)||d.exam||d.entries.some(b=>b.kind==='exam'))return
   const first=d.entries.find(b=>b.kind==='study')
   if(!first||first.start===op.start)return
   apply(d,i,{...op,type:'edit',id:first.id,duration:lengthOf(first)})
  })
 }else if(op.type==='transfer'){
  const src=days[index],i=src.entries.findIndex(x=>x.id===op.id),b=src.entries[i]
  const j=days.findIndex(d=>d.date===op.target)
  if(j<0||j===index||!b||fixed(b)||['Mock','Mark'].includes(b.phase))fail('Choose a different day and an unlocked block.')
  if(!Number.isInteger(op.start)||op.start<0||op.start+lengthOf(b)>1440)fail('Choose a time that fits before midnight.')
  next[index]=updateDay(src,removeAt(src,i,op.compress))
  const moved=retime(b,op.start,op.start+lengthOf(b))
  next[j]=updateDay(days[j],insert(days[j],moved,op.compress))
 }else apply(days[index],index,op)
 return next
}
