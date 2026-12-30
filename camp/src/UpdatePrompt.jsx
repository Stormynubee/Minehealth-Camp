import React,{useLayoutEffect,useRef} from 'react'
import {ArrowRight} from 'lucide-react'
import {phone} from './bridge'
import {version} from './autoUpdate'
import Item from './Items'
import './updatePrompt.css'

export default function UpdatePrompt({update}){
 const dialog=useRef(null)
 useLayoutEffect(()=>{
  const element=dialog.current
  element.showModal()
  return ()=>element.close()
 },[])
 const {current,target,phase,command,auto,blocked,applying,retry,apply,later}=update
 const web=command==='reload',downloading=phase==='downloading'
 const format=web?value=>'Build '+value:version
 const message=blocked?'Finish your edits or session before updating.':
  applying?'Starting the update…':
  retry?'Camp is still open. Finish any pending work and try again.':
  downloading?'Downloading the update… You can keep using Camp.':
  !command?(phone?'Fully close and reopen Camp to install.':'Exit Camp from the system tray and reopen it to update.'):
  web?'Camp will reload to open the new build.':
  phase==='postponed'?'Android postponed the update. Tap OK to try again.':
  phone?(phase==='permission'?'Allow installation in Android settings to continue.':'Android may ask you to confirm installation.'):
  'Minehealth will save your progress and restart.'
 return <dialog className="updatePrompt" ref={dialog} aria-labelledby="updateTitle" aria-describedby="updateDetail"
  onCancel={event=>{event.preventDefault();later()}}>
  <header><Item name="chest" size={52}/><div>
   <small>Minehealth · {web?'Web':phone?'Android':'Windows'}</small>
   <h2 id="updateTitle">{downloading?'Update available':'Update ready'}</h2>
  </div></header>
  <div className="updateVersions">
   <div>Current<strong>{format(current)}</strong></div><ArrowRight aria-hidden="true"/>
   <div>Latest<strong>{format(target)}</strong></div>
  </div>
  <p id="updateDetail" role="status">{message}</p>
  <footer>
   <button onClick={later}>{command||downloading?'Later':'OK'}</button>
   {command&&<button disabled={blocked||downloading||applying} onClick={apply}>
    {downloading?'Downloading…':applying?'Updating…':web?'OK, reload':phone?'OK, install':'OK, update'}
   </button>}
  </footer>
  {auto&&<small>Updates run when idle. Later pauses them for 10 minutes.</small>}
 </dialog>
}
