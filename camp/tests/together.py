from playwright.sync_api import expect,sync_playwright
import hashlib,os,secrets,json
from datetime import datetime,timezone,timedelta
from pathlib import Path
url='https://camp.minehealth.invalid/'
seed=secrets.token_hex(16)
owner=hashlib.sha256(('camp-duo-owner:'+seed).encode()).hexdigest()
db=dict(rev=0,body='',paired=False,expires=None)
auth={'host':owner}
offline=set()
conflict=[True]
loseJoin=[True]
errors=[]
with sync_playwright() as pl:
 br=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 def page(guest=False,phone=False):
  p=br.new_page(viewport={'width':1920,'height':1056})
  p.on('pageerror',lambda e:errors.append(str(e)))
  p.on('dialog',lambda d:d.accept())
  p.set_default_timeout(20000)
  folder=Path('web')
  def serve(route):
   req=route.request
   if req.url.startswith(url):
    if req.url.startswith(url+'pack-'):return route.fulfill(path=Path('companion/res/packs')/req.url.split('/')[-1])
    if req.url in (url+'emoji.txt',url+'emoji.png'):return route.fulfill(path=Path('companion/res')/req.url.split('/')[-1])
    if req.url==url+'worker.html':return route.fulfill(content_type='text/html',body='<meta charset="utf-8"><script src="roomWorker.js"></script>')
    if req.url in (url+'app.js',url+'roomWorker.js'):
     js=(folder/req.url.split('/')[-1]).read_text(encoding='utf8')
     empty='{"url":"","publishableKey":"","guestOnly":false}'
     assert empty in js, 'Build with the default empty Together settings'
     # This test only contacts its in-memory route, even if it fails midway.
     settings=json.dumps(dict(url='https://together.invalid',publishableKey='offline-fixture',guestOnly=False))
     return route.fulfill(content_type='application/javascript',body=js.replace(empty,settings))
    return route.fulfill(path=folder/(req.url.split('/')[-1] or 'index.html'))
   assert req.url.endswith(('camp_duo','camp_pocket'))
   if p in offline:return route.abort()
   assert req.url.startswith('https://together.invalid/rest/v1/rpc/')
   assert req.headers['apikey']=='offline-fixture'
   headers={'access-control-allow-origin':'*'}
   def reply(**kw):return route.fulfill(headers=headers,json=kw)
   r=req.post_data_json
   op=r['op']
   key=r['authkey']
   if req.url.endswith('camp_pocket'):
    base=dict(rev=db['rev'],paired=True,linked=bool(auth.get('mobile')),expires=auth.get("until"))
    if op=='issue' and key in (owner,auth.get('android')):
     assert r['payload'].startswith('MH2.')
     base['expires']=(datetime.now(timezone.utc)+timedelta(minutes=10)).isoformat()
     auth.update(pt=r['ticket'],box=r['payload'],until=base['expires'])
     return reply(**base)
    if op=='status' and key in (owner,auth.get('android')):
     if auth.get('denyAdmin'):return reply(error='denied')
     return reply(**base)
    if op=='claim_pc' and key==owner and auth.get('pt')==r['ticket']:
     auth['pc_digest']=r['payload']
     return reply(**base,box=auth['box'],body=db['body'])
    if hashlib.sha256(key.encode()).hexdigest()==auth.get('pc_digest'):auth['mobile']=key
    if op=='claim' and auth.get('pt')==r['ticket']:
     auth['mobile']=key
     return reply(**base,box=auth['box'],body=db['body'])
    if op=='revoke' and key in [owner,auth.get('mobile')]:
     auth.pop('mobile',None)
     auth.pop('pc_digest',None)
     auth.pop('until',None)
     return reply(**{**base,'linked':False})
    if key!=auth.get('mobile'):return reply(error='denied')
    if op=='ack':return reply(**base)
   if op=='setup' and key==owner:
    auth['setup']=r['ticket']
    return reply(rev=db['rev'])
   if op=='activate':
    if r['ticket']!=auth.get('setup'):return reply(error='denied')
    del auth['setup']
    auth['android']=key
    return reply(rev=db['rev'])
   if op=='invite' and key in (owner,auth.get('android')):
    auth['ticket']=r['ticket']
    db.update(expires=(datetime.now(timezone.utc)+timedelta(minutes=15)).isoformat())
   elif op=='join' and r['ticket']==auth.get('ticket'):
    auth['guest']=key
    del auth['ticket']
    db.update(paired=True,expires=None)
    if loseJoin[0]:
     db['rev']+=1
     loseJoin[0]=False
     return route.abort()
   elif op=='join' and key==auth.get('guest'):return reply(**db)
   elif key not in (owner,auth.get('guest'),auth.get('mobile'),auth.get('android')):return reply(error='denied')
   elif op=='write':
    if conflict[0]:
     conflict[0]=False
     db['rev']+=1
     return reply(error='conflict')
    if db['rev']!=r['expected']:return reply(error='conflict')
    assert r['payload'].startswith('MH2.') and all(x not in req.post_data for x in ['Physics','Private','....',seed])
    db['body']=r['payload']
   elif op=='close':
    auth.pop('guest',None)
    auth.pop('ticket',None)
    db.update(body='',paired=False,expires=None)
   else:assert op=='read'
   if op!='read':db['rev']+=1
   return reply(**{**db,'body':db['body'] if op in ('read','join') and r.get('expected')!=db['rev'] else None})
  p.route('https://**/*',serve)
  p.add_init_script("""
   window.outgoing=[]
   window.WebSocket=class {
    constructor(){window.wire=this;this.readyState=1;setTimeout(()=>this.onopen(),5)}
    close(){this.readyState=3;this.onclose()}
    send(raw){
     const m=JSON.parse(raw)
     if(m.event==='phx_join'||m.event==='heartbeat')
      this.onmessage({data:JSON.stringify({...m,event:'phx_reply',payload:{status:'ok'}})})
     if(m.event==='broadcast')outgoing.push(m)
    }
   }
  """)
  if not phone:p.add_init_script("""window.chrome=window.chrome||{};window.signals=[];window.guards=[];window.notices=[];window.petFrames=[];window.chrome.webview={addEventListener(){},postMessage(m){
    if(m.cmd==='room-ready')window.workerStatus=m.error;
    if(m.cmd==='pet-reply')window.mail=JSON.parse(m.reply);
    if(m.cmd==='duo-key')window.campEvent({type:'duo-key',value:'%s'});
    if(m.cmd==='forest-frame')petFrames.push(JSON.parse(m.model));if(m.cmd==='forest-react')notices.push(m);if(m.cmd==='guard')guards.push(m);if(m.cmd==='leaf')notices.push(m);if(m.cmd==='duo-signal')signals.push(m);
   }}"""%('' if guest else seed))
  if phone:
   p.set_viewport_size({'width':390,'height':844})
   p.add_init_script("""
    window.phoneEvents=[];
    window.CampAndroid={roomFeatures:()=>true,packEmotes:()=>true,linkPreviews:()=>true,post:raw=>{
     const m=JSON.parse(raw);phoneEvents.push(m);
     if(m.cmd==='link-preview')queueMicrotask(()=>campEvent({type:'link-preview',id:m.id,body:btoa(
      '<meta property="og:title" content="Example Reading List"><meta name="description" content="A linked resource &amp; notes"><img src="https://external.invalid/pixel">')}));
    }}
   """)
   p.add_init_script(path=Path(__file__).with_name('camera.js'))
  p.goto(url);p.get_by_text('Continue with current settings',exact=True).click()
  p.locator('.pageCamp').wait_for()
  p.locator('#gate').wait_for(state='detached')
  p.evaluate('document.fonts.ready')
  return p
 def scan(p,pc):
  img=pc.locator('canvas[aria-label="Private room QR"]').evaluate("e=>e.toDataURL()")
  click(p,'Scan room QR')
  p.get_by_text('Center the square',exact=False).wait_for()
  p.evaluate('src=>drawCode(src)',img)
  p.locator('.roomCamera').wait_for(state='detached')
  assert p.evaluate("stream.getTracks()[0].readyState==='ended'")
 def click(p,label):p.get_by_role('button',name=label,exact=True).first.click()
 def wait(p,expr):
  for _ in range(100):
   if p.evaluate(expr):return
   p.wait_for_timeout(110)
  raise AssertionError(expr)
 def flush(p):wait(p,"JSON.parse(localStorage.getItem('camp.together.1')).queue.length===0")
 def sync(p):p.evaluate("dispatchEvent(new Event('online'))")
 def add(p,title):
  p.get_by_label('Shared task',exact=True).fill(title)
  click(p,'Add shared task')
 def pet(p,op,room='',value='',coat=0,image='',replyTo=''):
  return p.evaluate("""async request=>{
   window.mail=null
   campEvent({type:'pet-mail',ticket:'test',request:JSON.stringify(request)})
   for(let i=0;i<150&&!window.mail;i++)await new Promise(resolve=>setTimeout(resolve,10))
   return window.mail
  }""",dict(op=op,room=room,value=value,coat=coat,image=image,replyTo=replyTo))
 a=page()
 assert not pet(a,'status')['paired']
 a.evaluate("campEvent({type:'native-status',status:{target:2,current:1,phase:'ready'}})")
 a.locator(".settings .updateMark").wait_for()
 a.evaluate("campEvent({type:'native-status',status:{current:2,phase:'current'}})")
 a.locator(".settings .updateMark").wait_for(state="detached")
 a.get_by_placeholder('Add one clear task').fill('Private physics notes')
 click(a,'Add quest')
 a.get_by_label('Complete Private physics notes').wait_for()
 cat=a.locator('.scene .cat')
 cat.click()
 cat.locator('.heartPop').wait_for()
 cat.click()
 cat.locator('.temper').wait_for()
 cat.locator('.temper').wait_for(state='detached')
 assert not cat.locator('.heartPop').count()
 a.screenshot(path='../Wide34.png')
 for w in [320,390,550,768,876,965,968,1024,1141,1240,1366,1920]:
  a.set_viewport_size({'width':w,'height':1056})
  assert a.evaluate("document.documentElement.scrollWidth<=innerWidth+1"),w
  assert a.evaluate("[...document.querySelectorAll('.bar>a,.bar nav a')].every(e=>e.scrollWidth<=e.clientWidth+2)"),('nav',w)
 a.goto(url+'#Miso')
 click(a,'More emotes')
 picker=a.locator('dialog.stampBook[open]')
 picker.get_by_text('Open Room').wait_for()
 assert picker.locator('.stampChoices button').count()==17
 for width in [320,390,768,1280]:
  a.set_viewport_size({'width':width,'height':750})
  assert picker.evaluate('(p)=>p.scrollWidth<=p.clientWidth+1 && p.getBoundingClientRect().right<=innerWidth'),width
  for button in picker.locator('.stampChoices button').all():
   assert button.evaluate('(b)=>b.scrollWidth<=b.clientWidth+1'),button.inner_text()
  if width==390:
   click(a,'Boop')
   picker.screenshot(path='../Emotes-preview.png')
 a.set_viewport_size({'width':1920,'height':1056})
 click(a,'Open Room')
 wait(a,"typeof window.chrome.webview.postMessage==='function'")
 click(a,'Create invite')
 code=a.locator('.invite').inner_text()
 assert len(code)==43
 a.evaluate('''Object.defineProperty(navigator,'clipboard',{value:{writeText:async text=>{window.copied=text}}})''')
 click(a,'Copy invite')
 assert a.evaluate('window.copied')==code
 b=page(True)
 b.locator('.duoLink').click()
 b.get_by_label('Team invitation').wait_for()
 assert not b.get_by_text('Create invite').count()
 for invalid in ['PHONE-'+code[4:],code[4:],'DUO-1234']:
  b.get_by_label('Team invitation').fill(invalid)
  assert not b.get_by_role('button',name='Join room').count()
 b.evaluate('''v=>Object.defineProperty(navigator,'clipboard',{value:{readText:async()=>v}})''',code)
 click(b,'Paste & join')
 b.locator('.sharedList').wait_for()
 sync(a)
 a.locator('.sharedList').wait_for()
 print('Paired host and guest bundles, checked desktop widths',flush=True)
 add(a,'Physics worksheet')
 flush(a)
 sync(b)
 click(b,'Check Physics worksheet')
 add(b,'Review the chapter together')
 flush(b)
 sync(a)
 a.get_by_text('Review the chapter together').wait_for()
 assert a.get_by_label('Check Physics worksheet').get_attribute('aria-pressed')=='true'
 assert 'Private physics notes' not in b.evaluate('JSON.stringify(localStorage)')
 b.locator('.brand').click()
 a.get_by_label('Personal notes').fill('Local only 🌙')
 a.reload()
 assert a.get_by_label('Personal notes').input_value()=='Local only 🌙'
 assert 'Local only' not in a.evaluate("localStorage.getItem('camp.together.1')")
 b.bring_to_front()
 b.locator('.duoLink').click()
 assert not b.get_by_label('Personal notes').input_value()
 assert 'Morse' not in a.locator('body').inner_text()
 a.bring_to_front()
 a.screenshot(path='../OurCamp34.png')
 for w in [320,390,768,876,1100,1920]:
  a.set_viewport_size({'width':w,'height':1056})
  assert a.evaluate("document.documentElement.scrollWidth<=innerWidth+1"),('room',w)
 print('Merged tasks and device-only scratchpad passed',flush=True)
 def emote(page,label):
  click(page,'Emotes')
  click(page,label)
  click(page,'Send to room')
 a.bring_to_front()
 a.evaluate("campEvent({type:'emotes'})")
 a.locator('dialog.stampBook[open]').wait_for()
 click(a,'Zoomies')
 a.locator('dialog.stampBook[open]').screenshot(path='../Emotes-paired.png')
 a.keyboard.press('Escape')
 assert not a.locator('.stampMessage').count()
 emote(a,'Zoomies')
 flush(a)
 b.bring_to_front()
 sync(b)
 b.get_by_label('Replay Zoomies').wait_for()
 assert b.locator('.incoming .stampMessage').count()==1
 b.locator('.stampArrival').wait_for()
 click(b,'Dismiss emote')
 assert 'Zoomies' not in db['body'] and 'zoom' not in db['body']
 click(b,'Replay Zoomies')
 b.locator('.incoming .stampMessage .textbtn').first.click()
 click(b,'Solid work')
 click(b,'Send to room')
 flush(b)
 a.bring_to_front()
 sync(a)
 a.get_by_label('Replay Solid work').wait_for()
 assert a.locator('.incoming .stampMessage').count()==1
 a.reload()
 a.get_by_label('Replay Solid work').wait_for()
 assert not a.locator('.stampArrival').count()
 offline.add(a)
 emote(a,'High five')
 a.get_by_text('Queued',exact=True).wait_for()
 a.locator('.roomStatus').get_by_text('Offline',exact=False).wait_for()
 offline.clear()
 sync(a)
 flush(a)
 sync(b)
 b.get_by_label('Replay High five').wait_for()
 assert b.get_by_label('Replay High five').count()==1
 print('PASS emote preview, direct replies, replay, reconnect and history',flush=True)
 ra,rb=pet(a,'status')['room'],pet(b,'status')['room']
 assert ra and rb and ra!=rb
 def relay_signal(sender,recipient):
  sender.wait_for_function("outgoing.length>0",timeout=3000)
  msg=sender.evaluate("outgoing.pop()")
  assert 'typing' not in str(msg) and 'refresh' not in str(msg) and seed not in str(msg)
  recipient.evaluate("m=>wire.onmessage({data:JSON.stringify(m)})",msg)
 for sender,recipient,room in [(a,b,ra),(b,a,rb)]:
  sender.evaluate("outgoing.length=0")
  assert pet(sender,'typing',room,'1')['accepted']
  relay_signal(sender,recipient)
  assert pet(recipient,'thread')['typing'] and not pet(sender,'thread')['typing']
  if sender==a:
   assert pet(sender,'typing',room,'0')['accepted']
   relay_signal(sender,recipient)
  else:recipient.wait_for_timeout(4600)
  assert not pet(recipient,'thread')['typing']
 print('PASS two-way encrypted typing, stop and lost-stop expiry',flush=True)
 assert pet(a,'write',rb,'do not send').get('error')
 assert pet(a,'write',ra,'a'*241).get('error')
 assert pet(a,'emote',ra,'invalid').get('error')
 oldurl=a.url
 offline.add(a)
 assert pet(a,'emote',ra,'hug',2)['accepted']
 assert pet(a,'write',ra,'Hello 🌙')['accepted']
 assert a.url==oldurl and not a.locator('dialog.stampBook[open]').count()
 assert pet(a,'notes',ra)['notes'][-1]['pending']
 offline.clear()
 sync(a)
 flush(a)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.messages.some(m=>m.emote==='hug' && m.coat===2)")
 inbox=pet(b,'notes',rb)
 assert inbox['notes'][-2]['emote']=='hug' and not inbox['notes'][-2]['mine']
 note=inbox['notes'][-1]
 assert 'plain' not in note and note['code'].startswith('.... . .-.. .-.. ---')
 assert pet(b,'reveal',rb,note['id'])['plain']=='HELLO 🌙'
 assert pet(b,'write',rb,'Got it!')['accepted']
 flush(b)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.messages.at(-1).by==='guest'")
 assert pet(a,'reveal',ra,pet(a,'notes',ra)['notes'][-1]['id'])['plain']=='GOT IT!'
 assert pet(a,'emote',ra,'meow',2)['accepted']
 assert pet(a,'emote',ra,'meow',2).get('error')
 flush(a)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.messages.some(m=>m.emote==='meow' && m.coat===2)")
 mk=pet(b,'peek')
 assert mk['meowId'] and mk['meowCoat']==2
 assert mk['incomingId']==pet(a,'peek')['incomingId']==''
 assert 'incomingId' not in pet(b,'status') and 'incomingId' not in inbox
 assert pet(a,'status')['meowAt']>0
 before=pet(b,'notes',rb)['notes']
 assert pet(a,'thread-send',rb,'wrong room').get('error')
 offline.add(a)
 assert pet(a,'thread-send',ra,'Hello partner 📚')['accepted']
 assert pet(a,'thread')['chats'][-1]['pending']
 assert pet(a,'peek')['incomingId']==''
 assert 'Hello partner' not in a.evaluate("JSON.stringify(localStorage)")
 assert not pet(a,'status')['pending']
 offline.clear()
 testimg='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=='
 assert pet(a,'chat',ra,'',image=testimg)['accepted']
 assert pet(a,'chat',ra,'',image='not-an-image')['error']
 assert pet(a,'chat',ra,'x'*2001)['error']
 flush(a)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread?.length===2")
 peek=pet(b,'peek')
 assert set(peek)==set('paired online quiet room pending meowAt incomingId meowId meowTime meowCoat callRing'.split())
 assert 'Hello partner' not in str(peek) and testimg not in str(peek)
 cl=pet(b,'thread')
 brief=pet(b,'thread',rb,cl['tag'])
 assert brief['unchanged'] and 'chats' not in brief and 'Hello partner' not in str(brief)
 assert pet(b,'dismiss',rb)['accepted']
 assert pet(b,'thread')['chats']==cl['chats']
 assert peek['incomingId']==cl['incomingId']==cl['chats'][-1]['id']
 assert pet(a,'peek')['incomingId']==''
 assert len(cl['chats'])==2 and cl['chats'][0]['text']=='Hello partner 📚' and not cl['chats'][0]['mine'] and cl['chats'][1]['image'].startswith('data:image/png')
 assert pet(b,'notes',rb)['notes']==before
 assert 'Hello partner' not in b.evaluate("JSON.stringify(localStorage)") and testimg not in b.evaluate("JSON.stringify(localStorage)")
 assert b.get_by_text('Hello partner',exact=False).count()==0 and not b.locator('.letterLog img[src^="data:image/"]').count()
 for msg in cl['chats']:
  assert not pet(b,'reveal',rb,msg['id']).get('plain')
 assert pet(b,'chime',rb,coat=3)['accepted']
 assert pet(b,'chime',rb,coat=3).get('error') and pet(b,'emote',rb,'meow',2).get('error')
 assert pet(b,'thread-send',rb,'reply 🐈',replyTo=cl['chats'][0]['id'])['accepted']
 flush(b)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread?.length===3")
 assert pet(a,'peek')['meowCoat']==3
 response=pet(a,'thread')['chats'][-1]
 assert pet(a,'peek')['incomingId']==response['id']
 assert pet(b,'peek')['incomingId']==peek['incomingId']
 print('PASS private incoming IDs for photos and replies, independent of own sends, notes and meows',flush=True)
 assert response['text']=='reply 🐈' and response['replyTo']==cl['chats'][0]['id']
 assert pet(b,'notes',rb)['notes']==before
 # Reactions can be changed independently. Private notices don't count as unread messages.
 target=response['id']
 assert pet(a,'reaction',ra,'bad',replyTo=target).get('error')
 assert pet(a,'reaction',ra,'😭',replyTo=target)['accepted']
 assert pet(a,'opened',ra)['accepted']
 flush(a)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.opened?.host")
 lines=pet(b,'thread')['chats']
 assert lines[-1]['system'] and lines[-2]['otherReaction']=='😭'
 assert pet(b,'peek')['incomingId']==peek['incomingId']
 assert pet(b,'reaction',rb,'✨',replyTo=target)['accepted']
 flush(b)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.at(-1).guestReaction==='✨'")
 assert pet(a,'reaction',ra,'😭',replyTo=target)['accepted']
 assert pet(a,'thread')['chats'][-1]['otherReaction']=='✨' and not pet(a,'thread')['chats'][-1]['mineReaction']
 flush(a)
 assert pet(b,'notes',rb)['notes']==before
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.at(-1).hostReaction===''")
 # Simulate a 3.7.24 cache plus a queued message on an offline, linked PC.
 old=page(True)
 offline.add(old)
 cached=b.evaluate("JSON.parse(localStorage.getItem('camp.together.1'))")
 legacy=dict(id=secrets.token_hex(16),by='host',time=1234,code='.... ..',text='Older text',image=testimg)
 cached['data']['messages'].append(legacy)
 cached['queue'].append(dict(kind='message',value={**legacy,'id':secrets.token_hex(16),'by':'guest','text':'Queued legacy'}))
 old.evaluate("v=>localStorage.setItem('camp.together.1',JSON.stringify(v))",cached)
 old.reload()
 old.locator('.pageCamp').wait_for()
 old.locator('.duoLink').click()
 old.locator('.sharedList').wait_for()
 handle=pet(old,'status')['room']
 assert pet(old,'notes',handle)['notes']==before and not pet(old,'reveal',handle,legacy['id']).get('plain')
 assert 'Older text' not in old.locator('body').inner_text() and 'Queued legacy' not in old.locator('body').inner_text()
 assert len(pet(old,'thread')['chats'])==4  # Both earlier legacy messages are hidden.
 assert pet(old,'peek')['incomingId']==peek['incomingId']
 offline.clear()
 sync(old)
 flush(old)
 assert 'Older text' not in old.evaluate('JSON.stringify(localStorage)') and 'Queued legacy' not in old.evaluate('JSON.stringify(localStorage)')
 old.close()
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread?.length===5")
 assert len([m for m in pet(b,'thread')['chats'] if not m.get('system')])==3
 assert 'Older text' not in str(pet(b,'thread')['chats'])
 assert b.evaluate("JSON.parse(localStorage.getItem('camp.together.1')).data.thread.every(m=>m.body&&!m.text)")
 assert pet(b,'notes',rb)['notes']==before
 print('PASS existing and queued messages migrate out of Notes',flush=True)
 gif='data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///ywAAAAAAQABAAACAUwAOw=='
 b.evaluate("outgoing.length=0")
 assert pet(b,'thread-send',rb,'',image=gif)['accepted']
 flush(b)
 relay_signal(b,a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread?.length===6")
 assert pet(a,'thread')['chats'][-1]['image']==gif
 assert gif not in a.evaluate('JSON.stringify(localStorage)')
 print('PASS GIF delivery, realtime refresh and unchanged thread replies',flush=True)
 print('PASS sealed partner chat, pending, private meow, two-way emoji, photos and Morse isolation',flush=True)
 assert not any(k in inbox for k in ['tasks','secret','auth','code','profile'])
 print('PASS in-pet emote, meow cooldown, offline note, decode, reply, room validation and no window switch',flush=True)
 offline.add(a)
 add(a,'Read the next section')
 a.locator('.roomStatus').get_by_text('Offline',exact=False).wait_for()
 add(b,'Pack books')
 flush(b)
 offline.clear()
 sync(a)
 flush(a)
 a.get_by_text('Pack books').wait_for()
 sync(b)
 b.get_by_text('Read the next section').wait_for()
 click(a,'My phone')
 click(a,'Create phone code')
 a.locator('dialog summary').click()
 mobilecode=a.locator('dialog .invite').inner_text()
 mobile=page(phone=True)
 mobile.locator('.duoLink').click()
 mobile.get_by_label('Phone setup or link code').fill(code)
 assert mobile.get_by_role('button',name='Enable hosting').is_disabled()
 scan(mobile,a)
 click(a,'Close phone link')
 click(mobile,'Link this phone')
 mobile.get_by_text('Pack books').wait_for()
 mobile.locator('.settings .moonStar').wait_for()
 mobile.locator('.settings').click()
 def enter(code):
  mobile.get_by_label('Quick access',exact=True).fill(code)
  click(mobile,'Open quick access')
 dialog=mobile.locator('dialog.moonPhone[open]')
 entry=mobile.get_by_label('Message',exact=True)
 enter('wrong')
 assert not dialog.count()
 enter('cookie')
 dialog.get_by_text('Hello partner 📚',exact=True).first.wait_for()
 mobile.locator('.settings .moonStar').wait_for(state='detached')
 click(mobile,'Star notifications')
 assert mobile.evaluate("phoneEvents.some(e=>e.cmd==='room-alerts'&&e.enabled)")
 dialog.get_by_text('reply 🐈',exact=False).first.click()
 click(mobile,'Reply')
 entry.fill('Mobile reply')
 click(mobile,'Send message')
 dialog.get_by_text('Mobile reply',exact=False).wait_for()
 for w in [320,390]:
  mobile.set_viewport_size({'width':w,'height':740})
  assert dialog.evaluate("p=>[p,p.querySelector('form'),p.querySelector('section')].every(el=>el.scrollWidth<=el.clientWidth+1)")
 for kind in ['hearts','flowers']:
  dialog.get_by_role('button',name='Send '+kind,exact=True).wait_for()
 click(mobile,'Emoji')
 assert dialog.locator('.moonFaces button').count()>=420
 click(mobile,'Emoji')
 wait(mobile,"(()=>{const p=document.querySelector('.moonLog');return p.scrollHeight-p.scrollTop-p.clientHeight<3})()")
 mobile.screenshot(path='../Moonrise-phone.png')
 flush(mobile)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.length===7")
 assert pet(b,'thread')['chats'][-1]['text']=='Mobile reply'
 entry.press("'")
 dialog.wait_for(state='detached')
 assert 'Mobile reply' not in mobile.evaluate('JSON.stringify(localStorage)')
 assert not mobile.locator('.settings .moonStar').count()
 assert pet(b,'thread-send',rb,'New on phone')['accepted']
 flush(b)
 sync(mobile)
 mobile.locator('.settings .moonStar').wait_for()
 assert mobile.evaluate("phoneEvents.some(e=>e.cmd==='room-star'&&e.lit)")
 enter('cookie')
 dialog.get_by_text('New on phone').wait_for()
 assert 'Mobile reply' not in dialog.inner_text()
 entry.fill('🍪🍪')
 dialog.get_by_text('Mobile reply',exact=False).wait_for()
 assert not entry.input_value()
 mobile.evaluate("campEvent({type:'chat-close'})")
 dialog.wait_for(state='detached')
 enter('cookie')
 dialog.get_by_text('Nothing new').wait_for()
 entry.press('Escape')
 enter('🍪🍪')
 dialog.get_by_text('Mobile reply',exact=False).wait_for()
 click(mobile,'Close Moonrise')
 dialog.wait_for(state='detached')
 flush(mobile)
 mobile.locator('.duoLink').click()
 print('PASS linked phone conversation, two-way replies, stars, exit, hidden history and temporary reveal',flush=True)
 add(mobile,'Mobile exercise')
 flush(mobile)
 sync(b)
 b.get_by_text('Mobile exercise').wait_for()
 click(b,'Toggle Miso alerts')
 mobile.bring_to_front()
 emote(mobile,'GG')
 flush(mobile)
 sync(b)
 b.get_by_label('Replay GG').wait_for()
 assert not b.locator('.stampArrival').count() and not b.evaluate('signals.at(-1).signal')
 click(b,'Toggle Miso alerts')
 click(mobile,'Unlink phone')
 mobile.get_by_label('Phone setup or link code').wait_for()
 mobile.close()
 sync(a)
 a.get_by_text('Mobile exercise').wait_for()
 print('PASS phone link, encrypted claim, update, unlink',flush=True)
 click(a,'Invite to focus')
 flush(a)
 sync(b)
 click(b,'Join focus')
 flush(b)
 sync(a)
 a.locator('.togetherClock').wait_for()
 assert a.locator('.togetherClock').inner_text().startswith(('90:','89:'))
 emote(a,'Disco')
 flush(a)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.messages.some(m=>m.emote==='dance')")
 assert not b.locator('.stampArrival').count() and not b.get_by_label('Replay Disco').count()
 assert pet(b,'notes',rb)['quiet'] and 'notes' not in pet(b,'notes',rb)
 assert not pet(b,'write',rb,'quiet').get('accepted')
 def forest_action(p,cmd):
  p.evaluate("cmd=>campEvent({type:'forest-command',action:{cmd,session:petFrames.at(-1).session}})",cmd)
 wait(a,"petFrames.at(-1).joint&&petFrames.at(-1).phase==='focus'")
 wait(b,"petFrames.at(-1).joint&&petFrames.at(-1).phase==='focus'")
 # Local Miso frame only. Keep the exact allowlist so answers, selected
 # subjects, page titles and partner messages cannot leak into it.
 frame=a.evaluate("petFrames.at(-1)")
 assert set(frame)==set('session joint phase paired online requestInbox invited minutes end left watch share tree total recent recovery quietStudy working blockEnd attemptAt'.split())
 assert frame['recovery'] is True and frame['quietStudy'] is False and frame['working'] is False
 assert frame['blockEnd']==frame['attemptAt']==0
 a.evaluate("campEvent({type:'forest-command',action:{cmd:'watch',session:'wrong'}})")
 a.wait_for_timeout(100)
 assert not a.evaluate("petFrames.at(-1).watch")
 forest_action(a,'share')
 a.wait_for_timeout(100)
 assert not a.evaluate("petFrames.at(-1).share")
 forest_action(a,'watch')
 wait(a,"Number(guards.at(-1).until)>Date.now()")
 assert b.evaluate("signals.at(-1).until")== '0'
 def drift():
  a.evaluate("campEvent({type:'drift',text:guards.at(-1).session})")
 drift()
 a.locator('.forestToast').wait_for()
 a.wait_for_timeout(300)
 assert not a.evaluate("JSON.parse(localStorage.getItem('camp.together.1')).data.focus.hostPulse")
 forest_action(a,'share')
 wait(a,'petFrames.at(-1).share')
 a.wait_for_timeout(250)
 drift()
 flush(a)
 sync(b)
 b.locator('.forestToast').wait_for()
 b.wait_for_timeout(800)
 b.screenshot(path='../leaf34.png')
 wait(b,'notices.length>0')
 forest_action(b,'leaf')
 flush(b)
 sync(a)
 a.get_by_text('A leaf for you',exact=True).wait_for()
 wait(a,'notices.length>0')
 forest_action(a,'private')
 wait(a,'!petFrames.at(-1).share&&petFrames.at(-1).watch')
 forest_action(a,'off')
 wait(a,'!petFrames.at(-1).watch')
 print("PASS Miso, consent, stale command ignored, minimal fields, partner drift, return leaf, revoke",flush=True)
 click(b,'End session')
 flush(b)
 sync(a)
 wait(a,"!petFrames.at(-1).joint&&guards.at(-1).until===0")
 b.get_by_label('Replay Disco').wait_for()
 # Standalone transport, using the original same-origin storage after Camp exits.
 a.goto(url+'worker.html')
 wait(a,"window.workerStatus===''")
 standalone=pet(a,'status')['room']
 assert standalone==ra
 assert pet(a,'thread-send',standalone,'Standalone test')['accepted']
 flush(a)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.length===9")
 assert pet(b,'thread')['chats'][-1]['text']=='Standalone test'
 assert pet(b,'opened',rb)['accepted']
 flush(b)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.opened.guest")
 assert pet(a,'thread')['chats'][-1]['system']
 a.goto(url+'#Together')
 a.locator('.sharedList').wait_for()
 assert pet(a,'status')['room']==standalone
 assert pet(a,'thread')['chats'][-2]['text']=='Standalone test'
 print('PASS standalone room, notices, reactions and return to Camp',flush=True)
 # The original device administers the room. Guest and linked clients cannot.
 assert not b.get_by_role('button',name='Admin panel').count()
 assert not pet(b,'block',rb).get('accepted')
 click(a,'My phone')
 click(a,'Create phone code')
 mobile=page(phone=True)
 mobile.locator('.duoLink').click()
 scan(mobile,a)
 click(a,'Close phone link')
 click(mobile,'Link this phone')
 mobile.locator('.sharedList').wait_for()
 assert not mobile.get_by_role('button',name='Admin panel').count()
 def goals(p,room,items=None,date=None):
  value='' if items is None else json.dumps(dict(day=date or today,items=items))
  return pet(p,'daily-goals',room,value)
 initial=goals(b,rb)
 today=initial['goalsDay']
 assert today==b.evaluate('new Date(Date.now()+19800000).toISOString().slice(0,10)')
 assert initial['accepted'] and initial['myGoals']==initial['partnerGoals']==[]
 assert goals(b,ra).get('error') and goals(b,rb,[],'2000-01-01').get('error')
 guest=[dict(text='Review optics',done=False)]
 for invalid in [guest*11,[dict(text='x'*101,done=False)],[dict(text=' ',done=True)],[dict(text='a\nb',done=True)],[dict(text='read',done=1)]]:
  assert goals(b,rb,invalid).get('error')
 assert goals(b,rb,guest)['myGoals']==guest
 stale=json.dumps(dict(day=today,items=[],previous=[]))
 assert pet(b,'daily-goals',rb,stale).get('error')
 assert goals(b,rb)['myGoals']==guest
 flush(b)
 sync(mobile)
 mobile.set_viewport_size({'width':320,'height':740})
 board=mobile.locator('.dailyGoals')
 board.get_by_text('Review optics').wait_for()
 assert board.get_by_role('checkbox').is_disabled()
 board.get_by_label('Daily goal',exact=True).fill('Read')
 click(board,'Share goal')
 click(board,'Edit goal 1')
 board.get_by_label('Daily goal',exact=True).fill('x'*100)
 click(board,'Save goal')
 board.get_by_role('checkbox',name='x'*100).check()
 assert board.evaluate("el=>el.scrollWidth<=el.clientWidth+1")
 flush(mobile)
 sync(b)
 b.locator('.dailyGoals').get_by_text('x'*100).wait_for()
 assert goals(b,rb)['partnerGoals']==[dict(text='x'*100,done=True)]
 assert 'Review optics' not in db['body']
 b.evaluate("window.actualTime=Date.now;Date.now=()=>window.actualTime()+86400000")
 tomorrow=goals(b,rb)
 assert tomorrow['partnerGoals']==tomorrow['myGoals']==[] and goals(b,rb,guest).get('error')
 b.evaluate('Date.now=window.actualTime')
 click(board,'Clear my goals')
 flush(mobile)
 sync(b)
 # The simulated rollover can already have hidden the row before sync.
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.goals.host.items.length===0")
 b.locator('.dailyGoals').get_by_text('x'*100).wait_for(state='detached')
 assert goals(b,rb)['myGoals']==guest and not goals(b,rb)['partnerGoals']
 print('PASS daily goals, native edits, mobile, rollover and clear')
 click(a,'Set status')
 a.get_by_label('Custom status').fill('Studying ray optics')
 a.get_by_label('Clear after').select_option('30')
 click(a,'Share status')
 flush(a)
 sync(b)
 b.locator('.activityStrip').get_by_text('Studying ray optics',exact=False).wait_for()
 assert pet(b,'thread')['partnerActivity']=='Studying ray optics'
 before=pet(b,'thread')
 b.evaluate("window.actualTime=Date.now;Date.now=()=>window.actualTime()+31*60000")
 assert not pet(b,'thread',rb,before['tag'])['partnerActivity']
 b.evaluate('Date.now=window.actualTime')
 # The desktop editor submits a JSON string through the native mailbox.
 def edit_status(label,minutes,room=rb):
  return pet(b,'edit-activity',room,json.dumps(dict(label=label,minutes=minutes)))
 assert edit_status('Wrong room',30,ra).get('error')
 for payload in ['{','null','{}','{"label":42,"minutes":30}']:
  assert pet(b,'edit-activity',rb,payload).get('error')
 for label,minutes in [('x'*61,30),('two\nlines',30),('hidden\u202e',30),('split\u2028line',30),('OK',15),('OK','30')]:
  assert edit_status(label,minutes).get('error')
 assert not pet(b,'thread')['myActivity']
 for minutes in [30,60,120,240,0]:
  assert edit_status('  Reading "optics" 🌙  ',minutes)['accepted']
  flush(b)
  entry=b.evaluate("JSON.parse(localStorage.getItem('camp.together.1')).data.presence.guest")
  assert entry['until']==(entry['time']+minutes*60000 if minutes else 0)
  assert pet(b,'thread')['myActivity']=='Reading "optics" 🌙'
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.presence?.guest?.until===0")
 assert pet(a,'thread')['partnerActivity']=='Reading "optics" 🌙'
 assert edit_status('',0)['accepted']
 assert not pet(b,'thread')['myActivity']
 assert pet(b,'set-activity',rb,'Custom').get('error')
 assert pet(b,'set-activity',ra,'Busy').get('error')
 assert pet(b,'set-activity',rb,'Busy')['accepted']
 flush(b)
 sync(mobile)
 mobile.locator('.activityStrip').get_by_text('Busy',exact=False).wait_for()
 assert 'ray optics' not in db['body']
 mobile.set_viewport_size({'width':320,'height':740})
 mobile.locator('.settings').click()
 enter('cookie')
 chat=mobile.locator('dialog.moonPhone[open]')
 chat.locator('.partnerStatus').filter(has_text='Busy').wait_for()
 click(chat,'Room status')
 click(chat,'Clear status')
 flush(mobile)
 sync(b)
 wait(b,"!JSON.parse(localStorage.getItem('camp.together.1')).data.presence.host.label")
 click(chat,'Emoji')
 chat.get_by_label('Emote pack').select_option('Pepe Paradise')
 assert chat.locator('.packGrid button').count()==50
 chat.get_by_label('Search packs').fill('rooSips')
 click(chat,'rooSips')
 draft=chat.get_by_label('Message',exact=True)
 assert draft.input_value()==':mh_rooSips:'
 names=[f[:-4] for group in json.loads(Path('src/moonPacks.json').read_text()).values() for f in group]
 options=chat.locator('.moonSuggestions button')
 for letters in ['', 'pe', 'roo', 'clap', 'pepeclap']:
  draft.fill('/'+letters)
  matches=[n for n in names if letters in n.lower()]
  matches.sort(key=lambda n:(n.lower()!=letters,not n.lower().startswith(letters),n.lower()))
  assert options.all_text_contents()==matches
 draft.fill(':pe')
 draft.press('ArrowUp')
 assert options.last.get_attribute('aria-selected')=='true'
 draft.press('ArrowLeft')
 selected=options.nth(-2).text_content()
 draft.press('Enter')
 assert draft.input_value()==':'+selected+':'
 draft.fill('/pe')
 draft.press('Escape')
 assert not options.count() and chat.is_visible()
 draft.fill(':mh_rooSips: /pepecl')
 chat.locator('.moonSuggestions button').filter(has_text='PepeClap').first.click()
 assert draft.input_value()==':mh_rooSips: /PepeClap'
 draft.fill(':mh_rooSips: /pepeclap :gatoHOT: https://example.org/rooSips /missing')
 assert not chat.locator('.moonSuggestions').count()
 expected=':mh_rooSips: :mh_PepeClap: :mh_GatoHot: https://example.org/rooSips /missing'
 click(chat,'Send message')
 img=chat.locator('.moonBubble img[alt=rooSips]')
 img.wait_for()
 wait(mobile,"document.querySelector('.moonBubble img[alt=rooSips]')?.naturalWidth>0")
 assert chat.evaluate('e=>e.scrollWidth<=e.clientWidth+1')
 flush(mobile)
 sync(b)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.length===10")
 sent=next(m for m in pet(b,'thread')['chats'] if m['text']==expected)
 assert not sent['image'] and ':mh_rooSips:' not in db['body']
 click(chat,'Close Moonrise')
 mobile.locator('.duoLink').click()
 flush(mobile)
 print('PASS two-sided status, linked clear, search and compact animated emote')

 click(a,'Admin panel')
 panel=a.get_by_role('dialog',name='Room admin panel')
 panel.get_by_text('My phone',exact=True).wait_for()
 panel.get_by_text('My PC',exact=True).wait_for()
 for w in [320,390,1056]:
  a.set_viewport_size({'width':w,'height':720})
  assert panel.evaluate('e=>e.scrollWidth<=e.clientWidth+1')
 click(panel,'Remove partner')
 click(panel,'Cancel')
 assert db['paired']
 # Even a previously loaded panel needs a fresh owner check on the action.
 auth['denyAdmin']=True
 click(panel,'Block typing')
 panel.get_by_role('alert').wait_for()
 assert not a.locator('.roomPause').count()
 del auth['denyAdmin']
 offline.add(b)
 assert pet(b,'thread-send',rb,'Held offline')['accepted']
 assert edit_status('Private offline draft',60)['accepted']
 assert goals(b,rb,[dict(text='Held goal',done=False)])['accepted']
 click(panel,'Block typing')
 panel.get_by_text('Typing blocked',exact=False).wait_for()
 offline.clear()
 sync(mobile)
 mobile.locator('.roomPause').wait_for()
 sync(b)
 b.locator('.roomPause').wait_for()
 assert pet(b,'thread')['typingBlocked'] and not pet(a,'thread')['typingBlocked']
 for op in ['typing','chat','write','thread-send','request']:
  assert 'paused' in pet(b,op,rb,'1')['error']
 assert pet(b,'thread-send',rb,'',image=testimg).get('error')
 assert pet(b,'set-activity',rb,'custom message').get('error')
 assert goals(b,rb)['myGoals'][0]['text']=='Held goal'
 assert goals(a,ra)['partnerGoals']==guest
 assert 'paused' in goals(b,rb,guest)['error']
 assert goals(b,rb,[])['accepted']
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).data.goals.guest.items.length===0")
 assert 'paused' in edit_status('custom message',0)['error']
 assert pet(b,'thread')['myActivity']=='Private offline draft'
 # A normal allowed change must sync while the offline custom status stays local.
 add(b,'Allowed quest')
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).queue.length===2")
 sync(a)
 a.get_by_text('Allowed quest',exact=True).wait_for()
 assert pet(a,'thread')['partnerActivity']=='Busy'
 assert edit_status('Away',30)['accepted']
 assert pet(b,'thread')['myActivity']=='Away'
 assert edit_status('',0)['accepted']
 assert not pet(b,'thread')['myActivity']
 assert pet(a,'thread-send',ra,'Host still sends')['accepted']
 flush(a)
 wait(b,"JSON.parse(localStorage.getItem('camp.together.1')).queue.length===1")
 sync(a)
 wait(a,"!JSON.parse(localStorage.getItem('camp.together.1')).data.presence.guest.label")
 assert 'Held offline' not in str(pet(a,'thread'))
 assert not pet(a,'thread')['partnerActivity']
 b.goto(url+'worker.html')
 wait(b,"window.workerStatus===''")
 assert pet(b,'thread')['typingBlocked'] and pet(b,'chat',rb,'blocked').get('error')
 click(panel,'Allow typing')
 panel.get_by_text('Typing allowed',exact=False).wait_for()
 sync(b)
 flush(b)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.length===12")
 assert str(pet(a,'thread')).count('Held offline')==1
 assert not pet(a,'thread')['partnerActivity']
 assert pet(b,'typing',rb,'1')['accepted']
 b.goto(url+'#Together')
 b.locator('.sharedList').wait_for()
 request_text='A private request from the phone'
 for invalid in ['{',json.dumps(dict(kind='invalid',text='test')),json.dumps(dict(kind='bug',text='x'*501))]:
  assert pet(b,'request',rb,invalid).get('error')
 assert pet(b,'request',ra,json.dumps(dict(kind='bug',text='stale'))).get('error')
 assert pet(b,'request',rb,json.dumps(dict(kind='bug',text='attachment')),image=testimg).get('error')
 chat=mobile.locator('dialog.moonPhone[open]')
 if not chat.count():
  mobile.locator('.settings').click()
  enter('cookie')
 composer=chat.get_by_label('Message',exact=True)
 composer.fill('/req Cancel this')
 click(chat,'Send message')
 chat.get_by_label('Description',exact=True).press('Escape')
 expect(composer).to_be_focused()
 assert composer.input_value()=='/req Cancel this'
 composer.fill('/ request '+request_text)
 click(chat,'Send message')
 form=chat.get_by_role('form',name='New request')
 assert form.evaluate('el=>el.scrollWidth<=el.clientWidth+1')
 form.get_by_label('Category').select_option('bug')
 click(form,'Send request')
 form.wait_for(state='detached')
 flush(mobile)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.requests?.length===1")
 assert request_text not in db['body'] and request_text not in a.evaluate('JSON.stringify(localStorage)')
 assert any(m.get('request',{}).get('text')==request_text and m['text'].startswith('Request · Bug') for m in pet(a,'thread')['chats'])
 first_link='https://example.org/wiki/One_(two)?emote=:mh_PepeClap:#notes'
 second_link='www.example.net'
 lookup_count=mobile.evaluate("phoneEvents.filter(m=>m.cmd==='link-preview').length")
 composer.fill(f'See ({first_link}), {second_link}! javascript:alert(1)')
 click(chat,'Send message')
 link_row=chat.locator('article').filter(has=mobile.get_by_role('link',name=first_link,exact=True))
 card=link_row.get_by_role('link',name='Open website example.org')
 expect(card).to_contain_text('Example Reading List')
 expect(card).to_contain_text('A linked resource & notes')
 expect(chat.get_by_role('link',name=first_link,exact=True)).to_have_attribute('href',first_link)
 expect(chat.get_by_role('link',name=second_link,exact=True)).to_have_attribute('href','https://www.example.net/')
 assert not chat.get_by_role('link',name='javascript:alert(1)').count()
 assert mobile.evaluate("n=>phoneEvents.filter(m=>m.cmd==='link-preview').slice(n).map(m=>m.url)",lookup_count)==[first_link.split('#')[0]]
 card.click()
 assert mobile.evaluate("phoneEvents.filter(m=>m.cmd==='link').at(-1).url")==first_link
 expect(link_row.get_by_role('button',name='Message actions')).to_have_attribute('aria-expanded','false')
 click(link_row,'Message actions')
 expect(link_row.get_by_role('button',name='Reply',exact=True)).to_be_visible()
 flush(mobile)
 sync(a)
 wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.length===14")
 posted=next(m for m in pet(a,'thread')['chats'] if first_link in m['text'])
 assert posted['linkPreview']==dict(title='Example Reading List',description='A linked resource & notes')
 assert first_link not in mobile.evaluate('JSON.stringify(localStorage)') and 'Example Reading List' not in db['body']
 assert pet(a,'thread-send',ra,'http://example.com/fallback')['accepted']
 flush(a)
 sync(mobile)
 fallback=chat.get_by_role('link',name='Open website example.com')
 expect(fallback).to_have_attribute('href','http://example.com/fallback')
 expect(fallback).to_contain_text('http://example.com/fallback')
 print('PASS clickable Moonrise links, encrypted preview cards, native browser handoff and fallback',flush=True)
 a.evaluate("campEvent({type:'route',text:'#Camp/requests'})")
 inbox=a.locator('.requestInbox')
 inbox.get_by_text(request_text,exact=True).wait_for()
 click(inbox,'Resolve')
 flush(a)
 mobile.goto(url+'#Camp/requests')
 mobile.locator('.requestInbox').get_by_role('button',name='Request inbox 0 open').wait_for()
 click(mobile.locator('.requestInbox'),'Done')
 mobile.locator('.requestInbox').get_by_text(request_text,exact=True).wait_for()
 click(mobile.locator('.requestInbox'),'Reopen')
 flush(mobile)
 a.reload()
 a.locator('.requestInbox').get_by_text(request_text,exact=True).wait_for()
 b.goto(url+'#Camp')
 assert not b.locator('.requestInbox').count()
 b.goto(url+'#Together')
 a.goto(url+'#Together')
 click(a,'Admin panel')
 panel=a.get_by_role('dialog',name='Room admin panel')
 print('PASS requests, validation, pause, phone composer, sealed delivery, resolve/reopen and reload',flush=True)
 click(panel,'Remove linked device')
 click(panel,'Confirm unlink')
 panel.get_by_text('No extra device linked.').wait_for()
 mobile.goto(url+'#Together')
 sync(mobile)
 mobile.get_by_label('Phone setup or link code').wait_for()
 mobile.close()
 assert db['paired'] and 'mobile' not in auth
 click(panel,'Remove partner')
 click(panel,'Close room and remove')
 print('PASS host panel, offline hold, browser and worker gates, resume, link revoke and room removal')
 a.get_by_text('Create invite').first.wait_for()
 sync(b)
 b.get_by_label('Team invitation').wait_for()
 assert not db['body'] and not errors,errors
 print('Offline queue, joint focus, local consent, disconnect passed')
 click(a,'Set up Android host')
 a.locator('.hostSetup summary').click()
 setup=a.locator('.hostSetup .invite').inner_text()
 assert setup.startswith('HOST-')
 host=page(phone=True)
 host.locator('.duoLink').click()
 field=host.get_by_label('Phone setup or link code')
 field.fill(mobilecode)
 assert host.get_by_role('button',name='Link this phone').is_enabled()
 scan(host,a)
 a.close()
 click(host,'Enable hosting')
 host.get_by_text('Create invite',exact=True).wait_for()
 assert setup not in host.evaluate('JSON.stringify(localStorage)')
 other=page(phone=True)
 other.locator('.duoLink').click()
 other.get_by_label('Phone setup or link code').fill(setup)
 click(other,'Enable hosting')
 other.get_by_text('Invalid or expired HOST code.',exact=False).wait_for()
 other.close()
 click(host,'Create invite')
 direct=host.locator('.invite').inner_text()
 assert direct.startswith('DUO-')
 for width in [320,390]:
  host.set_viewport_size({'width':width,'height':820})
  assert host.evaluate("document.documentElement.scrollWidth<=innerWidth+1")
 host.reload()
 host.locator('.duoLink').click()
 assert host.locator('.invite').inner_text()==direct
 host.evaluate('''{const start=Date.now();Date.now=()=>start+16*60000}''')
 host.get_by_text('Invite expired',exact=True).wait_for()
 host.reload()
 host.locator('.duoLink').click()
 click(host,'Cancel invite')
 click(host,'Create invite')
 fresh=host.locator('.invite').inner_text()
 assert fresh!=direct
 b.get_by_label('Team invitation').fill(setup)
 assert not b.get_by_role('button',name='Join room').count()
 b.get_by_label('Team invitation').fill(fresh)
 click(b,'Join room')
 b.locator('.sharedList').wait_for()
 sync(host)
 host.locator('.sharedList').wait_for()
 assert not host.get_by_text('Unlink phone').count()
 add(host,'New study block')
 flush(host)
 sync(b)
 click(b,'Check New study block')
 flush(b)
 sync(host)
 host.locator('[aria-label="Check New study block"][aria-pressed="true"]').wait_for()
 host.reload()
 host.locator('.duoLink').click()
 host.get_by_text('New study block',exact=True).wait_for()
 pc=page()
 pc.locator('.duoLink').click()
 click(pc,'Join my phone’s room')
 click(host,'My PC')
 scan(host,pc)
 click(host,'Allow my PC')
 host.get_by_text('Tap Finish linking',exact=False).wait_for()
 click(pc,'Finish linking')
 pc.get_by_text('New study block',exact=True).wait_for()
 click(host,'Close PC link')
 pc.reload()
 pc.locator('.duoLink').click()
 pc.get_by_text('New study block',exact=True).wait_for()
 add(pc,'Linked PC exercise')
 flush(pc)
 sync(b)
 b.get_by_text('Linked PC exercise',exact=True).wait_for()
 click(host,'Admin panel')
 host.get_by_role('dialog',name='Room admin panel').get_by_text('My PC',exact=True).wait_for()
 assert not pc.get_by_role('button',name='Admin panel').count()
 click(host,'Block typing')
 host.get_by_role('button',name='Allow typing').wait_for()
 sync(b)
 b.locator('.roomPause').wait_for()
 click(host,'Allow typing')
 host.get_by_role('button',name='Block typing').wait_for()
 click(host,'Close admin panel')
 click(pc,'Unlink PC')
 pc.get_by_text('Create invite',exact=True).wait_for()
 sync(b)
 b.get_by_text('Linked PC exercise',exact=True).wait_for()
 print('PASS linked PC from Android, restart, task and safe unlink')
 click(b,'Disconnect')
 sync(host)
 host.get_by_text('Create invite',exact=True).wait_for()
 assert not db['body'] and not errors,errors
 # A saved sign-in must block background access until explicitly enabled from Camp.
 for allowed in [False,True]:
  b.evaluate('''allowed=>new Promise(resolve=>{
   const open=indexedDB.open('minehealth.camp')
   open.onsuccess=()=>{
    const tx=open.result.transaction('records','readwrite'),store=tx.objectStore('records')
    store.put({v:{salt:'fixture'}},'local/signin')
    store.put({v:allowed},'local/misoAfterExit')
    tx.oncomplete=resolve
   }
  })''',allowed)
  b.goto(url+'worker.html')
  wait(b,"typeof window.workerStatus==='string'")
  assert (b.evaluate('workerStatus')=='')==allowed
 print('PASS Android host setup, replay denial, restart, cancellation, new invite, PC sync and disconnect')
 br.close()
