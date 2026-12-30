// Work with the real board history. The short set is local, the attempts use
// the same review schedule as Boards, including work done on another device.
export const setSize=3
export const pcm=['Physics','Maths','Chemistry']

// Prefer a fresh worked problem on the exact topic just retrieved. Keep
// scheduled reviews spaced even when there is only one written variant.
export function transfer(m,from){
 const ready=new Set(m.due.filter(d=>d.ready).map(d=>d.id))
 const candidates=m.deck.filter(q=>usable(q)&&!q.choices.length&&q.id!==from.id&&
  q.subject===from.subject&&q.chapter===from.chapter&&(!m.seen.get(q.id)?.review||ready.has(q.id)))
 const cost=q=>ready.has(q.id)?-1:(m.seen.get(q.id)?.n||0)*10+(q.id.startsWith('PCM')?0:1)
 const q=candidates.sort((a,b)=>cost(a)-cost(b))[0]
 return q&&{q,reason:'Same topic on paper'}
}
export const usable=q=>!q.hidden&&q.prompt&&q.answer&&Array.isArray(q.choices)&&
 (q.choices.length===0||q.choices.length===4&&new Set(q.choices).size===4)

export function pickPractice(m,{subject='',target='',minute,exam='',paper=false,omit=''}={}){
 const deck=m.deck.filter(usable)
 const available=s=>s&&deck.some(q=>q.subject===s)
 const slot=m.scene?.entries.find(b=>b.kind==='study'&&b.start<=minute&&b.end>minute&&!b.id.startsWith('example-'))
 const mentions=(text,label)=>label?.length>=3&&text.toLowerCase().includes(label.toLowerCase())
 const topic=deck.find(q=>mentions(target,q.chapter))?.chapter
 const timer=deck.find(q=>mentions(target,q.subject))?.subject||deck.find(q=>topic&&q.chapter===topic)?.subject
 const requested=subject
 const priority=requested||timer||(available(slot?.subject)&&slot.subject)||(available(exam)&&exam)||''
 const automatic=!priority&&deck.some(q=>pcm.includes(q.subject)&&q.id!==omit&&(!paper||!q.choices.length))
 const pool=deck.filter(q=>(!automatic||pcm.includes(q.subject))&&(!requested||q.subject===requested)&&(!paper||!q.choices.length)&&q.id!==omit)
 if(!pool.length)return null
 const ready=m.due.filter(d=>d.ready).map(d=>pool.find(q=>q.id===d.id)).filter(Boolean)
 // Do not short-circuit the two intervening attempts if the deck is tiny.
 const fresh=pool.filter(q=>!m.seen.get(q.id)?.review)
 const match=q=>q.subject===priority
 const due=ready.find(match)||(!priority||!fresh.some(match)?ready[0]:null)
 if(due)return {q:due,reason:'Due for recall'}
 // Without a plan, give each subject a short turn instead of emptying
 // the entire Physics deck before the first Maths question.
 const rotation=pcm.filter(available)
 const recent=m.log.filter(a=>rotation.includes(a.subject)).slice(0,30)
 const count=s=>recent.filter(a=>a.subject===s).length
 const last=recent[0]?.subject
 const turn=last&&recent.slice(0,setSize).filter(a=>a.subject===last).length<setSize&&count(last)%setSize
  ?last:rotation.sort((a,b)=>count(a)-count(b))[0]
 const weak=new Set(recent.filter(a=>m.seen.get(a.qid)?.last===a&&a.result!=='clean').map(a=>deck.find(q=>q.id===a.qid)?.chapter))
 // Use representative unit coverage as a tie-breaker after a diagnostic.
 // These are topic preferences, never predicted chapter marks.
 const core=['Derivatives','Integrals','Applications of derivatives','Vectors','Electrochemistry',
  'Kinetics','Aldehydes and ketones','Electrostatics','Induction','Wave optics']
 const foundation=q=>!priority&&recent.length>=setSize&&core.includes(q.chapter)&&!m.seen.has(q.id)
 const weighted=fresh.map(q=>{
  const seen=m.seen.get(q.id)
  const repeated=seen&&m.log.length-seen.index<=3
  const planned=m.scheduled.includes(q.id)
  // Prioritize quick starts, then new material over familiar successes.
  const relevant=topic?q.chapter===topic:slot&&mentions(slot.shortName||'',q.chapter)
  const score=(match(q)?100:0)+(relevant?55:0)+(planned?42:0)+(q.choices.length?25:0)
    +(!priority&&q.subject===turn?45:0)
    +(foundation(q)?3:0)+(recent.length>=setSize&&weak.has(q.chapter)&&!seen?8:0)+(paper&&q.id.startsWith('PCM')?20:0)
    +(q.id.startsWith('Q')?10:0)-Math.min(90,(seen?.n||0)*22)-(repeated?90:0)
  return {q,score}
 }).sort((a,b)=>b.score-a.score)
 const q=weighted[0]?.q
 if(!q)return null
 const reason=paper?'On paper':requested?'Your choice':match(q)&&timer?'Focus target':
  match(q)&&slot?.subject===priority?'On your schedule':match(q)&&exam?'Next exam':
  m.scheduled.includes(q.id)?'Scheduled practice':recent.length>=setSize&&weak.has(q.chapter)?'Revisit a weak topic':
  foundation(q)?'Core practice':q.choices.length?'Quick start':'On paper'
 return {q,reason}
}
