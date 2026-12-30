import React,{useEffect,useState} from 'react'
import {phone,win,send,onNative} from './bridge'
import {reviewUpdate,version} from './autoUpdate'

const apk='https://github.com/Stormynubee/Minehealth-Camp/releases/latest/download/Minehealth-Boss-Trail.apk'

export default function NativeStatus(){
 const [info,set]=useState(null)
 useEffect(()=>{
  if(!phone&&!win)return
  const unsubscribe=onNative(event=>{
   if(event.type!=='native-status')return
   try{
    const next=event.status||JSON.parse(event.text)
    if(Number.isInteger(next.current))set(next)
   }catch{}
  })
  // Read cached device state only. Opening Sync never starts an installation.
  const refresh=()=>{if(!document.hidden)send('native-status')}
  const timer=setInterval(refresh,3000)
  const fallback=setTimeout(()=>set(previous=>previous||{}),3500)
  document.addEventListener('visibilitychange',refresh)
  refresh()
  return ()=>{
   unsubscribe()
   clearInterval(timer)
   clearTimeout(fallback)
   document.removeEventListener('visibilitychange',refresh)
  }
 },[])
 if(!phone&&!win)return null
 const {current,phase,target,checked,allowed,manual,auto}=info||{}
 const canInstall=['ready','permission','postponed'].includes(phase)
 const busy=['checking','downloading','installing','confirm','installed'].includes(phase)
 const release=target?' '+version(target):''
 const message={
  idle:'Waiting for the first check',
  checking:'Checking for native updates…',
  current:'Up to date',
  downloading:'Downloading'+release+'…',
  ready:'Downloaded'+release+'. '+(auto?'Applies automatically when you’re idle.':phone?(manual?'Install now or reopen Camp after fully closing it.':'Fully close and reopen Camp to install.'):'Exit Camp from the system tray and reopen it.'),
  permission:'Update ready. Allow Minehealth to install updates in Android settings.',
  installing:'Installing'+release+'…',
  confirm:'Waiting for Android confirmation',
  postponed:'Installation postponed. Tap Install to try again.',
  installed:'Installed. Android may ask you to open Camp.',
  error:'Could not check or verify the update. Camp will retry automatically.'
 }[phase]
 return <section aria-label="Native updates">
  <hr/><b>Native updates · {phone?'Android':'Windows'}</b>
  {current?<><p>Installed · {version(current)}</p>
   <p role="status">{message||'Status unavailable'}</p>
   {checked>0&&<small>Last checked {new Date(checked).toLocaleString()}</small>}
   {phone&&typeof allowed==='boolean'&&<p>Install permission · {allowed?'Allowed':'Not granted'}</p>}
  </>:<p>{info?'This version of Camp cannot report native updates yet. Fully exit and reopen after the native update downloads.':'Reading device status…'}</p>}
  {win&&auto&&canInstall&&<button type="button" onClick={reviewUpdate}>Update and restart</button>}
  {win&&manual&&<button type="button" disabled={busy} onClick={()=>send('native-check')}>Check for Windows updates</button>}
  {phone&&<div className="stack">
   {manual&&<button type="button" className="primary" disabled={busy}
    onClick={canInstall?reviewUpdate:()=>send('native-check')}>
    {canInstall?'Install Android update':'Check for Android updates'}
   </button>}
   <button type="button" onClick={()=>send('link',{url:apk})}>Download APK from GitHub</button>
   <small>Automatic downloads use your internet connection. If an update fails, open the GitHub APK and choose Update. Keep your existing app installed.</small>
  </div>}
 </section>
}
