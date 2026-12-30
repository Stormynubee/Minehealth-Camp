import React,{useState,useEffect} from 'react'
import {Pencil,Plus,RefreshCw,ShieldCheck,X,RotateCcw} from 'lucide-react'
import {toast} from 'sonner'
import {uid,day,put,get,batch} from './store'
import {win,onNative,phone,send,status,sync,watchSync} from './bridge'
import {configureBoard,guard,base,devices} from './boardState'
import {subjects} from './boardEngine'
import {PackLink} from './Pcm'
import {Guides,AudioShelf} from './Sound'
export function GuardPanel(){
 const g=guard(),[info,change]=useState(status)
 useEffect(()=>{if(phone)send('board-status');return watchSync(()=>change(status()))},[])
 const config=opts=>send('board-config',opts)
 return <div className="bTools">
 <div className="bRow"><h3>Shorts guard</h3><span className="bTag">{phone?(g.running&&g.enabled?'Active':'Off'):'Android'}</span></div>
 <p>On Android, the guard backs out of the Shorts player. Regular lessons and guided videos stay available. A blocked visit can return one HP every two minutes, up to three extra questions a day.</p>
 {phone?<><div className="bInfo">Android grants screen access to this service. It checks YouTube controls and supported browser address bars locally. The optional toll checks time in selected apps. Only event types, IDs and times enter personal sync. You can turn access off at any time.</div>
 <button className="bAction" onClick={()=>send('board-access')}><ShieldCheck size={17}/>{g.running?'Manage Android access':'Open Accessibility settings'}</button>
 <p>Choose Minehealth · Shorts guard under installed or downloaded apps. Enable it, then come back to check the status above.</p>
 <label className="bCheck"><input type="checkbox" checked={g.enabled!==false} onChange={e=>config({enabled:e.target.checked})}/>Block Shorts whenever access is on</label>
 <label className="bCheck"><input type="checkbox" checked={!!g.social} onChange={e=>config({social:e.target.checked})}/>Add scroll toll for social apps</label></>:<div className="bInfo">On your phone, open Boards → Guard → Accessibility settings. Keep this PC open or in the tray to receive a question. Your PC must be awake.</div>}
 <p>The optional toll interrupts Instagram, Reddit, Snapchat and TikTok after 90–180 seconds of foreground use, including messaging. Every two minutes adds one HP within the same daily cap. Personal sync sends a short question to your PC. Without sync you can answer here. A 10-second exit works offline.</p>
 <div className="bRow"><b>Personal sync</b><a href="#Sync">{devices()?'Manage':'Pair devices'} →</a></div>
 <p>{info.text} · Shared study rooms do not receive your practice or guard history.</p>
 {devices()&&<button onClick={()=>sync()}><RefreshCw size={16}/> Sync now</button>}
 <p>Browser detection needs a visible address bar in Chrome, Brave, Edge, Firefox or Samsung Internet. YouTube layout changes can affect detection.</p>
 </div>
}
export function SessionOptions({m,close}){
 const s=m.settings
 const [goal,change]=useState(String(s.goal))
 const save=async e=>{
  e.preventDefault()
  const n=Number(goal)
  if(!Number.isInteger(n)||n<1||n>200)return
  await configureBoard({goal:n});close()
 }
 return <form className="bTools" onSubmit={save}>
 <h3>Daily round</h3><label>Correct answers to beat the boss<input required type="number" min="1" max="200" value={goal} onChange={e=>change(e.target.value)}/></label>
 <div className="bInline">{[5,10,20,30,50].map(n=><button type="button" key={n} aria-pressed={+goal===n} onClick={()=>change(String(n))}>{n}</button>)}</div>
 <label className="bCheck"><input type="checkbox" checked={!!s.pauses} onChange={e=>configureBoard({pauses:e.target.checked})}/>Offer a 10-second rest every five attempts</label>
 <label className="bCheck"><input type="checkbox" checked={get('local/openBoards',false)} onChange={e=>batch([['local/openBoards',e.target.checked],['local/openPractice',false]])}/>Open Boards first on this device</label>
 <p>A correct answer removes one HP. A miss or guess goes into review. A slow correct answer still counts. After a win you can stop or keep going. A new round starts at midnight IST.</p>
 <button className="bAction">Save target</button></form>
}
function Generator({draft,apply}){
 const [pending,set]=useState(''),[error,warn]=useState('')
 useEffect(()=>{
  if(!pending)return
  const stop=onNative(v=>{
   if(v.type!=='bank-draft'||v.id!==pending)return
   set('')
   if(v.error)return warn(v.error)
   try{
    const {question,solution}=JSON.parse(v.text.trim().replace(/^\x60{3}(json)?\s*|\x60{3}$/gi,''))
    if([question,solution].some((x,i)=>typeof x!=='string'||!x.trim()||x.length>[2000,3500][i]))throw Error()
    apply(question,solution)
    warn('Draft ready. Check the solution against your textbook before saving.')
   }catch{warn('The reply was incomplete. Try again or write the question yourself.')}
  })
  const timer=setTimeout(()=>{set('');warn('Request timed out. Your bank is unchanged.')},55000)
  return ()=>{clearTimeout(timer);stop()}
 },[pending])
 const run=()=>{
  const id=uid();set(id);warn('')
  send('bank-generate',{id,subject:draft.subject,chapter:draft.chapter.trim(),marks:String(draft.marks)})
 }
 return <details className="bGen"><summary>Draft with Command Code</summary>
 <p>{win?'Enter a chapter above. Only the subject, topic and marks go to Command Code via your Miso key. Uses API credits. Start with a blank question and solution.':'Generate a draft on Windows and sync it here, or write your own below.'}</p>
 {win&&<button type="button" disabled={!!pending||!draft.chapter.trim()||!!draft.prompt||!!draft.answer||!!draft.choices.length} onClick={run}>{pending?'Writing…':'Generate one example'}</button>}
 <p role="status">{error}</p></details>
}
export function Editor({card,onDone}){
 const blank={subject:'Physics',prompt:'',answer:'',chapter:'',choices:[],marks:2,secs:150,kind:'Paper',id:'',tip:''}
 const [draft,set]=useState(card||blank)
 const [mc,auto]=useState(!!draft.choices.length)
 function update(k,v){set(d=>({...d,[k]:v}))}
 const edit=!!card,id=card?.id||''
 const root=card?.custom?'boardcustom/':'boardedit/'
 async function save(e){
  e.preventDefault()
  const record={...draft,id:id||'C-'+uid(),custom:card?!!card.custom:true,choices:mc?draft.choices.map(c=>c.trim()):[],prompt:draft.prompt.trim(),answer:draft.answer.trim(),chapter:draft.chapter.trim()||'Practice',marks:+draft.marks,secs:+draft.secs,kind:mc?'MCQ':'Paper',hidden:false}
  if(!record.prompt||!record.answer)return toast.error('Add a question and a worked answer.')
  if(mc&&(record.choices.length!==4||record.choices.some(x=>!x)||new Set(record.choices.map(x=>x.toLowerCase())).size!==4))return toast.error('Use four different choices.')
  await put((record.custom?'boardcustom/':'boardedit/')+record.id,record)
  onDone(record)
 }
 return <form className="bTools" onSubmit={save}>
 <h3>{edit?'Edit '+id:'Add a board question'}</h3>
 <div className="bCols"><label>Subject<select value={draft.subject} onChange={e=>update('subject',e.target.value)}>{subjects.map(s=><option key={s}>{s}</option>)}</select></label>
 <label>Chapter or reference<input maxLength="90" placeholder="e.g. NCERT 3.2 Q5" value={draft.chapter} onChange={e=>update('chapter',e.target.value)}/></label></div>
 {!edit&&!mc&&<Generator key={draft.subject+':'+draft.chapter+':'+draft.marks} draft={draft} apply={(prompt,answer)=>set(old=>old.prompt||old.answer?old:{...old,prompt,answer})}/>}
 <label>Question<textarea required maxLength="2000" rows="3" value={draft.prompt} onChange={e=>update('prompt',e.target.value)}/></label>
 <label className="bCheck"><input type="checkbox" checked={mc} onChange={e=>{auto(e.target.checked);if(!draft.choices.length)update('choices',['','','',''])}}/>Automatically mark four choices</label>
 {mc&&<div className="bCols">{['Correct answer','Other choice 1','Other choice 2','Other choice 3'].map((n,i)=><label key={n}>{n}<input required maxLength="175" value={draft.choices[i]||''} onChange={e=>{const a=[...draft.choices];a[i]=e.target.value;update('choices',a)}}/></label>)}</div>}
 <label>Worked answer<textarea required rows="3" maxLength="3500" value={draft.answer} onChange={e=>update('answer',e.target.value)}/></label>
 <div className="bCols"><label>Marks<input type="number" required min="1" max="10" value={draft.marks} onChange={e=>update('marks',e.target.value)}/></label>
 <label>Target seconds<input required type="number" min="10" max="1800" value={draft.secs} onChange={e=>update('secs',e.target.value)}/></label></div>
 <div className="bInline"><button className="bAction">Save &amp; practise</button>
 {card&&!card.custom&&get(root+id)&&<button type="button" onClick={async()=>{await put(root+id,null);onDone(base.find(b=>b.id===id))}}>Restore original</button>}
 {card&&<button type="button" onClick={async()=>{await put(root+id,{...card,hidden:!card.hidden});onDone(null)}}>{card.hidden?'Restore to queue':'Hide from queue'}</button>}</div>
 </form>
}
export function LibraryPanel({m,select,edit}){
 const [search,find]=useState(''),[cat,set]=useState('All')
 const list=m.deck.filter(q=>(cat==='All'||(cat==='Mine'?q.custom:cat==='Hidden'?q.hidden:q.subject===cat))&&[q.id,q.chapter,q.prompt].join(' ').toLowerCase().includes(search.trim().toLowerCase()))
 return <div className="bTools"><div className="bRow"><h3>Question bank</h3><PackLink/><button className="bAction" onClick={()=>edit(null)}><Plus size={17}/> New</button></div>
 <div className="bCols"><input aria-label="Find a question" type="search" value={search} onChange={e=>find(e.target.value)} placeholder="ID, topic or question"/>
 <select aria-label="Bank subject" value={cat} onChange={e=>set(e.target.value)}>{['All',...subjects,'Mine','Hidden'].map(s=><option key={s}>{s}</option>)}</select></div>
 <p>{list.length} results · W, M and H match Question Bank 01. Hidden items can be restored here.</p>
 {list.map(q=><div key={q.id} className="bList"><button disabled={!!q.hidden} onClick={()=>select(q)}><small>{q.custom?'Mine':q.id} · {q.subject} · {q.marks}m {q.hidden?'· Hidden':''}</small><span>{q.prompt.replaceAll('//',' ')}</span></button>
 <button aria-label={'Edit '+q.id} onClick={()=>edit(q)}><Pencil size={16}/></button></div>)}</div>
}
export function Reviews({m,select}){
 const rows=m.deck.filter(q=>!q.hidden&&m.seen.get(q.id)?.review).map(q=>[q,m.seen.get(q.id).review]).sort((a,b)=>a[1].due.localeCompare(b[1].due))
 return <div className="bTools"><h3>Review notebook</h3><PackLink/>
 <p>Missed, guided, guessed and slow answers return after two other questions or on another day. One question also schedules independent successes. Reviews spread out as you recall them. A fresh miss starts a new cycle. Your clue stays hidden until you try.</p>
 {!rows.length&&<div className="bInfo">No reviews waiting. Try a question to start practising.</div>}
 {rows.map(([q,r])=><div className="bList" key={q.id}><button onClick={()=>select(q)}><small>{r.due<=day()?'Due now':r.due} · {r.tag||r.reason} · {r.secs}s</small><span>{q.subject} · {q.chapter}</span></button><button aria-label={'Retry '+q.id} onClick={()=>select(q)}><RotateCcw size={16}/></button></div>)}
 </div>
}
export function Drawer({tab,close,...params}){
 const ref=React.useRef()
 useEffect(()=>{const d=ref.current;d.showModal();return()=>d.close()},[])
 return <dialog className="bDrawer" ref={ref} onCancel={close} onClick={e=>{if(e.target===ref.current)close()}}>
 <div><button className="bClose" aria-label="Close panel" onClick={close}><X size={20}/></button>
 {tab==='guard'?<GuardPanel/>:tab==='goal'?<SessionOptions {...params} close={close}/>:tab==='new'?<Editor card={params.card} onDone={params.onDone}/>:tab==='bank'?<LibraryPanel {...params}/>:tab==='sound'?<><AudioShelf/><Guides/><a href="#Rest" onClick={close}>Open quiet time →</a></>:<Reviews {...params}/>}
 </div></dialog>
}
