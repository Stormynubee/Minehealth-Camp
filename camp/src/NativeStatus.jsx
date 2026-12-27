import React,{useEffect,useState} from 'react'
import {phone,win,send,onNative} from './bridge'

function version(build){
 return phone && build>=30700 && build<30800 ? '3.7.'+(build-30700) : 'build '+build
}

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
 const {current,phase,target,checked,allowed}=info||{}
 const release=target?' '+version(target):''
 const message={
  idle:'Waiting for the first check',
  checking:'Checking for native updates…',
  current:'Up to date',
  downloading:'Downloading'+release+'…',
  ready:'Downloaded'+release+'. '+(phone?'Fully close and reopen Camp to install.':'Exit Camp from the system tray and reopen it.'),
  permission:'Update ready. Allow Minehealth to install updates in Android settings.',
  installing:'Installing'+release+'…',
  confirm:'Waiting for Android confirmation',
  postponed:'Installation postponed. Camp will retry later.',
  installed:'Installed. Reopen Camp to use the new version.',
  error:'Could not check or verify the update. Camp will retry automatically.'
 }[phase]
 return <section aria-label="Native updates">
  <hr/><b>Native updates · {phone?'Android':'Windows'}</b>
  {current?<><p>Installed · {version(current)}</p>
   <p role="status">{message||'Status unavailable'}</p>
   {checked>0&&<small>Last checked {new Date(checked).toLocaleString()}</small>}
   {phone&&typeof allowed==='boolean'&&<p>Install permission · {allowed?'Allowed':'Not granted'}</p>}
  </>:<p>{info?'This version of Camp cannot report native updates yet. Fully exit and reopen after the native update downloads.':'Reading device status…'}</p>}
 </section>
}
