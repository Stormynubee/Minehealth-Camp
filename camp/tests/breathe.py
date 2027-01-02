"""Use real Room encryption with isolated Moonrise clients and an in-memory relay."""
import json
import os
from pathlib import Path
from playwright.sync_api import expect, sync_playwright

origin = 'https://camp.minehealth.invalid/'
relay = dict(rev=1, paired=True, body='')
errors = []


def serve(route):
    req = route.request
    if req.url.startswith(origin):
        name = req.url[len(origin):] or 'index.html'
        if name == 'worker.html':
            return route.fulfill(content_type='text/html', body='<script src="roomWorker.js"></script>')
        if name in ('app.js', 'roomWorker.js'):
            js = Path('web', name).read_text(encoding='utf8')
            empty = '{"url":"","publishableKey":"","guestOnly":false}'
            fixture = '{"url":"https://room.invalid","publishableKey":"test","guestOnly":false}'
            assert empty in js
            return route.fulfill(content_type='application/javascript', body=js.replace(empty, fixture))
        return route.fulfill(path=Path('web', name))
    assert req.url.startswith('https://room.invalid/rest/v1/rpc/camp_')
    data = req.post_data_json
    response = dict(relay)
    if data['op'] == 'write':
        assert data['payload'].startswith('MH2.') and 'breathe' not in data['payload']
        if data['expected'] != relay['rev']:
            response = dict(error='conflict')
        else:
            relay.update(rev=relay['rev']+1, body=data['payload'])
            response = dict(rev=relay['rev'])
    else:
        assert data['op'] == 'read'
    route.fulfill(headers={'access-control-allow-origin':'*'}, json=response)


def device(side, phone=False, **settings):
    page = browser.new_page(viewport={'width':320 if phone else 1200, 'height':680})
    page.set_default_timeout(8000)
    page.on('pageerror', lambda error:errors.append(str(error)))
    page.route('**/*', serve)
    room = dict(side=side, mobile=phone, secret='1'*32, auth='test', paired=True,
                data=dict(messages=[], tasks=[], **settings), rev=1, queue=[], seen=[])
    page.add_init_script('if(!localStorage.getItem("camp.together.1"))localStorage.setItem("camp.together.1",'+
        json.dumps(json.dumps(room))+');'+"""
        window.room=()=>JSON.parse(localStorage.getItem('camp.together.1'))
        window.packets=[]
        window.WebSocket=class {
          constructor(){window.socket=this;this.readyState=1;setTimeout(()=>this.onopen(),5)}
          send(raw){
            const m=JSON.parse(raw)
            if(m.event==='broadcast')packets.push(m)
            else this.onmessage({data:JSON.stringify({...m,event:'phx_reply',payload:{status:'ok'}})})
          }
          close(){this.readyState=3;this.onclose()}
        }
        window.receive=m=>{
          if(m.cmd==='pet-reply')window.box=JSON.parse(m.reply)
          if(m.cmd==='room-ready')window.workerReady=m.error===''
        }
        """+('window.CampAndroid={post:s=>receive(JSON.parse(s))}' if phone else
             'window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage:receive}'))
    page.goto(origin+'#Sync')
    page.get_by_text('Continue with current settings', exact=True).click()
    page.wait_for_function('()=>!!window.socket && room().petHandle')
    return page


def mail(page, op, **fields):
    return page.evaluate("""async request=>{
      window.box=null
      campEvent({type:'pet-mail',ticket:'test',request:JSON.stringify({room:room().petHandle,...request})})
      for(let n=0;n<150&&!box;n++)await new Promise(resolve=>setTimeout(resolve,10))
      return box
    }""", dict(op=op, **fields))


def transfer(sender, recipient):
    sender.wait_for_function('()=>packets.length>0')
    packets = sender.evaluate('packets.splice(0)')
    assert 'breathe' not in json.dumps(packets)
    recipient.evaluate('async packets=>{for(const p of packets)await socket.onmessage({data:JSON.stringify(p)})}', packets)
    return packets


def refresh(page):
    page.evaluate("dispatchEvent(new Event('online'))")
    page.wait_for_function('rev=>room().rev>=rev', arg=relay['rev'])


