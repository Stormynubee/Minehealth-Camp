import React,{useEffect,useMemo,useRef,useState,useSyncExternalStore} from 'react'
import {Phone,Video,ArrowRight,ChevronLeft,ImagePlus,Smile,Send,Reply,X,Bell,BellOff,Ellipsis,ExternalLink} from 'lucide-react'
import {phoneChat,useDuo,syncRoom,earlierProof} from './duo'
import {onNative,send,status as deviceStatus,watchSync} from './bridge'
import RoomActivity from './RoomActivity'
import {requestDraft,requestKinds} from './roomChat'
import {chatLinks} from './chatLinks'
import {completedName,EmoteTray,encodePackNames,packCompletion,PackSuggestions,packsAvailable,pickerValue,withPacks} from './MoonPacks'
import {startPhoneCall,useCallLabel} from './PhoneCall'
import {GiftIcon} from './GiftSky'
import './pocketChat.css'

// Earlier Android shells receive the web update before native assets arrive.
const native=!!window.CampAndroid?.roomFeatures?.()
let atlas
async function loadFaces(){
 if(!native)return null
 const r=await fetch('./emoji.txt')
 if(!r.ok)return null
 return new Map((await r.text()).trim().split(/\r?\n/).map(row=>row.split('\t')))
}
const segmenter=typeof Intl.Segmenter==='function'?new Intl.Segmenter(undefined,{granularity:'grapheme'}):null
function rich(text,faces){
 if(!text||!faces||!segmenter)return text
 const parts=[]
 let start=0
 for(const {segment,index} of segmenter.segment(text)){
  const cell=faces.get(segment)
  if(cell===undefined)continue
  if(index>start)parts.push(text.slice(start,index))
  parts.push(<span className="moonGlyph" key={index} style={{backgroundPosition:(cell%12/11*100)+'% '+(Math.floor(cell/12)/34*100)+'%'}}>{segment}</span>)
  start=index+segment.length
 }
 parts.push(text.slice(start))
 return parts
}
const cookiePair=value=>value.replace(/[\s\u200b-\u200f\u2060\ufe0e\ufe0f\ufeff]/gu,'')==='🍪🍪'
const hiddenKey='camp.pocket.hidden'
const tooLong='Emotes and message text must fit within 2,000 characters.'
const alertsKey='camp.pocket.alerts'
const reactions=['❤️','😹','😭','🙀','🐾','✨']
const emoji='😹 😻 😿 😼 😽 🙀 😸 😾 🐱 🐈‍⬛ 🐈 🐾 💀 😭 🫠 🫡 🤡 🥀 💅 🗿 🫶 🫰 🥹 😮‍💨 🫣 🥺 🫂 🥲 🤍 🩷 💜 ❤️ 🌙 ⭐ ✨ 💫 🔥 👀 💯 🫵 🤝 🙏 🤨 😭 🥳 😌 😴 💤 🧶 🎧 🪄 🍓 🍪 🍜 🧋 🌷 🦦 🐧 🐻 🐸 🐥 🐰 🦊 🦋 🌸 🎀 🧷 🪐 🪩 🎮 🎯 👾 🚀'.split(' ')
const time=ms=>new Date(ms).toLocaleTimeString([],{hour:'2-digit',minute:'2-digit'})
function prior(){
 try{return new Set(JSON.parse(localStorage.getItem(hiddenKey)||'[]'))}catch{return new Set()}
}
async function photo(file){
 if(file.type==='image/gif'){
  if(file.size>149982)throw Error('Choose a GIF under 146 KB.')
  return new Promise((resolve,reject)=>{
   const reader=new FileReader()
   reader.onload=()=>resolve(reader.result)
   reader.onerror=()=>reject(Error('Could not read this GIF.'))
   reader.readAsDataURL(file)
  })
 }
 if(!/^image\/(jpeg|png|webp)$/.test(file.type)||file.size>25*1024*1024)throw Error('Choose a JPG, PNG, WebP or small GIF.')
 const image=await createImageBitmap(file)
 try{
  const canvas=document.createElement('canvas'),ctx=canvas.getContext('2d')
  for(const limit of [800,640,480,320]){
   const scale=Math.min(1,limit/Math.max(image.width,image.height))
   canvas.width=Math.max(1,Math.round(image.width*scale));canvas.height=Math.max(1,Math.round(image.height*scale))
   ctx.fillStyle='#fff';ctx.fillRect(0,0,canvas.width,canvas.height)
   ctx.drawImage(image,0,0,canvas.width,canvas.height)
   const result=canvas.toDataURL('image/jpeg',.8)
   if(result.length<=190000)return result
  }
  throw Error('Choose a smaller image.')
 }finally{image.close()}
}

