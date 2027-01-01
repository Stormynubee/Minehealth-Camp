import React,{useEffect,useRef,useState} from 'react'
import packs from './moonPacks.json'

const names=Object.keys(packs),files=Object.values(packs).flat()
const nameOf=file=>file.slice(0,-4)
const token=file=>':mh_'+nameOf(file)+':'
const catalogue=files.map(file=>({file,key:nameOf(file).toLowerCase()}))
const maxNameLength=Math.max(...catalogue.map(({key})=>key.length))
const lookup=new Map(catalogue.map(({file,key})=>[key,file]))
// Older shells can receive the web update before the bundled assets.
export const packsAvailable=!!window.CampAndroid?.packEmotes?.()

// Named shortcuts start a word. Keep paths, links, filenames and unknown codes literal.
const startsWord=(text,i)=>i===0||/[\s([{"“‘]/u.test(text[i-1])
const endsWord=(text,i)=>i===text.length||/[\s)\]}"”’]/u.test(text[i])||
 /^[.,!?;]+(?:$|[\s)\]}"”’])/u.test(text.slice(i))
function packParts(text,replace){
 const pattern=/:mh_([A-Za-z0-9_]+):|:([A-Za-z0-9_]+):|\/([A-Za-z0-9_]+)/g
 const parts=[]
 let last=0
 let hit
 while((hit=pattern.exec(text))){
  const [raw,legacy,colon,slash]=hit,end=hit.index+raw.length
  const file=lookup.get((legacy||colon||slash).toLowerCase())
  if(!file||(!legacy&&(!startsWord(text,hit.index)||!endsWord(text,end)))){
   // A literal such as ":note" can sit directly before a picker token.
   if(raw.endsWith(':'))pattern.lastIndex--
   continue
  }
  if(hit.index>last)parts.push(text.slice(last,hit.index))
  parts.push(replace(file,raw,hit.index))
  last=end
 }
 if(last<text.length)parts.push(text.slice(last))
 return parts
}
export function encodePackNames(text){
 return packsAvailable&&/[:/]/.test(text)?packParts(text,file=>token(file)).join(''):text
}
// Only named shortcuts require separators. Legacy picker tokens can touch ordinary text.
export function pickerValue(text,start,end,value){
 if(!packsAvailable)return value
 const left=/(:([A-Za-z0-9_]+):|\/([A-Za-z0-9_]+))$/.exec(text.slice(0,start))
 const right=/^(:([A-Za-z0-9_]+):|\/([A-Za-z0-9_]+))/.exec(text.slice(end))
 const known=hit=>hit&&lookup.has((hit[2]||hit[3]).toLowerCase())
 if(known(left)&&startsWord(text,left.index))value=' '+value
 if(known(right)&&endsWord(text,end+right[0].length))value+=' '
 return value
}
function Art({file,large=false}){
 return <img className={'moonPackArt'+(large?' large':'')} loading="lazy" decoding="async"
  src={'./pack-'+file.toLowerCase()} alt={nameOf(file)}/>
}
export function withPacks(text,rich){
 if(!packsAvailable||!text||!/[:/]/.test(text))return rich(text)
 let count=0
 return packParts(text,(file,raw,i)=>count++<6?<Art key={i} file={file} large={raw===text}/>:raw)
  .map((part,i)=>typeof part==='string'?<React.Fragment key={'text'+i}>{rich(part)}</React.Fragment>:part)
}
export function packCompletion(text,caret){
 if(!packsAvailable||caret==null)return null
 const tail=text.slice(Math.max(0,caret-maxNameLength-1),caret)
 const hit=/([/:])([A-Za-z0-9_]*)$/.exec(tail)
 if(!hit)return null
 const start=caret-hit[0].length
 if(!startsWord(text,start))return null
 // Never replace the rest of a word when the caret is in the middle.
 let end=caret
 if(hit[1]===':'&&text[end]===':')end++
 if(!endsWord(text,end))return null
 const prefix=hit[2].toLowerCase()
 const matches=[]
 for(const {file,key} of catalogue){
  if(key.startsWith(prefix))matches.push(file)
  if(matches.length===6)break
 }
 return matches.length?{start,end,marker:hit[1],matches}:null
}
export function PackSuggestions({completion,active,choose}){
 const list=useRef()
 useEffect(()=>{
  if(active<0)list.current.scrollTop=0
  else list.current.children[active]?.scrollIntoView({block:'nearest'})
 },[active,completion])
 return <div ref={list} className="moonSuggestions" id="moon-emote-list" role="listbox" aria-label="Matching emotes">
  {completion.matches.map((file,i)=><button type="button" role="option" tabIndex={-1} aria-label={nameOf(file)} id={'moon-emote-'+i}
   aria-selected={active===i} key={file} onMouseDown={e=>e.preventDefault()} onClick={()=>choose(i)}>
   <Art file={file}/><span>{nameOf(file)}</span>
  </button>)}
 </div>
}
export function completedName(completion,i){
 return completion.marker+nameOf(completion.matches[i])+(completion.marker===':'?':':'')
}
export function EmoteTray({disabled,insert,children}){
 const [group,set]=useState('Emoji'),[query,search]=useState('')
 if(!packsAvailable)return children
 const find=query.trim().toLowerCase().replace(/^[:/]|:$/g,'')
 const list=find?catalogue.filter(({key})=>key.includes(find)).map(({file})=>file):packs[group]
 return <div className="moonPacks">
  <div><select aria-label="Emote pack" value={group} onChange={e=>{search('');set(e.target.value)}}>
   {['Emoji',...names].map(name=><option key={name}>{name}</option>)}
  </select>
  <input placeholder="Search packs" aria-label="Search packs" value={query} onChange={e=>search(e.target.value)}/></div>
  <small>Type /Name or :Name: in your message.</small>
  {!list?children:<div className="moonFaces packGrid">
   {list.map(f=><button key={f} disabled={disabled} aria-label={nameOf(f)} onClick={()=>insert(token(f))}><Art file={f}/><span>{nameOf(f)}</span></button>)}
   {!list.length&&<small>No matching emotes</small>}
  </div>}
 </div>
}
