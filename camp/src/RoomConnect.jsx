import React,{useEffect,useRef,useState} from 'react'
import {ArrowRight,Check,ClipboardPaste,Copy,LockKeyhole,Monitor,Plus,ScanLine,ShieldCheck,Smartphone,X} from 'lucide-react'
import {QRCodeCanvas} from 'qrcode.react'
import PairQR,{Scanner,pairingKey} from './PairQR'
import {activateHost,issueHostCode,phoneLink,claimPhone,canHost,connect,validRoomCode,manageRoom,syncRoom} from './duo'
import {phone} from './bridge'
import {uid} from './store'
import {stamp} from './components/Pomodoro'
import Item from './Items'
import './roomConnect.css'

function useAction(){
 const [busy,wait]=useState(false),[error,warn]=useState('')
 const pending=useRef(false)
 async function run(fn){
  if(pending.current)return
  pending.current=true;wait(true);warn('')
  try{await fn()}catch(e){warn(e.message)}finally{pending.current=false;wait(false)}
 }
 return {busy,run,warn,notice:error&&<p role="alert" className="roomError">{error}</p>}
}
function PrivateCode({code}){
 return <div className="privateRoom">
  <QRCodeCanvas value={code} size={246} level="M" marginSize={4} aria-label="Private room QR"/>
  <details><summary>Show manual code</summary><code className="invite">{code}</code></details>
  <small><LockKeyhole size={14}/> Only for your own devices</small>
 </div>
}
function ScanField({desk=false,ready=false,submit,busy}){
 const [code,set]=useState(''),[scan,show]=useState(false)
 const [scanned,remember]=useState('')
 const accept=value=>desk?validRoomCode(value,'DESK'):validRoomCode(value,'PHONE')||(!ready&&validRoomCode(value,'HOST'))
 const action=desk?'Allow my PC':ready||validRoomCode(code,'PHONE')?'Link this phone':'Enable hosting'
 useEffect(()=>{
  const hide=()=>{if(document.hidden)show(false)}
  document.addEventListener('visibilitychange',hide)
  return()=>document.removeEventListener('visibilitychange',hide)
 },[])
 if(scan)return <div className="roomCamera">
  <Scanner accept={value=>accept(value)||(!desk&&!!pairingKey(value))} found={value=>{
   show(false)
   const key=pairingKey(value)
   if(key)remember(key)
   else set(value)
  }}/>
  <button onClick={()=>show(false)}>Cancel scan</button>
 </div>
 return <>{scanned&&<PairQR scanned={scanned}/>}<form className="stack roomField" onSubmit={e=>{e.preventDefault();if(accept(code))submit(code.trim(),validRoomCode(code,'HOST'))}}>
  <button type="button" disabled={busy} onClick={()=>{remember('');show(true)}}><ScanLine size={18}/>Scan room QR</button>
  <input aria-label={desk?'PC link code':ready?'Phone invitation':'Phone setup or link code'} type="password" autoComplete="off" autoCapitalize="none" maxLength={64} placeholder={desk?'Or paste DESK-…':ready?'Or paste PHONE-…':'Or paste HOST-… or PHONE-…'} value={code} onChange={e=>set(e.target.value)}/>
  {code&&!accept(code)&&<small role="status">{/^duo-/i.test(code.trim())?'DUO invites belong on your teammate’s PC.':'Check the code type and copy the complete code.'}</small>}
  <button disabled={busy||!accept(code)} className="primary">{busy?'Connecting…':action}</button>
 </form></>
}

