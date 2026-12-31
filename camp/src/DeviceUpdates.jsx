import React,{useSyncExternalStore} from 'react'
import {MonitorSmartphone,RefreshCw} from 'lucide-react'
import {Card} from './components/Camp'
import {preference,useDuo} from './duo'
import {version} from './autoUpdate'
import {win} from './bridge'
import {checkDevices,reportSnapshot,watchReports} from './deviceReports'
import './deviceUpdates.css'

const labels={idle:'Awaiting update check',current:'Up to date at last check',ready:'Downloaded · awaiting update',
 checking:'Checking for updates',downloading:'Downloading',permission:'Install permission needed',
 postponed:'Install postponed',installing:'Installing',confirm:'Confirm on phone',installed:'Reopen to confirm',
 error:'Update check failed'}
const stamp=t=>new Date(t).toLocaleString()
function Device({name,report,waiting,started,expired,checkId,linked,mobile=false}){
 const fresh=!expired&&report&&report.received>=started&&report.id===checkId
 const state=fresh?'Reported':!linked?'Not linked':waiting?'Checking…':expired&&report?'Previous check':started?'No reply':'Not checked'
 return <article>
  <div><b>{name}</b><small className={fresh?'answered':''}>{state}</small></div>
  {report&&<>
   <strong>{fresh?'Running':'Last report'} · {report.current?version(report.current):'Version unknown'}
    {report.web>0&&' · Web '+report.web}</strong>
   {!mobile&&<span>Miso · {report.miso?version(report.miso):'No running version reported'}</span>}
   <span>{labels[report.phase]}{report.target>0&&' · '+version(report.target)}
    {report.pending>report.web&&' · Web '+report.pending+' ready'}</span>
   <small>Received {stamp(report.received)}</small>
   {report.checked>0&&<small>Updater checked {stamp(report.checked)}</small>}
  </>}
 </article>
}
export default function DeviceUpdates(){
 const room=useDuo(),reports=useSyncExternalStore(watchReports,reportSnapshot)
 const {waiting,started}=reports
 const props={waiting,started,expired:reports.expired,checkId:reports.checkId,linked:room.paired}
 return <Card name="Device updates" icon={MonitorSmartphone}>
  <div className="deviceUpdates">
   {win&&<>
    <div className="deviceList" aria-live="polite">
     <Device {...props} linked name="This PC" report={reports.local}/>
     <Device {...props} name="Partner’s PC" report={reports.partner}/>
     <Device {...props} name="My phone" mobile report={reports.phone}/>
    </div>
    <button className="primary" disabled={waiting} onClick={checkDevices}>
     <RefreshCw size={16}/>{waiting?'Waiting for replies…':'Check all devices'}</button>
    <small>Reads the running versions and last update check. Nothing is installed.</small>
    {started&&!waiting&&(!reports.partner||!reports.phone||reports.partner.id!==reports.checkId||reports.phone.id!==reports.checkId)&&
     <p>Missing a reply? Keep Camp open and connected to the same Moonrise room. A device may have sharing turned off or need an update.</p>}
   </>}
   {room.paired?<><label><input type="checkbox" checked={room.shareVersions}
    onChange={e=>preference({shareVersions:e.target.checked})}/>Share this device’s update status</label>
    <small>By default, this device replies automatically when a linked PC checks for updates. Everyone in this Moonrise room can read the encrypted version and update details. Turn this off to stop replies.</small>
    {!room.online&&<small>Moonrise is reconnecting. Remote checks need a connection.</small>}</>
   :<p><a href="#Together">Link Moonrise</a> to check devices in the same room.</p>}
  </div>
 </Card>
}
