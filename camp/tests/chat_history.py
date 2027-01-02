"""Real IndexedDB, synthetic chat keys, two PCs and a linked phone. No live network."""
import hashlib
import re
import json
import os
from pathlib import Path
from playwright.sync_api import sync_playwright

origin='https://camp.minehealth.invalid/'
db={'rev':1,'paired':True,'body':''}
errors=[]
# Exercise the actual gesture privately when supplied. Public test runs use
# a synthetic verifier in the disposable browser, never the production input.
gesture=os.environ.get('CAMP_HISTORY_TEST','🥝🎈')
digest=lambda s:hashlib.sha256(s.encode()).hexdigest()
proof=digest('moonrise-history/v1:'+gesture)
verifier=re.search(r"digest\(proof\)==='([a-f0-9]{64})'",Path('src/duo.js').read_text())[1]
assert verifier in Path('companion/Chat.cs').read_text()
if 'CAMP_HISTORY_TEST' in os.environ:assert digest(proof)==verifier
def serve(route):
    req=route.request
    if req.url.startswith(origin):
        name=req.url[len(origin):] or 'index.html'
        if name=='fixture':
            return route.fulfill(content_type='text/html',body='<title>Fixture</title>')
        if name in ['chatRestore','chatArchive','roomChat','chatLinks']:
            return route.fulfill(content_type='application/javascript',path=Path('src',name+'.js'))
        if name=='app.js':
            js=Path('web',name).read_text().replace('{"url":"","publishableKey":"","guestOnly":false}',
                '{"url":"https://room.invalid","publishableKey":"test","guestOnly":false}')
            assert verifier in js
            return route.fulfill(content_type='application/javascript',body=js.replace(verifier,digest(proof)))
        return route.fulfill(path=Path('web',name))
    assert req.url.startswith('https://room.invalid/rest/v1/rpc/camp_')
    data=req.post_data_json
    if data['op']=='write':
        assert len(data['payload'])<=1048576 and 'private-' not in data['payload']
        if data['expected']!=db['rev']:
            return route.fulfill(headers={'access-control-allow-origin':'*'},json={'error':'conflict'})
        db.update(rev=db['rev']+1,body=data['payload'])
    else:
        assert data['op']=='read'
    route.fulfill(headers={'access-control-allow-origin':'*'},
                  json={**db,'body':db['body'] if data['expected']!=db['rev'] else None})

def client(side,phone=False):
    p=browser.new_page(viewport={'width':320 if phone else 1200,'height':740})
    p.route('**/*',serve)
    p.on('pageerror',lambda e:errors.append(str(e)))
    p.add_init_script("""
      window.WebSocket=class{constructor(){throw Error('offline hints')}}
      window.room=()=>JSON.parse(localStorage.getItem('camp.together.1'))
    """+('window.CampAndroid={post(){}}' if phone else """
      window.chrome=window.chrome||{}
      chrome.webview={addEventListener(){},postMessage(m){if(m.cmd==='pet-reply')window.box=JSON.parse(m.reply)}}
    """))
    p.goto(origin+'fixture')
    p.evaluate("""async ([side,mobile])=>{
      const {sealChat}=await import('./roomChat')
      const secret='1'.repeat(32),thread=[]
      if(side==='host'&&!mobile){
       const {archiveFor}=await import('./chatArchive')
       const digest=async s=>Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256',new TextEncoder().encode(s))),x=>x.toString(16).padStart(2,'0')).join('')
       const archive=archiveFor(secret,digest)
       for(let i=1;i<=245;i++){
        const image=i===2||i===3||i===4?'data:image/jpeg;base64,'+'A'.repeat(185000):''
        const text='private-'+i
        thread.push(await sealChat({id:i.toString(16).padStart(32,'0'),time:1798788937212-(i<=50||i===245?1:0),by:'host',text,image},secret))
       }
       await archive.save({messages:[],thread:thread.slice(0,185)})
       thread.splice(0,185)
       thread[0].guestReaction='✨'
      }
      localStorage.setItem('camp.together.1',JSON.stringify({side,mobile,secret,auth:'test',rev:1,paired:true,
       data:{messages:[],tasks:[],thread},queue:[],seen:[]}))
    }""",[side,phone])
    p.goto(origin)
    p.get_by_text('Continue with current settings',exact=True).click()
    p.wait_for_function('()=>room().petHandle||!!window.CampAndroid')
    return p