function DeviceSetup(){
 const [code,set]=useState('')
 const {run,busy,notice}=useAction()
 const desk=code.startsWith('DESK-')
 return <div className="hostSetup">
 {code?<><p>{desk?'On your phone, open Room → My PC, scan this QR and tap Allow my PC. Then finish here.':'On your phone, open Room → Scan room QR and tap Enable hosting. This replaces any previous Android host. Valid for 24 hours.'}</p>
 <PrivateCode code={code}/>
 {desk&&<button className="primary" disabled={busy} onClick={()=>run(()=>claimPhone(code))}>{busy?'Connecting…':'Finish linking'}</button>}
 <button disabled={busy} className="textbtn" onClick={()=>set('')}>Hide code</button></>:<>
 <button disabled={busy} onClick={()=>run(async()=>set(await issueHostCode()))}><Smartphone size={16}/>Set up Android host</button>
 <button disabled={busy} onClick={()=>run(()=>set('DESK-'+uid().match(/.{4}/g).join('-')))}>Join my phone’s room</button>
 </>}
 {notice}</div>
}

export function RoomAdmin({d}){
 const modal=useRef()
 const {run,busy,notice,warn}=useAction()
 const [linked,setLinked]=useState(null),[confirm,setConfirm]=useState('')
 const own=phone?'My phone':'My PC',extra=phone?'My PC':'My phone'
 const check=()=>run(async()=>{
  setLinked(null)
  setLinked((await phoneLink('status')).linked)
 })
 const act=action=>run(async()=>{
  setConfirm('')
  await manageRoom(action)
  if(action==='unlink')setLinked(false)
 })
 const paused=d.guestPaused
 return <><button className="phoneLink" onClick={()=>{modal.current.showModal();check()}}>Admin panel</button>
 <dialog ref={modal} className="prefs pocket roomDialog roomAdmin" aria-label="Room admin panel" onClose={()=>{setConfirm('');warn('')}}><section>
 <header><ShieldCheck size={22}/><h2>Admin panel</h2><button className="flat" aria-label="Close admin panel" onClick={()=>modal.current.close()}><X size={19}/></button></header>
 <div className="roomMember">{phone?<Smartphone/>:<Monitor/>}<div><b>{own}</b><small>Room admin · This device</small></div></div>
 {notice}
 {linked===null?<p role="status">{busy?'Checking linked devices…':<button onClick={check}>Retry</button>}</p>:<>
 <div className="roomMember"><Monitor/><div><b>My partner’s PC</b><small role="status">{paused?'Typing blocked':'Typing allowed'} · Guest</small></div></div>
 <div className="row"><button disabled={busy||!!confirm} onClick={()=>act(paused?'allow':'block')}>{paused?'Allow typing':'Block typing'}</button>
 <button disabled={busy||!!confirm} className="removeMember" onClick={()=>setConfirm('remove')}>Remove partner</button></div>
 <small>Blocks new Moonrise messages and typing indicators after sync on updated apps. Queued messages wait until you allow typing. Study tools stay available.</small>
 {linked?<><div className="roomMember">{phone?<Monitor/>:<Smartphone/>}<div><b>{extra}</b><small>Linked to me</small></div></div>
 <button disabled={busy||!!confirm} className="removeMember" onClick={()=>setConfirm('unlink')}>Remove linked device</button></>:<small>No extra device linked.</small>}
 {confirm?<div className="adminConfirm" role="alert">
 <b>{confirm==='remove'?'Close the room for everyone?':'Unlink '+extra+'?'}</b>
 <p>{confirm==='remove'?'Removing your partner closes this two-person room, clears shared tasks and messages from the server and disconnects any linked device. You lose access to this room’s history. Existing copies may remain. A new invite is required to rejoin.':'The linked device loses room access. Both room members stay connected. Personal sync is separate.'}</p>
 <div className="row"><button autoFocus onClick={()=>setConfirm('')}>Cancel</button><button className="removeMember" onClick={()=>act(confirm)}>{confirm==='remove'?'Close room and remove':'Confirm unlink'}</button></div></div>:
 <button className="textbtn" disabled={busy} onClick={check}>{busy?'Updating…':'Refresh devices'}</button>}
 </>}
 </section></dialog></>
}

