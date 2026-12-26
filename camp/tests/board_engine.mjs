import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
const mod=async file=>import('data:text/javascript;base64,'+readFileSync('src/'+file).toString('base64'))
const {afterDay,boss,progress,nextCard,shuffled,dateKey}=await mod('boardEngine.js')
const {quick}=await mod('rapid.js')
const all=[...quick,...JSON.parse(readFileSync('src/practice.json','utf8'))]
const date='2026-12-26'
assert.equal(new Set(all.map(q=>q.id)).size,all.length)
for(const q of all){
 assert(q.prompt&&q.answer&&q.marks>0&&q.secs>=10,q.id)
 if(q.choices.length){
  assert.equal(new Set(q.choices).size,4,q.id)
  assert(q.choices.every(x=>!!x),q.id)
  assert.equal(shuffled(q,23).filter(a=>a.correct)[0].label,q.choices[0])
 }
}
const correct=(i,qid='W01',d=0)=>({qid,date:afterDay(date,d),at:i,result:'clean'})
const logs=[{...correct(0),result:'missed',tag:'Memory'}]
assert(!progress(logs,date).due[0].ready)
logs.push(correct(1,'M01'),correct(2,'H02'))
assert.equal(nextCard(all,logs,{date}).id,'W01')
for(const [i,d] of [0,1,3,6,8].entries()){
 const now=afterDay(date,d)
 assert.equal(progress(logs,now).due[0].due,now)
 logs.push(correct(i+3,'W01',d))
 assert.equal(progress(logs,now).due.length,0)
}
assert(!progress(logs,afterDay(date,9)).seen.get('W01').review)
const heal=[1,2,3,4,5].map(at=>({at,kind:'heal',date}))
assert.equal(boss([correct(0)],heal,date,3).left,5)
assert.equal(boss([correct(0)],heal,date,1).left,0)
assert.equal(boss([correct(0)],heal,afterDay(date,1),3).left,3)
assert.equal(dateKey(Date.parse('2026-12-26T18:30:00Z')),'2026-12-27')
const list=[]
for(let i=0;i<45;i++){const next=nextCard(all,list,{date});list.push(correct(i,next.id))}
assert.equal(new Set(list.map(q=>q.qid)).size,45)
assert.equal(nextCard(all,[],{date,mode:'Due'}),null)
assert(!nextCard(all,[],{date,mode:'Paper'}).choices.length)
assert.equal(nextCard(all,[],{date,filter:'Maths'}).subject,'Maths')
const {encode,decode}=await mod('morse.js')
for(const s of ['HI','Ready? 20:30','चलो पढ़ें 🐱','a/b ✦'])assert.equal(decode(encode(s)),s.toUpperCase())
console.log(all.length,'cards,',all.filter(q=>q.choices.length).length,'auto /',all.filter(q=>!q.choices.length).length,'paper. 45 mixed questions without repeats. Due dates, heal cap, victory, IST reset, Morse passed.')

