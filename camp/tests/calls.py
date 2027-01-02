"""Moonrise calls between isolated phone clients with real WebRTC and fake devices."""
import json
import os
import time
from pathlib import Path
from playwright.sync_api import expect, sync_playwright

origin = 'https://camp.minehealth.invalid/'
relay = dict(rev=1, paired=True, body='')
sockets = {}
errors = []
drop_offer = True
turn = bool(os.environ.get('CALL_TEST_TURN'))


def serve(route):
    req = route.request
    if req.url.startswith(origin):
        name = req.url[len(origin):] or 'index.html'
        if name == 'app.js':
            js = Path('web', name).read_text(encoding='utf8')
            empty = '{"url":"","publishableKey":"","guestOnly":false}'
            fixture = '{"url":"https://room.invalid","publishableKey":"test","guestOnly":false}'
            if turn:
                fixture = json.dumps(dict(json.loads(fixture), turnEnabled=True))
            assert empty in js
            return route.fulfill(content_type='application/javascript', body=js.replace(empty, fixture))
        return route.fulfill(path=Path('web', name))
    if turn and req.url == 'https://room.invalid/functions/v1/moonrise-turn':
        assert req.post_data_json['authkey']=='test'
        return route.fulfill(headers={'access-control-allow-origin':'*'},
            json=dict(iceServers=[dict(urls='turn:127.0.0.1:34790',username='test',credential='localtest')]))
    assert req.url.startswith('https://room.invalid/rest/v1/rpc/camp_')
    data = req.post_data_json
    response = dict(relay)
    if data['op'] == 'write':
        assert data['payload'].startswith('MH2.')
        if data['expected'] != relay['rev']:
            response = dict(error='conflict')
        else:
            relay.update(rev=relay['rev']+1, body=data['payload'])
            response = dict(rev=relay['rev'])
    else:
        assert data['op'] == 'read'
    route.fulfill(headers={'access-control-allow-origin':'*'}, json=response)


def connect(side, socket):
    def receive(raw):
        global drop_offer
        msg = json.loads(raw)
        if msg['event'] == 'broadcast':
            if msg['payload']['event']=='call':
                # Drop the first large encrypted setup packet to exercise retransmission.
                if drop_offer and len(raw)>1800:
                    drop_offer=False
                    return
                assert 'localtest' not in raw and 'candidate:' not in raw and 'sdp' not in msg['payload']['payload']

            for peer, (channel, target) in sockets.items():
                if peer != side and channel == msg['topic']:
                    target.send(raw)
        else:
            if msg['event'] == 'phx_join':
                sockets[side] = (msg['topic'], socket)
            socket.send(json.dumps(dict(msg, event='phx_reply', payload=dict(status='ok'))))
    socket.on_message(receive)


def device(side):
    page = browser.new_page(has_touch=True,viewport={'width':320, 'height':680})
    page.set_default_timeout(10000)
    page.on('pageerror', lambda error: errors.append(f'{side}: {error}'))
    page.route('**/*', serve)
    page.route_web_socket('wss://room.invalid/**', lambda socket: connect(side, socket))
    room = dict(side=side, mobile=True, secret='1'*32, auth='test', paired=True,
                data=dict(messages=[], tasks=[]), rev=1, queue=[], seen=[])
    page.add_init_script("localStorage.setItem('camp.together.1',"+json.dumps(json.dumps(room))+");"+"""
        window.CampAndroid={post(){}}
        window.peers=[]
        window.RTCPeerConnection=class extends RTCPeerConnection {
          constructor(options){
            if(window.forceRelay)options.iceTransportPolicy='relay'
            super(options); peers.push(this)
          }
        }
        window.requests=[]
        window.tracks=[]
        const capture=navigator.mediaDevices.getUserMedia.bind(navigator.mediaDevices)
        navigator.mediaDevices.getUserMedia=async constraints=>{
          requests.push(constraints)
          if(window.denyNext){
            window.denyNext=false
            throw new DOMException('Unavailable','NotAllowedError')
          }
          const stream=await capture(constraints)
          tracks.push(...stream.getTracks())
          return stream
        }
        window.activeTracks=kind=>tracks.filter(t=>t.kind===kind && t.readyState==='live')
    """)
    if turn:
        page.add_init_script("window.forceRelay=true")
    page.goto(origin+'#Sync')
    page.get_by_text('Continue with current settings', exact=True).click()
    page.wait_for_function("()=>JSON.parse(localStorage.getItem('camp.together.1')).petHandle")
    return page


