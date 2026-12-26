import React,{useState,useEffect,useContext,useRef} from 'react'
import {Volume2,Pause,Play,ArrowUpRight,CloudRain,Waves,Trees,Flame} from 'lucide-react'
import {toast} from 'sonner'
const tracks=[['rain','Rain',CloudRain,'Ylmir'],['forest','Forest',Trees,'TinyWorlds'],['waves','River',Waves,'RandomMind'],['fire','Fireplace',Flame,'PagDev']]
const sounds=React.createContext(null)
export function SoundRoom({children}){
 const player=useRef(),[track,select]=useState(localStorage.getItem('board.sound')||'rain'),[on,toggle]=useState(false),
 [volume,setVol]=useState(+(localStorage.getItem('board.volume')||'32')),current=useRef(''),seq=useRef(0),[busy,wait]=useState(false)
 const song=tracks.find(t=>t[0]===track)||tracks[0]
 const stop=()=>{seq.current++;player.current?.pause();toggle(false);wait(false)}
 useEffect(()=>{player.current.volume=Math.min(1,Math.max(0,volume/100));localStorage.setItem('board.volume',String(volume))},[volume])
 useEffect(()=>()=>{seq.current++;if(current.current)URL.revokeObjectURL(current.current)},[])
 async function play(name){
  if((on||busy)&&name===track){stop();return}
  stop()
  const audio=player.current,id=++seq.current
  wait(true);select(name);localStorage.setItem('board.sound',name)
  try{
   if(audio.dataset.clip!==name){
    // The native Android asset handler streams files. A local Blob makes looping
    // independent of byte-range support and keeps playback entirely offline.
    const response=await fetch(name+'.ogg')
    if(!response.ok)throw Error()
    const data=await response.blob()
    if(seq.current!==id)return
    if(current.current)URL.revokeObjectURL(current.current)
    current.current=URL.createObjectURL(new Blob([data],{type:'audio/ogg'}))
    audio.src=current.current;audio.dataset.clip=name
   }
   await audio.play()
  }catch{if(seq.current===id)toast.error('Playback could not start. Tap play to retry.')}
  finally{if(seq.current===id)wait(false)}
 }
 return <sounds.Provider value={{play,stop,on,track,volume,setVol,busy}}><audio ref={player} loop preload="none" onPlaying={()=>toggle(true)} onPause={()=>toggle(false)} onError={()=>{toggle(false);wait(false)}}/>
 {children}
 {on&&!['#Rest','#Boards'].includes(location.hash)&&<button className="bFloat" onClick={stop}><Pause size={15}/>{song[1]} · pause</button>}
 </sounds.Provider>
}
export function AudioShelf({compact=false}){
 const {on,track,play,volume,setVol,busy}=useContext(sounds)
 return <section className={'bSound'+(compact?' tight':'')} aria-label="Offline ambience">
 <div className="bRow"><b><Volume2 size={17}/> Soundscape</b><small>{on?'Playing · loop':busy?'Loading…':'Offline'}</small></div>
 <div className="bTracks">{tracks.map(([key,label,Icon,author])=><button type="button" title={label+' · '+author} aria-label={label} aria-pressed={on&&track===key} onClick={()=>play(key)} key={key}>{on&&track===key?<Pause size={18}/>:<Icon size={18}/>}{label}</button>)}</div>
 <label><Volume2 size={15}/><input type="range" aria-label="Sound volume" min="0" max="100" value={volume} onChange={e=>setVol(+e.target.value)}/><small>{volume}%</small></label>
 {!compact&&<p>Field recordings · CC0 · Ylmir, TinyWorlds, RandomMind and PagDev. Plays across Camp pages while the app is open.</p>}</section>
}
export function Guides(){
 const {stop}=useContext(sounds)
 return <section className="bGuide"><div className="bRow"><b>Guided rest</b><small>YouTube</small></div>
 {[
  ['NSDR · Dr. Andrew Huberman','AKGrmY8OSHM',167,'2:47'],
  ['Yoga Nidra','N_nYA4rCM28',13,'0:13']
 ].map(([title,id,t,label])=><div className="bGuideRow" key={id}>
  <a href={'https://www.youtube.com/watch?v='+id+'&t='+t+'s'} onClick={stop} target="_blank" rel="noreferrer"><Play size={15}/>{title}<small>From {label}</small></a>
  <a href={'https://www.youtube.com/watch?v='+id} onClick={stop} target="_blank" rel="noreferrer">Start at 0:00</a>
 </div>)}
 <a href="https://www.youtube.com/@nouboudy" onClick={stop} target="_blank" rel="noreferrer">nobody · music channel <ArrowUpRight size={15}/></a>
 </section>
}
export function RestShelf(){
 return <div className="bShelves"><AudioShelf/><Guides/></div>
}
