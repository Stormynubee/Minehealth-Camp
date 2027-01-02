const pattern=/(^|[\s([{<"'“‘])((?:https?:\/\/|www\.)[^\s<>"“”‘’\u0000-\u001f\u007f-\u009f\u202a-\u202e\u2066-\u2069]+)/giu
const opener={')':'(',']':'[','}':'{'}

function trimLink(value){
 const counts={}
 for(const char of value)if('()[]{}'.includes(char))counts[char]=(counts[char]||0)+1
 let end=value.length
 while(end){
  const char=value[end-1]
  if(!/[.,!?;:'…]/u.test(char)){
   if(!opener[char]||counts[char]<=(counts[opener[char]]||0))break
   counts[char]--
  }
  end--
 }
 return value.slice(0,end)
}

export function* chatLinks(text){
 for(const match of text.matchAll(pattern)){
  const label=trimLink(match[2])
  if(!/^(?:https?:\/\/|www\.)[^/\\]/i.test(label)||label.includes('\\'))continue
  try{
   const url=new URL(/^www\./i.test(label)?'https://'+label:label)
   if(!url.hostname||url.username||url.password)continue
   yield {start:match.index+match[1].length,label,url}
  }catch{}
 }
}

const clean=(value,limit)=>typeof value==='string'?value.replace(/[\u0000-\u001f\u007f-\u009f\u202a-\u202e\u2066-\u2069]/g,' ').replace(/\s+/g,' ').trim().slice(0,limit):''

export function linkDetails(value){
 const title=clean(value?.title,120),description=clean(value?.description,240)
 return title||description?{title,description}:undefined
}

// A template keeps styles, scripts and external resources inert while reading metadata.
export function previewDetails(body){
 if(typeof body!=='string'||!body||body.length>43692)return
 let html
 try{
  const bytes=Uint8Array.from(atob(body),char=>char.charCodeAt(0))
  if(bytes.length>32768)return
  html=new TextDecoder().decode(bytes)
 }catch{return}
 const page=document.createElement('template')
 page.innerHTML=html
 const meta=new Map()
 for(const element of page.content.querySelectorAll('meta[content]')){
  const key=(element.getAttribute('property')||element.getAttribute('name'))?.toLowerCase()
  if(key&&!meta.get(key))meta.set(key,element.getAttribute('content'))
 }
 return linkDetails({title:meta.get('og:title')||meta.get('twitter:title')||page.content.querySelector('title')?.textContent,
  description:meta.get('og:description')||meta.get('twitter:description')||meta.get('description')})
}