export function PocketLink(){
 const [status,set]=useState(null)
 const modal=useRef()
 const {run,busy,notice}=useAction()
 const request=(op,code)=>run(async()=>{
  const next=await phoneLink(op,code)
  if(op==='status'&&!next.linked&&next.expires===status?.expires)next.code=status?.code
  set(next)
 })
 const valid=(phone||status?.code)&&status?.expires&&Date.parse(status.expires)>Date.now()
 const name=phone?'PC':'phone'
 return <><button className="phoneLink" onClick={()=>{modal.current.showModal();request('status')}}>My {name}</button>
 <dialog className="prefs pocket roomDialog" ref={modal} onClose={()=>set(null)}><section>
 <header><Item name="gem"/><h2>My {name}</h2><button aria-label={'Close '+name+' link'} className="flat" onClick={()=>modal.current.close()}><X size={19}/></button></header>
 {notice}
 {busy?<p>Checking your room…</p>:!status?<button onClick={()=>request('status')}>Retry</button>:status.linked?<><p>Your {name} is linked. Both devices can use this room.</p>
 <button onClick={()=>{if(confirm('Remove this device from your side of the room?'))request('revoke')}}>Unlink {name}</button></>:valid?<><p>{phone?'Tap Finish linking on your PC.':'On Android, open Room → Scan room QR and tap Link this phone.'}</p>
 {status.code&&<PrivateCode code={status.code}/>}
 <div className="row"><small>Expires in {stamp(Date.parse(status.expires)-Date.now())}</small><button onClick={()=>request('status')}>Check link</button><button onClick={()=>request('revoke')}>Cancel link</button></div></>:phone?<><p>On your own host PC, open Room → Join my phone’s room. Only scan your own screen.</p>
 <ScanField desk busy={busy} submit={value=>request('issue',value)}/></>:<>
 <PairQR fromRoom onLinked={set}/>
 <p>For Room only, create a private phone code. It lasts 10 minutes and keeps your existing Device sync settings.</p>
 <button onClick={()=>request('issue')}>Create phone code</button></>}
 </section></dialog></>
}

function Join(){
 const [code,set]=useState(''),field=useRef()
 const {run,busy,warn,notice}=useAction()
 const valid=validRoomCode(code,'DUO')
 const paste=()=>run(async()=>{
  let text
  try{text=await navigator.clipboard.readText()}catch{
   field.current?.focus()
   throw Error('Paste the invite into the box with Ctrl + V, then press Enter.')
  }
  if(!validRoomCode(text,'DUO'))throw Error('Copy the complete DUO invite from your teammate first.')
  set(text.trim());await connect(text)
 })
 return <><header><Item name="gem"/><h2>Join your teammate</h2></header>
 <p>Copy their DUO invite, then select Paste &amp; join. It works whether they invited you from a phone or PC.</p>
 <form className="stack roomField" onSubmit={e=>{e.preventDefault();if(valid)run(()=>connect(code))}}>
 <input autoComplete="off" spellCheck={false} ref={field} value={code} readOnly={busy} onChange={e=>{set(e.target.value);warn('')}} aria-label="Team invitation" placeholder="DUO-…" maxLength={80}/>
 {code&&!valid&&<small role="status">{/^(host|desk|phone)-/i.test(code.trim())?'That code is private. Ask for the DUO invite.':'Paste the whole code, including DUO-.'}</small>}
 {valid?<button className="primary" disabled={busy}>{busy?'Joining…':'Join room'} <ArrowRight size={17}/></button>:
 <button type="button" className="primary" disabled={busy} onClick={paste}><ClipboardPaste size={17}/>{busy?'Joining…':'Paste & join'}</button>}
 </form>{notice}</>
}

