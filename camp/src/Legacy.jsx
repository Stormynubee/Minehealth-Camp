import React,{useState} from 'react'
import {importOld} from './store'
import {toast} from 'sonner'
export default function Legacy(){
 const [url,address]=useState(''),[pass,pw]=useState(''),[token,auth]=useState(''),[err,fail]=useState(''),[busy,lock]=useState(false),[msg,compose]=useState(''),[chat,set]=useState([])
 async function call(path,obj){
  const root=url.trim().replace(/\/+$/,'').replace(/\/api$/,'')
  if(!/^https:\/\/[A-Za-z0-9.-]+(:\d+)?$/.test(root))throw Error('Use your own HTTPS Minehealth address.')
  const ac=new AbortController(),limit=setTimeout(()=>ac.abort(),path==='/ai/chat'?40000:15000)
  try{
   const resp=await fetch(root+'/api'+path,{signal:ac.signal,redirect:'error',credentials:'omit',referrerPolicy:'no-referrer',method:obj?'POST':'GET',headers:{...(token?{Authorization:'Bearer '+token}:{}),...(obj?{'Content-Type':'application/json'}:{})},body:obj?JSON.stringify(obj):undefined})
   if(resp.status===401){auth('');throw Error('Sign-in rejected or expired. Check your app password.')}
   if(!resp.ok)throw Error('Old server returned '+resp.status+'. Your local camp is still available.')
   const data=await resp.json()
   if(data.error)throw Error('Old service unavailable. Local tools still work.')
   return data
  }finally{clearTimeout(limit)}
 }
 async function run(fn){
  if(busy)return;lock(true);fail('')
  try{await fn()}catch(e){fail(e.name==='AbortError'?'The old server timed out. Try later.':e instanceof TypeError||e instanceof SyntaxError?'Cannot reach this API. Check the address, server and allowed origins.':e.message)}finally{lock(false)}
 }
 return <details><summary>Original Minehealth server · optional</summary><p>Only connect to your own trusted deployment. Signing in sends its app password there. The session ends when you leave this screen.</p>
 {!token?<form className="stack" onSubmit={e=>{e.preventDefault();run(async()=>{const r=await call('/auth/login',{password:pass});if(!r.token)throw Error('Invalid server response.');auth(r.token);pw('')})}}>
 <input required type="url" value={url} onChange={e=>address(e.target.value)} placeholder="https://your-server.example" disabled={busy}/><input required type="password" autoComplete="off" value={pass} onChange={e=>pw(e.target.value)} placeholder="Existing app password"/><button disabled={busy}>Connect</button></form>:
 <div className="stack"><p>Connected to {url}. Import skips existing entries, settings, journal and chat. Imported records are included in your configured sync.</p>
 <button disabled={busy} onClick={()=>run(async()=>{if(confirm('Import your original records to this camp?'))toast((await importOld(await call('/data/export')))+' records imported')})}>Import original tracking data</button>
 <p>Online Blocky sends your chat to the original server and its AI provider. That server may store conversations. Avoid private details.</p>
 {chat.map(([q,a],i)=><div key={i}><b>{q}</b><p>{a}</p></div>)}
 <form className="row" onSubmit={e=>{e.preventDefault();run(async()=>{let r=await call('/ai/chat',{text:msg});if(!r.reply||typeof r.reply!=='string')throw Error('No answer returned. Try the offline helper.');set([...chat,[msg,r.reply]]);compose('')})}}><input value={msg} required onChange={e=>compose(e.target.value)} placeholder="Message online Blocky"/><button disabled={busy}>Send</button></form>
 <button disabled={busy} onClick={()=>{set([]);auth('');fail('')}}>Disconnect</button></div>}
 {busy&&<p>Contacting your server…</p>}{err&&<p role="alert">{err}</p>}</details>
}
