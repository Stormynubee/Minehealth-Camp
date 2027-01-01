import assert from 'node:assert/strict'
import {readFileSync} from 'node:fs'
import {roundOptions} from '../src/pcmRounds.mjs'
const source=name=>readFileSync(new URL('../src/'+name+'.js',import.meta.url))
const load=name=>import('data:text/javascript;base64,'+source(name).toString('base64'))
const {progress}=await load('boardEngine')
const {pcmId}=await load('preboard')
const bank=['P1','P2','P3','P4','P5','C1','M1','M2'].map(code=>({
 code,subject:code[0],chapter:code==='P3'?'waves':'other',priority:code==='P1'?'Optional':'Essential'
}))
const codes=list=>list.map(q=>q.code)
const attempts=[]
function add(code,marks,tag,date='2026-12-29',result=marks===5?'clean':'missed'){
 attempts.push({qid:pcmId(code),date,at:attempts.length,practice:true,result,possible:5,marks,tag})
}
function options(rows=bank){
 const {seen,due}=progress(attempts,'2027-01-01')
 return roundOptions(rows,seen,new Set(due.filter(d=>d.ready).map(d=>d.id)),pcmId)
}
assert.deepEqual(options([]).mixed,[])
assert.deepEqual(codes(options().mixed),['P2','C1','M1','P3'])
assert.deepEqual(codes(options(bank.slice(0,3)).mixed),['P2','P3','P1'])
add('P1',4,' Units ')
add('P2',1,'units')
add('P3',0,'units')
add('P3',5,'','2026-12-30')
add('P4',5,'','2026-12-28')
add('C1',5,'','2026-12-30','guessed')
add('M1',0,'setup','2027-01-01')
const {recall,repairs,mixed}=options()
assert.deepEqual(codes(repairs.get('units')),['P2','P1'])
assert.deepEqual(codes(repairs.get('unlabelled')),['C1'])
assert.equal(repairs.size,2)
assert.deepEqual(codes(recall),['P1','P2','P4','C1','P3'])
assert(!codes(mixed).includes('M1'))
assert.equal(new Set(mixed).size,4)
add('M2',5,'','2027-01-01')
add('P5',5,'','2027-01-01')
assert.deepEqual(codes(options().repairs.get('setup')),['M1'])
assert.equal(options().recall.length,5)
assert.deepEqual(options(bank.slice(-1)).mixed,[])
console.log('PCM round selection passed')
