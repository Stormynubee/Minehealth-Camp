// Work with the real board history. The short set is local, the attempts use
// the same review schedule as Boards, including work done on another device.
export const setSize=3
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
 const pool=deck.filter(q=>(!requested||q.subject===requested)&&(!paper||!q.choices.length)&&q.id!==omit)
 if(!pool.length)return null
 const ready=m.due.filter(d=>d.ready).map(d=>pool.find(q=>q.id===d.id)).filter(Boolean)
 // Do not short-circuit the two intervening attempts if the deck is tiny.
 const fresh=pool.filter(q=>!m.seen.get(q.id)?.review)
 const match=q=>q.subject===priority
 const due=ready.find(match)||(!priority||!fresh.some(match)?ready[0]:null)
 if(due)return {q:due,reason:'Due for recall'}
 // Without a plan, give each subject a short turn instead of emptying
 // the entire Physics deck before the first Maths question.
 const rotation=[...new Set(deck.map(q=>q.subject))]
 const turn=rotation[Math.floor(m.log.length/setSize)%rotation.length]
 const weighted=fresh.map(q=>{
  const seen=m.seen.get(q.id)
  const recent=seen&&m.log.length-seen.index<=3
  const planned=m.scheduled.includes(q.id)
  // Prioritize quick starts, then new material over familiar successes.
  const relevant=topic?q.chapter===topic:slot&&mentions(slot.shortName||'',q.chapter)
  const score=(match(q)?100:0)+(relevant?55:0)+(planned?42:0)+(q.choices.length?25:0)
    +(!priority&&q.subject===turn?8:0)
    +(q.id.startsWith('Q')?10:0)-Math.min(90,(seen?.n||0)*22)-(recent?90:0)
  return {q,score}
 }).sort((a,b)=>b.score-a.score)
 const q=weighted[0]?.q
 if(!q)return null
 const reason=paper?'On paper':requested?'Your choice':match(q)&&timer?'Focus target':
  match(q)&&slot?.subject===priority?'On your schedule':match(q)&&exam?'Next exam':
  m.scheduled.includes(q.id)?'Scheduled practice':q.choices.length?'Quick start':'On paper'
 return {q,reason}
}
