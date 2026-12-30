// Every answer and every guard hit is an independent sync record. A merge never
// replaces the day's totals with the other device's earlier snapshot.
export const periods=[0,1,3,6,8]
export const subjects=['Physics','Maths','Chemistry','Computer Science','English']
export function dateKey(at){return new Date(at+19800000).toISOString().slice(0,10)}
export function afterDay(start,offset){return new Date(Date.parse(start+'T00:00:00Z')+offset*86400000).toISOString().slice(0,10)}
export function boss(attempts,signals,date,goal){
 const today=attempts.filter(a=>a.date===date)
 const hits=signals.filter(a=>a.date===date&&['shorts','heal'].includes(a.kind))
 const events=[...today.filter(a=>a.result==='clean'||a.result==='slow'),...hits].sort((a,b)=>a.at-b.at)
 let healed=0,won=false,damage=0
 for(const e of events){
  if(e.result){damage++;if(damage>=goal+healed)won=true}
  else if(!won&&healed<3)healed++
 }
 return {goal,damage,healed,won,left:Math.max(0,goal+healed-damage),today:today.length,blocked:hits.filter(e=>e.kind==='shorts').length}
}
export function progress(attempts,date){
 const seen=new Map(),due=[]
 for(const [i,a] of [...attempts].sort((x,y)=>x.at-y.at).entries()){
  let v=seen.get(a.qid)||{n:0}
  v={...v,n:v.n+1,index:i,last:a}
  if(a.result!=='clean'){
   v.review={start:a.date,step:0,due:a.date,reason:a.result,tag:a.tag,clue:a.clue,secs:a.secs}
  }else if(v.review&&v.review.due<=a.date){
   // A late review is still just one successful retrieval.
   const k=v.review.step+1
   v.review=k<periods.length?{...v.review,step:k,due:afterDay(a.date,periods[k]-periods[k-1])}:null
  }else if(!v.review&&a.practice){
   v.review={start:a.date,step:1,due:afterDay(a.date,1),reason:'Recall',secs:a.secs}
  }
  seen.set(a.qid,v)
 }
 for(const [id,v] of seen)if(v.review&&v.review.due<=date)due.push({...v.review,id,ready:v.review.start!==date||attempts.length-v.index>=3})
 due.sort((a,b)=>a.due.localeCompare(b.due))
 return {seen,due}
}
export function nextCard(cards,attempts,{date,filter='Mix',mode='Mixed',chapter='',short=false,first='Physics',scheduled=[],omit='',offset=0}){
 const {seen,due}=progress(attempts,date)
 const recent=attempts.slice().sort((a,b)=>b.at-a.at)
 const today=recent.filter(x=>x.date===date),i=today.length+offset
 const valid=cards.filter(q=>!q.hidden&&(short?q.choices.length:(!chapter||q.chapter===chapter)&&(filter==='Mix'||q.subject===filter)
    &&(mode!=='Quick'||q.choices.length)&&(mode!=='Paper'||!q.choices.length)&&(mode!=='Mine'||q.custom)))
 if(!valid.length)return null
 const eligible=valid.length===1?valid:valid.filter(q=>q.id!==omit)
 const map=new Map(eligible.map(q=>[q.id,q]))
 const retry=due.find(d=>map.has(d.id)&&(d.ready||mode==='Due'))
 if(retry)return map.get(retry.id)
 if(mode==='Due'&&!short)return null
 const target=filter!=='Mix'?filter:[first,'Maths',first,'Chemistry',first,'Maths','Chemistry',first,'Computer Science','English'][i%10]
 const recentTen=recent.slice(0,10)
 const accuracy=recentTen.filter(a=>a.result==='clean').length/Math.max(1,recentTen.length)
 const hard=recentTen.length>=5&&accuracy<.65?false:(i%10===3||i%10===7||recentTen.length>=6&&accuracy>.95&&i%3===1)
 const score=q=>{
  const v=seen.get(q.id),n=v?.n||0
  const challenge=q.marks>=3
  let points= -38*n+(q.subject===target?48:0)+(challenge===hard?13:0)
  if(!n&&scheduled.includes(q.id))points+=25
  if(i===0&&q.id==='Q0-1'&&!n&&first==='Physics')points+=55
  if(i===0&&q.choices.length)points+=42
  if(q.chapter===recent[0]?.chapter)points-=21
  if(q.id===recent[0]?.qid)points-=400
  if(v&&attempts.length-v.index<=4)points-=90
  if(q.custom&&!n)points+=20
  if(q.choices.length&&recentTen.length>=5&&accuracy<.65)points+=18
  if(!short&&mode==='Mixed'&&i%3===2&&!q.choices.length)points+=20
  return points
 }
 return eligible.sort((a,b)=>score(b)-score(a))[0]||null
}
export function shuffled(q,round){
 const list=q.choices.map((label,i)=>({label,correct:i===0}))
 let seed=17+round
 for(const ch of q.id)seed=(seed*31+ch.charCodeAt(0))>>>0
 for(let n=list.length-1;n>0;n--){
  seed=(Math.imul(seed,1664525)+1013904223)>>>0
  const j=Math.floor(seed/4294967296*(n+1))
  ;[list[n],list[j]]=[list[j],list[n]]
 }
 return list
}
