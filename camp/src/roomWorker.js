// Only the room transport runs in Miso. Leave personal records and timers to Camp.
import {startDuo} from './duo'
import {send} from './bridge'

function unlocked(){
 return new Promise((resolve,reject)=>{
  const open=indexedDB.open('minehealth.camp')
  open.onupgradeneeded=()=>open.transaction.abort()
  open.onerror=reject
  open.onsuccess=()=>{
   const db=open.result
   try{
    const tx=db.transaction('records')
    const records=tx.objectStore('records')
    const lock=records.get('local/signin'),permission=records.get('local/misoAfterExit')
    tx.oncomplete=()=>resolve(!lock.result?.v||permission.result?.v===true)
    tx.onabort=reject
   }catch(e){reject(e)}
   finally{db.close()}
  }
 })
}
unlocked().then(ok=>{
 if(ok)startDuo()
 send('room-ready',{error:ok?'':'Unlock Minehealth to use this protected room.'})
}).catch(()=>send('room-ready',{error:'Open Minehealth and set up Room first.'}))
