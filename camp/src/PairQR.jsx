import React,{useEffect,useRef,useState} from 'react'
import {QRCodeCanvas} from 'qrcode.react'
import jsQR from 'jsqr'
import {QrCode,ScanLine} from 'lucide-react'
import {useDuo,phoneLink,claimPhone,validRoomCode} from './duo'
import {uid} from './store'
import {configure,verifyPersonalCode,hasCloud,onNative,phone,prefs,seal,openBox,send,win} from './bridge'
import cloud from './cloud.json'
const {url,publishableKey,table}=cloud
import './pairQR.css'

const prefix='https://minehealth-pair.nearbyaccordion128.chatgpt.site/#pair='
const legacy='minehealth:pair:1:'
const valid=value=>typeof value==='string'&&/^[a-f0-9]{32}$/.test(value)
async function digest(value){
 const bytes=await crypto.subtle.digest('SHA-256',new TextEncoder().encode(value))
 return Array.from(new Uint8Array(bytes),x=>x.toString(16).padStart(2,'0')).join('')
}
export function pairingKey(value){
 const format=[prefix,legacy].find(start=>value.startsWith(start))
 const key=format&&value.slice(format.length)
 return valid(key)?key:''
}
async function relay(method,secret,pass,roomCode){
 const claim=await digest('camp-claim:'+secret)
 const headers={apikey:publishableKey}
 let body
 if(method==='POST'){
  headers['x-camp-access']=await digest('camp-cloud-access:'+pass)
  headers['Content-Type']='application/json'
  headers.Prefer='resolution=merge-duplicates,return=minimal'
  body=JSON.stringify({slot:1,ticket:await digest(claim),box:await seal({pass,roomCode},secret)})
 }else{
  headers['x-camp-claim']=claim
  if(method==='DELETE')headers.Prefer='return=representation'
 }
 const controller=new AbortController(),timeout=setTimeout(()=>controller.abort(),12000)
 try{
  const query=method==='POST'?'?on_conflict=slot':'?slot=eq.1&select='+(method==='GET'?'slot':'box')
  const r=await fetch(url+'/rest/v1/camp_phone_qr'+query,{method,body,headers,signal:controller.signal,
   redirect:'error',credentials:'omit',referrerPolicy:'no-referrer',cache:'no-store'})
  if(!r.ok)throw Error('Pairing unavailable')
  if(method!=='POST')return (await r.json())[0]
 }finally{clearTimeout(timeout)}
}
function savedCode(){
 return new Promise((resolve,reject)=>{
  const off=onNative(d=>{
   if(d.type!=='internet-code')return
   clearTimeout(timeout);off()
   if(valid(d.value))resolve(d.value)
   else reject(Error('No saved code'))
  })
  const timeout=setTimeout(()=>{off();reject(Error('No response'))},5000)
  send('internet-code')
 })
}
function Display({secret,close,both,onLinked}){
 const [taken,markTaken]=useState(false)
 const [seconds,set]=useState(120)
 useEffect(()=>{
  const until=Date.now()+120000
  let stopped=false,checking=false
  const timer=setInterval(()=>{
   const left=Math.ceil((until-Date.now())/1000)
   if(left<=0)close(taken?'Check Room → My phone for the link status.':'Code expired. Show a new code to try again.')
   else set(left)
  },1000)
  const poll=setInterval(async()=>{
   if(checking)return
   checking=true
   try{
    if(taken){
     const status=await phoneLink('status')
     if(!stopped&&status.linked){
      close('Phone linked to Room. Check Device sync on your phone.')
      onLinked?.(status)
     }
    }else if(!await relay('GET',secret)&&!stopped){
     if(both)markTaken(true)
     else close('QR claimed. Check the connection on your phone.')
    }
   }catch{}finally{checking=false}
  },3000)
  return ()=>{stopped=true;clearInterval(timer);clearInterval(poll);relay('DELETE',secret).catch(()=>{})}
 },[secret,taken])
 if(taken)return <><h2>Finish on your phone</h2><p role="status">Waiting for the Room link. If you chose sync only, you can close this window.</p></>
 return <>
 <h2>{both?'Device sync + Room':'Pair your phone'}</h2>
 <p>{both?'On Android, open Device sync → Scan PC code. Leave Room selected and tap Pair devices.':'Scan with your Android camera. Tap the link, then confirm in Minehealth.'}</p>
 <QRCodeCanvas value={prefix+secret} size={280} level="M" marginSize={4} aria-label="Private pairing QR code"/>
 <strong>One use · {seconds}s remaining</strong>
 <p>Keep this code private. Anyone who scans it can access your synced records{both?' and Room messages':''}.</p>
 </>
}
export function Scanner({found,accept}){
 const ref=useRef()
 const [message,set]=useState('Allow camera access to scan your PC screen.')
 useEffect(()=>{
  let stopped=false,stream,timer,attempt=0
  const canvas=document.createElement('canvas'),ctx=canvas.getContext('2d',{willReadFrequently:true})
  function stop(){stopped=true;clearInterval(timer);stream?.getTracks().forEach(t=>t.stop())}
  async function open(){
   try{
    stream=await navigator.mediaDevices.getUserMedia({video:{facingMode:{ideal:'environment'},width:{ideal:1280}},audio:false})
    if(stopped)return stop()
    const v=ref.current
    v.srcObject=stream
    await v.play()
    if(stopped)return
    set('Center the square code inside the camera view.')
    timer=setInterval(()=>{
     if(stopped||v.readyState<2||!v.videoWidth)return
     // Vary sampling slightly when a stationary screen aliases with the camera grid.
     const size=Math.min(v.videoWidth,v.videoHeight)
     const n=Math.round(Math.min(size,640)*[1,.9,.8][attempt++%3])
     canvas.width=canvas.height=n
     ctx.drawImage(v,(v.videoWidth-size)/2,(v.videoHeight-size)/2,size,size,0,0,n,n)
     const qr=jsQR(ctx.getImageData(0,0,n,n).data,n,n,{inversionAttempts:'dontInvert'})
     if(!qr)return
     if(accept){
      if(!accept(qr.data)){set('Use the QR from Room on your own PC.');return}
      stop();found(qr.data);return
     }
     const key=pairingKey(qr.data)
     if(!valid(key)){set('Use the pairing QR shown by Minehealth on your PC.');return}
     stop();found(key)
    },180)
   }catch{stop();set('Camera unavailable. Allow camera access in Android settings or enter the code manually.')}
  }
  open()
  return stop
 },[])
 return <><h2>Scan PC code</h2><video ref={ref} muted playsInline/><p role="status">{message}</p></>
}
export default function PairQR({connected,fromRoom=false,onLinked,scanned=''}) {
 const room=useDuo()
 const host=win&&room.paired&&room.side==='host'&&!room.mobile
 const [mode,setMode]=useState(scanned?'confirm':''),[key,setKey]=useState(scanned),[notice,notify]=useState('')
 const [both,includeRoom]=useState(false),[allowRoom,allow]=useState(true)
 const dialog=useRef(),pending=useRef(false),claimed=useRef(null)
 const existing=prefs().mode==='paired'
 function confirmScan(value){
  claimed.current=null
  notify('');allow(true);setKey(value);setMode('confirm')
 }
 useEffect(()=>{
  if(!phone||scanned||!hasCloud||table!=='camp_boss_sync')return
  const off=onNative(d=>{
   if(d.type==='pair-ready')send('pair-take')
   if(d.type==='pair-link'&&valid(d.text)&&!pending.current&&!claimed.current)confirmScan(d.text)
  })
  send('pair-take')
  return off
 },[])
 useEffect(()=>{
  if(!mode)return
  const el=dialog.current
  if(!el.open)el.showModal()
  const hide=()=>{if(document.hidden&&!pending.current)close()}
  document.addEventListener('visibilitychange',hide)
  return ()=>document.removeEventListener('visibilitychange',hide)
 },[mode])
 function close(message=''){
  if(pending.current)return
  claimed.current=null;setKey('');setMode('');notify(message)
 }
 async function connect(pass){
  const cfg={mode:'paired',pass}
  if(!existing||prefs().pass!==pass)await configure(cfg)
  connected?.(cfg)
 }
 async function issue(withRoom=false,recover=false){
  if(pending.current)return
  includeRoom(withRoom)
  pending.current=true;setMode('loading')
  try{
   const useCurrent=existing&&!recover
   const pass=useCurrent?prefs().pass:await savedCode()
   try{await verifyPersonalCode(pass)}
   catch(e){
    if(e.message==='code'&&useCurrent){
     const saved=await savedCode()
     if(saved!==pass){
      await verifyPersonalCode(saved)
      setMode('recover')
      return
     }
    }
    throw e
   }
   let roomCode
   if(withRoom){
    try{
     const result=await phoneLink('issue')
     if(!validRoomCode(result.code,'PHONE'))throw Error('Could not create the Room link.')
     roomCode=result.code
    }catch(e){
     setMode('');notify(e.message+' Check Room → My phone. You can still pair Device sync only.')
     return
    }
   }
   // Only the encrypted, one-use envelope carries the second invitation.
   // Neither the URL nor personal sync records contain a Room credential.
   const secret=uid()
   await relay('POST',secret,pass,roomCode)
   if(!useCurrent)await connect(pass)
   setKey(secret);setMode('show')
  }catch(e){
   setMode('')
   notify(['code','No saved code'].includes(e.message)
    ?'No working personal code found. Enter your Device sync code from the original PC, or choose private Wi-Fi. Room codes only work in Room.'
    :'Could not create a QR code. Check your internet connection and try again.')
  }
  finally{pending.current=false}
 }
 async function redeem(){
  if(pending.current)return
  pending.current=true;setMode('loading')
  try{
   if(!claimed.current){
    const row=await relay('DELETE',key)
    if(!row){notify('Code expired or already used. Show a new QR on the PC.');setMode('');setKey('');return}
    const {pass,roomCode}=await openBox(row.box,key)
    if(!valid(pass)||roomCode!==undefined&&!validRoomCode(roomCode,'PHONE'))throw Error('Invalid code')
    claimed.current={pass,roomCode,synced:false}
   }
   // A retry after a lost Room response must reuse the same invitation
   // and device identity without redeeming the QR or merging records again.
   const link=claimed.current
   if(!link.synced){
    await verifyPersonalCode(link.pass)
    await connect(link.pass)
    link.synced=true
   }
   let message='Code accepted. Check the connection status above.'
   if(link.roomCode){
    if(!room.configured||room.login||!allowRoom)message='Device sync configured. Your Room settings are unchanged.'
    else{
     await claimPhone(link.roomCode)
     message='Phone linked to Room. Device sync configured.'
    }
   }
   claimed.current=null;setKey('');setMode('');notify(message)
  }catch(e){
   if(claimed.current?.synced){notify(e.message);setMode('roomRetry')}
   else setMode('retry')
  }
  finally{pending.current=false}
 }
 function start(){
  notify('')
  if(phone)setMode('scan')
  else if(host)setMode('choose')
  else if(existing)issue()
  else setMode('setup')
 }
 if(!hasCloud||table!=='camp_boss_sync'||(!phone&&!win))return null
 return <div className="qrPair">
 {!scanned&&<button type="button" className="primary" onClick={start}>
 {phone?<><ScanLine size={18}/> Scan PC code</>:<><QrCode size={18}/> {fromRoom?'Pair both with one QR':'Show pairing QR'}</>}</button>}
 {host&&!fromRoom&&<small>Pair Device sync and Room together in one scan.</small>}
 {notice&&!mode&&<p role="status">{notice}</p>}
 {mode&&<dialog ref={dialog} aria-label="Pair devices" onCancel={e=>{e.preventDefault();close()}}>
 {mode==='choose'&&<>
 <h2>Pair your phone</h2>
 <p>Scan once on your own phone. Device sync merges your personal records, including health logs and locked journal entries.</p>
 <div className="pairOption">
 <strong>One QR for both</strong>
 <p>Also give this phone access to Room messages and shared tasks. A new code replaces any unused Room invitation for your phone.</p>
 <button type="button" className="primary" onClick={()=>issue(true)}>Device sync + Room</button>
 </div>
 <button type="button" onClick={()=>issue()}>Device sync only</button>
 </>}
 {mode==='show'&&<Display secret={key} both={both} close={close} onLinked={onLinked}/>}
 {mode==='scan'&&<Scanner found={confirmScan}/>}
 {mode==='loading'&&<p role="status">Connecting…</p>}
 {mode==='recover'&&<>
 <h2>Restore Device sync?</h2>
 <p>The current code was rejected. The saved code on this PC works. Restoring it will merge your personal Camp records with the saved cloud account.</p>
 <button type="button" className="primary" onClick={()=>issue(both,true)}>Use saved code &amp; show QR</button></>}
 {(mode==='setup'||mode==='confirm')&&<>
 <h2>{phone?'Pair with this PC?':'Enable internet sync?'}</h2>
 <p>{phone?'Only continue if you scanned your own PC.':'Use the saved internet pairing code on this PC and show a private QR for your phone.'}</p>
 <p>This switches to internet sync and merges your personal records, including battles, health logs and locked journal entries.</p>
 {phone&&room.configured&&(room.login?<p>Your existing Room stays unchanged.</p>:
 <label className="pairOption"><input type="checkbox" checked={allowRoom} onChange={e=>allow(e.target.checked)}/> Link Room messages and tasks if included</label>)}
 <button type="button" className="primary" onClick={phone?redeem:()=>issue()}>{phone?'Pair devices':'Connect & show QR'}</button></>}
 {mode==='retry'&&<><p>Could not finish pairing. Check your connection and retry.</p><button type="button" onClick={redeem}>Retry pairing</button></>}
 {mode==='roomRetry'&&<>
 <h2>Device sync configured</h2>
 <p role="alert">Room couldn’t finish linking. {notice}</p>
 <button type="button" className="primary" onClick={redeem}>Retry Room link</button>
 </>}
 {mode!=='loading'&&<button type="button" onClick={()=>close(mode==='roomRetry'?'Device sync configured. Check Room before creating another link.':'')}>{mode==='show'?'Hide code':'Cancel'}</button>}
 </dialog>}
 </div>
}
