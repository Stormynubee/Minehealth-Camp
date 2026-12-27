"""Exercise both host bridge formats with a staged web release."""
import sys, os
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

root = Path(sys.argv[1])
origin = 'https://camp.minehealth.invalid/'
with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=os.environ.get('CHROME'))
    for phone in [True,False]:
        web = (root/'androidbuild' if phone else root)/'web'
        page = browser.new_page(viewport={'width':320 if phone else 1280,'height':800})
        page.set_default_timeout(6500)
        def serve(route):
            if not route.request.url.startswith(origin):
                return route.abort()
            return route.fulfill(path=web/Path(urlparse(route.request.url).path).name)
        page.route('**/*',serve)
        page.add_init_script("""window.reads=0
          function receive(m) {
            if(m.cmd!=='native-status') return
            reads++
            if(window.info) window.campEvent({type:'native-status',""" +
            ('text:JSON.stringify(info)' if phone else 'status:info')+"""})
          }
          """+('window.CampAndroid={post:s=>receive(JSON.parse(s))}' if phone else
                'window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage:receive}'))
        page.goto(origin+'index.html#Sync')
        page.get_by_text('Continue with current settings').click()
        page.evaluate("location.hash='Sync'")
        card = page.get_by_role('region',name='Native updates')
        card.get_by_text('cannot report',exact=False).wait_for()
        def show(phase,expected):
            page.evaluate("""phase=>{
                window.info={current:30711,phase,target:30712,checked:Date.now(),allowed:false}
                document.dispatchEvent(new Event('visibilitychange'))
            }""",phase)
            card.get_by_text(expected,exact=False).first.wait_for()
        show('current','Up to date')
        card.get_by_text('3.7.11' if phone else 'build 30711',exact=False).wait_for()
        card.get_by_text('Last checked',exact=False).wait_for()
        show('downloading','Downloading')
        show('ready','Fully close' if phone else 'system tray')
        if phone:
            show('permission','Allow Minehealth')
            show('confirm','Waiting for Android confirmation')
            card.get_by_text('Not granted',exact=False).wait_for()
        show('error','retry automatically')
        assert card.evaluate('el=>el.scrollWidth<=el.clientWidth+1')
        page.close()
        print('Android' if phone else 'Windows','status passed')
    browser.close()
