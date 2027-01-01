import React,{useState} from 'react'
import packs from './moonPacks.json'

const names=Object.keys(packs),files=Object.values(packs).flat()
const token=f=>':mh_'+f.slice(0,-4)+':'
const lookup=new Map(files.map(f=>[token(f),f]))
// Older shells can receive the web update before the bundled assets.
const available=!!window.CampAndroid?.packEmotes?.()
function Art({file,large=false}){
 return <img className={'moonPackArt'+(large?' large':'')} loading="lazy" decoding="async"
  src={'./pack-'+file.toLowerCase()} alt={file.slice(0,-4)}/>
}
export function withPacks(text,rich){
 if(!available||!text?.includes(':mh_'))return rich(text)
 let count=0
 return text.split(/(:mh_[a-zA-Z0-9_]{1,44}:)/g).map((part,i)=>{
  const file=lookup.get(part)
  return file&&count++<6?<Art key={i} file={file} large={part===text}/>:<React.Fragment key={i}>{rich(part)}</React.Fragment>
 })
}
export function EmoteTray({disabled,insert,children}){
 const [group,set]=useState('Emoji'),[query,search]=useState('')
 if(!available)return children
 const find=query.trim().toLowerCase()
 const list=find?files.filter(f=>f.slice(0,-4).toLowerCase().includes(find)):packs[group]
 return <div className="moonPacks">
  <div><select aria-label="Emote pack" value={group} onChange={e=>{search('');set(e.target.value)}}>
   {['Emoji',...names].map(name=><option key={name}>{name}</option>)}
  </select>
  <input placeholder="Search packs" aria-label="Search packs" value={query} onChange={e=>search(e.target.value)}/></div>
  {!list?children:<div className="moonFaces packGrid">
   {list.map(f=><button key={f} disabled={disabled} aria-label={f.slice(0,-4)} onClick={()=>insert(token(f))}><Art file={f}/></button>)}
   {!list.length&&<small>No matching emotes</small>}
  </div>}
 </div>
}
