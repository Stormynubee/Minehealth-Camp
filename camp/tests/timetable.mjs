import assert from 'node:assert/strict'
import {existsSync,readFileSync} from 'node:fs'
import {revise,clock,minute,fixed,lengthOf} from '../src/timetable.js'
import {validPack} from '../src/preboard.js'
import test from 'node:test'

const block=(id,start,end,more={})=>({id:'custom-'+id,name:id,shortName:id,subject:'',ref:'',start,end,kind:'study',task:'',...more})
const plan=[{date:'2031-03-01',entries:[block('a',420,480),block('b',480,500,{kind:'break'}),block('c',500,620),block('d',670,750,{kind:'exam'})]}]
const apply=(op,days=plan)=>revise(days,{date:days[0].date,...op})[0].entries
const times=rows=>rows.map(b=>[b.start,b.end])
test('clock input, day limit, pins and space between blocks',()=>{
 for(let i=0;i<1440;i++)assert.equal(minute(clock(i)),i)
 assert.ok(Number.isNaN(minute('24:00')))
 const op={type:'edit',id:'custom-a',start:450,duration:60}
 assert.deepEqual(times(apply(op)),[[450,510],[510,530],[530,650],[670,750]])
 assert.throws(()=>apply({...op,start:490}),/20 more min/)
 assert.throws(()=>apply({...op,start:1430}),/midnight/)
 assert.throws(()=>apply({...op,id:'custom-d'}),/Unlock/)
 assert.throws(()=>apply({...op,duration:3.5}))
 assert.throws(()=>apply({...op,start:NaN}))
 assert.deepEqual(times(apply({...op,start:420,duration:45})),[[420,465],[465,485],[485,605],[670,750]])
 assert.deepEqual(times(plan[0].entries),[[420,480],[480,500],[500,620],[670,750]])
})
test('insertion, order, transfer, custom step validation and deletion',()=>{
 const op={type:'add',start:450,duration:30,kind:'break',id:'walk',fields:{name:'Walk'}}
 assert.deepEqual(times(apply(op)),[[420,450],[450,480],[480,510],[510,530],[530,650],[670,750]])
 assert.throws(()=>apply({...op,start:680}),/outside/)
 assert.deepEqual(times(apply({type:'swap',id:'custom-a',direction:1})).slice(0,2),[[420,440],[440,500]])
 assert.deepEqual(times(apply({type:'remove',id:'custom-b'})),[[420,480],[480,600],[670,750]])
 const moved=revise([...plan,{date:'2031-03-02',entries:[block('e',100,150)]}],{type:'transfer',id:'custom-a',start:210,target:'2031-03-02',date:plan[0].date})
 assert.equal(moved[1].entries[1].id,'custom-a')
 assert.equal(moved[0].entries.length,3)
 assert.throws(()=>apply({type:'edit',id:'custom-a',start:420,duration:60,steps:[{label:'Test',minutes:45}]}),/total/)
})
const path=process.env.PCM_PLAN||'../artifacts/Preboard-0930/lecture-plan.json'
if(existsSync(path)){
 const days=JSON.parse(readFileSync(path)),date=days[0].date
 const original=JSON.stringify(days)
 const fixedTimes=d=>d.entries.filter(fixed).map(b=>[b.id,b.start,b.end])
 function check(next){
  assert.ok(validPack(next))
  for(const [i,d] of next.entries()){
   assert.deepEqual(fixedTimes(d),fixedTimes(days[i]))
   let end=0
   for(const b of d.entries){
    assert.ok(b.start>=end&&lengthOf(b)>0&&b.end<=1440)
    end=b.end
   }
  }
 }
 test('real timetable changes preserve school, linked questions and unique IDs',()=>{
  const changed=revise(days,{type:'start',date,start:600,compress:true,future:true})
  check(changed)
  for(const [i,d] of changed.entries()){
   if(d.exam)assert.equal(d,days[i])
   else assert.equal(d.entries.find(x=>x.kind==='study').start,600)
  }
  const first=days[0].entries.find(x=>x.kind==='study')
  assert.throws(()=>apply({type:'remove',id:first.id},days),/linked/)
  for(const t of [first.start+5,first.start+45,first.end]){
   const edited=revise(days,{date,type:'add',id:'test',kind:'break',start:t,duration:20,compress:true,fields:{name:'Pause'}})
   check(edited)
   assert.equal(edited[0].entries.filter(x=>x.questions.includes('P61')).length,1)
  }
  assert.equal(JSON.stringify(days),original)
 })
 test('vary delays and cutoffs at every study boundary',()=>{
  let accepted=0
  for(const d of days)for(const b of d.entries.filter(x=>x.kind==='study'))for(const delta of [-90,-15,5,35,120]){
   let next
   try{next=revise(days,{date:d.date,type:'edit',id:b.id,start:b.start+delta,duration:lengthOf(b),compress:true})}
   catch(e){assert.match(e.message,/more min|fixed block|midnight/);continue}
   check(next)
   accepted++
  }
  assert.ok(accepted>100)
  assert.equal(JSON.stringify(days),original)
 })
}
