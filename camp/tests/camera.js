window.camera=document.createElement('canvas');camera.width=camera.height=480
window.drawCode=async src=>{const i=new Image();i.src=src;await i.decode();window.frameImage=i}
navigator.mediaDevices.getUserMedia=async ()=>{
 // A real camera keeps sending frames. The canvas may otherwise drop the
 // only QR frame when it arrives just after the initial blank frame.
 window.frameImage=null
 const ctx=camera.getContext('2d')
 window.stream=camera.captureStream(24)
 const track=stream.getVideoTracks()[0]
 const timer=setInterval(()=>{
  if(track.readyState==='ended'){clearInterval(timer);return}
  ctx.fillStyle='white';ctx.fillRect(0,0,480,480)
  if(window.frameImage)ctx.drawImage(window.frameImage,100,100,280,280)
 },80)
 return stream
}
