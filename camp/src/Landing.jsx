import React,{useState,useRef} from 'react'
import {createPortal} from 'react-dom'
import {ArrowRight,ArrowLeft,Lock,Minus,Plus,Eye,X} from 'lucide-react'
import {toast} from 'sonner'
import {get,batch,put,uid,profile,waterTimes} from './store'
import {fields,targets,daily} from './daily'
import {win,phone,send,status} from './bridge'
import Item from './Items'
import {Motes} from './Scene'

async function verifier(pass,salt){
 const enc=new TextEncoder()
 const key=await crypto.subtle.importKey('raw',enc.encode(pass),'PBKDF2',false,['deriveBits'])
 const bytes=await crypto.subtle.deriveBits({name:'PBKDF2',hash:'SHA-256',iterations:600000,salt:enc.encode(salt)},key,256)
 return btoa(String.fromCharCode(...new Uint8Array(bytes)))
}
export function Landing({enter,settings=false}){
 const today=daily()
 const auth=get('local/signin'),locked=!!auth&&!settings
 const [step,go]=useState(0),[name,setName]=useState(profile().name||''),[goals,set]=useState(targets)
 const [pass,setPass]=useState(''),[repeat,again]=useState(''),[old,previous]=useState(''),[remove,unset]=useState(false)
 const [busy,wait]=useState(false),[error,warn]=useState(''),[remind,enable]=useState('keep')
 const [share,consent]=useState(!!get('local/sendTotals')), pending=useRef(false)
 const hasReminders=get('config/water')?.on
 function next(n){warn('');go(n);window.scrollTo(0,0)}
 async function submit(e){
  e.preventDefault()
  if(pending.current)return
  pending.current=true;wait(true);warn('')
  try{
   if(locked||step===0){
    if(auth&&(locked||pass||remove)){
     if((auth.retry||0)>Date.now())return warn('Wait 30 seconds before trying again.')
     if(await verifier(locked?pass:old,auth.salt)!==auth.proof){
      const misses=(auth.misses||0)+1
      await put('local/signin',{...auth,misses,retry:misses%5?0:Date.now()+30000})
      return warn(misses%5?'That password didn’t match. Try again.':'Wait 30 seconds before trying again.')
     }
     await put('local/signin',{...auth,misses:0,retry:0})
    }
    if(locked){enter();return}
    if(pass&&!remove&&(pass.length<8||pass!==repeat))return warn('Use at least 8 characters and repeat the same password.')
    if(!name.trim())return warn('Pick a name or nickname for your camp.')
    next(1);return
   }
   const changes=[['local/arrived',true],['config/profile',{...get('config/profile',{}),name:name.trim()}],['config/rhythm',goals]]
   if(win)changes.push(['local/sendTotals',share])
   if(remind!=='keep')changes.push(['config/water',{from:8,until:20,interval:2,count:+remind,on:+remind>0}])
   if(remove||pass)changes.push(['local/misoAfterExit',false])
   if(remove)changes.push(['local/signin',null])
   else if(pass){
    const salt=uid()
    changes.push(['local/signin',{salt,proof:await verifier(pass,salt)}])
   }
   await batch(changes)
   if(+remind>0&&phone&&!status().notify)send('notify')
   if(settings){toast.success('Your daily goals are saved.');location.hash='Camp'}
   else enter()
  }catch{warn('Couldn’t save on this device. Check storage and try again.')}
  finally{pending.current=false;wait(false)}
 }
 function password(text,value,change,current=false){
  return <label>{text}<input type="password" autoComplete={current?'current-password':'new-password'} maxLength={160} value={value} onChange={e=>change(e.target.value)}/></label>
 }
 const form=<form className="arrivalCard" onSubmit={submit}>
  <div className="trailMark"><Item name={locked?'moon':step?'sun':'grass'} size={29}/>Minehealth <span>{locked?'Local sign-in':step?'02 / 02':'01 / 02'}</span></div>
  <h1>{locked?'Welcome back.':step?'Set your pace.':settings?'Your profile':'Make camp.'}</h1>
  {!step?<>{locked?<><p>Unlock your camp on this device.</p>{password('Camp password',pass,setPass,true)}</>:<>
   <label>What should Miso call you?<input placeholder="Name or nickname" autoComplete="nickname" maxLength={26} value={name} onChange={e=>setName(e.target.value)}/></label>
   {auth&&<>{password('Current password to change the lock',old,previous,true)}<label className="lineCheck"><input type="checkbox" checked={remove} onChange={e=>unset(e.target.checked)}/>Remove this device lock</label></>}
   {!remove&&password(auth?'New password (optional)':'Device password (optional)',pass,setPass)}
   {pass&&!remove&&password('Repeat password',repeat,again)}
   <p className="asideCopy">{pass?'Eight characters or more. Save it safely. There’s no password reset.':'A password locks the app when reopened. It stays on this device and does not encrypt storage.'}</p>
  </>}</>:<>
   <p>Choose a small win for each day. Set any goal to zero to skip it.</p>
   {fields.map(([k,label,icon,,max])=><div className="pace" key={k}><Item name={icon} size={26}/><strong>{label}</strong>
    <button type="button" aria-label={'Fewer '+label} disabled={!goals[k]} onClick={()=>set({...goals,[k]:goals[k]-1})}><Minus size={15}/></button>
    <input aria-label={label} inputMode="numeric" type="number" min="0" max={max} value={goals[k]} onChange={e=>set({...goals,[k]:Math.max(0,Math.min(max,Math.floor(Number(e.target.value)||0)))})}/>
    <button type="button" aria-label={'More '+label} disabled={goals[k]>=max} onClick={()=>set({...goals,[k]:goals[k]+1})}><Plus size={15}/></button></div>)}
   <label className="remindSelect">Water breaks per day<select value={remind} onChange={e=>enable(e.target.value)}>
    <option value="keep">{hasReminders?'Keep '+waterTimes().length+' reminders':'Off for now'}</option>
    {hasReminders&&<option value="0">Turn reminders off</option>}
    {Array.from({length:13},(_,i)=><option key={i} value={i+1}>{i+1} · {i?'8 am to 8 pm':'8 am'} IST</option>)}
   </select></label>
   {win&&<><label className="lineCheck"><input type="checkbox" checked={share} onChange={e=>consent(e.target.checked)}/>Include daily totals when I ask Miso via Command Code</label>
    <SharedPreview goals={goals} reminders={remind}/></>}
   <p className="asideCopy">Your name, goals and logs follow private device sync. Your partner won’t see them.</p>
  </>}
  {error&&<p role="alert">{error}</p>}
  <div className="arrivalActions">{!!step&&<button type="button" aria-label="Previous step" onClick={()=>next(0)}><ArrowLeft size={19}/></button>}
  <button className="primary" disabled={busy}>{locked?'Unlock camp':!step?'Choose daily goals':settings?'Save changes':'Enter camp'} <ArrowRight size={18}/></button></div>
  {!settings&&!locked&&!step&&<button type="button" className="textbtn quickEntry" disabled={busy} onClick={async()=>{await put('local/arrived',true);enter()}}>Continue with current settings</button>}
  {settings&&!step&&auth&&<button type="button" className="textbtn quickEntry" onClick={()=>location.reload()}><Lock size={16}/> Lock now</button>}
 </form>
 return settings?<div className="profileSide">{form}<section className="panel"><h2>Today at camp</h2><div className="stampRow">{fields.map(([key,title,icon])=>{
  const {goals,values}=today,n=goals[key],v=values[key],hit=n>0&&v>=n
  return <div className={hit?'gotStamp':''} key={key} title={title} aria-label={title+(hit?' reached':'')}><Item name={icon} size={29}/><span>{hit?'✓ ':''}{v}{n?' / '+n:''}</span></div>
 })}</div><Numbers/>
 <p>{win?(get('local/sendTotals')?'Daily totals are included when you send a Miso chat.':'Daily totals are private. You can opt in on the goals screen.'):'Manage optional Command Code sharing on your PC.'}</p>
 <a href="#Sync">Connect my devices →</a></section></div>:<div className={"arrival "+(step?"chooseGoals":"")}><Motes/><div className="shore"><span className="shoreStar">✦</span> Stillwater Lake <span>Camp journal &nbsp; / &nbsp; 01</span></div>{form}</div>
}
function SharedPreview({goals,reminders}){
 const modal=useRef(null)
 function preview(){
  const el=modal.current
  if(!el||el.open)return
  el.classList.toggle('reserveGutter',document.documentElement.clientWidth<innerWidth)
  el.showModal()
  el.querySelector('.previewBody').scrollTop=0
 }
 function close(){modal.current?.close()}
 return <>
  <button type="button" className="previewTrigger" aria-haspopup="dialog" onClick={preview}>
   <Eye size={16} aria-hidden="true"/>Preview shared numbers
  </button>
  {createPortal(<dialog ref={modal} className="numbersPreview" aria-labelledby="previewTitle" aria-describedby="previewNote"
   onClick={e=>{if(e.target===e.currentTarget)close()}}>
   <div className="previewSheet">
    <div className="previewHeading">
     <Item name="star" size={26}/><h2 id="previewTitle">Daily totals</h2>
     <button type="button" aria-label="Close preview" onClick={close}><X size={18}/></button>
    </div>
    <div className="previewBody" tabIndex={0} role="region" aria-label="Daily totals and goals">
     <p id="previewNote">These are the numbers Miso can include in a Command Code chat. Opening this preview sends nothing.</p>
     <div className="previewCaption">Today / goal</div>
     <Numbers goals={goals} reminders={reminders}/>
    </div>
    <div className="previewFooter"><span>Only you see this preview.</span>
     <button type="button" className="primary" onClick={close}>Done</button>
    </div>
   </div>
  </dialog>,document.body)}
 </>
}
function Numbers({goals,reminders="keep"}){
 return <dl className="campNumbers">{daily().rows.map(([k,v,g],i)=><div key={k}><dt>{k}</dt><dd>{k==="Water reminders"&&reminders!=="keep"?reminders:v}{(goals?.[fields[i]?.[0]]??g)>0?' / '+(goals?.[fields[i]?.[0]]??g):''}</dd></div>)}</dl>
}
export function Profile(){return <Landing settings/>}
