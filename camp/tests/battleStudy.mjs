import assert from 'node:assert/strict'
import test from 'node:test'
import {selectStudy,gradeStudy,studyAttempt,validStudyTurn} from '../src/battleStudy.js'

const bank=[
 {code:'P1',subject:'Physics',chapter:'Wave',priority:'Essential',marks:3,plot:'private'},
 {code:'P2',subject:'Physics',chapter:'Ray',priority:'Optional'},
 {code:'M1',subject:'Maths',chapter:'Sets',priority:'Deferred'}
]
const days=[{pcm:{bank},date:'today',entries:[{questions:['P1'],extras:['P2']}]}]
const attempts=[{qid:'PB-P2',at:2,result:'guided'},{qid:'PB-P1',at:3,result:'clean'},{qid:'PB-P1',at:1,result:'missed'}]
const deck=(config,subject='Mix')=>selectStudy(days,attempts,'today',subject,config)
test('deals by code, unseen first, avoids immediate repeats',()=>{
 assert.equal(deck({}).next(),'M1')
 assert.equal(deck({}).next('M1'),'P2')
 assert.equal(deck({scope:'Today'}).next(),'P2')
 assert.equal(deck({scope:'Today',priority:'Deferred'}).next(),undefined)
 assert.equal(deck({chapter:'Wave'},'Physics').next('P1'),'P1')
 assert.equal(deck({chapter:'Wave'},'Maths').next(),undefined)
 assert.equal(selectStudy([],[],'today','Mix',{}).next(),undefined)
})
test('only latest unresolved PCM attempts enter retry',()=>{
 assert.deepEqual(deck({scope:'Retry'}).cards,[bank[1]])
})
test('only unassisted, unguessed full marks are clean',()=>{
 for(const [confidence,expected] of Object.entries({Confident:'clean',Unsure:'clean',Assisted:'guided',Guessed:'guessed'}))
  assert.equal(gradeStudy(confidence,3,3),expected)
 assert.equal(gradeStudy('Confident',2.5,3),'missed')
 for(const score of [null,'',-1,3.5,1.2,NaN])assert.throws(()=>gradeStudy('Confident',score,3))
 assert.throws(()=>gradeStudy('',3,3))
})
test('records one battle ID with PCM timings and no pack data',()=>{
 assert.deepEqual(studyAttempt({id:'abc',turn:2,stage:1,started:1000},bank[0],'Assisted',3,' sign ',' redo ',61000,76000,'today'),
 {id:'abc-2',at:76000,date:'today',battle:1,qid:'PB-P1',subject:'Physics',practice:true,marks:3,possible:3,
 confidence:'Assisted',assisted:true,result:'guided',secs:60,fixSecs:15,tag:'sign',clue:'redo'})
})

test('paired study turns require a consistent history and a valid reveal',()=>{
 const run={study:{scope:'Today',priority:'',chapter:''},subject:'Mix',code:'P1',used:['P1'],turn:1,
  started:1,move:0,confidence:'',revealed:0}
 assert.ok(validStudyTurn(run))
 assert.ok(validStudyTurn({...run,confidence:'Unsure',revealed:100}))
 for(const change of [{used:[]},{used:['P1','P1'],turn:2},{code:'P101'},{revealed:100},{order:[]},
                       {result:{}},{move:9},{subject:'English'}])
  assert.equal(validStudyTurn({...run,...change}),false)
})
