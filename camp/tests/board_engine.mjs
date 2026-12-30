import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
const mod=async file=>import('data:text/javascript;base64,'+readFileSync('src/'+file).toString('base64'))
const {afterDay,boss,progress,nextCard,shuffled,dateKey}=await mod('boardEngine.js')
const {quick}=await mod('rapid.js')
const all=[...quick,...JSON.parse(readFileSync('src/practice.json','utf8')),...JSON.parse(readFileSync('src/pcmPaper.json','utf8'))]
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


const {resolveTurn,danger}=await mod('battleEngine.js')
const initial={stage:1,turn:1,hearts:3,hp:7,energy:0,combo:0,best:0,solved:0}
assert.throws(()=>resolveTurn(initial,2,true))
const strike=resolveTurn(initial,0,true)
assert.equal(strike.energy,1)
assert.equal(strike.hp,6)
assert.throws(()=>resolveTurn(strike,0,true))
const heavy={...strike,result:null,turn:3}
assert.equal(danger(heavy),2)
assert.equal(resolveTurn(heavy,0,false).hearts,1)
const blocked=resolveTurn(heavy,1,false)
assert.equal(blocked.hearts,3)
assert.equal(blocked.energy,0)
assert.equal(blocked.combo,0)
assert.equal(blocked.best,1)
const win=resolveTurn({...heavy,energy:2,hp:3},2,true)
assert.equal(win.hp,0)
assert.equal(win.ended,true)
assert.equal(danger({...initial,stage:3,hp:4}),2)
assert.equal(resolveTurn({...heavy,hearts:1},0,false).hearts,0)
console.log('Boss trail damage, power, guard, combo, victory and defeat passed.')

const {pickPractice,transfer}=await mod('practiceEngine.js')
const model=(log=[],deck=all)=>({deck,log,scheduled:[],...progress(log,date)})
const guided={...correct(0,'Q0-1'),result:'guided',practice:true}
const delayed=[guided,correct(1,'Q0-1',12)]
assert.equal(progress(delayed,afterDay(date,12)).seen.get('Q0-1').review.due,afterDay(date,13))
assert.equal(boss([guided],[],date,3).damage,0)
assert.equal(progress([{...correct(0),practice:true}],date).seen.get('W01').review.due,afterDay(date,1))
assert.equal(pickPractice(model()).q.id,'Q0-1')
assert.equal(pickPractice(model(),{target:'Study chemistry',exam:'Maths'}).q.subject,'Chemistry')
assert.equal(pickPractice(model(),{subject:'English',target:'Study chemistry'}).q.subject,'English')
assert.equal(pickPractice(model(),{target:'Practise Integrals'}).q.chapter,'Integrals')
assert.equal(pickPractice(model([],[quick[0]]),{subject:'Maths'}),null)
const scene={entries:[{id:'custom-1',kind:'study',start:60,end:80,subject:'Maths'}]}
assert.equal(pickPractice({...model(),scene},{minute:65,exam:'Physics'}).q.subject,'Maths')
assert.equal(pickPractice({...model(),scene},{minute:80,exam:'English'}).q.subject,'English')
assert.equal(pickPractice(model([guided],[quick[0]])),null)
assert.equal(pickPractice(model([],[{...quick[0],hidden:true}])),null)
assert.equal(pickPractice(model([guided,correct(1),correct(2,'Q0-2')])).q.id,'Q0-1')
console.log('Practice priority, review spacing, hidden items and guided attempts passed.')

assert.equal(transfer(model(),quick[0]).q.id,'PCMP01')
assert.equal(transfer(model([{...guided,qid:'PCMP01'}]),quick[0]),undefined)
const history=[]
for(const subject of ['Physics','Maths','Chemistry']){
 for(let i=0;i<3;i++){
  const {q}=pickPractice(model(history))
  assert.equal(q.subject,subject)
  history.unshift({...correct(history.length,q.id),subject,practice:true})
 }
}
