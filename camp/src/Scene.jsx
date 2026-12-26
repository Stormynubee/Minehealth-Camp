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
export function Pet({pose=0,coat=get('config/coat',0),name='Pat Miso'}){
 const [pet,set]=useState(false),ref=useRef()
 useEffect(()=>()=>clearTimeout(ref.current),[])
 if(!locationOf(device).here)return <Away/>
 return <button className={'cat'+(pet?' patted':'')} aria-label={name} title={name} onClick={()=>{set(true);clearTimeout(ref.current);ref.current=setTimeout(()=>set(false),2400)}}>
 <span className="sprite" style={{backgroundImage:'url(cat'+coat+'.png)',backgroundPositionY:((pet?4:pose)*12.5)+'%'}}/>
 {pet&&<i className="heartPop"><Item name="heart" size={25}/></i>}</button>
}
export function Motes(){
 return <div className="motes" aria-hidden="true">{Array.from({length:26},(_,i)=><i key={i} style={{left:((13+37*i)%100)+'%',bottom:((11+i*47)%91)+'%',animationDelay:-i*0.79+'s',animationDuration:(5+i%6)+'s'}}/>)}</div>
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
 return <section className={'scene '+w}><img className="scenic" alt="" src={w+'.png'}/><div className="mist"/><Motes/><SkyXP/><LinkState/><div className="herotext">{children}</div><Pet pose={w==='lodge'?1:0}/><Look/><a className="denLink" href="#Miso" aria-label="Miso’s den">Miso’s den <span>→</span></a></section>
}
