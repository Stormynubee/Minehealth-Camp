// The private import holds one library on its first day. Personal sync already
// moves the whole schedule atomically. Question attempts remain separate events.
export const pcmId=code=>'PB-'+code
export const pcmCode=/^[PCM](?:[1-9]\d?|100)$/
export const isPreboard=b=>b?.id?.startsWith('custom-lecture-pb-')
const list=(a,max)=>Array.isArray(a)&&a.length<=max
const text=v=>typeof v==='string'&&v.length<20000
const official=url=>text(url)&&/^https:\/\/cbseacademic\.nic\.in\/web_material\/[\w./%-]+\.pdf$/.test(url)
export function validPack(days){
 const pack=days[0]?.pcm
 if(!pack)return !days.some(d=>d?.pcm||d?.entries?.some?.(isPreboard))
 const {bank,starters,guide,papers}=pack
 if(!list(bank,300)||bank.length!==300||!list(starters,3)||starters.length!==3||
    !list(guide,12)||!list(papers,6)||papers.length!==6)return false
 if(!guide.every(g=>text(g?.title)&&text(g.body))||!starters.every(s=>text(s?.title)&&text(s.body)&&text(s.check))||
    !papers.every(p=>text(p?.subject)&&[p.paper,p.scheme,p.syllabus].every(official)))return false
 const ids=new Map()
 for(const q of bank){
  if(!q||!text(q.code)||!pcmCode.test(q.code)||ids.has(q.code)||
     q.subject!==({P:'Physics',C:'Chemistry',M:'Maths'})[q.code[0]]||
     ![q.chapter,q.topic,q.meta,q.session,q.prompt,q.answer,q.note,q.retry].every(text)||!q.answer||!q.prompt||
     !['Essential','Optional','Deferred'].includes(q.priority)||
     ![q.qPage,q.keyPage,q.marks].every(n=>Number.isInteger(n)&&n>0)||q.marks>5||
     (q.plot!=null&&(typeof q.plot!=='string'||q.plot.length>150000||!/^iVBORw0KGgo[A-Za-z0-9+/=]+$/.test(q.plot))))return false
  ids.set(q.code,q.priority)
 }
 const codes=new Set(ids.keys())
 const take=(codes,priority)=>list(codes,10)&&codes.every(code=>ids.get(code)===priority&&ids.delete(code))
 for(const d of days){
  if(d.mock!=null&&(!text(d.mock)||![70,80].includes(d.maximum)))return false
  for(const b of d.entries){
   if(!isPreboard(b)||!list(b.retryCodes,30)||!b.retryCodes.every(c=>codes.has(c))||!text(b.phase)||!Number.isInteger(b.credit)||b.credit<0||b.credit>b.end-b.start||
      !take(b.questions,'Essential')||!take(b.extras,'Optional')||!list(b.steps,16))return false
   let at=b.start
   for(const step of b.steps){
    if(step?.start!==at||!Number.isInteger(step.end)||step.end<=at||!text(step.label))return false
    at=step.end
   }
   if(b.steps.length&&at!==b.end)return false
  }
 }
 return [...ids.values()].every(p=>p==='Deferred')
}
