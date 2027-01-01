// Rows already respect the bank filters. Never pull a scheduled retry forward.
export function roundOptions(rows,seen,ready,id){
 const recall=[],fresh=[],repairs=new Map()
 for(const q of rows){
  const key=id(q.code),entry=seen.get(key)
  if(!entry){fresh.push(q);continue}
  if(!ready.has(key))continue
  recall.push(q)
  const a=entry.last
  if(a.result==='clean')continue
  const cause=a.tag?.trim().toLowerCase()||'unlabelled'
  if(!repairs.has(cause))repairs.set(cause,[])
  repairs.get(cause).push(q)
 }
 const last=q=>seen.get(id(q.code)).last
 const lost=q=>last(q).possible-last(q).marks
 for(const group of repairs.values())group.sort((a,b)=>lost(b)-lost(a))
 const due=q=>seen.get(id(q.code)).review.due
 recall.sort((a,b)=>due(a).localeCompare(due(b)))
 const pool=[...recall,...fresh.sort((a,b)=>Number(b.priority==='Essential')-Number(a.priority==='Essential'))]
 const mixed=[],subjects=new Set(),chapters=new Set()
 while(pool.length&&mixed.length<4){
  const prev=mixed[mixed.length-1]
  const score=q=>!subjects.has(q.subject)?4:q.subject!==prev.subject?3:
   !chapters.has(q.chapter)?2:q.chapter!==prev.chapter?1:0
  const next=pool.reduce((best,q)=>score(q)>score(best)?q:best)
  mixed.push(next)
  subjects.add(next.subject)
  chapters.add(next.chapter)
  pool.splice(pool.indexOf(next),1)
 }
 return {recall:recall.slice(0,5),repairs,mixed}
}
