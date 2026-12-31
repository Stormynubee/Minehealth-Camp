"""Two isolated PC rooms, a mock relay and a synthetic study window. No desktop access."""
from pathlib import Path
import json, os, secrets
from playwright.sync_api import sync_playwright

root=Path(__file__).resolve().parents[1]
origin='https://camp.minehealth.invalid/'
db={'rev':1,'paired':True}
errors=[]
def serve(route):
    req=route.request
    if req.url.startswith(origin):
        file=root/'web'/(req.url.split('/')[-1] or 'index.html')
        if file.name in ("emoji.txt","emoji.png"):
            return route.fulfill(path=root/"companion/res"/file.name)
        if file.name=='Moonpeek.html':
            return route.fulfill(path=root/'companion'/file.name)
        if file.name=='app.js':
            js=file.read_text().replace('{"url":"","publishableKey":"","guestOnly":false}',
                 '{"url":"https://room.invalid","publishableKey":"test","guestOnly":false}')
            return route.fulfill(content_type='application/javascript',body=js)
        return route.fulfill(path=file)
    assert req.url.startswith('https://room.invalid/rest/v1/rpc/camp_')
    data=req.post_data_json
    if data['op']=='write':
        assert data['expected']==db['rev']
        assert 'Moonpeek' not in data['payload'] and 'image/jpeg' not in data['payload']
        db.update(body=data['payload'],rev=db['rev']+1)
    else:
        assert data['op']=='read'
    route.fulfill(headers={'access-control-allow-origin':'*'},json=db)

def wait(p,expr):
    for _ in range(100):
        if p.evaluate(expr):return
        p.wait_for_timeout(50)
    raise AssertionError((expr,errors))

def mail(p,op,s='',image=''):
    return p.evaluate("""async ([op,value,image])=>{
      window.box=null
      campEvent({type:'pet-mail',ticket:'test',request:JSON.stringify({op,value,image,room:window.handle})})
      for(let i=0;i<200&&!window.box;i++)await new Promise(r=>setTimeout(r,10))
      return box
    }""",[op,s,image])

def relay(p,q):
    wait(p,'outgoing.length>0')
    msg=p.evaluate('outgoing.shift()')
    assert 'moon:' not in json.dumps(msg)
    q.evaluate('m=>wire.onmessage({data:JSON.stringify(m)})',msg)
    return msg

def pc(browser,side):
    p=browser.new_page()
    p.on('pageerror',lambda error:errors.append(str(error)))
    p.route('**/*',serve)
    room=dict(side=side,secret='1'*32,auth='test',paired=True,rev=1,
              data=dict(messages=[],tasks=[],focus=None),queue=[],seen=[])
    p.add_init_script('localStorage.setItem("camp.together.1",JSON.stringify('+json.dumps(room)+'));'+"""
    window.chrome=window.chrome||{}
    chrome.webview={addEventListener(){},postMessage(m){if(m.cmd==='pet-reply')window.box=JSON.parse(m.reply)}}
    window.outgoing=[]
    window.WebSocket=class{
      constructor(){window.wire=this;this.readyState=1;setTimeout(()=>this.onopen(),5)}
      close(){this.readyState=3;this.onclose()}
      send(raw){
       const m=JSON.parse(raw)
       if(m.event==='broadcast')outgoing.push(m)
       else this.onmessage({data:JSON.stringify({...m,event:'phx_reply',payload:{status:'ok'}})})
      }
    }
    """)
    p.goto(origin)
    p.get_by_text('Continue with current settings',exact=True).click()
    wait(p,'!!window.wire')
    for _ in range(30):
        result=mail(p,'status')
        if result['online']:break
        p.wait_for_timeout(100)
    assert result['online']
    p.evaluate('r=>window.handle=r',result['room'])
    return p

