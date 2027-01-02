import React,{useEffect} from 'react'
import art from './skyArt.json'

export function GiftIcon({kind}){
 return <svg viewBox="0 0 100 100" width="22" height="22" aria-hidden="true">
  {art[kind==='flowers'?'bloom':'heart'].map(([fill,d],i)=><path key={i} fill={fill} d={d}/>)}
 </svg>
}

// Rasterize each cut-paper illustration once. Only the transparent surface
// moves, so a shower never changes layout, focus or the current draft.
function sprite(layers){
 const tile=document.createElement('canvas')
 tile.width=tile.height=200
 const c=tile.getContext('2d')
 c.scale(2,2)
 for(const [fill,d] of layers){c.fillStyle=fill;c.fill(new Path2D(d))}
 return tile
}
function play(kind){
 const canvas=document.createElement('canvas')
 canvas.className='giftSky'
 canvas.dataset.kind=kind
 canvas.setAttribute('aria-hidden','true')
 const reduced=matchMedia('(prefers-reduced-motion: reduce)').matches
 const flowers=kind==='flowers'
 const images=Object.fromEntries(Object.entries(art).map(([key,layers])=>[key,sprite(layers)]))
 const c=canvas.getContext('2d')
 const w=innerWidth,h=innerHeight,dpr=Math.min(devicePixelRatio,2,Math.sqrt(3000000/(w*h)))
 canvas.width=w*dpr;canvas.height=h*dpr
 c.scale(dpr,dpr)
 // Manual popovers share the top layer with Moonrise without making it inert.
 if(canvas.showPopover)canvas.popover='manual'
 const parent=canvas.showPopover?document.body:document.querySelector('dialog[open]')||document.body
 parent.append(canvas)
 canvas.showPopover?.()
 const size=Math.min(105,Math.max(51,Math.min(w,h)*.117))
 const count=reduced?9:Math.min(84,Math.max(38,Math.round(w*h/(size*size)*.45)))
 // Stagger rows of flowers before adding wind. Keep petals free to drift.
 const cols=Math.max(1,Math.round(Math.sqrt(count*w/h))),rows=Math.ceil(count/cols)
 const pieces=Array.from({length:count*2},(_,i)=>{
  const r=Math.random,small=i>=count,row=Math.floor(i/cols)
  const spaced=flowers&&!small
  const x=spaced?(i%cols+.25+(row%2)*.22+r()*.32)/cols:(i*.618034+r()*.055)%1
  const y=spaced?(row+.2+r()*.38)/rows:(i*.414214+r()*.09)%1
  const shape=small?(flowers&&i%3?'petal':'star'):flowers?'bloom':'heart'
  const delay=flowers?.95*x+.68*(1-y)+r()*.55:r()*1.9
  return {x,y,shape,delay,duration:2.7+r()*1.1,phase:r()*6.28,
   width:size*(.45+r()*.77)*(small?.36:1),spin:r()>.5?1:-1}
 })
 const start=performance.now()
 let frame,timeout
 function stop(){
  clearTimeout(timeout)
  cancelAnimationFrame(frame)
  document.removeEventListener('visibilitychange',stop)
  canvas.remove()
 }
 function draw(now){
  const t=(now-start)/1000
  if(t>(reduced?2.2:6)||!canvas.isConnected)return stop()
  c.clearRect(0,0,w,h)
  for(const p of pieces){
   const u=reduced?.4:(t-p.delay)/p.duration
   if(u<=0||u>=1)continue
   const wave=Math.sin(u*6.28+p.phase),drift=Math.sin(u*3.14)
   const star=p.shape==='star',bloom=p.shape==='bloom'
   const alpha=Math.min(1,u*7,(1-u)*4)
   let x=p.x*w,y=p.y*h,angle=0,scale=1,tilt=1
   if(!reduced){
    x+=wave*size*(bloom?.26:.55)*drift
    if(flowers){
     y+=size*(u*u*(bloom?1.35:3)-.45*drift)
     angle=p.spin*(u*(bloom?1.75:5)+wave*.21)
     scale=1-Math.exp(-13*u)*Math.cos(17*u)
     if(p.shape==='petal')tilt=.25+.75*Math.abs(Math.cos(u*9+p.phase))
    }else{
     y=h+size-u*(h+size*2)
     x+=(.5-p.x)*w*.62*(1-u)**4
     angle=.32*wave
     scale=1+.11*Math.sin(u*18+p.phase)
    }
    if(star)scale*=.68+.32*Math.sin(u*19+p.phase)
   }
   const s=p.width*scale
   c.save()
   c.globalAlpha=alpha*(star?.84:.96)
   c.translate(x,y);c.rotate(angle);c.scale(tilt,1)
   c.drawImage(images[p.shape],-s/2,-s/2,s,s)
   c.restore()
  }
  if(reduced)timeout=setTimeout(stop,2200)
  else frame=requestAnimationFrame(draw)
 }
 document.addEventListener('visibilitychange',stop)
 frame=requestAnimationFrame(draw)
 return stop
}
export function GiftSky({gift}){
 useEffect(()=>{
  if(!gift||Date.now()-gift.time>=14000)return
  const key='camp.gift.seen'
  try{
   if(localStorage.getItem(key)===gift.id)return
   localStorage.setItem(key,gift.id)
  }catch{}
  if(!document.hidden&&!document.querySelector('.moonBreathe[open]'))return play(gift.kind)
 },[gift])
 return null
}
