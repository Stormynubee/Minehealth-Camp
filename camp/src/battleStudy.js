import {pcmId,pcmCode} from './preboard.js'

export const confidenceLevels=['Confident','Unsure','Guessed','Assisted']
export const studySubjects=['Physics','Chemistry','Maths']

export function selectStudy(days,attempts,date,subject,config){
 const bank=days[0]?.pcm?.bank||[]
 const pool=bank.filter(q=>subject==='Mix'||q.subject===subject)
 const chapters=[...new Set(pool.map(q=>q.chapter))]
 const latest=new Map()
 for(const a of attempts){
  if(typeof a.qid!=='string'||!a.qid.startsWith('PB-'))continue
  const old=latest.get(a.qid)
  if(!old||old.at<a.at)latest.set(a.qid,a)
 }
 const last=q=>latest.get(pcmId(q.code))
 const entries=days.find(d=>d.date===date)?.entries||[]
 const today=new Set([...entries.flatMap(b=>b.questions||[]),...entries.flatMap(b=>b.extras||[])])
 const order=[...today]
 const cards=config?pool.filter(q=>{
  if(config.priority&&config.priority!==q.priority||config.chapter&&config.chapter!==q.chapter)return false
  if(config.scope==='Today')return today.has(q.code)
  if(config.scope==='Retry')return last(q)&&last(q).result!=='clean'
  return true
 }).sort((a,b)=>(last(a)?.at||0)-(last(b)?.at||0)||
   (config.scope==='Today'?order.indexOf(a.code)-order.indexOf(b.code):0)):[]
 return {bank,chapters,cards,next:omit=>(cards.find(q=>q.code!==omit)||cards[0])?.code}
}

export function gradeStudy(confidence,marks,possible){
 if(!confidenceLevels.includes(confidence)||!Number.isInteger(marks*2)||typeof marks!=='number'||marks<0||marks>possible)
  throw Error('Check confidence and marks')
 if(confidence==='Guessed')return 'guessed'
 if(confidence==='Assisted')return 'guided'
 return marks===possible?'clean':'missed'
}

export function studyAttempt(run,q,confidence,marks,tag,clue,revealed,at,date){
 const result=gradeStudy(confidence,marks,q.marks)
 return {id:run.id+'-'+run.turn,at,date,battle:run.stage,qid:pcmId(q.code),subject:q.subject,
  practice:true,marks,possible:q.marks,confidence,assisted:result==='guided'||result==='guessed',result,
  secs:Math.max(1,Math.round((revealed-run.started)/1000)),fixSecs:Math.max(0,Math.round((at-revealed)/1000)),
  tag:tag.trim().slice(0,80),clue:clue.trim().slice(0,600)}
}

// Only references and the chosen filters travel with an in-progress turn.
// The private bank already belongs to the synced timetable.
export function validStudyTurn(run){
 const s=run?.study
 return !!s&&['All','Today','Retry'].includes(s.scope)&&['','Essential','Optional','Deferred'].includes(s.priority)&&
  typeof s.chapter==='string'&&s.chapter.length<1000&&['Mix',...studySubjects].includes(run.subject)&&
  typeof run.code==='string'&&pcmCode.test(run.code)&&!run.q&&!run.order&&
  Number.isInteger(run.move)&&run.move>=0&&run.move<=2&&Number.isSafeInteger(run.started)&&
  (run.revealed===0?!run.result&&run.confidence==='':
   Number.isSafeInteger(run.revealed)&&run.revealed>0&&confidenceLevels.includes(run.confidence))&&
  Array.isArray(run.used)&&run.used.length===run.turn&&run.used.length<=300&&
  run.used[run.turn-1]===run.code&&new Set(run.used).size===run.turn&&
  run.used.every(c=>typeof c==='string'&&pcmCode.test(c))
}