def mail(p,op,value='',skip='',room=None,token=''):
    return p.evaluate("""async ([op,value,replyTo,handle,proof])=>{
      window.box=null
      campEvent({type:'pet-mail',ticket:'fixture',request:JSON.stringify({op,value,replyTo,proof,room:handle||room().petHandle})})
      for(let i=0;i<300&&!box;i++)await new Promise(r=>setTimeout(r,10))
      return box
    }""",[op,value,skip,room,token])

def history(p,early=False):
    rows=[]
    cursor=''
    while True:
        result=mail(p,'earlier' if early else 'history',cursor,token=proof if early else '')
        assert len(json.dumps(result))<1100000
        rows=result['chats']+rows
        cursor=result['next']
        if not cursor:return rows

def pump(devices,until):
    for i in range(1250):
        for p in devices:p.evaluate("dispatchEvent(new Event('online'))")
        if until():return
        if i and i%300==0:print('Syncing history, test revision',db['rev'])
        devices[0].wait_for_timeout(120)
    raise AssertionError(('history sync timeout',db['rev'],errors))

with sync_playwright() as pw:
    browser=pw.chromium.launch(executable_path=os.environ.get('CHROME'))
    host=client('host')
    assert mail(host,'history',room='stale').get('error')
    assert len(mail(host,'thread')['chats'])==59
    assert 'private-245' not in str(mail(host,'thread'))
    assert mail(host,'earlier').get('error') and mail(host,'earlier',token='0'*64).get('error')
    assert mail(host,'history',json.dumps([1798788937211,'f'*32])).get('error')
    assert mail(host,'earlier',json.dumps([1798788937212,'f'*32]),token=proof).get('error')
    assert mail(host,'thread-send',gesture).get('error')
    assert mail(host,'thread-send','private-last')['accepted']
    host.wait_for_function('()=>!room().queue.length')
    host.reload()
    host.locator('.pageCamp').wait_for()
    rows=history(host)
    earlier=history(host,True)
    assert [m['text'] for m in rows]==['private-'+str(i) for i in range(51,245)]+['private-last']
    assert [m['text'] for m in earlier]==['private-'+str(i) for i in range(1,51)]+['private-245']
    assert rows[135]['otherReaction']=='✨' and len(earlier[1]['image'])>180000
    assert 'private-' not in host.evaluate('JSON.stringify(localStorage)')
    assert not host.evaluate("""async()=>{
      const db=await new Promise(resolve=>indexedDB.open('camp.moonrise').onsuccess=e=>resolve(e.target.result))
      const req=db.transaction('messages').objectStore('messages').getAll()
      return new Promise(resolve=>req.onsuccess=()=>resolve(JSON.stringify(req.result).includes('private-')))
    }""")
    print('PASS restart, encrypted storage, 246 messages, equal times, large photos, paging, reactions and stale handles')
    guest=client('guest')
    guest.wait_for_function('()=>room().rev>=2')
    assert len(history(guest))==59 and len(history(guest,True))==1
    assert mail(guest,'history-sync')['accepted']
    pump([guest,host],lambda: guest.evaluate("room().data.recall?.done?.includes('host')"))
    copied=history(guest)
    assert len(copied)==195 and history(guest,True)[1]['image']==earlier[1]['image']
    assert not copied[1]['mine'] and copied[135]['mineReaction']=='✨'
    assert len(mail(guest,'thread')['chats'])==59
    print('PASS linked PC retrieves missing texts and multipart photos without changing the live window')
    mobile=client('host',True)
    pump([mobile,guest],lambda: guest.evaluate("!room().data.recall") and mobile.evaluate("!room().data.recall"))
    mobile.locator('.settings').click()
    def enter(value):
        mobile.get_by_label('Quick access',exact=True).fill(value)
        mobile.get_by_role('button',name='Open quick access').click()
    enter('🍪️ 🍪️')
    dialog=mobile.locator('dialog.moonPhone[open]')
    dialog.get_by_text('private-last',exact=True).wait_for()
    def tap(name):dialog.get_by_role('button',name=name,exact=True).click()
    assert dialog.locator('.moonLog').evaluate("el=>el.clientHeight>160")
    tap('Sync history')
    assert not dialog.locator('[role=alert]').count(),dialog.locator('[role=alert]').all_inner_texts()
    pump([mobile,host,guest],lambda: mobile.evaluate("room().data.recall?.by==='mobile'"))
    pump([mobile,host,guest],lambda: mobile.evaluate("!room().data.recall"))
    tap('Older')
    dialog.get_by_text('private-186',exact=True).wait_for()
    assert dialog.evaluate("el=>el.scrollWidth<=el.clientWidth+1")
    tap('Older')
    dialog.get_by_text('private-146',exact=True).wait_for()
    tap('Older')
    tap('Older')
    dialog.get_by_text('private-51',exact=True).wait_for()
    assert not dialog.get_by_text('private-50',exact=True).count()
    assert dialog.get_by_role('button',name='Oldest',exact=True).is_disabled()
    tap('Newer')
    tap('Newer')
    tap('Newer')
    dialog.get_by_text('private-186',exact=True).wait_for()
    tap('Latest')
    dialog.get_by_text('private-last',exact=True).wait_for()
    tap('Close Moonrise')
    enter('cookie')
    dialog.get_by_text('Nothing new',exact=True).wait_for()
    dialog.get_by_label('Message',exact=True).fill('🍪\u200b🍪')
    dialog.get_by_text('private-last',exact=True).wait_for()
    assert not dialog.get_by_label('Message',exact=True).input_value()
    entry=dialog.get_by_label('Message',exact=True)
    assert 'private-245' not in dialog.inner_text()
    entry.fill(gesture[::-1])
    assert entry.input_value()==gesture[::-1]
    entry.fill(gesture)
    dialog.get_by_text('private-245',exact=True).wait_for()
    assert not entry.input_value() and 'private-last' not in dialog.inner_text()
    tap('Older')
    dialog.get_by_text('private-3',exact=True).wait_for()
    tap('Older')
    dialog.get_by_text('private-1',exact=True).wait_for()
    entry.fill('🍪🍪')
    dialog.get_by_text('private-last',exact=True).wait_for()
    assert not dialog.get_by_text('private-1',exact=True).count()
    tap('Close Moonrise')
    enter(gesture)
    dialog.get_by_text('private-245',exact=True).wait_for()
    tap('Latest')
    dialog.get_by_text('Nothing new',exact=True).wait_for()
    assert gesture not in mobile.evaluate('JSON.stringify(localStorage)')
    tap('Close Moonrise')
    enter('🍪🍪')
    dialog.get_by_text('private-last',exact=True).wait_for()
    assert 'private-245' not in dialog.inner_text()
    print('PASS strict cutoff, private view, wrong order, cookies, paging, quick access and relock')
    print('PASS 320px phone history sync, cookie variants, older, newer, latest and relock')
    text='private-request retained outside the live window'
    assert mail(host,'request',json.dumps(dict(kind='other',text=gesture))).get('error')
    sent=mail(host,'request',json.dumps(dict(kind='other',text=text)))
    assert sent['accepted']
    host.wait_for_function('()=>!room().queue.length')
    assert next(m for m in history(host) if m['id']==sent['sentId'])['request']==dict(kind='other',text=text)
    assert text not in host.evaluate('JSON.stringify(localStorage)') and text not in db['body']
    host.evaluate("""async()=>{
      const r=room(),{appendChat,sealChat}=await import('./roomChat')
      for(let i=0;i<60;i++){
        const id=crypto.randomUUID().replaceAll('-','')
        r.data.thread=appendChat(r.data.thread,await sealChat({id,by:'host',time:Date.now(),text:'Newer message'},r.secret))
      }
      localStorage.setItem('camp.together.1',JSON.stringify(r))
    }""")
    host.goto(origin+'#Camp/requests')
    host.reload()
    host.locator('.requestInbox').get_by_text(text,exact=True).wait_for()
    assert all(m['id']!=sent['sentId'] for m in mail(host,'thread')['chats'])
    print('PASS request survives the live window and remains sealed in saved history and Room storage')
    for i in range(23):
        assert mail(host,'request',json.dumps(dict(kind='feature',text='Request '+str(i))))['accepted']
    host.wait_for_function('()=>!room().queue.length&&room().data.requests.length===24')
    assert 'inbox is full' in mail(host,'request',json.dumps(dict(kind='bug',text='Overflow')))['error']
    assert mail(host,'thread-send','Ordinary chat still works')['accepted']
    host.locator('.requestInbox article').filter(has_text=text).get_by_role('button',name='Resolve').click()
    assert mail(host,'request',json.dumps(dict(kind='bug',text='Replacement')))['accepted']
    host.wait_for_function('id=>!room().queue.length&&room().data.requests.length===24&&!room().data.requests.some(r=>r.id===id)',arg=sent['sentId'])
    print('PASS full request inbox preserves open requests, allows chat and reclaims the oldest resolved item')
    host.evaluate("""()=>{
      const r=room();r.secret='2'.repeat(32);r.data={messages:[],tasks:[]}
      localStorage.setItem('camp.together.1',JSON.stringify(r))
    }""")
    host.reload()
    host.locator('.pageCamp').wait_for()
    assert not history(host) and not history(host,True)
    assert not errors,errors
    print('PASS different room cannot see saved messages')
    browser.close()
