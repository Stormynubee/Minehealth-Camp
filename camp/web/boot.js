(()=>{
 const gate=document.querySelector('#gate'),msg=document.querySelector('#loadText'),retry=document.querySelector('#retryCamp')
 for(let n=0;n<26;n++){
  const i=document.createElement('span')
  i.className='ember';i.style.left=(n*47%100)+'%';i.style.animationDelay=(-n*.47)+'s';gate.append(i)
 }
 const start=performance.now(),reduce=matchMedia('(prefers-reduced-motion:reduce)').matches
 retry.onclick=()=>location.reload()
 const delayed=setTimeout(()=>{msg.textContent='Still opening local storage…';retry.hidden=false},8000)
 window.campReady=error=>{
  clearTimeout(delayed)
  if(error){msg.textContent='Camp could not open. Check device storage.';retry.hidden=false;return}
  gate.style.pointerEvents='none'
  retry.hidden=true
  const wait=reduce||location.hash?0:Math.max(0,950-(performance.now()-start))
  setTimeout(()=>{msg.textContent='Camp ready';gate.classList.add('done')
   setTimeout(()=>{gate.classList.add('ready');setTimeout(()=>gate.remove(),380)},reduce||location.hash?0:125)
  },wait)
 }
})()
