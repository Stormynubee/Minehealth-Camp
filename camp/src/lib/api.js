import {get,put,profile,all,add,day,days,sum,topics,batch} from '../store'
import {toast} from 'sonner'
export const showXP=n=>n&&toast(n>0?'+'+n+' XP':n+' XP')
function stats(key){
 let rows=all(key),chart=days(7).map(date=>({date,minutes:sum(rows.filter(v=>v.date===date),'duration_mins')}))
 return {chart,total:sum(chart,'minutes'),total_minutes:sum(rows,'duration_mins'),sessions:rows.length}
}
function badges(){
 let s=topics()
 return [['🌱','First steps','Finish one quest',all('task').filter(x=>x.completed).length,1],['🕯','Quiet corner','Log 20 minutes of meditation',stats('calm').total_minutes,20],['📚','Scholar','Master five chapters',s.mastered,5],['⛏','Deep work','Log 90 minutes of focus',stats('focus').total_minutes,90],['🍃','Routine','Complete ten check-ins',all('tick').filter(Boolean).length,10],['💡','Inventor','Save ideas on three days',all('ideas').length,3],['🧭','Explorer','Create three career entries',all('career').length,3],['⭐','Camp keeper','Earn 500 XP',profile().total_xp,500]].map(([icon,name,desc,cur,target],id)=>({id,icon,name,desc,unlocked:cur>=target,progress:{cur,target}}))
}
function counts(a){let out={};for(let v of a)out[v.type]=(out[v.type]||0)+1;return out}
const safe=v=>{if(v?.link&&!/^https?:\/\//i.test(v.link))v={...v,link:''};return v}
async function read(k,o){
 switch(k){
 case '/tasks':return all('task').filter(t=>!o?.params?.category||t.category===o.params.category).map(safe)
 case '/profile':return profile()
 case '/career':return all('career').map(safe)
 case '/career/stats':return {totals:counts(all('career')),today:counts(all('career').filter(x=>x.date===day()))}
 case '/career/programs':return [{name:'Smart India Hackathon',host:'SIH',tag:'projects',url:'https://www.sih.gov.in/'},{name:'SWAYAM',host:'Ministry of Education',tag:'courses',url:'https://swayam.gov.in/'}]
 case '/achievements':return badges()
 case '/distractions/today':{const entries=all('distraction').filter(t=>t.date===day()),by_source={};entries.forEach(x=>by_source[x.source]=(by_source[x.source]||0)+x.duration_mins);return {entries,by_source,total_minutes:sum(entries,'duration_mins')}}
 case '/distractions/stats':return stats('distraction')
 case '/jee/syllabus':return topics()
 case '/pomodoro/stats':return stats('focus')
 case '/ideas/recent':return all('ideas')
 case '/ideas/today':return get('ideas/'+day(),{})
 default:throw Error(k)}
}
async function post(k,d){
 if(k==='/tasks'){await add('task',{...d,xp:Math.min(100,Math.max(1,Math.round(+d.xp)||25)),completed:d.status==='completed'});return {}}
 if(k==='/career'){await add('career',{...d,xp:25});return {}}
 if(k==='/ideas/day'){let key='ideas/'+day(),first=!get(key);await put(key,{...d,date:day()});return {count:d.ideas.length,xp_awarded:first?25:0}}
 if(k==='/distractions'){let xp_penalty=-Math.min(60,d.duration_mins*2);await add('distraction',{...d,xp_penalty});return {xp_penalty}}
 if(k==='/ai/linkedin-recap'){let titles=all('career').filter(x=>days(7).includes(x.date)).map(x=>'• '+x.title);return {post:titles.length?'This week I worked on\n'+titles.join('\n'):'Add a career entry to draft your recap.'}}
 throw Error(k)
}
async function patch(k,v){
 if(k==='/profile')return put('config/profile',{...get('config/profile',{}),...v})
 if(k.startsWith('/jee/topic/')){let p='topic/'+k.split('/')[3];return put(p,{...get(p,{}),...v})}
 let p='task/'+k.split('/')[2],t=get(p)
 if(!t)throw Error('Missing quest')
 await put(p,{...t,completed:!t.completed,date:day()})
 return {xp_awarded:t.completed?-t.xp:t.xp}
}
const wrap=f=>async(...a)=>({data:await f(...a)})
export const api={get:wrap(read),post:wrap(post),patch:wrap(patch),delete:wrap(async path=>{let [,type,id]=path.split('/');if(confirm('Remove this entry on paired devices?'))await put(({tasks:'task',distractions:'distraction',career:'career'})[type]+'/'+id,null)})}