with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=os.environ.get('CHROME'))
    paused = device('guest', guestPaused=True)
    assert mail(paused,'shower',value='flowers').get('error')
    assert not mail(paused,'breathe')['breathe']['shared']
    assert not paused.evaluate('packets.length || room().queue.length')
    paused.close()
    guest = device('guest')
    phone = device('host', True)
    host = device('host')
    assert mail(guest, 'breathe', room='expired').get('error')
    host.goto(origin+'worker.html')
    host.wait_for_function('()=>window.workerReady')
    assert mail(guest,'shower',value='other').get('error')
    assert mail(guest,'shower',value='hearts')['accepted']
    assert mail(guest,'shower',value='flowers').get('error')
    packets = transfer(guest,host)
    assert 'hearts' not in json.dumps(packets)
    gift=mail(host,'peek')['shower']
    assert gift['kind']=='hearts' and mail(host,'thread')['shower']==gift
    assert not mail(guest,'peek').get('shower')
    guest.wait_for_function('()=>!room().queue.length')
    refresh(phone)
    sky=phone.locator('canvas.giftSky')
    expect(sky).to_have_attribute('data-kind','hearts')
    phone.wait_for_function('''()=>{
        const c=document.querySelector('.giftSky')
        return c && c.getContext('2d').getImageData(0,0,c.width,c.height).data.some(x=>x>0)
    }''')
    assert sky.evaluate('c=>c.clientWidth===innerWidth && c.clientHeight===innerHeight && getComputedStyle(c).pointerEvents==="none"')
    phone.evaluate('async packets=>{for(const p of packets)await socket.onmessage({data:JSON.stringify(p)})}',packets)
    expect(sky).to_have_count(1)
    expect(sky).to_have_count(0,timeout=9000)
    assert not mail(host,'thread')['chats']
    for peer in [phone,guest,host]:
        peer.evaluate('packets.length=0')
    print('PASS encrypted hearts, fallback with chat closed, drawing, duplicate suppression, cleanup and cooldown')
    first = mail(guest, 'breathe')['breathe']
    assert first['shared'] and not first['remote']
    packets = transfer(guest, host)
    expected = dict(first, remote=True)
    assert mail(host, 'peek')['breathe'] == expected
    tag = mail(host, 'thread')['tag']
    cached = mail(host, 'thread', value=tag)
    assert cached['breathe'] == expected and cached['unchanged']
    assert not cached['incomingId'] and not mail(host, 'thread')['chats']
    guest.wait_for_function('()=>!room().queue.length')
    refresh(phone)  # Deliberately drop the live signal, and leave Moonrise closed.
    pause = phone.get_by_role('dialog', name='Moonrise breathing pause')
    expect(pause).to_be_visible()
    assert phone.evaluate("localStorage.getItem('camp.breathe.seen')")==first['id']
    pause.get_by_role('button', name='Nature sounds').click()
    expect(phone.get_by_role('button', name='Rain', exact=True)).to_be_visible()
    phone.evaluate("campEvent({type:'breathe-close'})")
    expect(pause).to_be_visible()
    pause.get_by_role('button', name='Try grounding instead').click()
    expect(pause.get_by_text('Find a color')).to_be_visible()
    assert mail(host, 'peek')['breathe'] == expected
    assert not phone.locator('.moonPhone').count()
    phone.evaluate("campEvent({type:'breathe-close'})")
    expect(pause).to_have_count(0)
    phone.evaluate('async packets=>{for(const p of packets)await socket.onmessage({data:JSON.stringify(p)})}', packets)
    phone.reload()
    phone.get_by_label('Quick access', exact=True).wait_for()
    expect(pause).to_have_count(0)
    assert not mail(guest, 'breathe')['breathe']['shared']
    print('PASS live pet, encrypted fallback, closed chat, duplicate delivery and local dismissal')

    phone.get_by_label('Quick access', exact=True).fill('cookie')
    phone.get_by_role('button', name='Open quick access').click()
    chat = phone.get_by_role('dialog', name='Moonrise', exact=True)
    entry = chat.get_by_label('Message', exact=True)
    chat.get_by_text('Up to date').wait_for()
    phone.wait_for_function('()=>!room().queue.length')
    for peer in [phone,guest,host]:
        peer.evaluate('()=>{const now=Date.now;Date.now=()=>now()+65000;packets.length=0}')
    assert not mail(host,'peek').get('shower')
    entry.fill('Keep this draft')
    chat.get_by_role('button',name='Send flowers').click()
    phone.wait_for_function('()=>room().data.showers?.host?.kind==="flowers"')
    transfer(phone,guest)
    assert mail(guest,'peek')['shower']['kind']=='flowers'
    expect(entry).to_have_value('Keep this draft')
    assert mail(guest,'shower',value='flowers')['accepted']
    guest.wait_for_function('()=>!room().queue.length')
    refresh(phone)
    expect(sky).to_have_attribute('data-kind','flowers')
    assert sky.evaluate('c=>!c.showPopover||c.matches(":popover-open")')
    entry.click()
    expect(entry).to_be_focused()
    expect(sky).to_have_count(0,timeout=9000)
    for peer in [phone,guest,host]:
        peer.evaluate('packets.length=0')
    print('PASS flowers both ways, no stale replay, preserved phone draft and click-through over Moonrise')
    entry.fill('  /BREATHE  ')
    entry.press('Enter')
    expect(pause).to_be_visible()
    assert pause.evaluate('el=>el.scrollWidth<=innerWidth && el.scrollHeight<=innerHeight')
    phone.wait_for_function('()=>!room().queue.length')
    transfer(phone, guest)
    second = mail(guest, 'peek')['breathe']
    assert second['remote'] and second['id']==phone.evaluate("localStorage.getItem('camp.breathe.seen')")
    assert second['start']==phone.evaluate('room().data.breathe.time')
    assert not phone.evaluate('room().data.thread?.length')
    phone.keyboard.press('Escape')
    expect(pause).to_have_count(0)
    expect(entry).to_have_value('')
    entry.fill('/breathe later')
    entry.press('Enter')
    expect(pause).to_have_count(0)
    expect(entry).to_have_value('/breathe later\n')
    entry.fill('/breathe')
    chat.get_by_role('button', name='Send message').click()
    expect(pause).to_be_visible()
    phone.evaluate("campEvent({type:'chat-close'})")
    expect(pause).to_have_count(0)
    expect(chat).to_be_visible()
    entry.fill('/breathe')
    entry.press('Shift+Enter')
    expect(pause).to_have_count(0)
    expect(entry).to_have_value('/breathe\n')
    entry.fill('/breathe')
    entry.evaluate("""el=>{
        el.dispatchEvent(new KeyboardEvent('keydown',{key:'Unidentified',bubbles:true}))
        el.setRangeText('\\n',el.value.length,el.value.length)
        el.dispatchEvent(new InputEvent('input',{inputType:'insertLineBreak',bubbles:true}))
    }""")
    expect(pause).to_be_visible()
    pause.get_by_role('button', name='Close', exact=True).click()
    expect(pause).to_have_count(0)
    print('PASS phone Enter and send, synchronized start, ordinary text and Android Back')

    entry.fill('A draft that should still be here')
    for peer in [guest,phone]:
        peer.evaluate('()=>{const now=Date.now;Date.now=()=>now()+65000;packets.length=0}')
    refresh(guest)
    assert mail(guest,'breathe')['breathe']['shared']
    transfer(guest,phone)
    expect(pause).to_be_visible()
    pause.get_by_role('button', name='Mute', exact=False).click()
    expect(pause).to_have_count(0)
    expect(entry).to_have_value('A draft that should still be here')
    guest.wait_for_function('()=>!room().queue.length')
    for peer in [guest,phone]:
        peer.evaluate('()=>{const now=Date.now;Date.now=()=>now()+65000;packets.length=0}')
    assert mail(guest,'breathe')['breathe']['shared']
    transfer(guest,phone)
    guest.wait_for_function('()=>!room().queue.length')
    refresh(phone)
    expect(pause).to_have_count(0)
    expect(entry).to_have_value('A draft that should still be here')
    entry.fill('/breathe')
    entry.press('Enter')
    expect(pause).to_be_visible()
    for cue in ['What you feel matters.', 'Find a color', 'Make room']:
        expect(pause.get_by_text(cue, exact=True)).to_be_visible()
        phone.evaluate('()=>{const now=Date.now;Date.now=()=>now()+20500}')
    pause.get_by_role('button', name='Replay solo').click()
    expect(pause.get_by_text('Quiet minute')).to_be_visible()
    pause.get_by_role('button', name='Close', exact=True).click()
    expect(pause).to_have_count(0)
    print('PASS incoming pause over a draft, local quiet hour, finish and private replay')

    # A disconnected PC can still start on its own. Never replay an old invite.
    guest.evaluate('()=>{const now=Date.now;Date.now=()=>now()+65000;packets.length=0}')
    guest.context.set_offline(True)
    assert not mail(guest, 'breathe')['breathe']['shared']
    assert not guest.evaluate('packets.length || room().queue.length')
    guest.context.set_offline(False)
    refresh(guest)
    assert not mail(guest, 'peek')['breathe']['remote']
    assert mail(guest, 'breathe')['breathe']['shared']
    guest.wait_for_function('()=>!room().queue.length')
    assert not errors,errors
    browser.close()
    print('PASS paused guest, offline local pause and explicit retry after reconnect')
