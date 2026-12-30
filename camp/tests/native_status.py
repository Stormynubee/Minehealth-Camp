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
        page.add_init_script("""window.reads=0; window.commands=[]
          function receive(m) {
            if(m.cmd!=='native-status'){commands.push(m);return}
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
        def show(phase,expected,manual=False):
            page.evaluate("""([phase,manual])=>{
                window.info={current:30711,phase,manual,target:30712,checked:Date.now(),allowed:false}
                document.dispatchEvent(new Event('visibilitychange'))
            }""",[phase,manual])
            card.get_by_text(expected,exact=False).first.wait_for()
        show('current','Up to date')
        card.get_by_text('3.7.11',exact=False).wait_for()
        card.get_by_text('Last checked',exact=False).wait_for()
        show('downloading','Downloading')
        show('ready','Fully close' if phone else 'system tray')
        page.evaluate("window.info={...info,auto:true};document.dispatchEvent(new Event('visibilitychange'))")
        card.get_by_text('Applies automatically',exact=False).wait_for()
        if phone:
            show('permission','Allow Minehealth')
            show('confirm','Waiting for Android confirmation')
            card.get_by_text('Not granted',exact=False).wait_for()
        show('error','retry automatically')
        if phone:
            assert page.get_by_text('App updates', exact=True).bounding_box()['y'] < 320
            check=card.get_by_role('button',name='Check for Android updates')
            install=card.get_by_role('button',name='Install Android update')
            assert not check.count()
            card.get_by_text('Download APK from GitHub').click()
            assert page.evaluate("commands.filter(c=>c.cmd==='link').pop().url") == (
                'https://github.com/Stormynubee/Minehealth-Camp/releases/latest/download/Minehealth-Boss-Trail.apk')
            show('error','retry automatically',True)
            check.click()
            show('checking','Checking for native',True)
            assert check.is_disabled()
            show('ready','Install now',True)
            install.click()
            page.get_by_role('dialog').get_by_text('OK, install').click()
            page.wait_for_function("commands.some(c=>c.cmd==='native-install'&&c.target===30712)")
            show('permission','Allow Minehealth',True)
            assert install.is_enabled()
            show('confirm','Waiting for Android confirmation',True)
            assert check.is_disabled()
            show('postponed','Installation postponed',True)
            assert install.is_enabled()
            assert page.evaluate("commands.map(c=>c.cmd).filter(c=>c.startsWith('native-'))")==['native-check','native-install']
        else:
            assert not card.get_by_text('Download APK from GitHub').count()
            check=card.get_by_role('button',name='Check for Windows updates')
            assert not check.count()
            show('error','retry automatically',True)
            check.click()
            show('checking','Checking for native',True)
            assert check.is_disabled()
            show('ready','system tray',True)
            assert check.is_enabled()
            assert page.evaluate("commands.map(c=>c.cmd).filter(c=>c.startsWith('native-'))")==['native-check']
        assert card.evaluate('el=>el.scrollWidth<=el.clientWidth+1')
        page.close()
        print('Android' if phone else 'Windows','status passed')
    browser.close()