def button(root, name):
    return root.get_by_role('button', name=name, exact=True)


def invite(caller, recipient, kind):
    before = recipient.evaluate('requests.length')
    caller.get_by_label('Quick access', exact=True).fill('cookie')
    button(caller, 'Open quick access').click()
    chat = caller.get_by_role('dialog', name='Moonrise', exact=True)
    chat.get_by_text('Up to date').wait_for()
    button(chat, kind+' call').click()
    expect(caller.locator('dialog.moonCall')).to_be_visible()
    incoming = recipient.locator('dialog.moonCall')
    expect(button(incoming, 'Answer')).to_be_visible()
    expect(button(incoming, 'Decline')).to_be_visible()
    assert recipient.evaluate('requests.length') == before
    return incoming


def media(page, video):
    check = """async video=>{
      const pc=peers.at(-1)
      if(!pc || pc.connectionState!=='connected')return false
      const inbound=[...(await pc.getStats()).values()].filter(s=>s.type==='inbound-rtp')
      return inbound.some(s=>s.kind==='audio' && s.totalAudioEnergy>0) &&
        (!video || inbound.some(s=>s.kind==='video' && s.framesDecoded>1))
    }"""
    deadline = time.monotonic()+20
    while not page.evaluate(check, video):
        assert time.monotonic()<deadline, 'No decoded media arriving'
        page.wait_for_timeout(100)
    assert page.evaluate("activeTracks('audio').some(t=>t.enabled)")
    assert page.evaluate("activeTracks('video').some(t=>t.enabled)") == video


def switch(page, call, kind, off=False):
    select = call.get_by_role('combobox', name='Microphone' if kind=='audio' else 'Camera')
    expect(select).to_be_enabled()
    select.locator('option').first.wait_for(state='attached')
    selected = select.input_value()
    options = select.evaluate('(el)=>Array.from(el.options,o=>o.value).filter(Boolean)')
    assert len(options)>=2, (kind, options)
    device = next(value for value in options if value!=selected)
    count = page.evaluate('requests.length')
    select.select_option(device)
    if off:
        assert page.evaluate('requests.length')==count
        assert page.evaluate("activeTracks('video').length===0")
    else:
        page.wait_for_function("""([kind,id])=>{
            const live=activeTracks(kind)
            return live.length===1 && live[0].getSettings().deviceId===id &&
              peers.at(-1).getSenders().some(s=>s.track===live[0])
        }""",arg=[kind,device])
    return device


def layout(page, call, other):
    mine = call.locator('.mine')
    partner = call.locator('.partner')
    reset = button(call, 'Restore layout')
    before = page.evaluate('[requests.length,peers.length]')
    def check(big, small):
        width = page.viewport_size['width']
        large, preview = big.bounding_box(), small.bounding_box()
        assert large['width']==width and large['height']==page.viewport_size['height'],large
        assert 0<preview['width']<width*.45 and preview['x']>=-1 and preview['x']+preview['width']<=width+1,preview
        assert preview['y']+preview['height']<=call.locator('nav').bounding_box()['y']+1,preview
        assert preview['y']>=call.locator('header').bounding_box()['height']-1,preview
    check(partner, mine)
    mine.click()
    check(mine, partner)
    expect(other.locator('.mine.preview')).to_be_visible()
    partner.click()
    check(partner, mine)
    mine.tap()
    check(mine, partner)
    partner.tap()
    check(partner, mine)
    mine.press('Enter')
    check(mine, partner)
    mine.click()
    check(partner, mine)
    partner.click()
    expect(mine).to_be_hidden()
    reset.click()
    check(partner, mine)
    page.set_viewport_size(dict(width=1200,height=740))
    check(partner, mine)
    box = mine.bounding_box()
    page.mouse.move(box['x']+40,box['y']+30)
    page.mouse.down()
    page.mouse.move(48,122,steps=8)
    page.mouse.up()
    check(partner, mine)
    assert mine.bounding_box()['x']<60
    page.set_viewport_size(dict(width=640,height=320))
    check(partner, mine)
    page.keyboard.press('Escape')
    expect(reset).to_be_hidden()
    assert mine.bounding_box()['x']>300
    page.set_viewport_size(dict(width=320,height=680))
    assert page.evaluate('[requests.length,peers.length]')==before
    print('PASS local video focus, swap, restore, keyboard, drag and resize')


