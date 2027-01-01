"""Exercise real IndexedDB transactions and encrypted sync in a disposable origin."""
import os
from pathlib import Path
from playwright.sync_api import sync_playwright


def serve(route):
    name = route.request.url.split('/')[-1]
    if not name:
        return route.fulfill(content_type='text/html', body='<title>Cache test</title>')
    source = Path('src', name if name.endswith('.js') else name+'.js').read_text()
    # Provide just the non-module dependencies of the unbundled source.
    source = source.replace("import {useSyncExternalStore} from 'react'", "")
    source = source.replace("import syllabus from './boards.json'", "const syllabus=[]")
    source = source.replace("require('./cloud.json')", "{url:'',publishableKey:''}")
    route.fulfill(content_type='application/javascript', body=source)


with sync_playwright() as pl:
    browser = pl.chromium.launch(executable_path=os.environ.get('CHROME'))
    page = browser.new_page()
    page.route('**/*', serve)
    page.goto('https://camp.minehealth.invalid/')
    page.evaluate("""async()=>{
      const s=await import('./store')
      await s.init()
      Date.now=()=>Date.parse('2026-12-30T18:29:59Z')
      await s.batch(Array.from({length:1536},(_,i)=>['task/'+i,{id:i}]))
    }""")
    page.reload()
    page.evaluate("""async()=>{
      const s=await import('./store'),b=await import('./bridge')
      function check(ok,label){if(!ok)throw Error(label)}
      await s.init()
      const rows=s.all('task')
      check(rows.length===1536&&rows.every(r=>s.get('task/'+r.id)===r),'batch read')
      rows.reverse().pop()
      check(s.all('task').length===1536&&s.all('task')[0].id===0,'independent stable lists')
      Date.now=()=>Date.parse('2026-12-30T18:29:59Z')
      const yesterday=s.day(-1),today=s.day(),key='tick/'+today+'/walk'
      await s.put('tick/'+yesterday+'/walk',true)
      check(s.profile().streak===1&&s.all('tick/'+today).length===0,'yesterday')
      const pending=s.put(key,true)
      check(s.checks(today)===0,'no optimistic state')
      await pending
      const profile=s.profile()
      check(profile.streak===2&&profile.total_xp===20&&s.all('tick/'+today)[0],'nested views')
      profile.level=99
      check(s.profile().level===1,'profile copy')
      const version=s.syncVersion()
      await s.put('local/test','secret')
      check(s.syncVersion()===version&&!s.snapshot().records['local/test'],'private write')
      await s.batch([[key,false],['task/bad',()=>0]]).then(()=>check(false,'must abort'),()=>{})
      check(s.syncVersion()===version&&s.checks(today)===1,'rollback')
      await s.merge({schema:'camp.2',records:{[key]:{t:Date.now()+1,id:'remote',v:null}}})
      check(!s.checks(today)&&!s.all('tick/'+today).length&&s.profile().streak===1,'merged deletion')
      Date.now=()=>Date.parse('2026-12-30T18:30:00Z')
      check(s.profile().streak===0,'IST rollover')

      await s.put('local/link',{mode:'cloud',url:'https://example.org',pass:'test'})
      let rev=1,body='',reads=0,writes=0,snapshots=0
      const stringify=JSON.stringify
      JSON.stringify=(obj,...args)=>{
        if(obj?.schema==='camp.2')snapshots++
        return stringify(obj,...args)
      }
      window.fetch=async(url,opts)=>{
        if(opts.method==='PUT'){
          body=opts.body
          rev++
          if(++writes===1)await s.put('task/concurrent',{id:'concurrent'})
        }else reads++
        return new Response(body,{headers:{etag:String(rev)}})
      }
      await b.sync()
      await b.sync()
      const saved=await b.openBox(body,'test')
      check(writes===2&&saved.records['task/concurrent']&&!saved.records['local/test'],'concurrent edit')
      await s.put('local/test',2)
      await b.sync()
      check(reads===3&&writes===2&&snapshots===2&&b.status().ok,'idle poll')
      saved.records['tick/'+s.day()+'/walk']={v:true,t:Date.now(),id:'other'}
      body=await b.seal(saved,'test')
      rev++
      await b.sync()
      check(reads===4&&writes===2&&s.checks(s.day())===1,'remote edit after idle')
    }""")
    browser.close()
print('Batched load, cached views, rollback, rollover and encrypted polling passed')
