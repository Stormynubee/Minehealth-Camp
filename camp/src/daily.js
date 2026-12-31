import {get,all,day,profile,sum,habits,checked,waterTimes,alarms} from './store'

// The order is the wire format for Miso. No user-entered strings cross this boundary.
export const fields=[
 ['water','Glasses of water','water',6,24],['tasks','To-dos','quest',3,30],
 ['rounds','Focus sessions','focus',2,16],['quiet','Quiet minutes','lotus',10,180]
]
export function targets(){
 const saved=get('config/rhythm',{})
 return Object.fromEntries(fields.map(([key,,,base,max])=>[key,Number.isInteger(saved[key])&&saved[key]>=0&&saved[key]<=max?saved[key]:base]))
}
export function daily(){
 const date=day(),today=k=>all(k).filter(r=>r.date===date)
 const focus=today('focus'),rest=today('calm'),tasks=all('task'),p=profile()
 const values={water:today('water').length,tasks:tasks.filter(r=>r.completed&&r.date===date).length,rounds:focus.length,quiet:sum(rest,'duration_mins')}
 const goals=targets()
 const rows=fields.map(([key,label])=>[label,values[key],goals[key]])
 const extra=[
  ['Focus minutes',sum(focus,'duration_mins')],['Open to-dos',tasks.filter(x=>!x.completed).length],
  ['Checked habits',habits().filter(([id])=>checked(id)).length],['Active habits',habits().length],
  ['Water reminders',waterTimes().length],['Daily alarms',alarms().filter(x=>x.kind!=='med'&&x.kind!=='water').length],
  ...['NSDR','Yoga nidra','Meditation'].map(name=>[name+' minutes',sum(rest.filter(r=>r.practice===name),'duration_mins')]),
  ['Streak in days',p.streak],['Level',p.level],['Total XP',p.total_xp]
 ]
 return {goals,values,rows:[...rows,...extra],wire:[...rows.flatMap(([,v,g])=>[v,g]),...extra.map(([,v])=>v)].map(n=>Math.max(0,Math.min(99999999,Math.floor(n)||0)))}
}
export function celebrate(title,xp){
 window.dispatchEvent(new CustomEvent('camp-earned',{detail:{title,xp,total:profile().total_xp}}))
}
