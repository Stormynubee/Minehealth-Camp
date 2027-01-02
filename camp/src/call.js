// Self contained for the isolated WebView2 window and Android's web bundle.
const token=()=>Array.from(crypto.getRandomValues(new Uint8Array(16)),n=>n.toString(16).padStart(2,'0')).join('')
const icons={
 devices:'M3 7h4m4 0h10M3 17h10m4 0h4 M7 5h4v4H7z M13 15h4v4h-4z',
 mic:'M9 5a3 3 0 0 1 6 0v7a3 3 0 0 1-6 0Z M5 11v1a7 7 0 0 0 14 0v-1 M12 19v3',
 audio:'M3 15v-3a9 9 0 0 1 18 0v3 M3 14h4v7H5a2 2 0 0 1-2-2Z M21 14h-4v7h2a2 2 0 0 0 2-2Z',
 camera:'M3 5h11a1 1 0 0 1 1 1v12H3Z M15 10l6-4v12l-6-4Z',
 end:'M3 16c-3-1-1-6 1-7q8-4 16 0c2 1 4 6 1 7l-4-1-1-3q-4-1-8 0l-1 3Z',
 answer:'M5 3h4l1 5-2 2q2 4 6 6l2-2 5 1v4q0 2-3 2C10 20 4 14 3 6q0-3 2-3Z',
 small:'M5 9l7 7 7-7'
}
const icon=(name,off=false)=>'<svg viewBox="0 0 24 24" aria-hidden="true"><path d="'+icons[name]+(off?' M2 2L22 22':'')+'"/></svg>'
const css=`
:host{display:block;height:100%;color:#faf7ff;font:500 14px/1.35 "Segoe UI",system-ui,sans-serif;color-scheme:dark}
*{box-sizing:border-box} [hidden]{display:none!important}
main{position:relative;isolation:isolate;height:100%;overflow:hidden;background:radial-gradient(ellipse at 62% 38%,#503662,#292443 45%,#15172a 85%);display:grid;grid-template-rows:auto 1fr auto}
main:before{content:"";position:absolute;inset:0;z-index:-2;background:radial-gradient(circle,#fff6df 0 1px,transparent 1.5px) 18px 4px/131px 157px,radial-gradient(circle,#c7c2ff 0 1px,transparent 1.5px) 0 0/233px 191px;opacity:.34}
header{display:flex;align-items:center;gap:10px;padding:16px 20px;background:linear-gradient(#101120ba,transparent);z-index:2}
header b{display:block;font-size:15px}small{font-size:12px;color:#e0dcfa}.dot{width:9px;height:9px;background:#ffcf8d;border-radius:50%;box-shadow:0 0 10px #ffce9960}
.live .dot{background:#87ebcd}.stats{margin-left:auto;font-variant-numeric:tabular-nums}
section{min-height:0;align-self:center;text-align:center;padding:0 16px}
.moon{position:relative;margin:auto;width:clamp(62px,22vh,146px);aspect-ratio:1;border-radius:50%;background:linear-gradient(145deg,#fff8d3,#efac86);box-shadow:0 0 0 12px #ffe9c210,0 0 0 27px #ffd4cb09,0 0 72px #ffc39b50}
.moon:before{content:"";position:absolute;inset:3% -5% 18% 24%;border-radius:50%;background:#45305a}
.moon:after{content:"✦";position:absolute;right:2%;top:19%;font-size:clamp(35px,10vh,75px);color:#ffe5ae}
@media(prefers-reduced-motion:no-preference){.moon{animation:float 4s ease-in-out infinite alternate}@keyframes float{to{transform:translateY(-6px)}}}
h1{font:400 clamp(25px,5.2vh,44px)/1.1 Georgia,serif;margin:32px 0 9px}p{margin:0;color:#e1daef}
main{grid-template-columns:3% minmax(0,1fr) 3%}
header,section,footer{grid-column:1/-1}
.bounds{position:absolute;grid-area:2/2/3/3;inset:0;pointer-events:none}
button.tile{position:absolute;display:block;overflow:hidden;padding:0;background:#111326;user-select:none;-webkit-tap-highlight-color:transparent}
.tile video{display:block;width:100%;height:100%;object-fit:contain;pointer-events:none}
.self{transform:scaleX(-1)}
.tile.hero{inset:0;width:100%;height:100%;z-index:-1;cursor:zoom-in}
.tile.hero.focused{cursor:zoom-out}
.partner.focused video,.preview video{object-fit:cover}
.tile.preview{grid-area:2/2/3/3;z-index:1;top:var(--py,100%);left:var(--px,100%);transform:translate(calc(-1 * var(--px,100%)),calc(-1 * var(--py,100%)));width:clamp(100px,25%,200px);height:auto;aspect-ratio:var(--ratio,16/9);max-height:min(32vh,100%);border-radius:17px;border:2px solid #ffffff70;box-shadow:0 6px 24px #0006;touch-action:none;cursor:grab}
.preview:active{cursor:grabbing}
.tile:focus-visible{outline:3px solid #99ffe1;outline-offset:-4px}
.tile span{display:none}
.preview span{position:absolute;bottom:6px;left:6px;display:flex;align-items:center;gap:5px;padding:3px 7px;border-radius:20px;background:#101120bd;font-size:11px;pointer-events:none}
.preview span:after{content:'↗';font-size:12px}
button.restore{display:block;margin:0 auto 8px;font-size:12px;padding:8px 14px;border-radius:22px;background:#18172dd9;border:1px solid #ffffff42}
@media(prefers-reduced-motion:no-preference){.hero video{animation:openView .2s ease-out}.preview video{animation:smallView .2s ease-out}
@keyframes openView{from{scale:.96;opacity:.7}}@keyframes smallView{from{scale:1.08;opacity:.75}}}
footer{padding:18px 8px 22px;background:linear-gradient(transparent,#0d0e1ad9);text-align:center}
nav{display:flex;gap:clamp(6px,2vw,18px);justify-content:center}
button{display:inline-flex;flex-direction:column;align-items:center;gap:5px;min-width:61px;border:none;background:none;color:#fff;font:600 12px/1.3 "Segoe UI",system-ui;cursor:pointer;padding:2px;touch-action:manipulation}
svg{width:49px;height:49px;background:#393b54;border-radius:50%;padding:13px;fill:none;stroke:currentColor;stroke-width:1.9;stroke-linecap:round;stroke-linejoin:round}
button:hover svg{filter:brightness(1.22)}button:active svg{transform:scale(.94)}
button[aria-pressed=true] svg{background:#ffe6e7;color:#942747}
.end svg,.decline svg{background:#d74460}.answer svg{background:#8ee3c7;color:#153038}
.min{min-width:40px}.min svg{width:40px;height:40px;padding:9px}
.hint{display:block;margin:0 auto 12px;max-width:92%;color:#ffe3bd}
.showing section{visibility:hidden}.showing .hint{background:#141426d9;padding:5px 12px;border-radius:15px;width:fit-content}
.play{background:#353750;border-radius:20px;padding:10px 18px;margin:0 auto 10px}
@media(max-height:460px){header{padding:6px 14px}footer{padding:7px}h1{margin:12px 0 4px}.moon{width:52px}svg{width:43px;height:43px;padding:10px}.hint{margin-bottom:4px}}
.devices{flex-direction:row;align-items:center;min-width:40px;padding:0 12px 0 0;background:#393b54;border-radius:22px;gap:0}
.devices svg{width:40px;height:40px;padding:9px}
.devices[aria-expanded=true],.devices[aria-expanded=true] svg{background:#a9f3df;color:#153038}
.inputs{position:absolute;z-index:3;right:14px;top:76px;max-height:calc(100% - 196px);overflow:auto;width:min(342px,100% - 28px);padding:16px;background:#26253c;border:1px solid #ffffff26;border-radius:22px;box-shadow:0 14px 46px #09081985}
.inputs div{display:flex;align-items:center;justify-content:space-between;font-size:16px}
.inputs button{color:#a9f3df;padding:9px;background:#334049;border-radius:18px}
.inputs label{display:block;margin-top:12px;color:#dad4ed;font-size:13px}
.inputs select{display:block;width:100%;height:44px;border-radius:12px;background:#16172a;color:white;border:1px solid #ffffff36;padding:0 10px;margin-top:5px;text-overflow:ellipsis;font:14px system-ui}
.inputs small:not(:empty){display:block;color:#ffe4b7;margin-top:10px}
@media(max-width:460px){header{padding:10px;gap:6px}.devices{padding:0}.devices span{display:none}.stats{max-width:84px;text-align:right}.inputs{top:66px}}
@media(max-height:460px){.inputs{top:8px;max-height:calc(100% - 100px)}}
@media(max-height:335px){.moon{display:none}h1{margin:0}}
`
export function mountCall(root,{start,send,close,minimize,active=()=>{},label=()=>{}}){
 const shadow=root.shadowRoot||root.attachShadow({mode:'open'})
 shadow.innerHTML=`<style>${css}</style><main>
 <header><i class="dot"></i><div><b>Moonrise</b><small class="state" role="status"></small></div>
 <small class="stats"></small>
 <button class="devices" aria-label="Devices" title="Devices" aria-controls="inputs" aria-expanded="false" hidden>${icon('devices')}<span>Devices</span></button><button class="min" aria-label="Minimize call">${icon('small')}</button></header>
 <aside class="inputs" id="inputs" aria-label="Call devices" hidden>
 <div><b>Call devices</b><button class="done">Done</button></div>
 <label>Microphone<select class="microphones"></select></label>
 <label>Camera<select class="cameras"></select></label>
 <small role="status"></small></aside>
 <div class="bounds"></div>
 <button class="tile partner" hidden><video class="remote" autoplay playsinline></video><span>Partner</span></button><audio autoplay></audio>
 <section><div class="moon"></div><h1></h1><p></p></section>
 <button class="tile mine" hidden><video class="self" autoplay playsinline muted></video><span>You</span></button>
 <footer><small class="hint" role="status" hidden></small><button class="play" hidden>Play audio</button>
 <button class="restore" hidden>Restore layout</button>
 <nav>${['mic','audio','camera','answer','decline','end'].map(k=>'<button class="'+k+'" hidden></button>').join('')}</nav></footer>
 </main>`
 const get=s=>shadow.querySelector(s)
 const local=get('.self'),remote=get('.remote'),audio=get('audio')
 local.muted=remote.muted=true
 const caller=start!=='incoming',me=token(),created=Date.now()
 let id=caller?token():'',peer='',video=start==='video',phase=caller?'starting':'waiting'
 let pc,stream,channel,micSender,cameraSender,readyAt=0,downAt=0,lastRing=0,lastRetry=0,stats='',remoteMuted=false,remoteDeaf=false,remoteCamera=false
 let muted=false,deaf=false,busy=false,finished=false,disposed=false,timer,closeTimer,ringTone,ringTimer
 let serial=Promise.resolve(),sequence=0,revision=0,remoteRevision=0
 const pending=new Map(),seen=new Set(),candidates=[]
 const rtc={iceServers:[{urls:['stun:stun.cloudflare.com:3478','stun:stun.l.google.com:19302']}],bundlePolicy:'max-bundle'}
 function message(type,fields={},to=peer){
  if(id&&!disposed)send({type,id,from:me,to,...fields})
 }
 function reliable(type,fields){
  const seq=++sequence
  pending.set(seq,{type,fields:{...fields,seq},at:Date.now(),tries:0})
  message(type,{...fields,seq})
 }
 function control(key,name,caption,off){
  const button=get('.'+key)
  button.hidden=!name
  if(!name)return
  if(button.getAttribute('aria-label')!==name){
   button.setAttribute('aria-label',name)
   button.title=name
   if(off!==undefined)button.setAttribute('aria-pressed',String(off))
   button.innerHTML=icon(key==='decline'?'end':key,off)+caption
  }
 }
 function hint(text=''){get('.hint').textContent=text;get('.hint').hidden=!text}
 function camera(){return stream?.getVideoTracks().find(t=>t.readyState==='live')}
 // Layout is local to this call. Keep both video elements attached to their
 // original tracks so a swap never renegotiates or interrupts playback.
 const stage=get('main'),mine=get('.mine'),theirs=get('.partner'),restore=get('.restore')
 let focus='',x=1,y=1
 function position(left,top){
  x=Math.max(0,Math.min(1,left));y=Math.max(0,Math.min(1,top))
  stage.style.setProperty('--px',x*100+'%')
  stage.style.setProperty('--py',y*100+'%')
 }
 function resetLayout(){
  focus='';position(1,1);show()
 }
 restore.onclick=resetLayout
 function layout(on,showRemote,live){
  if(!live||(!on&&focus==='mine')||(!showRemote&&focus==='partner'))focus=''
  const enlarged=focus==='mine'
  stage.classList.toggle('showing',showRemote||enlarged)
  function tile(el,visible,preview,action){
   el.hidden=!visible
   el.classList.toggle('preview',preview)
   el.classList.toggle('hero',!preview)
   el.classList.toggle('focused',!preview&&!!focus)
   el.disabled=!live
   el.setAttribute('aria-label',action)
   el.title=action+(preview?' · Drag to move':'')
  }
  tile(mine,on&&focus!=='partner',!enlarged,enlarged?'Shrink my video':'Enlarge my video')
  tile(theirs,showRemote,enlarged,focus==='partner'?'Fit partner video':'Enlarge partner video')
  restore.hidden=!focus&&(!on||x===1&&y===1)
 }
 for(const tile of [mine,theirs]){
  const feed=tile.querySelector('video')
  feed.onresize=()=>{
   if(feed.videoWidth)tile.style.setProperty('--ratio',feed.videoWidth+' / '+feed.videoHeight)
  }
  let drag,moved=false
  tile.onclick=e=>{
   if(e.detail&&moved){moved=false;return}
   if(focus){resetLayout();return}
   focus=tile===mine?'mine':'partner'
   show()
  }
  tile.onpointerdown=e=>{
   if(!e.isPrimary||e.button!==0)return
   moved=false
   if(!tile.classList.contains('preview'))return
   const area=get('.bounds').getBoundingClientRect(),box=tile.getBoundingClientRect()
   drag={id:e.pointerId,left:e.clientX,top:e.clientY,x,y,w:area.width-box.width,h:area.height-box.height}
   tile.setPointerCapture(e.pointerId)
  }
  tile.onpointermove=e=>{
   if(!drag||e.pointerId!==drag.id||!tile.classList.contains('preview'))return
   const dx=e.clientX-drag.left,dy=e.clientY-drag.top
   if(!moved&&Math.hypot(dx,dy)<6)return
   moved=true
   position(drag.w>0?drag.x+dx/drag.w:x,drag.h>0?drag.y+dy/drag.h:y)
  }
  tile.onlostpointercapture=()=>{
   if(drag&&moved&&!finished)show()
   drag=null
  }
 }
 function show(){
  if(disposed)return
  const incoming=phase==='incoming',live=phase==='live',on=!!camera(),mode=video?'Video call':'Voice call'
  const state={starting:'Checking permissions…',waiting:'Connecting…',incoming:'Incoming '+mode.toLowerCase(),ringing:'Ringing…',joining:'Connecting…',live:mode,reconnecting:'Reconnecting…',ended:'Call ended'}[phase]
  const showRemote=live&&remoteCamera&&remote.srcObject?.getVideoTracks().some(track=>!track.muted)
  get('main').classList.toggle('live',live)
  layout(on,!!showRemote,live)
  get('.state').textContent=state
  label(state,muted||deaf)
  get('h1').textContent=incoming?'Your partner is calling':live?'Together':state
  const detail=remoteDeaf?'Partner deafened':remoteMuted?'Partner muted':video&&!remoteCamera?'Partner’s camera is off':'Connected with your partner'
  get('p').textContent=incoming?(video?'Answer with microphone and camera':'Answer with microphone only'):live?detail:phase==='ringing'?'Waiting for your partner to answer':phase==='ended'?'':mode
  get('header b').textContent=showRemote&&(remoteMuted||remoteDeaf)?detail:'Moonrise'
  get('.devices').hidden=!stream||finished
  get('.min').hidden=!minimize||incoming||finished
  control('answer',incoming&&'Answer','Answer')
  control('decline',incoming&&'Decline','Decline')
  control('end',!incoming&&(finished?'Close':'End call'),finished?'Close':'End')
  control('mic',stream&&!finished&&(muted?'Unmute microphone':'Mute microphone'),muted?'Unmute':'Mute',muted)
  get('.mic').disabled=deaf
  control('audio',stream&&!finished&&(deaf?'Undeafen':'Deafen'),deaf?'Listen':'Deafen',deaf)
  control('camera',video&&stream&&!finished&&(on?'Turn camera off':'Turn camera on'),on?'Cam off':'Cam on',!on)
 }
 function silence(){
  clearInterval(ringTimer)
  if(ringTone){ringTone.close().catch(()=>{});ringTone=null}
 }
 function chime(){
  try{
   ringTone=new AudioContext()
   function pulse(){
    const t=ringTone.currentTime,o=ringTone.createOscillator(),v=ringTone.createGain()
    o.frequency.value=590;v.gain.value=0;v.gain.linearRampToValueAtTime(.032,t+.08)
    v.gain.exponentialRampToValueAtTime(.0001,t+.85)
    o.connect(v).connect(ringTone.destination);o.start(t);o.stop(t+.9)
   }
   pulse();ringTimer=setInterval(pulse,3200)
  }catch{}
 }
 function finish(reason='',notify=true){
  if(finished)return
  const decline=phase==='incoming'
  finished=true
  navigator.mediaDevices?.removeEventListener('devicechange',refreshDevices)
  panel.hidden=true
  pendingTrack?.stop()
  if(notify&&id){
   try{if(channel?.readyState==='open')channel.send('bye')}catch{}
   message(decline?'decline':'bye')
  }
  silence();clearInterval(timer);pending.clear()
  stream?.getTracks().forEach(t=>t.stop())
  pc?.close();active(false,false)
  local.srcObject=remote.srcObject=audio.srcObject=null
  phase='ended';get('.stats').textContent='';get('.play').hidden=true
  if(reason){hint(reason);show();closeTimer=setTimeout(close,5000)}
  else close()
 }
 function setMedia(){
  if(!stream||finished)return
  for(const track of stream.getAudioTracks())track.enabled=!muted&&!deaf
  if(pendingTrack?.kind==='audio')pendingTrack.enabled=!muted&&!deaf
  audio.muted=deaf
  const status={muted:muted||deaf,deaf,camera:!!camera()}
  if(channel?.readyState==='open')channel.send(JSON.stringify(status))
  else if(peer)message('status',status)
  show()
 }
 function partner(status){
  remoteMuted=status.muted===true;remoteDeaf=status.deaf===true;remoteCamera=status.camera===true;show()
 }
 const micOptions={echoCancellation:true,noiseSuppression:true,autoGainControl:true}
 const constraints={width:{ideal:1280},height:{ideal:720},frameRate:{ideal:24,max:30},facingMode:'user'}
 async function capture(){
  phase='starting';silence();show()
  active(true,video)
  try{
   const media=await navigator.mediaDevices.getUserMedia({audio:micOptions,video:video?constraints:false})
   if(finished){media.getTracks().forEach(t=>t.stop());return}
   stream=media
   watchMic(stream.getAudioTracks()[0])
   cameraId=camera()?.getSettings().deviceId||''
   cameras.parentElement.hidden=!video
   navigator.mediaDevices.addEventListener('devicechange',refreshDevices)
   local.srcObject=stream
   if(camera())camera().onended=setMedia
   phase=caller?'ringing':'joining'
   if(caller)ring()
   else reliable('accept',{})
   setMedia()
  }catch{
   finish(video?'Allow camera and microphone access or try a voice call.':'Allow microphone access and check your input device.')
  }
 }
 function ring(){lastRing=Date.now();message('ring',{video},'')}
 function data(ch){
  channel=ch
  ch.onopen=setMedia
  if(ch.readyState==='open')setMedia()
  ch.onmessage=e=>{
   if(e.data==='bye')return finish('',false)
   try{partner(JSON.parse(e.data))}catch{}
  }
 }
 function play(){audio.play().then(()=>get('.play').hidden=true).catch(()=>{if(!finished)get('.play').hidden=false})}
 function connect(){
  pc=new RTCPeerConnection(rtc)
  if(caller)data(pc.createDataChannel('controls'))
  else pc.ondatachannel=e=>data(e.channel)
  pc.onicecandidate=e=>{if(e.candidate&&!finished)reliable('ice',{candidate:e.candidate.toJSON(),revision})}
  pc.ontrack=e=>{
   const t=e.track
   if(t.kind==='video'){
    remote.srcObject=new MediaStream([t]);t.onmute=t.onunmute=show;show()
   }else{audio.srcObject=new MediaStream([t]);play()}
  }
  pc.onconnectionstatechange=()=>{
   if(finished)return
   if(pc.connectionState==='connected'){
    readyAt||=Date.now();downAt=0;phase='live';pending.clear();hint();setMedia()
   }else if(['disconnected','failed'].includes(pc.connectionState)){
    downAt||=Date.now();phase='reconnecting';show()
   }
  }
  for(const t of stream.getTracks()){
   const sender=pc.addTrack(t,stream)
   if(t.kind==='video')cameraSender=sender
    else micSender=sender
  }
  if(video&&!cameraSender)cameraSender=pc.addTransceiver('video',{direction:'sendrecv'}).sender
  phase='joining';show()
 }
 async function offer(){
  if(!pc)connect()
  revision++
  const desc=await pc.createOffer({iceRestart:revision>1})
  await pc.setLocalDescription(desc)
  if(!finished)reliable('offer',{sdp:desc.sdp,revision})
 }
 async function handle(p){
  if(finished||!p)return
  if(p.type==='error'){
   if(!pc&&!peer&&caller)return finish('Room is offline. Reconnect and try again.',false)
   return
  }
  if(p.type==='relay'&&p.id===id){
   rtc.iceServers=[rtc.iceServers[0],...p.servers]
   if(pc)pc.setConfiguration(rtc)
   return
  }
  if(p.type==='ring'){
   if(!id||p.id===id)lastRing=Date.now()
   if(!id&&!caller){
    id=p.id;peer=p.from;video=p.video;phase='incoming';show();chime()
   }else if(id!==p.id)send({type:'decline',id:p.id,from:me,to:p.from})
   return
  }
  if(p.id!==id||p.from===me)return
  if(peer&&p.from!==peer){
   if(caller&&p.type==='accept'&&p.to===me)message('chosen',{winner:peer},'')
   return
  }
  if(p.type==='chosen'&&!caller){
   if(p.winner!==me)finish('',false)
   return
  }
  if(p.to&&p.to!==me)return
  if(p.type==='bye'||p.type==='decline')return finish('',false)
  if(p.type==='ack'){pending.delete(p.seq);return}
  if(p.type==='accept'&&caller&&phase==='ringing'){
   peer=p.from
   message('chosen',{winner:peer},'')
  }
  if(!peer||peer!==p.from||!stream)return
  if(p.seq){
   message('ack',{seq:p.seq})
   if(seen.has(p.seq))return
   seen.add(p.seq)
  }
  if(p.type==='accept'&&caller&&!pc)return offer()
  if(p.type==='status'){partner(p);return}
  if(p.type==='restart'&&caller&&pc&&pc.signalingState==='stable'&&Date.now()-lastRetry>6500){
   lastRetry=Date.now()
   return offer()
  }
  if(p.type==='ice'){
   if(!pc?.remoteDescription||p.revision!==remoteRevision){
    if(p.revision>=revision&&candidates.length<64)candidates.push(p)
   }else await pc.addIceCandidate(p.candidate).catch(()=>{})
   return
  }
  if(p.type==='offer'&&!caller&&p.revision>revision){
   revision=p.revision
   if(!pc)connect()
  }else if(p.type!=='answer'||!caller||!pc||p.revision!==revision||pc.signalingState!=='have-local-offer')return
  await pc.setRemoteDescription({type:p.type,sdp:p.sdp})
  remoteRevision=revision
  for(const item of candidates.splice(0))if(item.revision===revision)await pc.addIceCandidate(item.candidate).catch(()=>{})
  if(p.type==='offer'){
   const answer=await pc.createAnswer()
   await pc.setLocalDescription(answer)
   if(!finished)reliable('answer',{sdp:answer.sdp,revision})
  }
 }
 function receive(p){
  serial=serial.then(()=>handle(p)).catch(()=>{if(!finished)finish('Unable to connect. Check your network and try again.')})
 }
 async function quality(){
  try{
   const report=await pc.getStats()
   for(const item of report.values())if(item.type==='transport'){
    const pair=report.get(item.selectedCandidatePairId)
    if(pair?.currentRoundTripTime!==undefined){
     const relay=[pair.localCandidateId,pair.remoteCandidateId].some(k=>report.get(k)?.candidateType==='relay')
     stats=(relay?'Relay':'Direct')+' · '+Math.round(pair.currentRoundTripTime*1000)+' ms'
    }
   }
  }catch{}
 }
 let measured=0
 function tick(){
  const now=Date.now()
  if(!readyAt&&now-created>45000)return finish(pc?'Network blocked the call. Try another network.':'No answer.')
  if((!id&&now-created>6000)||(phase==='incoming'&&now-lastRing>8000))return finish('',false)
  if(phase==='ringing'&&now-lastRing>1800)ring()
  if(downAt&&now-downAt>25000)return finish('Connection lost.')
  if(downAt&&now-downAt>2200&&now-lastRetry>6500){
   lastRetry=now
   if(caller&&pc.signalingState==='stable')serial=serial.then(offer).catch(()=>finish('Connection lost.'))
   else if(!caller)message('restart')
  }
  for(const [seq,item] of pending)if(now-item.at>1200){
   if(item.tries++>=8){pending.delete(seq);continue}
   item.at=now;message(item.type,item.fields)
  }
  if(readyAt){
   if(now-measured>=3000){measured=now;quality()}
   const seconds=Math.floor((now-readyAt)/1000)
   get('.stats').textContent=[stats,Math.floor(seconds/60)+':'+String(seconds%60).padStart(2,'0')].filter(Boolean).join(' · ')
  }
 }
 get('.min').onclick=minimize
 get('.play').onclick=play
 get('.answer').onclick=()=>{if(phase==='incoming')capture()}
 get('.decline').onclick=()=>finish()
 get('.end').onclick=()=>finished?close():finish()
 get('.mic').onclick=()=>{muted=!muted;setMedia()}
 get('.audio').onclick=()=>{deaf=!deaf;setMedia()}
 const panel=get('.inputs'),devices=get('.devices'),microphones=get('.microphones'),cameras=get('.cameras')
 const note=get('.inputs small'),mediaDevices=navigator.mediaDevices
 let cameraId='',pendingTrack,listing=0
 function watchMic(track){
  track.onended=()=>{
   if(finished||track!==stream.getAudioTracks()[0])return
   muted=true
   hint('Microphone disconnected. Choose another in Devices, then unmute.')
   setMedia();refreshDevices()
  }
 }
 async function refreshDevices(){
  if(panel.hidden||finished||busy)return
  const request=++listing
  try{
   const list=await mediaDevices.enumerateDevices()
   if(request!==listing||finished||busy||panel.hidden)return
   function fill(select,kind,current,name){
    const inputs=list.filter(d=>d.kind===kind&&d.deviceId)
    select.replaceChildren(...inputs.map((d,i)=>new Option(d.label||name+' '+(i+1),d.deviceId)))
    if(!inputs.some(d=>d.deviceId===current)){
     const placeholder=new Option(inputs.length?'Choose '+name.toLowerCase():'None available','')
     placeholder.disabled=true
     select.prepend(placeholder)
     current=''
    }
    select.value=current
    select.disabled=!inputs.length
   }
   const mic=stream.getAudioTracks()[0]
   fill(microphones,'audioinput',mic?.readyState==='live'?mic.getSettings().deviceId:'','Microphone')
   if(video)fill(cameras,'videoinput',cameraId,'Camera')
  }catch{if(!finished)note.textContent='Could not list devices. Check device permissions.'}
 }
 function toggleDevices(open){
  panel.hidden=!open
  devices.setAttribute('aria-expanded',String(open))
  if(open){
   note.textContent=video&&!camera()?'Your selection applies when you turn the camera on.':''
   refreshDevices();get('.done').focus()
  }else devices.focus()
 }
 devices.onclick=()=>toggleDevices(panel.hidden)
 get('.done').onclick=()=>toggleDevices(false)
 root.onkeydown=e=>{
  if(e.key!=='Escape')return
  if(!panel.hidden){e.preventDefault();toggleDevices(false)}
  else if(!restore.hidden){e.preventDefault();resetLayout()}
 }
 async function switchInput(kind,deviceId){
  if(busy||finished)return
  const visual=kind==='video'
  const old=visual?camera():stream.getAudioTracks()[0]
  busy=true;listing++
  microphones.disabled=cameras.disabled=get('.camera').disabled=true
  note.textContent='Switching…'
  let next
  try{
   if(visual&&deviceId===null){
    old?.stop()
    if(old)stream.removeTrack(old)
    if(cameraSender)await cameraSender.replaceTrack(null)
   }else{
    const options={...(visual?constraints:micOptions)}
    if(deviceId)options.deviceId={exact:deviceId}
    const acquire=()=>mediaDevices.getUserMedia({[kind]:options})
    let media
    try{media=await acquire()}catch(error){
     // Some phone cameras cannot be opened while a different lens is active.
     if(finished||!visual||!old||error.name!=='NotReadableError')throw error
     old.stop()
     media=await acquire()
    }
    next=media.getTracks()[0]
    if(finished){next.stop();return}
    pendingTrack=next
    if(!visual)next.enabled=!muted&&!deaf
    const sender=visual?cameraSender:micSender
    if(sender)await sender.replaceTrack(next)
    if(finished){next.stop();return}
    if(old){old.onended=null;old.stop();stream.removeTrack(old)}
    stream.addTrack(next)
    if(visual){
     cameraId=next.getSettings().deviceId||deviceId
     next.onended=setMedia
    }else watchMic(next)
   }
   if(visual)local.srcObject=stream
   note.textContent='';hint()
  }catch{
   next?.stop()
   if(!finished){
    const error=visual?'Camera unavailable. Try another camera.':'Microphone unavailable. Try another microphone.'
    note.textContent=error;hint(error)
   }
  }finally{
   pendingTrack=null;busy=false
   if(!finished){get('.camera').disabled=false;setMedia();refreshDevices()}
  }
 }
 microphones.onchange=()=>switchInput('audio',microphones.value)
 cameras.onchange=()=>{
  if(camera())switchInput('video',cameras.value)
  else{
   cameraId=cameras.value
   note.textContent='Camera stays off until you turn it on.'
  }
 }
 get('.camera').onclick=()=>switchInput('video',camera()?null:cameraId)
 show()
 timer=setInterval(tick,400)
 if(caller)capture()
 return {receive,dispose(){
  if(!finished){close=()=>{};finish()}
  disposed=true;root.onkeydown=null;clearTimeout(closeTimer);shadow.replaceChildren()
 }}
}