def finished():
    for page in (host, guest):
        expect(page.locator('dialog.moonCall')).to_be_hidden()
        expect(button(page, 'Return to call')).to_be_hidden()
        page.wait_for_function("""()=>tracks.every(t=>t.readyState==='ended') &&
            peers.every(pc=>pc.signalingState==='closed')""")
    assert not errors, errors


with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=os.environ.get('CHROME'), args=[
        '--use-fake-device-for-media-stream=device-count=2', '--use-fake-ui-for-media-stream',
        '--autoplay-policy=no-user-gesture-required'])
    host = device('host')
    guest = device('guest')
    incoming = invite(host, guest, 'Voice')
    button(incoming, 'Answer').click()
    for page in (host, guest):
        media(page, False)
        assert not page.evaluate('requests.some(r=>r.video)')
    assert not drop_offer
    call = host.locator('dialog.moonCall')
    button(call, 'Mute microphone').click()
    host.wait_for_function("()=>activeTracks('audio').every(t=>!t.enabled)")
    expect(incoming.get_by_text('Partner muted',exact=True)).to_be_visible()
    button(call, 'Devices').click()
    expect(call.get_by_role('combobox',name='Camera')).to_be_hidden()
    chosen_mic = switch(host, call, 'audio')
    mic = call.get_by_role('combobox',name='Microphone')
    host.evaluate('window.denyNext=true')
    mic.select_option(mic.evaluate('el=>Array.from(el.options).find(o=>o.value && !o.selected).value'))
    expect(call.locator('.inputs small')).to_contain_text('Microphone unavailable')
    expect(mic).to_have_value(chosen_mic)
    assert host.evaluate("activeTracks('audio')[0].getSettings().deviceId")==chosen_mic
    host.evaluate("navigator.mediaDevices.dispatchEvent(new Event('devicechange'))")
    assert host.evaluate("activeTracks('audio').every(t=>!t.enabled)")
    button(call, 'Done').click()
    button(call, 'Unmute microphone').click()
    host.wait_for_function("()=>activeTracks('audio').some(t=>t.enabled)")
    button(call, 'Deafen').click()
    expect(incoming.get_by_text('Partner deafened',exact=True)).to_be_visible()
    button(call, 'Undeafen').click()
    expect(call.locator('.stats')).to_contain_text('Relay' if turn else 'Direct', timeout=9000)
    button(call, 'Minimize call').click()
    expect(call).to_be_hidden()
    button(host, 'Return to call').click()
    button(call, 'Minimize call').click()
    button(host, 'Close Moonrise').click()
    button(host, 'Return to call').click()
    button(call, 'End call').click()
    finished()
    print('PASS voice, muted mic switch, denied switch rollback, incoming privacy, mute, deafen, minimize, return and cleanup')

    incoming = invite(guest, host, 'Video')
    button(incoming, 'Answer').click()
    for page in (guest, host):
        media(page, True)
    remote = guest.locator('dialog.moonCall video.remote')
    expect(remote).to_be_visible()
    layout(host, incoming, guest.locator('dialog.moonCall'))
    incoming.locator('.mine').click()
    button(incoming, 'Devices').click()
    switch(host, incoming, 'video')
    expect(incoming.locator('.mine.hero')).to_be_visible()
    button(incoming, 'Done').click()
    button(incoming, 'Turn camera off').click()
    expect(remote).to_be_hidden()
    expect(incoming.locator('.partner.hero')).to_be_visible()
    expect(button(incoming,'Restore layout')).to_be_hidden()
    host.wait_for_function("()=>activeTracks('video').every(t=>!t.enabled)")
    button(incoming, 'Devices').click()
    chosen = switch(host, incoming, 'video', off=True)
    button(incoming, 'Done').click()
    button(incoming, 'Turn camera on').click()
    host.wait_for_function("()=>activeTracks('video').some(t=>t.enabled)")
    expect(remote).to_be_visible()
    assert host.evaluate("activeTracks('video')[0].getSettings().deviceId")==chosen
    assert host.evaluate("peers.length")==2
    button(incoming, 'End call').click()
    finished()
    print('PASS reverse call, two-way audio and video, live and camera-off input changes and recipient hangup')

    before = guest.evaluate('requests.length')
    button(invite(host, guest, 'Video'), 'Decline').click()
    finished()
    assert guest.evaluate('requests.length') == before
    print('PASS decline without opening recipient devices')
    browser.close()
