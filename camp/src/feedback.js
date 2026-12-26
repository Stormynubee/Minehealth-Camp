import './feedback.css'

// Let the original action happen immediately. Transient artwork survives route changes.
const quiet=matchMedia('(prefers-reduced-motion: reduce)')
const enabled=()=>!quiet.matches && document.documentElement.dataset.motion!=='false' && !!Element.prototype.animate
const buttons='button,a[href],summary,[role="button"],input[type="submit"],input[type="checkbox"]'
const pending=new Map()
const active=new Set()
const tones={water:['#ccfcff','#53dfef','#3c99ff'],clock:['#fff4a2','#ffb746','#ff6f52'],flame:['#fff7a4','#ffb542','#ff553e'],focus:['#fff2bd','#ffc455','#80fffa'],leaf:['#efffc9','#a6ed72','#53dbb3'],star:['#fff4be','#ffba52','#ffd980'],plain:['#d9eaff','#b6eb91','#8bf3cb']}
function motion(el,frames,ms,ease='cubic-bezier(.23,.7,.28,1)',delay=0){
 return el.animate(frames,{duration:ms,easing:ease,delay,fill:'backwards'})
}
function layer(anchor,kind,x,y,duration){
 const fx=document.createElement('div')
 fx.className='campFx';fx.dataset.effect=kind
 fx.setAttribute('aria-hidden','true')
 fx.style.left=x+'px';fx.style.top=y+'px'
 const host=anchor.closest('dialog[open]')||document.fullscreenElement||document.body
 host.append(fx)
 const drop=()=>{active.delete(fx);fx.remove()}
 active.add(fx);if(active.size>6){const oldest=active.values().next().value;oldest.remove();active.delete(oldest)}
 setTimeout(drop,duration+80)
 return fx
}
function sparks(fx,kind,undo=false){
 const palette=tones[kind]||tones.plain
 const count=kind==='plain'?5:kind==='flame'?10:8
 for(let i=0;i<count;i++){
  const dot=document.createElement('i'),frac=i/(count-1),angle=frac*2.6-1.3
  const radius=(kind==='plain'?14:23)+(i%3)*7
  const dx=Math.round(Math.sin(angle)*radius)
  const dy=Math.round(-Math.cos(angle)*radius-6)
  dot.style.background=palette[i%3]
  if(i%3===0)dot.className='pixelGlint'
  fx.append(dot)
  motion(dot,[
   {transform:'translate(0,0) scale(.35)',opacity:0},
   {transform:'translate('+dx*.52+'px,'+dy*.75+'px) scale(1)',opacity:1,offset:.29},
   {transform:'translate('+dx+'px,'+dy+'px) scale(.85)',opacity:.98,offset:.58},
   {transform:'translate('+Math.round(dx*1.3)+'px,'+(dy+(kind==='flame'?-18:19))+'px) scale(.2)',opacity:0}
  ],kind==='plain'?300:530,'linear',i%4*24)
 }
 if(undo)fx.style.transform='rotate(180deg)'
}
function water(bottle,undo){
 const fill=bottle.querySelector('.liquid'),rim=bottle.querySelector('.meniscus')
 if(!fill)return
 bottle.getAnimations({subtree:true}).forEach(a=>a.cancel())
 const travel=undo?[0,3,6,9,11]:[11,8,5,2,-.5,0]
 motion(fill,travel.map(n=>({transform:'translateY('+n+'px)'})),520,'steps(5,end)')
 motion(rim,travel.map((n,i)=>({transform:'translate('+(i%2?1:-1)+'px,'+n+'px)'})),520,'linear')
 motion(bottle,[{transform:'scale(1)'},{transform:'scale(1.13,.86)'},{transform:'translateY(-3px) scale(.94,1.12)'},{transform:'scale(1.04,.96)'},{transform:'none'}],460)
 bottle.querySelectorAll('.bubbleBit').forEach((b,i)=>motion(b,[{opacity:0,transform:'translateY(2px)'},{opacity:1},{opacity:0,transform:'translateY(-6px)'}],320,'steps(6,end)',140+i*55))
}
function react(el,event){
 if(!enabled()||!el?.isConnected||el.matches(':disabled,[aria-disabled=true]'))return
 const area=el.closest('[data-hydration]')
 const src=area?.querySelector('svg[data-item=water]')||el.querySelector('svg.item')
 const code=src?.dataset.item
 const kind=area?'water':el.dataset.feedback||code||(el.querySelector('.lucide-check,.lucide-plus')?'leaf':el.querySelector('.lucide-star')?'star':el.querySelector('.lucide-rotate-ccw')?'reset':'plain')
 const r=(src||el).getBoundingClientRect()
 if(!r.width)return
 let x=r.left+r.width/2,y=r.top+r.height/2
 if(!src&&event.detail&&event.clientX){x=event.clientX;y=event.clientY}
 const fx=layer(el,kind,x,y,760)
 const undo=el.dataset.pour==='out'
 const lift=kind==='clock'?'3deg':kind==='flame'?'-2deg':'0deg'
 motion(el,[{scale:el.clientWidth>200?'.985':'.94',rotate:lift},{scale:'1.018',rotate:'0deg'},{scale:'1',rotate:'0deg'}],245)
 const pulse=document.createElement('b')
 fx.append(pulse)
 pulse.style.borderColor=(tones[kind]||tones.plain)[1]
 motion(pulse,[{transform:'scale(.35)',opacity:.75},{transform:'scale(1.3)',opacity:0}],330)
 sparks(fx,kind,undo)
 if(area){water(src,undo);return}
 if(src){
  const copy=src.cloneNode(true)
  copy.style.cssText='position:absolute;left:'+(-r.width/2)+'px;top:'+(-r.height/2)+'px;width:'+r.width+'px;height:'+r.height+'px;pointer-events:none;margin:0'
  fx.append(copy)
  const series={
   clock:['scale(1)','rotate(-18deg) scale(1.17)','rotate(17deg) scale(1.22)','rotate(-14deg) scale(1.22)','rotate(12deg) scale(1.2)','rotate(-9deg) scale(1.18)','rotate(6deg)','rotate(0deg)'],
   focus:['rotate(0) scale(1)','translateY(-6px) rotate(-16deg) scale(1.12)','translateY(-8px) rotate(88deg) scale(1.15)','rotate(194deg) scale(1.07)','rotate(180deg) scale(1)'],
   flame:['scale(1)','scale(1.12,.78)','translateY(-7px) scale(.93,1.56) rotate(7deg)','scale(1.18,1.25) rotate(-7deg)','scale(.98,1.32)','scale(1)'],
   star:['scale(1)','rotate(23deg) scale(1.48)','rotate(-8deg) scale(1.15)','scale(1)']
  }
  const seq=series[kind]||['scale(1)','translateY(-6px) rotate(-9deg) scale(1.2)','rotate(6deg) scale(1.03)','scale(1)']
  motion(copy,seq.map((transform,i)=>({transform,opacity:i===seq.length-1?0:1,filter:i===1?'brightness(1.4)':'brightness(1)'})),kind==='clock'?520:580,'linear')
  if(kind==='focus'||kind==='clock')for(let i=0;i<4;i++){
   const pix=document.createElement('i');fx.append(pix);pix.style.background='#ffdd72'
   const side=i%2?-1:1,ring=kind==='clock'
   motion(pix,[{opacity:0,transform:ring?'translate('+side*16+'px,-14px)':'translateY(-5px)'},{opacity:1},{opacity:0,transform:ring?'translate('+side*31+'px,-25px) scale(1.4)':'translateY(11px)'}],210,'steps(6,end)',ring?60*i:280+51*i)
  }
 }else{
  const icon=el.querySelector('svg,i')
  if(icon){
   const seq=kind==='clock'?[0,18,-18,12,-12,0].map(n=>({transform:'rotate('+n+'deg)'})):kind==='focus'||kind==='reset'?[0,-190,-360].map(n=>({transform:'rotate('+n+'deg)'})):[{transform:'none'},{transform:'scale(1.28)'},{transform:'none'}]
   motion(icon,seq,345)
  }
 }
}
document.addEventListener('click',e=>{
 if(e.button>0||!(e.target instanceof Element))return
 const el=e.target.closest?.(buttons)
 if(!el||el.tagName==='LABEL'&&el.querySelector('input'))return
 react(el,e)
},true)
document.addEventListener('pointerdown',e=>{
 const el=e.target.closest?.('button,a[href],summary,[role="button"]')
 if(!enabled()||e.button!==0||!el||el.matches(':disabled,[aria-disabled=true]'))return
 pending.get(e.pointerId)?.cancel()
 const a=motion(el,[{scale:'1'},{scale:el.clientWidth>200?'.99':'.96'}],95)
 pending.set(e.pointerId,a)
},true)
function release(e){pending.get(e.pointerId)?.cancel();pending.delete(e.pointerId)}
for(const e of ['pointerup','pointercancel'])document.addEventListener(e,release,true)
window.addEventListener('blur',()=>{pending.forEach(a=>a.cancel());pending.clear()})
