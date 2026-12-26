import {uid,get,put,batch} from './store'
// A two-device handoff. The sender relinquishes Miso before the receiver can
// show her. A call is a request to the owner, never an offline takeover.
export function locationOf(device){
 const linked=get('local/link')?.mode && get('local/link').mode!=='off'
 const trip=get('pet/journey')||{serial:0,id:'start',to:'pc'}
 const other=device==='pc'?'phone':'pc'
 const here=!linked||trip.to===device
 const received=trip.serial===0||get('pet/receipt-'+other)===trip.id
 const waiting=!here&&!received
 const called=!here&&get('pet/call-'+device)?.base===trip.id
 return {trip,here,other,linked,waiting,called}
}
let changing=false
export async function travel(device,receive=false){
 if(changing)return
 changing=true
 try{
 const {trip,here,other,linked}=locationOf(device)
 if(!linked)return
 if(!here){
   if(!receive)await put('pet/call-'+device,{id:uid(),base:trip.id})
   return
 }
 const calls=get('pet/call-'+other)
 const changes=[]
 if(trip.serial&&get('pet/receipt-'+device)!==trip.id)changes.push(['pet/receipt-'+device,trip.id])
 if(!receive||calls?.base===trip.id)changes.push(['pet/journey',{id:uid(),serial:trip.serial+1,to:other}])
 if(changes.length)await batch(changes)
 }finally{changing=false}
}
