import {get,put,all,day,batch,uid,update} from './store'
import {phone,prefs,sync,send,onNative} from './bridge'
import {quick} from './rapid'
import written from './practice.json'
import {studyPlan} from './studyPlan'
import {boss,dateKey,nextCard,progress} from './boardEngine'
import paper from './pcmPaper.json'
export const base=[...quick,...written,...paper]
export const exam=()=>{
 const today=day(),minute=Math.floor((Date.now()+19800000)%86400000/60000)
 const next=studyPlan().find(d=>d.exam&&(d.date>today||d.date===today&&d.entries.some(b=>b.kind==='exam'&&b.end>minute)))
 return next&&[next.date,next.exam]
}
export const devices=()=>prefs().mode!=='off'
export const guard=()=>get('local/boardGuard',{})
export const options=()=>({goal:20,filter:'Mix',mode:'Mixed',pauses:true,...get('config/boards',{})})
export const configureBoard=data=>update('config/boards',()=>({...options(),...data}))
export const sprint=()=>{const r=get('boardlive/sprint');return r&&r.end>Date.now()-600000?r:null}
export const signal=()=>all('boardevent').find(e=>e.kind==='toll'&&e.at+600000>Date.now()&&!get('release/'+e.id))
export const shortCard=e=>quick[parseInt(e.id.replace(/-/g,'').slice(0,6),16)%quick.length]||quick[0]
export function cards(){
 const custom=all('boardcustom').filter(x=>x?.custom&&typeof x.id==='string'&&typeof x.prompt==='string'&&Array.isArray(x.choices))
 return [...base.map(b=>get('boardedit/'+b.id)||b),...custom]
}
export function board(){
 const deck=cards(),log=all('boardtry').sort((x,y)=>y.at-x.at),events=all('boardevent'),settings=options()
 const scene=studyPlan().find(x=>x.date===day())
 const scheduled=[]
 for(const e of scene?.entries||[]){
  const m=(e.ref||e.shortName||'').match(/([WMH])(\d{1,2})\s*[–-]\s*(\d{1,2})/)
  if(m)for(let i=+m[2];i<=+m[3]&&i<31;i++)scheduled.push(m[1]+String(i).padStart(2,'0'))
 }
 const bossState=boss(log,events,day(),settings.goal)
 const {due,seen}=progress(log,day())
 const visible=new Set(deck.filter(q=>!q.hidden).map(q=>q.id))
 return {deck,log,events,settings,scene,scheduled,bossState,due:due.filter(d=>visible.has(d.id)),seen,
  next:(opts={})=>nextCard(deck,log,{date:day(),scheduled,first:exam()?.[1]||'Physics',...settings,...opts})}
}
export async function begin(q){
 const m=board()
 const question=q||m.next({short:true})
 const at=Date.now()
 await batch([['boardlive/sprint',{id:uid(),at,end:at+90000,qid:question.id,from:phone?'phone':'pc'}],['local/boardPage',null]])
 location.hash='Boards'
 if(devices())sync()
}
export async function finish(){
 await put('boardlive/sprint',null)
 if(devices())sync()
}
export async function release(id,why){
 await put('release/'+id,{id,why,at:Date.now()})
 if(phone)send('board-config',{release:id})
 if(devices())sync()
}
let processing=Promise.resolve()
async function receive(raw){
 const {events,...state}=JSON.parse(raw)
 const writes=[]
 if(JSON.stringify(guard())!==JSON.stringify(state))writes.push(['local/boardGuard',state])
 for(const e of events){
  if(!get('boardevent/'+e.id))writes.push(['boardevent/'+e.id,{...e,date:dateKey(e.at)}])
 }
 if(writes.length)await batch(writes)
 if(events.length){
  send('board-config',{ack:events.map(e=>e.id)})
  if(devices())sync()
 }
 if(state.pending&&get('release/'+state.pending))send('board-config',{release:state.pending})
}
export function boardNative(){
 const off=onNative(d=>{
  if(d.type==='board-state')processing=processing.then(()=>receive(d.text)).catch(()=>send('feedback',{text:'Retrying guard sync'}))
  if(d.type==='guard-refresh'||d.type==='permissions')send('board-status')
 })
 if(phone)send('board-status')
 return off
}
