import React,{useState,useEffect,useRef} from 'react'
import {get,time,put} from './store'
import {X,Check,Palette,SlidersHorizontal} from 'lucide-react'
import Item from './Items'
import {SkyXP,LinkState} from './Expedition'
import {Away,device} from './Passport'
import {locationOf} from './travel'
export const biomes=['spring','panorama','lodge','lake']
const labels=['Cherry valley','Sunset falls','Moonlit cabin','Stillwater Lake']
export function theme(){return get('local/look',{world:'auto',accent:'lime',motion:true})}
export function world(){
 const w=theme().world
 if(w!=='auto')return w
 let t=time()
 return t>='06:00'&&t<'17:00'?'spring':t>='17:00'&&t<'21:00'?'panorama':'lodge'
}
export function Pet({pose=0,visitor=false,coat=get('config/coat',0),name='Pat Miso'}){
 const [pet,set]=useState(''),ref=useRef(),last=useRef(-Infinity)
 function pat(){
  const now=performance.now(),grumpy=now-last.current<600
  last.current=now
  set(grumpy?'grumpy':'patted')
  clearTimeout(ref.current)
  ref.current=setTimeout(()=>set(''),grumpy?2350:3000)
 }
 useEffect(()=>()=>clearTimeout(ref.current),[])
 if(!locationOf(device).here)return <Away/>
 const watching=visitor&&!pet&&pose===0
 return <button className={'cat '+(watching?'watching':pet)} aria-label={name} title="Pat once for hearts · tap twice for a grumpy face" onClick={pat}>
 <span className="sprite" style={{backgroundImage:'url(cat'+coat+'.png)',backgroundPositionY:((pet==='grumpy'?0:pet?4:pose)*12.5)+'%'}}/>
 {watching&&<svg className="visitor" aria-hidden="true" viewBox="0 0 18 16" shapeRendering="crispEdges">
 <g className="wings" stroke="#352338" strokeWidth="1.5">
 <path fill="#52dfd0" d="M9 7 5 3H1v5l4 3h8l4-3V3h-4Z"/>
 <path fill="#388bbd" d="M9 10 4 9v5h3l2-2 2 2h3V9Z"/>
 <path stroke="#fff7be" d="M3 5h2m8 0h2"/>
 </g>
 <path stroke="#352338" strokeWidth="2" d="M9 12V6l-3-4m3 4 3-4"/>
 <path stroke="#ffc342" d="M9 7v4M5 1h2m4 0h2"/>
 </svg>}
 {pet==='grumpy'&&<svg className="temper" aria-hidden="true" viewBox="0 0 76 60" shapeRendering="crispEdges">
 <path stroke="#412138" strokeWidth="2.5" d="M21 19l8 3m12 0 8-3"/>
 <path stroke="#fff1c8" strokeWidth="4" fill="none" d="M55 3q0 5-5 5m10-5q0 5 5 5m-10 7q0-5-5-5m10 5q0-5 5-5"/>
 <path stroke="#f9494c" strokeWidth="2" fill="none" d="M55 3q0 5-5 5m10-5q0 5 5 5m-10 7q0-5-5-5m10 5q0-5 5-5"/>
 </svg>}
 {pet==='patted'&&<i className="heartPop"><Item name="heart" size={25}/></i>}</button>
}
export function Motes(){
 return <div className="motes" aria-hidden="true">{Array.from({length:26},(_,i)=><i key={i} style={{left:((13+37*i)%100)+'%',bottom:((11+i*47)%91)+'%',animationDelay:-i*0.79+'s',animationDuration:(8+i%7)+'s'}}/>)}</div>
}
export function Look(){
 const dlg=useRef(),t=theme()
 const update=value=>put('local/look',{...t,...value})
 return <><button className="look" title="Customize camp" aria-label="Customize camp" onClick={()=>dlg.current.showModal()}><Palette size={18}/></button>
 <dialog ref={dlg} className="prefs" onClick={e=>{if(e.target===dlg.current)dlg.current.close()}} aria-label="Camp appearance"><section>
 <header><Item name="grass"/><h2>Make camp yours</h2><button className="flat" aria-label="Close" onClick={()=>dlg.current.close()}><X/></button></header>
 <h3>Landscape</h3><div className="biomes">{biomes.map((v,i)=><button key={v} className={t.world===v?'chosen':''} onClick={()=>update({world:v})}><img src={v+'.png'} alt=""/>{labels[i]}</button>)}</div>
 <button className="switch" aria-pressed={t.world==='auto'} onClick={()=>update({world:t.world==='auto'?world():'auto'})}><i/>Change with the time of day</button>
 <h3>Accent color</h3><div className="row swatches">{['lime','sky','lilac','honey'].map((v,i)=><button key={v} aria-label={v} data-accent={v} onClick={()=>update({accent:v})}>{t.accent===v&&<Check size={20}/>}</button>)}</div>
 <button className="switch" aria-pressed={t.motion} onClick={()=>update({motion:!t.motion})}><i/>Animate Miso and fireflies</button>
 <a href="#Miso" className="tile"><Item name="heart" size={24}/>Choose Miso’s coat →</a></section></dialog></>
}
export default function Scene({children}){
 let w=world()
 return <section className={'scene '+w}><img className="scenic" alt="" src={w+'.png'}/><div className="mist"/><Motes/><SkyXP/><LinkState/><div className="herotext">{children}</div><Pet visitor pose={w==='lodge'?1:0}/><Look/><a className="denLink" href="#Miso" aria-label="Miso’s den">Miso’s den <span>→</span></a></section>
}
