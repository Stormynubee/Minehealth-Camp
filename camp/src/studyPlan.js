import {validPack} from './preboard'
import bundled from './plan.json'
import {get} from './store'
import {subjects} from './boardEngine'

export function planChanges(days){
 const previous=get(planKey)
 if(JSON.stringify(previous)===JSON.stringify(days))return []
 return [['local/previousPlan',previous],[planKey,days]]
}
export const planKey='config/studyPlan'
const text=s=>typeof s==='string'&&s.length<=1000
const validDate=s=>text(s)&&/^\d{4}-\d\d-\d\d$/.test(s)&&Number.isFinite(Date.parse(s))&&new Date(s).toISOString().startsWith(s)
export function validPlan(days){
 if(!Array.isArray(days)||!days.length||days.length>90)return false
 const ids=new Set()
 return days.every((d,i)=>{
  if(!validDate(d?.date)||(i&&d.date<=days[i-1].date)||!text(d.note)||!text(d.brief))return false
  if(d.exam!=null&&!subjects.includes(d.exam))return false
  if(d.check!=null&&(!Array.isArray(d.check)||d.check.length!==2||!d.check.every(text)))return false
  return Array.isArray(d.entries)&&d.entries.length>0&&d.entries.length<=48&&d.entries.every((b,j)=>{
   if(!text(b?.id)||!/^custom-[\w-]{1,100}$/.test(b.id)||ids.has(b.id))return false
   ids.add(b.id)
   return ['study','break','exam'].includes(b.kind)&&[b.name,b.shortName,b.task,b.ref,b.subject].every(text)&&
    typeof b.optional==='boolean'&&typeof b.keep==='boolean'&&Number.isInteger(b.start)&&Number.isInteger(b.end)&&
    b.start>=(j?d.entries[j-1].end:0)&&b.end>b.start&&b.end<=1440
  })
 })&&validPack(days)
}
let last,active=bundled
export function studyPlan(){
 const days=get(planKey)
 if(days!==last){last=days;active=validPlan(days)?days:bundled}
 return active
}
