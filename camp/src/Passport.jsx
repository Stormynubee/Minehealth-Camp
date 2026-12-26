import React,{useState,useSyncExternalStore} from 'react'
import {phone,sync,status,watchSync,send} from './bridge'
import {locationOf,travel} from './travel'
import {ArrowRight,RefreshCw,Smartphone,Monitor} from 'lucide-react'
import {toast} from 'sonner'
import Item from './Items'
export const device=phone?'phone':'pc'
export function Away(){
 const {waiting,other,called}=locationOf(device)
 return <a className="portal" href="#Miso" aria-label="Find Miso"><Item name="gem" size={34}/>{waiting?'Travelling…':called?'Called Miso':other==='pc'?'On PC':'On phone'}</a>
}
export function Trip(){
 const {linked,here,other,waiting,called}=locationOf(device),s=useSyncExternalStore(watchSync,status)
 const [busy,set]=useState(false),dest=other==='pc'?'PC':'phone'
 async function act(){
   set(true)
   try{await travel(device);await sync()}catch{toast.error('Could not save Miso’s trip. Try again.')}finally{set(false)}
 }
 return <div className="trip">
 <div className="road"><Monitor size={22}/><div className={'rail '+(waiting?'moving':(here?!phone:phone)?'left':'right')}><Item name="heart" size={20}/></div><Smartphone size={21}/></div>
 {!linked?<><b>One Miso, two devices</b><p>Link this camp to your other device. Miso starts on the PC.</p><a href="#Sync">Connect devices →</a></>:<>
 <b>{here?'Miso is here':waiting?'On the way to your '+dest:called?'Waiting for the '+dest:'Miso is on your '+dest}</b>
 <p>{waiting?'Waiting for arrival confirmation. Open Minehealth on your '+dest+' to finish the trip.':called?'Open both apps to complete the return trip.':s.text}</p>
 <div className="row">{!waiting&&!called&&<button className="primary" disabled={busy} onClick={act}>{here?'Send to '+dest:'Call Miso here'}<ArrowRight size={16}/></button>}
 <button disabled={busy} onClick={()=>sync()} aria-label="Check Miso’s location"><RefreshCw size={16}/></button><a href="#Sync">Connection</a></div></>}
 </div>
}
