import {linkDetails} from './chatLinks'

// Chat never has a Morse fallback. Older Room clients preserve the extra field
// but only display messages[]. Protect queued and cached bodies as well as the
// outer room envelope. This uses the paired device's key, not the UI shortcut.
const utf8=new TextEncoder()
const legacy=m=>m.text!==undefined||m.image!==undefined
export const isChat=op=>op.kind==='chat'||(op.kind==='message'&&legacy(op.value))
export const isNote=m=>!legacy(m)
export const validImage=s=>typeof s==='string'&&s.length<=200000&&(s===''||/^data:image\/(jpeg|png|webp|gif);base64,[A-Za-z0-9+/=]+$/.test(s))
export const requestKinds={feature:'Feature',bug:'Bug',other:'Other'}
export function requestDraft(raw){
 const match=/^\s*\/[ \t]*req(?:uest)?(?=\s|$)/i.exec(raw)
 return match?raw.slice(match[0].length).trim():null
}
export function requestDetails(value){
 if(!value||!Object.hasOwn(requestKinds,value.kind)||typeof value.text!=='string')throw Error('Choose a request category and enter a description.')
 const text=value.text.trim()
 if(!text||text.length>500)throw Error('Use a description of 1–500 characters.')
 return {kind:value.kind,text}
}
function chatBody(text='',image='',replyTo=''){
 if(typeof text!=='string'||(!text.trim()&&!image))throw Error('Write a message or add an image.')
 if(text.length>2000)throw Error('Keep messages under 2000 characters.')
 if(!validImage(image))throw Error('Use a PNG, JPG, GIF or WEBP image.')
 if(replyTo&&!/^[a-f0-9]{32}$/.test(replyTo))throw Error('Invalid reply.')
 return {text:text.trim(),image,replyTo}
}
export function validThread(list,valid){
 return Array.isArray(list)&&list.length<=60&&list.every(m=>valid(m)&&Number.isSafeInteger(m.time)&&
  typeof m.body==='string'&&m.body.length<=290000&&/^[A-Za-z0-9+/]+={0,2}$/.test(m.body))
}
async function key(secret){
 const material=await crypto.subtle.importKey('raw',utf8.encode(secret),'HKDF',false,['deriveKey'])
 return crypto.subtle.deriveKey({name:'HKDF',hash:'SHA-256',salt:utf8.encode('Minehealth Room'),info:utf8.encode('chat/v1')},
  material,{name:'AES-GCM',length:256},false,['encrypt','decrypt'])
}
const params=(m,iv)=>({name:'AES-GCM',iv,additionalData:utf8.encode(JSON.stringify([m.id,m.by,m.time]))})
export async function sealChat(m,secret){
 const request=m.request&&requestDetails(m.request)
 const body=chatBody(request?`Request · ${requestKinds[request.kind]}\n${request.text}`:m.text,m.image,m.replyTo)
 if(request)body.requestKind=request.kind
 else if(m.linkPreview)body.linkPreview=linkDetails(m.linkPreview)
 // Older clients can still read the caption and the rest of the conversation.
 if(body.image.startsWith('data:image/gif;')){
  body.gif=body.image;body.image=''
  if(!body.text){body.text='GIF';body.noCaption=true}
 }
 return sealEnvelope(m,secret,body)
}
export async function sealEnvelope(m,secret,body){
 const {id,by,time}=m
 const iv=crypto.getRandomValues(new Uint8Array(12))
 const data=await crypto.subtle.encrypt(params(m,iv),await key(secret),utf8.encode(JSON.stringify(body)))
 const bytes=new Uint8Array(12+data.byteLength)
 bytes.set(iv);bytes.set(new Uint8Array(data),12)
 let raw=''
 for(let i=0;i<bytes.length;i+=8192)raw+=String.fromCharCode(...bytes.subarray(i,i+8192))
 return {id,by,time,body:btoa(raw)}
}
export async function openEnvelope(m,secret){
 const bytes=Uint8Array.from(atob(m.body),c=>c.charCodeAt(0))
 const plain=await crypto.subtle.decrypt(params(m,bytes.subarray(0,12)),await key(secret),bytes.subarray(12))
 return JSON.parse(new TextDecoder().decode(plain))
}
export async function readChat(m,secret){
 if(!m.body)return chatBody(m.text,m.image,m.replyTo)
 const {text,image,replyTo,gif,noCaption,requestKind,linkPreview}=await openEnvelope(m,secret)
 const body=chatBody(gif&&noCaption?'':text,gif||image,replyTo)
 const prefix=`Request · ${requestKinds[requestKind]}\n`
 if(Object.hasOwn(requestKinds,requestKind)&&!body.image&&!body.replyTo&&body.text.startsWith(prefix))
  body.request=requestDetails({kind:requestKind,text:body.text.slice(prefix.length)})
 else if(linkPreview){
  const preview=linkDetails(linkPreview)
  if(preview)body.linkPreview=preview
 }
 return body
}
export function appendChat(list=[],m){
 if(list.some(x=>x.id===m.id))return list
 const next=[...list,m].slice(-60)
 // Leave space for study notes, tasks and the room envelope (1 MiB wire cap).
 let size=0
 for(let i=next.length-1;i>=0;i--){
  size+=next[i].body.length
  if(size>620000)return next.slice(i+1)
 }
 return next
}
export function thread(data){
 const list=data.thread||[]
 const old=data.messages.filter(legacy)
 return old.length?[...list,...old].sort((a,b)=>a.time-b.time):list
}
export async function migrateChat(data,secret){
 if(data.messages.every(isNote))return data
 const migrated=await Promise.all(data.messages.filter(legacy).map(m=>sealChat(m,secret)))
 return {...data,messages:data.messages.filter(isNote),thread:[...migrated,...(data.thread||[])].sort((a,b)=>a.time-b.time).reduce(appendChat,[])}
}
