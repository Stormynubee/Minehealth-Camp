// The native shell pins these values. The server supplies no executable URLs.
;(async () => {
  const config = /* CONFIG */ null
  const {platform,base,publicKey,key} = config
  const decode = value => Uint8Array.from(atob(value), c => c.charCodeAt(0))
  const listeners = new Set()
  let state = {revision:config.revision,message:'Automatic updates enabled'}
  let lastCheck = 0, db
  function status(changes) {
    state = {...state,...changes}
    listeners.forEach(fn => fn())
  }
  window.campUpdates = {
    subscribe(fn) { listeners.add(fn); return () => listeners.delete(fn) },
    snapshot:() => state, check:() => check(true)
  }

  function open() {
    return new Promise((resolve,reject) => {
      const req = indexedDB.open('minehealth-updates-'+platform,1)
      req.onupgradeneeded = () => req.result.createObjectStore('release')
      req.onerror = req.onblocked = () => reject(Error('Storage unavailable'))
      req.onsuccess = () => resolve(req.result)
    })
  }
  function cache(value) {
    return new Promise((resolve,reject) => {
      const tx = db.transaction('release',value ? 'readwrite' : 'readonly')
      const store = tx.objectStore('release')
      const req = value ? store.put(value,'latest') : store.get('latest')
      tx.oncomplete = () => resolve(req.result)
      tx.onabort = () => reject(tx.error)
    })
  }
  async function authenticate({revision,digest,signature}) {
    if (!Number.isSafeInteger(revision) || revision < 1 || !/^[0-9a-f]{64}$/.test(digest)) throw Error()
    const pub = await crypto.subtle.importKey('spki',decode(publicKey),
      {name:'RSA-PSS',hash:'SHA-256'},false,['verify'])
    const message = JSON.stringify(['camp-v1',platform,revision,digest])
    if (!await crypto.subtle.verify({name:'RSA-PSS',saltLength:32},pub,
      decode(signature),new TextEncoder().encode(message))) throw Error()
  }
  async function unpack(release) {
    await authenticate(release)
    const bytes = new Uint8Array(release.bytes)
    const hash = await crypto.subtle.digest('SHA-256',bytes)
    if (Array.from(new Uint8Array(hash),v => v.toString(16).padStart(2,'0')).join('') !== release.digest) throw Error()
    const aes = await crypto.subtle.importKey('raw',decode(key),'AES-GCM',false,['decrypt'])
    return crypto.subtle.decrypt({name:'AES-GCM',iv:bytes.slice(0,12)},aes,bytes.slice(12))
  }
  async function download(suffix,limit) {
    const controller = new AbortController()
    const timer = setTimeout(() => controller.abort(),45000)
    try {
      const res = await fetch(base+platform+suffix,{signal:controller.signal,cache:'no-store',
        credentials:'omit',redirect:'error',referrerPolicy:'no-referrer'})
      if (!res.ok || Number(res.headers.get('Content-Length')) > limit) throw Error()
      const bytes = await res.arrayBuffer()
      if (bytes.byteLength > limit) throw Error()
      return bytes
    } finally { clearTimeout(timer) }
  }
  const failed = 'camp.failed.'+platform
  async function manifest(fresh) {
    const suffix = fresh ? '.json?check='+Date.now() : '.json'
    const release = JSON.parse(new TextDecoder().decode(await download(suffix,4096)))
    await authenticate(release)
    return release
  }
  async function downloadRelease(release) {
    status({message:'Downloading build '+release.revision+'…'})
    release.bytes = await download('.bin?v='+release.digest,8*1024*1024)
    await unpack(release)
  }
  async function check(manual=false) {
    if (state.busy || state.pending) return
    lastCheck = Date.now()
    status({busy:true,message:'Checking for updates…'})
    try {
      let release = await manifest(manual===true)
      if (release.revision <= state.revision) return status({message:'Up to date'})
      if (release.revision <= Number(localStorage.getItem(failed)))
        return status({message:'Skipped a build that failed to start'})
      try {
        await downloadRelease(release)
      } catch (error) {
        // A CDN may still serve the previous manifest as a new bundle arrives.
        // Only retry a strictly newer signed release, and verify it normally.
        const newer = await manifest(true)
        if (newer.revision <= release.revision) throw error
        await downloadRelease(newer)
        release = newer
      }
      await cache(release)
      status({pending:release.revision,message:'Downloaded · waiting for a quiet moment'})
    } catch {
      status({message:'Update unavailable. Camp will retry automatically.'})
    } finally { status({busy:false}) }
  }
  let url = './app.js', rollback, timeout
  try {
    db = await Promise.race([open(),new Promise((_,reject) => setTimeout(reject,4000))])
    const release = await cache()
    if (release && release.revision > config.revision && release.revision > Number(localStorage.getItem(failed))) {
      const code = await unpack(release)
      url = URL.createObjectURL(new Blob([code],{type:'application/javascript'}))
      status({revision:release.revision})
      // A crash before React mounts leaves the marker for the next launch.
      localStorage.setItem(failed,String(release.revision))
      rollback = () => location.reload()
      timeout = setTimeout(rollback,20000)
    }
  } catch { url = './app.js'; status({revision:config.revision}) }
  const ready = window.campReady
  window.campReady = error => {
    if (error && rollback) return rollback()
    clearTimeout(timeout)
    if (rollback) {
      URL.revokeObjectURL(url)
      localStorage.removeItem(failed)
      rollback = null
    }
    ready(error)
    if (error) return
    const resume = () => {
      if (!document.hidden && Date.now()-lastCheck >= 15*60*1000) check()
    }
    document.addEventListener('visibilitychange',resume)
    window.addEventListener('online',check)
    setInterval(resume,15*60*1000)
    check()
  }
  const script = document.createElement('script')
  script.src = url
  script.onerror = () => rollback ? rollback() : ready(true)
  document.head.append(script)
})()