def phone_history(browser,image):
    phone=browser.new_page(viewport={'width':320,'height':740})
    phone.route('**/*',serve)
    phone.on('pageerror',lambda error:errors.append(str(error)))
    room=dict(side='host',mobile=True,secret='1'*32,auth='test',paired=True,rev=1,
              data=dict(messages=[],tasks=[],focus=None),queue=[],seen=[])
    phone.add_init_script('localStorage.setItem("camp.together.1",JSON.stringify('+json.dumps(room)+'));'+"""
        window.events=[]
        window.CampAndroid={roomFeatures:()=>true,post:m=>events.push(JSON.parse(m))}
        window.WebSocket=class{constructor(){throw Error('offline relay')}}
    """)
    phone.goto(origin)
    phone.get_by_text('Continue with current settings',exact=True).click()
    wait(phone,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread?.length===1")
    assert not phone.locator('.settings .moonStar').count()
    assert not phone.evaluate("events.some(e=>e.cmd==='room-star'&&e.lit)")
    phone.locator('.settings').click()
    phone.get_by_label('Quick access',exact=True).fill('cookie')
    phone.get_by_role('button',name='Open quick access',exact=True).click()
    dialog=phone.locator('dialog.moonPhone[open]')
    dialog.get_by_text('Moonpeek · Shared screen',exact=True).first.wait_for(timeout=5000)
    assert dialog.locator('img').evaluate_all("(imgs,data)=>imgs.some(i=>i.src===data)",image)
    assert not dialog.get_by_role('button',name='Moonpeek',exact=True).count()
    phone.close()

def picker(browser):
    ui=browser.new_page(viewport={'width':392,'height':336})
    ui.on('pageerror',lambda error:errors.append(str(error)))
    ui.route('**/*',serve)
    ui.add_init_script("""
      window.events=[]
      window.chrome=window.chrome||{}
      chrome.webview={postMessage:m=>events.push(m),addEventListener:(_,f)=>window.receive=data=>f({data})}
      window.calls=0
      navigator.mediaDevices.getDisplayMedia=async opts=>{
        if(opts.audio)throw Error('unexpected audio')
        if(!calls++)throw new DOMException('Canceled','NotAllowedError')
        const c=document.createElement('canvas');c.width=1280;c.height=720
        const ctx=c.getContext('2d');ctx.fillStyle='#185249';ctx.fillRect(0,0,c.width,c.height)
        ctx.fillStyle='#fff';ctx.font='40px sans-serif';ctx.fillText('Study fixture',90,240)
        window.source=c.captureStream(2)
        return source
      }
    """)
    ui.goto(origin+'Moonpeek.html')
    ui.evaluate("receive('shot')")
    assert ui.evaluate('!calls&&!events.length&&document.documentElement.scrollHeight<=innerHeight')
    start=ui.locator('#start')
    start.click()
    ui.get_by_text('Sharing canceled.',exact=False).wait_for()
    assert ui.evaluate('!events.length')
    start.click()
    ui.wait_for_function("events[0]?.kind==='joined'")
    ui.set_viewport_size({'width':222,'height':42})
    ui.locator('#stop').wait_for()
    ui.evaluate("receive('shot')")
    assert ui.evaluate('events.length===1')
    ui.evaluate("receive('mutual')")
    ui.get_by_text('Sharing · 0 sent').wait_for()
    ui.evaluate("const startTime=Date.now(); Date.now=()=>startTime+8*3600000")
    ui.wait_for_timeout(650)
    assert ui.evaluate("events.length===1&&source.getVideoTracks()[0].readyState==='live'")
    ui.evaluate("receive('shot')")
    ui.wait_for_function('events.length===2')
    image=ui.evaluate('events[1].image')
    assert image.startswith('data:image/jpeg;base64,') and len(image)<=185000
    ui.evaluate("receive('sent')")
    ui.get_by_text('Shared shot #1').wait_for()
    assert ui.evaluate('document.documentElement.scrollWidth<=222&&document.documentElement.scrollHeight<=42')
    ui.locator('#stop').click()
    ui.evaluate("receive('shot')")
    assert ui.evaluate("events.length===3&&events[2].kind==='stop'&&source.getTracks()[0].readyState==='ended'")
    ui.close()
    return image

with sync_playwright() as pw:
    browser=pw.chromium.launch(executable_path=os.environ.get('CHROME'))
    image=picker(browser)
    print('PASS local choice, cancellation, synthetic image, visible receipt and Stop')
    a,b=pc(browser,'host'),pc(browser,'guest')
    x,y=secrets.token_hex(16),secrets.token_hex(16)
    assert not mail(a,'moon-ask',x).get('accepted')
    assert not mail(a,'moon-share',x,image).get('accepted')
    assert mail(a,'moon-start',x)['accepted']
    relay(a,b)
    assert not mail(a,'moon-ask',x).get('accepted')
    assert mail(b,'moon-start',y)['accepted']
    relay(b,a);relay(a,b);relay(b,a);relay(a,b)
    assert mail(a,'moon-tick',x)['mutual'] and mail(b,'moon-tick',y)['mutual']
    assert not mail(b,'moon-share',y,image).get('accepted')
    assert mail(a,'moon-ask',x)['accepted']
    assert not mail(a,'moon-ask',x).get('accepted')
    request=relay(a,b)
    assert mail(b,'moon-tick',y)['shot']
    b.evaluate('m=>wire.onmessage({data:JSON.stringify(m)})',request)
    assert not mail(b,'moon-tick',y)['shot']
    assert mail(b,'moon-share',y,image)['accepted']
    assert not mail(b,'moon-share',y,image).get('accepted')
    relay(b,a)
    wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread?.length===1")
    for p in (a,b):
        result=mail(p,'thread')
        assert not result['incomingId'] and result['chats'][0]['image']==image
        assert result['chats'][0]['mine']==(p==b)
        assert 'image/jpeg' not in p.evaluate('JSON.stringify(localStorage)')
    assert mail(b,'moon-ask',y)['accepted']
    relay(b,a)
    assert mail(a,'moon-tick',x)['shot']
    assert mail(a,'moon-stop',x)['accepted']
    assert not mail(a,'moon-share',x,image).get('accepted')
    relay(a,b)
    assert not mail(b,'moon-ask',y).get('accepted')
    phone_history(browser,image)
    print('PASS linked Android chat can view the photo without a new star or capture button')
    assert mail(b,'thread-send','Hello')['accepted']
    relay(b,a)
    wait(a,"JSON.parse(localStorage.getItem('camp.together.1')).data.thread.length===2")
    assert mail(a,'peek')['incomingId']
    assert not errors,errors
    browser.close()
    print('PASS mutual consent, sealed chat, throttle, replay, revocation, no screenshot star and ordinary unread')
