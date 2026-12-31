"""Three isolated app profiles, native bridge fixtures and a simulated Room relay."""
import json
import os
from pathlib import Path
from playwright.sync_api import sync_playwright, expect

origin = 'https://camp.minehealth.invalid/'
with sync_playwright() as pl:
    browser = pl.chromium.launch(executable_path=os.environ.get('CHROME'))
    errors = []
    def serve(route):
        url = route.request.url
        if url.startswith(origin):
            file = Path('web')/(url.split('/')[-1] or 'index.html')
            if file.name == 'app.js':
                js = file.read_text()
                blank = '{"url":"","publishableKey":"","guestOnly":false}'
                assert blank in js
                return route.fulfill(content_type='application/javascript',body=js.replace(
                    blank,'{"url":"https://room.invalid","publishableKey":"test","guestOnly":false}'))
            return route.fulfill(path=file)
        assert url.startswith('https://room.invalid/rest/v1/rpc/camp_')
        assert route.request.post_data_json['op']=='read'
        route.fulfill(headers={'access-control-allow-origin':'*'},json={'paired':True,'rev':1})

    def device(side,phone,build):
        p = browser.new_page(viewport={'width':320 if phone else 1280,'height':850})
        p.on('pageerror',lambda e:errors.append(str(e)))
        p.route('**/*',serve)
        room=dict(side=side,mobile=phone,secret='1'*32,auth='test',paired=True,rev=1,
                  data=dict(messages=[],tasks=[],focus=None),queue=[],seen=[])
        p.add_init_script('if(!localStorage.getItem("camp.together.1"))localStorage.setItem("camp.together.1",JSON.stringify('+json.dumps(room)+'));'+
            'window.build='+str(build)+';'+"""
            window.sent=[];window.commands=[]
            window.WebSocket=class{
             constructor(){window.ws=this;this.readyState=1;setTimeout(()=>this.onopen(),1)}
             send(raw){
              const m=JSON.parse(raw)
              if(m.event==='broadcast')sent.push(m)
              else this.onmessage({data:JSON.stringify({...m,event:'phx_reply',payload:{status:'ok'}})})
             }
             close(){this.readyState=3;this.onclose()}
            }
            window.receive=m=>{
             commands.push(m.cmd)
             if(m.cmd==='native-status'){
              const status={current:build,phase:build===30740?'permission':'current',target:30743,checked:Date.now()}
              campEvent(window.CampAndroid?{type:'native-status',text:JSON.stringify(status)}:{type:'native-status',status})
             }
             if(m.cmd==='companion-version')campEvent({type:'companion-version',current:30739})
            }
            window.campUpdates={interval:30000,snapshot:()=>window.web,subscribe:()=>()=>{}}
            window.web={revision:31}
            """+('window.CampAndroid={post:s=>receive(JSON.parse(s))}' if phone else
                 'window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage:receive}'))
        p.goto(origin+'#Sync')
        p.get_by_text('Continue with current settings',exact=True).click()
        p.evaluate("location.hash='Sync'")
        p.get_by_text('Device updates',exact=True).wait_for()
        p.wait_for_function("!!window.ws")
        expect(p.get_by_text('Moonrise is reconnecting.',exact=False)).to_have_count(0)
        return p

    def take(p):
        p.wait_for_function("sent.length>0",timeout=4000)
        msg=p.evaluate('sent.shift()')
        assert 'devices:' not in json.dumps(msg) and 'current' not in json.dumps(msg)
        return msg

    def deliver(p,msg):
        p.evaluate("m=>ws.onmessage({data:JSON.stringify(m)})",msg)

    pc=device('host',False,30743)
    partner=device('guest',False,30742)
    mobile=device('host',True,30740)
    check=pc.get_by_role('button',name='Check all devices')
    share='Share this device’s update status'
    # Existing links without a saved choice must respond without any setup.
    for p in (pc,partner,mobile):
        expect(p.get_by_label(share)).to_be_checked()
        assert not p.evaluate('sent.length')
    check.click()
    query=take(pc)
    deliver(partner,query)
    deliver(mobile,query)
    old=take(partner)
    deliver(pc,old)
    deliver(pc,take(mobile))
    cards=pc.locator('.deviceList article')
    for i,build in enumerate(['3.7.43','3.7.42','3.7.40']):
        expect(cards.nth(i)).to_contain_text('Running · '+build+' · Web 31')
    expect(cards.nth(1)).to_contain_text('Miso · 3.7.39')
    expect(cards.nth(2)).to_contain_text('Install permission needed')
    for p in (pc,partner,mobile):
        assert p.evaluate("document.documentElement.scrollWidth<=innerWidth+1")
        assert not p.evaluate("commands.some(x=>['native-apply','native-install','native-check'].includes(x))")
        assert not p.evaluate("JSON.parse(localStorage.getItem('camp.together.1')).queue.length")
    expect(check).to_be_enabled(timeout=10000)
    partner.get_by_label(share).uncheck()
    mobile.get_by_label(share).uncheck()
    partner.reload()
    partner.evaluate("location.hash='Sync'")
    expect(partner.get_by_label(share)).not_to_be_checked()
    partner.wait_for_function("!!window.ws")
    expect(partner.get_by_text('Moonrise is reconnecting.',exact=False)).to_have_count(0)
    check.click()
    second=take(pc)
    deliver(partner,second)
    deliver(mobile,second)
    deliver(pc,old)
    expect(cards.nth(1)).to_contain_text('Last report')
    expect(cards.nth(1)).to_contain_text('No reply',timeout=10000)
    for p in (partner,mobile):
        assert not p.evaluate('sent.length')
        assert p.evaluate("JSON.parse(localStorage.getItem('camp.together.1')).shareVersions===false")
    assert not errors,errors
    browser.close()
print('Three-device status, automatic replies, persistent opt-out, stale replies and timeout passed')