export default function PocketChat(){
 const {configured,paired,mobile,online}=useDuo()
 const [code,setCode]=useState(''),[mode,open]=useState(''),[help,setHelp]=useState(false)
 useEffect(()=>{if(!paired)open('')},[paired])
 if(!configured)return null
 async function go(e){
  e.preventDefault()
  const entry=code.trim()
  setCode('')
  const proof=await earlierProof(code)
  if(!proof&&!cookiePair(entry)&&!['cookie','🍪'].includes(entry)){setHelp(false);return}
  if(!paired){setHelp(true);return}
  setHelp(false);open(proof||(cookiePair(entry)?'history':'new'))
 }
 return <div className="pocketAccess">
  {paired&&mobile&&<small className="phoneLinked"><span aria-hidden="true">✓</span> Phone linked to Room{online?'':' · Reconnecting…'}</small>}
  <form onSubmit={go}>
   <input type="password" name="quick-entry" maxLength={16} aria-label="Quick access" placeholder="Quick access" autoComplete="off"
    autoCapitalize="none" spellCheck={false} value={code} onChange={e=>setCode(e.target.value)}/>
   <button type="submit" aria-label="Open quick access"><ArrowRight size={20}/></button>
  </form>
  {help&&!paired&&<p>On your PC choose Show pairing QR → Device sync + Room. Tap Scan PC code below, or <a href="#Together">open Room</a> for a Room-only code.</p>}
  {mode&&paired&&<Conversation mode={mode} close={()=>open('')}/>}
 </div>
}

// Keep grapheme segmentation and pack parsing off the typing path.
const MessageText=React.memo(function MessageText({text,faces}){
 return withPacks(text,t=>linkedText(t,value=>rich(value,faces)))
})

const openLink={target:'_blank',rel:'noopener noreferrer'}
function linkedText(text,plain=value=>value){
 const parts=[]
 let start=0
 for(const link of chatLinks(text)){
  parts.push(<React.Fragment key={start}>{plain(text.slice(start,link.start))}</React.Fragment>,
   <a key={'link'+link.start} href={link.url.href} {...openLink}>{link.label}</a>)
  start=link.start+link.label.length
 }
 return parts.length?[...parts,<React.Fragment key={start}>{plain(text.slice(start))}</React.Fragment>]:plain(text)
}

function LinkCard({link,preview}){
 const {host,href}=link.url
 return <a className="moonLinkCard" href={href} {...openLink} aria-label={`Open website ${host}`}>
  <ExternalLink size={16} aria-hidden="true"/>
  <span><small>{host}</small><strong>{preview?.title||link.label}</strong>{preview?.description&&<span>{preview.description}</span>}</span>
 </a>
}

let lookupId=0
function linkMarkup(text){
 const link=chatLinks(text).next().value
 if(!link||link.url.protocol!=='https:'||link.url.port||!window.CampAndroid?.linkPreviews?.())return
 return new Promise(resolve=>{
  const id=String(++lookupId)
  const finish=body=>{clearTimeout(timer);unsubscribe();resolve({label:link.label,body})}
  const unsubscribe=onNative(message=>{if(message.type==='link-preview'&&message.id===id)finish(message.body)})
  const timer=setTimeout(()=>finish(''),2800)
  link.url.hash=''
  send('link-preview',{id,url:link.url.href})
 })
}

