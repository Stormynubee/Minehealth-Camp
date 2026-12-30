import {toast} from 'sonner'
import {signal,sprint} from './boardState'

// A nudge must never discard a draft, cover a guard question or start a
// second activity in the middle of a battle.
let pending=''
export function takeMethod(){
 const method=pending
 pending=''
 return method
}
export function openPractice(method=''){
 if(location.hash==='#Practice'){
  window.dispatchEvent(new Event('practice-return'))
  return
 }
 const active=document.querySelector('dialog[open]:not(.room),[aria-modal="true"],[aria-busy="true"]')
 const draft=[...document.querySelectorAll('main textarea,main input:not([type]):not([aria-label="Focus target"]),main input[type="text"],main [contenteditable="true"]')]
  .some(el=>el.isContentEditable?el.textContent:el.value)
 if(document.querySelector('.bQuestion,.duel')){
  toast('Your current question is open. Try the first step from memory.')
  return
 }
 if(active||draft){
  toast('Finish or save this step first. Study one question is waiting in Camp.')
  return
 }
 if(signal()||sprint()?.end>Date.now()){location.hash='Boards';return}
 pending=method
 location.hash='Practice'
}
