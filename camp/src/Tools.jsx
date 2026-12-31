import DeviceUpdates from './DeviceUpdates'
import {reviewUpdate} from './autoUpdate'
import NativeStatus from './NativeStatus'
import PairQR from './PairQR'
import PocketChat from './PocketChat'
import React,{useState,useEffect,useSyncExternalStore} from 'react'
import {get,put,add,all,uid,snapshot,merge,importOld,alarms,habits,checked,minToday,day} from './store'
import {LinkState} from './Expedition'
import Legacy from './Legacy'
import {Trip,device} from './Passport'
import {locationOf} from './travel'
import {EmoteButton} from './Emotes'
import {Pet,Motes} from './Scene'
import {Card,Empty,Remove} from './components/Camp'
import {seal,openBox,download,configure,verifyPersonalCode,prefs,status,watchSync,win,phone,sync,send,hasCloud} from './bridge'
import {Cloud,Lock,Cat,Save} from 'lucide-react'
import {toast} from 'sonner'
function Updates({service}){
 const {revision,message,pending,busy}=useSyncExternalStore(service.subscribe,service.snapshot)
 return <Card name="App updates" icon={Cloud}>
 <p role="status">Web build {revision} · {message}</p>
 <p>Updates download automatically. Camp refreshes after 30 seconds of inactivity. Finish edits and leave the question screen to let it update.</p>
 {pending?<button onClick={reviewUpdate}>Review updates</button>
 :<button disabled={busy} onClick={service.check}>Check for web updates</button>}
 <NativeStatus/>
 </Card>
}
export function Connect(){
 const s=useSyncExternalStore(watchSync,status),[c,set]=useState(prefs),[show,reveal]=useState(false),[pass,password]=useState(''),[busy,wait]=useState(false)
 function field(k,label,privateField=false){return <label>{label}<input autoComplete="off" type={privateField&&!show?'password':'text'} value={c[k]||''} onChange={e=>set({...c,[k]:e.target.value.trim()})}/></label>}
 async function apply(e){
 e.preventDefault()
 if(c.mode==='paired'&&!/^[a-f0-9]{32}$/.test(c.pass||''))return toast.error('Use your 32-character Minehealth code.')
 if(c.mode==='join'&&!/^[a-f0-9]{32}$/.test(c.pass||''))return toast.error('Enter the 32 characters shown on the PC.')
 if(c.mode==='join'&&!/^(10\.|192\.168\.|172\.(1[6-9]|2\d|3[01])\.)/.test(c.ip||''))return toast.error('Use the private address shown on your PC.')
 if(c.mode==='cloud'&&(!/^https:\/\//.test(c.url||'')||!(c.pass?.length>=16&&c.token?.length>=32)||c.token===c.pass))return toast.error('Check HTTPS address and use separate token and encryption password.')
 try{
  wait(true)
  if(c.mode==='paired')await verifyPersonalCode(c.pass)
  await configure(c);reveal(false);toast('Connection preference saved')
 }catch(x){
  toast.error(x.message==='code'?'Code rejected. Use your personal Device sync code or pair by QR. Your connection settings are unchanged.':x.name==='AbortError'||x instanceof TypeError?'Could not verify the connection. Try again when online.':x.message)
 }finally{wait(false)}
 }
 async function backup(){
 if(pass.length<12)return toast.error('Use at least 12 characters for the backup password.')
 wait(true);try{download(await seal(snapshot(),pass))}finally{wait(false)}}
 async function restore(file){if(!file||!confirm('Merge this backup? Newer Minehealth records win. Existing legacy records are skipped.'))return
 wait(true);try{const text=await file.text()
 let count=text.trim().startsWith('MH2.')?await merge(await openBox(text,pass)):await importOld(JSON.parse(text))
 toast.success(count+' records merged')}catch{toast.error('Check the file and backup password.')}finally{wait(false)}}
 return <>{win&&<DeviceUpdates/>}{phone&&window.campUpdates&&<Updates service={window.campUpdates}/>}{phone&&<DeviceUpdates/>}{phone&&<PocketChat/>}<a className="tile profileLink" href="#Profile">My profile, daily goals &amp; device lock →</a><div className="cols" aria-busy={busy}><Card name="Device sync" icon={Cloud}><p>{s.text} {s.ip&&' · '+s.ip}</p>
 <PairQR connected={cfg=>{set(cfg);reveal(false)}}/>
 <form className="stack" onSubmit={apply}>
 <select aria-label="Connection" value={c.mode} onChange={e=>{let mode=e.target.value;set(mode===prefs().mode?prefs():mode==='host'?{mode,pass:uid()}:{mode});reveal(false)}}>
 <option value="off">Local only</option>{hasCloud&&<option value="paired">Internet sync (Supabase)</option>}{!phone&&<option value="host">Host on my private Wi-Fi</option>}{!win&&<option value="join">Pair with my PC</option>}<option value="cloud">Private HTTPS server</option></select>
 {c.mode==='paired'&&<>
 <div className="cloudNote"><b>Internet sync</b><p>Use Show pairing QR on the host PC to include Room. A personal code alone syncs only your own records. Your fight and personal Camp records merge through an encrypted cloud save. Mobile data works too. Keep the code private.</p>
 </div>
 <label>Minehealth pairing code<input autoComplete="off" spellCheck="false" autoCapitalize="none" type={show?'text':'password'} value={show?(c.pass||'').match(/.{1,4}/g)?.join(' ')||'':c.pass||''} onChange={e=>set({...c,pass:e.target.value.toLowerCase().replace(/[\s-]/g,'')})}/></label>
 {prefs().mode==='paired'&&s.ok&&<a href="#Miso">Visit Miso’s den →</a>}</>}
 {c.mode==='host'&&<><p>Save to start listening on port 48763. On your phone choose Pair with my PC, then enter one of the displayed addresses and this pairing key. Only use a trusted private network.</p><code>{show?c.pass:'•••• •••• •••• ••••'}</code></>}
 {c.mode==='join'&&<>{field('ip','PC address')}{field('pass','Pairing key',true)}<p>Keep both apps open during pairing. Your phone can save changes without the PC.</p></>}
 {c.mode==='cloud'&&<>{field('url','HTTPS server address')}{field('token','Server token',true)}{field('pass','Separate encryption password',true)}<p>Use your own Minehealth relay and the same credentials on both devices.</p></>}
 {c.mode!=='off'&&<><button type="button" onClick={()=>reveal(!show)}>{show?'Hide':'Show'} connection details</button><p>Encrypted sync includes health logs, alarms, tasks and locked journal entries. Keys stay in this device’s app storage. Sync runs while the app is open.</p></>}
 <button className="primary" disabled={busy}>Save connection</button>{prefs().mode!=='off'&&<button type="button" onClick={sync}>Sync now</button>}</form></Card>
 <Card name="Backups" icon={Save}><p>Save an encrypted copy before reinstalling. Keep the password somewhere safe. Active timers sync too. Connection details stay on this device.</p>
 <label>Backup password<input type="password" value={pass} onChange={e=>password(e.target.value)} autoComplete="off"/></label>
 <button disabled={busy} onClick={backup}>Save encrypted backup</button><hr/>
 <p>Merge a .camp backup or an old Minehealth JSON export. Legacy import skips chat, journal, secrets and settings. Imported medication reminders start off.</p>
 <input aria-label="Import backup" type="file" disabled={busy} onChange={e=>{restore(e.target.files[0]);e.target.value=''}}/></Card>{!phone&&window.campUpdates&&<Updates service={window.campUpdates}/>}</div></>}
export function Vault(){
 let [pass,set]=useState(''),[open,lock]=useState(false),[note,write]=useState(''),[pic,image]=useState(''),[items,show]=useState([]),[busy,wait]=useState(false)
 let proof=get('vault/check')
 function close(){lock(false);set('');show([]);write('');image('')}
 useEffect(()=>{let f=()=>{if(document.hidden&&document.activeElement?.type!=='file')close()};document.addEventListener('visibilitychange',f);return()=>document.removeEventListener('visibilitychange',f)},[])
 async function unlock(){if(pass.length<12)return toast.error('Use 12 or more characters')
 wait(true);try{
 if(proof)await openBox(proof,pass);else await put('vault/check',await seal('minehealth',pass))
 let a=[];for(let r of all('journal')){try{a.push({...await openBox(r.body,pass),id:r.id})}catch{toast.error('One entry needs its original password.')}}
 show(a);lock(true)}catch{toast.error('Could not unlock. Check your password.')}finally{wait(false)}}
 async function save(){wait(true);try{let id=uid(),obj={note,pic,date:day()};await put('journal/'+id,{id,body:await seal(obj,pass)});show([{...obj,id},...items]);write('');image('')}finally{wait(false)}}
 async function pick(file){if(!file)return
 try{let im=await createImageBitmap(file),ratio=Math.min(1,800/Math.max(im.width,im.height)),c=document.createElement('canvas');c.width=im.width*ratio;c.height=im.height*ratio;c.getContext('2d').drawImage(im,0,0,c.width,c.height);image(c.toDataURL('image/jpeg',.78));im.close()}catch{toast.error('Choose a supported photo.')}}
 return <div className="narrow"><Card name="Private journal" icon={Lock} action={open&&<button onClick={close}>Lock</button>}>{open?<><textarea placeholder="Write a private note" value={note} onChange={e=>write(e.target.value)}/><label>Optional photo<input type="file" accept="image/*" onClick={e=>e.currentTarget.focus()} onChange={e=>pick(e.target.files[0])}/></label>{pic&&<img width="120" src={pic}/>}<button className="primary" disabled={busy||!(note.trim()||pic)} onClick={save}>Save entry</button>{items.filter(x=>get('journal/'+x.id)).map(x=><div className="line" key={x.id}><div className="grow"><small>{x.date}</small>{x.note}{x.pic&&<img src={x.pic}/>}</div><Remove k={'journal/'+x.id}/></div>)}</>:<><p>{proof?'Unlock this journal with your password.':'Create a separate journal password of at least 12 characters. There is no password reset. Pair before creating a journal on a second device.'}</p>
 <input type="password" autoComplete="off" placeholder="Journal password" value={pass} onChange={e=>set(e.target.value)}/><button disabled={busy} onClick={unlock}>{proof?'Unlock':'Create journal'}</button></>}</Card></div>}
export function Companion(){
 const [pose,act]=useState(5)
 let [q,set]=useState(''),[log,reply]=useState([]),[name,rename]=useState(get('config/profile',{}).name||'')
 function ask(value){if(!value.trim())return;let t=value.toLowerCase(),task=all('task').find(x=>!x.completed)
 let a=/habit|water/.test(t)?'Still open today: '+(habits().filter(([id])=>!checked(id)).map(x=>x[1]).join(', ')||'all checked off')+'.':/alarm|remind/.test(t)?'Daily times in IST: '+(alarms().map(a=>a.time).join(', ')||'none yet')+'.':/focus|time/.test(t)?'You logged '+minToday()+' focus minutes today. Start with one question, then check the first step.':task?'Try just the first two minutes of “'+task.title+'”.':'Add a quest in Camp. I can check habits, alarms or focus time.'
 reply([...log,[value,a]]);set('')}
 return <div className="cols"><Card name="Miso’s den" icon={Cat}><div className="den"><img src="lodge.png" alt=""/><Motes/><Pet visitor pose={pose}/></div><Trip/>{locationOf(device).here&&<div className="denActions">{[['Play',5],['Butterfly',0],['Read',1],['Nap',3],['Chat',6]].map(([s,n])=><button key={s} className={pose===n?'chosen':''} onClick={()=>act(n)}>{s}</button>)}</div>}<EmoteButton den initial={({0:'peek',5:'play',1:'read',3:'nap',6:'chat'})[pose]}/><p>Choose a coat for both devices.</p><div className="coats">{['Calico','Ginger','Tuxedo','Cloud','Sakura'].map((n,i)=><button key={n} onClick={()=>put('config/coat',i)} className={get('config/coat',0)===i?'chosen':''}><span className="sprite" style={{backgroundImage:'url(cat'+i+'.png)'}}/>{n}</button>)}</div><hr/><label>Your display name<input value={name} maxLength="24" onChange={e=>rename(e.target.value)}/></label><button onClick={()=>{put('config/profile',{...get('config/profile',{}),name:name.trim()});toast('Name saved')}}>Save name</button></Card>
 <Card name="Blocky · offline helper"><p>Local replies based on your camp. For Command Code, open the floating Windows cat and choose Chat.</p>{log.slice(-4).map(([q,a],i)=><div key={i}><b>{q}</b><p>{a}</p></div>)}
 <div className="row">{['Next quest','Habits','Focus time','Alarms'].map(s=><button key={s} onClick={()=>ask(s)}>{s}</button>)}</div>
 <form className="row" onSubmit={e=>{e.preventDefault();ask(q)}}><input placeholder="Ask about your camp" value={q} onChange={e=>set(e.target.value)}/><button>Ask</button></form><hr/><Legacy/></Card></div>}