function Conversation({mode,close}){
 const [partner,setPartner]=useState('')
 const callLabel=useCallLabel()
 const dialog=useRef(),log=useRef(),input=useRef(),picker=useRef(),picking=useRef(false)
 const session=useRef({tag:'',room:'',ids:null,writing:0,closed:false,hidden:prior(),show:mode==='history',proof:mode.length===64?mode:'',pages:[],generation:0,edit:0})
 const [show,reveal]=useState(mode!=='new'),[page,display]=useState(null),[loading,load]=useState(false)
 const [savedStatus,report]=useState('')
 const [recent,list]=useState([]),[text,edit]=useState(''),[image,attach]=useState(''),[status,setStatus]=useState('Connecting…')
 const [busy,setBusy]=useState(false),[board,toggle]=useState(false),[selected,select]=useState(''),[reply,quote]=useState(null)
 const [error,tell]=useState(''),[alerts,notify]=useState(()=>localStorage.getItem(alertsKey)==='1')
 const [sentGift,setSentGift]=useState('')
 useEffect(()=>{
  if(!sentGift)return
  const timer=setTimeout(()=>setSentGift(''),6000)
  return ()=>clearTimeout(timer)
 },[sentGift])
 const [cool,setCool]=useState(0),[faces,setFaces]=useState(null)
 const [caret,setCaret]=useState(null),[active,setActive]=useState(-1)
 const [request,setRequest]=useState(null)
 const requestInput=useRef(),dismissed=useRef(null)
 const draft=requestDraft(text)
 const breathing=text.trim().toLowerCase()==='/breathe'
 const completion=useMemo(()=>board||busy||breathing||draft!==null?null:packCompletion(text,caret),[board,busy,breathing,draft,text,caret])
 useEffect(()=>{if(request)requestInput.current?.focus()},[!!request])
 function closeRequest(){setRequest(null);tell('');requestAnimationFrame(()=>input.current?.focus())}
 function trackCaret(el,changed=false){
  const at=el.selectionStart===el.selectionEnd?el.selectionStart:null
  if(at!==dismissed.current)dismissed.current=null
  setCaret(at===dismissed.current?null:at)
  if(changed||at!==caret)setActive(-1)
 }
 function insert(value,start,end){
  const next=text.slice(0,start)+value+text.slice(end)
  if(next.length>2000||encodePackNames(next).length>2000){
   tell(tooLong)
   return
  }
  dismissed.current=start+value.length
  tell('');change(next);toggle(false);setCaret(null)
  requestAnimationFrame(()=>{
   const el=input.current
   if(el&&el.value===next){el.focus();el.setSelectionRange(start+value.length,start+value.length)}
  })
 }
 function insertFromPicker(value){
  const {selectionStart:start,selectionEnd:end}=input.current
  insert(pickerValue(text,start,end,value),start,end)
 }
 function choose(i){
  if(completion)insert(completedName(completion,i),completion.start,completion.end)
 }
 function suggestionKey(e){
  s.modifiedEnter=e.key==='Enter'&&(e.shiftKey||e.ctrlKey||e.altKey||e.metaKey)
  if(breathing&&e.key==='Enter'&&!e.nativeEvent.isComposing&&!s.modifiedEnter){
   e.preventDefault()
   if(!e.repeat)submit(e)
   return
  }
  if(!completion||e.nativeEvent.isComposing||e.shiftKey||e.ctrlKey||e.altKey||e.metaKey)return
  const n=completion.matches.length
  const horizontal=e.key==='ArrowRight'||e.key==='ArrowLeft'
  if(e.key==='ArrowDown'||e.key==='ArrowUp'||(horizontal&&active>=0)){
   e.preventDefault()
   const grid=document.getElementById('moon-emote-list')
   const columns=getComputedStyle(grid).gridTemplateColumns.split(' ').length
   const forward=e.key==='ArrowDown'||e.key==='ArrowRight'
   const next=active+(forward?1:-1)*(horizontal?1:columns)
   if(active<0)setActive(forward?0:n-1)
   else if(next<0)setActive(active===0?n-1:0)
   else if(next>=n)setActive(active===n-1?0:n-1)
   else setActive(next)
  }else if((e.key==='Enter'&&active>=0)||e.key==='Tab'){
   e.preventDefault();choose(Math.max(active,0))
  }else if(e.key==='Escape'){
   e.preventDefault();dismissed.current=caret;setCaret(null)
  }
 }
 const permissions=useSyncExternalStore(watchSync,deviceStatus)
 const s=session.current
 const items=page?.chats||(s.proof?[]:recent)
 function end(){
  requestAnimationFrame(()=>{if(log.current)log.current.scrollTop=log.current.scrollHeight})
 }
 function latest(){
  if(s.proof){s.proof='';s.show=false;reveal(false);list([]);quote(null)}
  s.generation++;s.fetching=false;s.pages=[];s.tag='';s.skip=''
  load(false);select('');display(null);tell('');end()
 }
 async function browse(back){
  if(!s.room||s.closed||s.fetching)return
  if(!back&&s.pages.length<=1)return latest()
  if(!s.pages.length)s.skip=s.proof?'':JSON.stringify(s.ids||[])
  const pages=back?[...s.pages,page?.next||'']:s.pages.slice(0,-1)
  const generation=++s.generation
  s.fetching=true;load(true);tell('');select('');toggle(false)
  try{
   const box=await phoneChat(s.proof?'earlier':'history',{room:s.room,proof:s.proof,value:pages.at(-1),replyTo:s.skip})
   if(s.closed||generation!==s.generation)return
   if(!box.chats?.length){tell('No earlier messages saved here. Try Sync history.');return}
   s.pages=pages;display(box);end()
  }catch(e){if(!s.closed&&generation===s.generation)tell(e.message)}
  finally{if(generation===s.generation){s.fetching=false;load(false)}}
 }
 function typing(active){
  if(!s.room||s.closed||(!active&&!s.writing)||(active&&Date.now()-s.writing<1600))return
  s.writing=active?Date.now():0
  phoneChat('typing',{room:s.room,value:active?'1':'0'}).catch(()=>{})
 }
 function unlock(proof){
  latest();s.show=!proof;s.proof=proof
  reveal(true);edit('');quote(null);typing(false);toggle(false);list([])
  if(proof&&s.room)browse(true)
 }
 async function change(value){
  const editId=++s.edit
  if(cookiePair(value))return unlock('')
  if(value.length>2000)return
  if(error===tooLong)tell('')
  edit(value)
  if(value.length>=4&&value.length<=6){
   const proof=await earlierProof(value)
   if(s.closed||editId!==s.edit)return
   if(proof)return unlock(proof)
  }
  typing(!!value.trim())
 }
 useEffect(()=>{
  const el=dialog.current
  el.showModal()
  if(!atlas)atlas=loadFaces().catch(()=>null)
  atlas.then(map=>{if(!s.closed)setFaces(map)})
  send('room-view',{open:true})
  let reading=false,notified=false
  const pane=log.current
  let height=pane.clientHeight
  const resize=new ResizeObserver(()=>{
   // Compare against the old height so a keyboard or emoji tray opening
   // does not look like the reader deliberately scrolled up.
   if(pane.scrollHeight-pane.scrollTop-height<90)pane.scrollTop=pane.scrollHeight
   height=pane.clientHeight
  })
  resize.observe(pane)
  async function read(){
   if(s.closed||reading||document.hidden||document.querySelector('.moonBreathe[open],.moonCall[open]'))return
   reading=true
   try{
    const generation=s.generation,first=!s.room
    const box=await phoneChat('thread',{value:s.tag,browsing:!!s.proof||!!s.pages.length})
    if(s.closed)return
    if(!box.paired||s.room&&box.room!==s.room){close();return}
    s.room=box.room
    setPartner(box.partnerActivity||'')
    if(first&&s.proof)browse(true)
    if(box.chime&&localStorage.getItem('camp.pocket.heard')!==box.chime.id){
     localStorage.setItem('camp.pocket.heard',box.chime.id)
     if(Math.abs(Date.now()-box.chime.time)<300000)send('room-meow')
    }
    if(!notified){
     notified=true
     phoneChat('opened',{room:s.room}).catch(()=>{})
    }
    setCool(Math.max(0,Math.ceil((box.meowAt+600000-Date.now())/1000)))
    report(box.historyStatus||'')
    setStatus(box.archiveError?'History paused · check storage':!box.online?'Offline · sends queue':box.typing?'Typing…':box.pending?'Syncing…':'Up to date')
    if(!box.unchanged&&generation===s.generation){
     s.tag=box.tag
     if(s.proof)return
     if(!s.pages.length)s.ids=box.chats.map(m=>m.id)
     const follow=log.current.scrollHeight-log.current.scrollTop-log.current.clientHeight<90
     list(box.chats.filter(m=>s.show||!s.hidden.has(m.id)))
     if(follow&&!s.pages.length)end()
    }
   }catch{if(!s.closed)setStatus('Reconnecting…')}
   finally{reading=false}
  }
  const off=onNative(e=>{
   if(e.type!=='chat-close'||picking.current||document.querySelector('.moonBreathe[open],.moonCall[open]'))return
   if(dialog.current?.querySelector('.moonRequestForm')){if(!s.sending)closeRequest()}
   else close()
  })
  const hide=()=>{if(!document.hidden)picking.current=false;else if(!picking.current)close()}
   const key=e=>{if(e.target.closest?.('.activityEditor,.moonRequestForm,.moonBreathe,.moonCall'))return
  if(e.key==='Escape'&&e.target===input.current&&input.current.hasAttribute('aria-controls'))return
  if(e.key==="'"||e.key==='Escape'){e.preventDefault();close()}}
  document.addEventListener('visibilitychange',hide)
  document.addEventListener('keydown',key,true)
  window.addEventListener('pagehide',close)
  syncRoom();read()
  const timer=setInterval(read,500)
  return ()=>{
   clearInterval(timer);resize.disconnect();off();typing(false);s.closed=true;s.proof='';s.generation++
   document.removeEventListener('visibilitychange',hide)
   document.removeEventListener('keydown',key,true)
   window.removeEventListener('pagehide',close)
   if(s.ids)try{localStorage.setItem(hiddenKey,JSON.stringify(s.ids))}catch{}
   if(s.room)phoneChat('dismiss',{room:s.room}).catch(()=>{})
   send('room-view',{open:false})
   el.close()
  }
 },[])
 async function action(op,value='',replyTo='',media=''){
  if(busy||s.sending||!s.room||s.closed)return
  s.sending=true;setBusy(true);tell('')
  try{
   const room=s.room,link=op==='thread-send'?await linkMarkup(value):undefined
   const result=await phoneChat(op,{room,value,replyTo,image:media,coat:0,link})
   if(!result.accepted)throw Error('Check the Room link.')
   if(op==='breathe'){edit('');typing(false);setCaret(null)}
   if(op==='thread-send'||op==='request'){
    if(result.sentId){
     if(s.closed){
      const ids=prior();ids.add(result.sentId)
      localStorage.setItem(hiddenKey,JSON.stringify([...ids].slice(-122)))
     }else if(!s.ids?.includes(result.sentId))s.ids=[...(s.ids||[]),result.sentId]
    }
    if(s.proof||s.pages.length||loading)latest()
    edit('');typing(false)
    if(op==='request')closeRequest()
    else{attach('');quote(null)}
   }
   if(op==='shower'){setSentGift(value);return}
   if(op==='chime')setCool(600)
   select('');toggle(false)
   if(log.current)log.current.scrollTop=log.current.scrollHeight
  }catch(e){tell(e.message)}
  finally{s.sending=false;setBusy(false)}
 }
 function submit(e){
  e.preventDefault()
  if(breathing){
   if(!s.room)return tell('Check the Room link.')
   action('breathe')
   return
  }
  if(draft!==null){
   if(!s.room)return tell('Check the Room link.')
   toggle(false);typing(false);tell('');setRequest({kind:'feature',text:draft});return
  }
  const value=encodePackNames(text)
  if(value.length>2000)return tell(tooLong)
  if(value.trim()||image)action('thread-send',value,reply?.id,image)
 }
 async function fileChosen(e){
  picking.current=false
  const file=e.target.files?.[0]
  e.target.value=''
  if(!file)return
  tell('');setBusy(true)
  try{attach(await photo(file))}catch(e){tell(e.message)}finally{setBusy(false)}
 }
 function setAlerts(){
  localStorage.setItem(alertsKey,alerts?'0':'1')
  send('room-alerts',{enabled:!alerts})
  notify(!alerts)
 }
 return <dialog ref={dialog} className="moonPhone" aria-label="Moonrise" onCancel={e=>{e.preventDefault();if(request){if(!busy)closeRequest()}else close()}}>
  <header>
   <button onClick={close} aria-label="Close Moonrise"><ChevronLeft/></button>
   <div><strong>Moonrise</strong><small role="status">{status}</small>{partner&&<small className="partnerStatus" dir="auto">{partner}</small>}</div>
   <button aria-label="Voice call" onClick={()=>startPhoneCall('audio')}><Phone size={19}/></button>
   <button aria-label="Video call" onClick={()=>startPhoneCall('video')}><Video size={20}/></button>
   <RoomActivity compact/>
   {native&&<button onClick={setAlerts} aria-label="Star notifications" aria-pressed={alerts}>{alerts?<Bell/>:<BellOff/>}</button>}
  </header>
   {callLabel&&<button className="chatCallReturn" aria-label="Return to call" onClick={()=>startPhoneCall('return')}>● {callLabel} · Return</button>}
   {request&&<form className="moonRequestForm" aria-label="New request" onSubmit={e=>{e.preventDefault();const trimmed=request.text.trim();if(!trimmed||trimmed.length>500)return tell('Use a description of 1–500 characters.');action('request',JSON.stringify({...request,text:trimmed}))}}>
    <h2>New request</h2>
    <small>This posts to Moonrise and the room host’s request inbox.</small>
    <label htmlFor="moon-request-category">Category</label>
    <select id="moon-request-category" disabled={busy} value={request.kind} onChange={e=>setRequest({...request,kind:e.target.value})}>
     {Object.entries(requestKinds).map(([kind,label])=><option key={kind} value={kind}>{label}</option>)}
    </select>
    <label htmlFor="moon-request-description">Description</label>
    <textarea id="moon-request-description" ref={requestInput} rows={5} readOnly={busy} value={request.text} onChange={e=>{setRequest({...request,text:e.target.value});tell('')}}/>
    <small>{request.text.trim().length} / 500</small>
    {error&&<small role="alert">{error}</small>}
    <div><button type="button" disabled={busy} onClick={closeRequest}>Cancel</button><button disabled={busy}>{busy?'Queueing request…':'Send request'}</button></div>
   </form>}
   {show&&<div hidden={!!request} role="group" className="moonHistory" aria-label="Saved history">
   <div>
    <button disabled={loading||!!page&&!page.next} onClick={()=>browse(true)}>{page&&!page.next?'Oldest':'Older'}</button>
    {page&&(!s.proof||s.pages.length>1)&&<button disabled={loading} onClick={()=>browse(false)}>Newer</button>}
    {(page||s.proof)&&<button onClick={latest}>Latest</button>}
    <button disabled={busy||loading} onClick={()=>action('history-sync')}>Sync history</button>
   </div>
   <small>{loading?'Loading…':savedStatus||(s.proof?'Earlier messages':page?'Saved messages · page '+s.pages.length:'History unlocked · latest messages')}</small>
  </div>}
  <section hidden={!!request} className="moonLog" ref={log} aria-label="Conversation">
   {!items.length&&<div className="moonEmpty"><i/>{s.proof?(loading?"Loading…":"No saved messages here"):show?"No recent messages":"Nothing new"}</div>}
   {items.map(m=>{
    if(m.system)return <small key={m.id} className="moonSystem">{m.text} · {time(m.time)}</small>
    const original=items.find(x=>x.id===m.replyTo)
    const link=chatLinks(m.request?.text??m.text).next().value
    const actions=()=>select(selected===m.id?'':m.id)
    const bubble=<>
      {original&&<small>↳ {rich(original.text.slice(0,65),faces)||'Image'}</small>}
      {m.image&&<img src={m.image} alt="Attachment" onLoad={()=>{if(log.current&&m===items.at(-1))log.current.scrollTop=log.current.scrollHeight}}/>}
       {m.request?<><strong>{requestKinds[m.request.kind]} request</strong>{'\n'}{linkedText(m.request.text)}</>:<MessageText text={m.text} faces={faces}/>}
    </>
    return <article key={m.id} className={m.mine?'out':''}>
     {link?<>
      <div className="moonBubble">{bubble}</div>
      <LinkCard link={link} preview={m.linkPreview}/>
      <button className="moonLinkActions" onClick={actions} aria-label="Message actions" aria-expanded={selected===m.id}><Ellipsis size={17}/></button>
     </>:<button className="moonBubble" onClick={actions} aria-expanded={selected===m.id}>{bubble}</button>}
     <small>{rich(m.mineReaction,faces)}{rich(m.otherReaction,faces)} {page&&new Date(m.time).toLocaleDateString()} {time(m.time)}{m.mine?(m.pending?' · Queued':'  ✓'):''}</small>
     {selected===m.id&&<div className="moonReact">
      {!page&&reactions.map(g=><button key={g} disabled={busy} onClick={()=>action('reaction',g,m.id)}>{rich(g,faces)}</button>)}
      <button aria-label="Reply" onClick={()=>{quote(m);select('');input.current.focus()}}><Reply size={18}/></button>
     </div>}
    </article>
   })}
  </section>
   <footer hidden={!!request}>
   {native&&alerts&&!permissions.notify&&<small role="status">Allow notifications in Android settings for star alerts.</small>}
   {error&&<small role="alert">{error}</small>}
   {breathing&&<small className="moonPauseHint">Send to invite your partner to a one-minute pause. Your attachments stay here.</small>}
   {reply&&<div className="moonPreview"><span>↳ {reply.text||'Image'}</span><button aria-label="Cancel reply" onClick={()=>quote(null)}><X/></button></div>}
   {image&&<div className="moonPreview"><img src={image} alt="Preview"/><button aria-label="Remove image" onClick={()=>attach('')}><X/></button></div>}
   {board&&<EmoteTray disabled={busy} insert={insertFromPicker}><div className="moonFaces">{[...new Set([...emoji,...(faces?.keys()||[])])].map((g,i)=><button key={i} disabled={busy} onClick={()=>insertFromPicker(g)}>{rich(g,faces)}</button>)}</div></EmoteTray>}
   {completion&&<PackSuggestions completion={completion} active={active} choose={choose}/>}
   <div className="moonQuick">
    <button disabled={busy||!!cool} onClick={()=>action('chime')}>{cool?Math.floor(cool/60)+':'+String(cool%60).padStart(2,'0'):'Meow'}</button>
    {['hearts','flowers'].map(kind=><button className={'gift '+kind} aria-label={'Send '+kind} key={kind} disabled={busy||!!sentGift} onClick={()=>action('shower',kind)}>
      <GiftIcon kind={kind}/><span aria-live="polite">{sentGift===kind?'Sent':kind==='hearts'?'Hearts':'Flowers'}</span>
    </button>)}
   </div>
   <form onSubmit={submit}>
    <input type="file" hidden ref={picker} accept="image/*" onCancel={()=>{picking.current=false}} onChange={fileChosen}/>
    <button type="button" aria-label="Photo or GIF" disabled={busy} onClick={()=>{picking.current=true;picker.current.click()}}><ImagePlus size={21}/></button>
    <button type="button" aria-label="Emoji" disabled={busy} aria-pressed={board} onClick={()=>toggle(!board)}><Smile size={21}/></button>
    <textarea rows={1} maxLength={2000} ref={input} autoComplete="off" spellCheck={false} value={text} disabled={busy} placeholder={packsAvailable?"Message · / or : for emotes":"Write a message…"} title="/breathe to pause together · /request to open a request form" aria-label="Message"
     aria-autocomplete={packsAvailable?'list':undefined} aria-controls={completion?'moon-emote-list':undefined}
     aria-activedescendant={completion&&active>=0?'moon-emote-'+active:undefined}
     onKeyDown={suggestionKey} onSelect={e=>trackCaret(e.target)}
     onChange={e=>{
      // Some Android keyboards send insertLineBreak without an Enter key event.
      if(breathing&&!s.modifiedEnter&&!e.nativeEvent.isComposing&&e.nativeEvent.inputType==='insertLineBreak'){
       submit(e);return
      }
      dismissed.current=null;trackCaret(e.target,true)
      if(e.target.value.endsWith("'"))close();else change(e.target.value)
     }} onBlur={e=>{typing(false);if(!e.relatedTarget?.closest('.moonSuggestions'))setCaret(null)}}/>
    <button disabled={busy||(!text.trim()&&!image)} aria-label="Send message"><Send size={19}/></button>
   </form>
  </footer>
 </dialog>
}
