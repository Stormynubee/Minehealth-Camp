(()=>{
 let blocked=false
 function check(){
  if(!blocked&&/^\/shorts(?:\/|$)/i.test(location.pathname)){
   blocked=true
   document.querySelectorAll('video').forEach(v=>v.pause())
   location.replace(chrome.runtime.getURL('pause.html'))
  }
 }
 check()
 for(const name of ['yt-navigate-start','yt-navigate-finish','popstate','pageshow','yt-page-data-updated'])window.addEventListener(name,check,true)
 window.addEventListener('click',e=>{
  const a=e.target?.closest?.('a[href]')
  if(!a)return
  let url
  try{url=new URL(a.href,location.href)}catch{return}
  if(/^(?:www\.|m\.)?youtube\.com$/.test(url.hostname)&&/^\/shorts(?:\/|$)/i.test(url.pathname)){
   e.preventDefault();e.stopImmediatePropagation()
   location.assign(chrome.runtime.getURL('pause.html'))
  }
 },true)
 setInterval(check,500)
})()