function Invite({d,Leave}){
 const {run,busy,notice}=useAction()
 const [copied,setCopied]=useState(false),[expanded,expand]=useState(false)
 const [checked,markChecked]=useState(0)
 const left=Date.parse(d.expires)-Date.now()
 const display=d.code?'DUO-'+d.code.match(/.{4}/g).join('-'):''
 const create=()=>run(async()=>{setCopied(false);await connect('',true)})
 const copy=()=>run(async()=>{
  try{await navigator.clipboard.writeText(display);setCopied(true)}
  catch{throw Error('Select the DUO code above and copy it manually.')}
 })
 if(!d.login)return <><header><Item name="house"/><h2>Invite your teammate</h2></header>
 <p>Send one private invite to their PC. Once they join, either of your devices can use the room.</p>
 <button disabled={busy} className="primary" onClick={create}><Plus size={18}/>{busy?'Creating…':'Create invite'}</button>{notice}
 {phone?<details className="roomExtra" onToggle={e=>expand(e.currentTarget.open)}><summary>Already connected on your PC?</summary>{expanded&&<PhoneSetup ready/>}</details>:<DeviceSetup/>}</>
 return <><header><Item name="gem"/><h2>{left>0?'Your invite':'Invite expired'}</h2></header>
 {left>0?<><div className="roomWait"><span role="status">{d.online?'Waiting for your teammate':d.text}</span><b>{stamp(left)}</b></div>
 <progress className="roomTime" max="900000" value={left} aria-label="Time left to join"/>
 <code className="invite">{display}</code>
 <button disabled={busy} className="primary" onClick={copy}>{copied?<Check size={18}/>:<Copy size={18}/>}{copied?'Copied · copy again':'Copy invite'}</button>
 <p>Send this code privately. On their PC, your teammate opens Room → Paste &amp; join.</p></>:<>
 <p>The 15 minutes are up. Create a new invite for your teammate.</p>
 <button disabled={busy} className="primary" onClick={create}>Create new invite</button></>}
 {notice}<div className="row"><button disabled={busy} className="textbtn" onClick={()=>run(async()=>{await syncRoom();markChecked(Date.now())})}>{busy?'Checking…':d.online&&Date.now()-checked<3500?'Checked just now':'Check connection'}</button><Leave pending/></div></>
}
function PhoneSetup({ready=false}){
 const {busy,run,notice}=useAction()
 return <>{!ready&&<header><Item name="gem"/><h2>Connect this phone</h2></header>}
 <p>{ready?'On your PC, open Room → My phone → Create phone code.':'Use your private HOST code once, or open Room → Set up Android host on your PC and scan the QR.'}</p>
 <ScanField ready={ready} busy={busy} submit={(value,setup)=>run(()=>setup?activateHost(value):claimPhone(value))}/>
 {notice}{!ready&&<p>Already linked on two PCs? Use the QR from My phone in that room.</p>}</>
}
export default function RoomConnect({d,Leave}){
 const [host,setHost]=useState(null)
 useEffect(()=>{
  let mounted=true
  if(!phone)canHost().then(value=>{if(mounted)setHost(value)})
  return()=>{mounted=false}
 },[])
 const owner=phone?d.hostReady:host
 return <><div className="cols pairCols">
 <section className="panel roomEntry">
 <small className="roomDevice">{phone?<Smartphone size={16}/>:<Monitor size={16}/>}{phone?'Your phone':host?'Your PC':'Windows'}</small>
 {d.login||owner?<Invite d={d} Leave={Leave}/>:phone?<PhoneSetup/>:host===null?<p role="status">Checking this PC…</p>:<Join/>}
 {!d.login&&d.text&&<p role="status">{d.text}</p>}
 </section>
 <section className="panel duoGuide"><header><Item name="book"/><h2>Inside the room</h2></header>
 <div><Item name="quest"/><span><b>Shared quests</b>Check off tasks together.</span></div>
 <div><Item name="book"/><span><b>Notes</b>Keep a scratchpad on this device.</span></div>
 <div><Item name="focus"/><span><b>Quiet focus</b>Start a timer when you’re both ready.</span></div>
 <p className="privacyLine"><LockKeyhole size={14}/> Your journal, health logs and personal tasks stay private.</p></section></div></>
}
