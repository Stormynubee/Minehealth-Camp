"""Test idle activation in both host bridges, with no live updater or real clock delay."""
from pathlib import Path
from playwright.sync_api import sync_playwright
from urllib.parse import urlparse
import os
import sys

root = Path(sys.argv[1]) if len(sys.argv)>1 else Path.cwd()
origin = 'https://camp.minehealth.invalid/'
with sync_playwright() as pw:
    browser = pw.chromium.launch(executable_path=os.environ.get('CHROME'))
    for phone in [False, True]:
        web = (root/'androidbuild' if phone and (root/'androidbuild').exists() else root)/'web'
        page = browser.new_page(viewport={'width':320 if phone else 1280,'height':650})
        page.set_default_timeout(8000)
        def serve(route):
            if not route.request.url.startswith(origin):
                return route.abort()
            name = Path(urlparse(route.request.url).path).name
            if name == 'index.html':
                body = (web/name).read_text().replace('./updates.js','./app.js')
                return route.fulfill(content_type='text/html',body=body)
            return route.fulfill(path=web/name)
        page.route('**/*',serve)
        page.add_init_script("""
          window.sent=[];window.checks=0
          window.native={auto:true,manual:true,current:30717,target:30718,phase:'downloading'}
          const clock=Date.now
          window.offset=0
          Date.now=()=>clock()+offset
          const listeners=new Set()
          let state={revision:9}
          window.campUpdates={
            subscribe(fn){listeners.add(fn);return ()=>listeners.delete(fn)},
            snapshot:()=>state, check:()=>checks++,
            test(pending){state={...state,pending};listeners.forEach(f=>f())}
          }
          window.step=async (advance=0,pending=0)=>{
            offset+=advance
            campEvent({type:'native-status',status:native})
            campUpdates.test(pending)
            await new Promise(resolve=>setTimeout(resolve,20))
            return sent
          }
          function bridge(m){
            if(m.cmd==='native-apply'||m.cmd==='native-install')sent.push(m.cmd+'-'+m.target)
            if(m.cmd==='native-status')campEvent({type:'native-status',status:native})
          }
          """+('window.CampAndroid={post:s=>bridge(JSON.parse(s))}' if phone else
               'window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage:bridge}'))
        page.goto(origin+'index.html#Camp')
        page.get_by_text('Continue with current settings',exact=True).click()
        task=page.get_by_placeholder('Add one clear task')
        task.wait_for()
        dialog=page.get_by_role('dialog')
        dialog.get_by_text('3.7.17').wait_for()
        dialog.get_by_text('3.7.18').wait_for()
        assert dialog.get_by_role('button',name='Downloading…').is_disabled()
        assert dialog.evaluate('el=>el.scrollWidth<=el.clientWidth+1 && el.getBoundingClientRect().x>=0')
        page.evaluate("native.phase='ready'")
        assert page.evaluate('step()')==[]
        confirm=dialog.get_by_role('button',name='OK, install' if phone else 'OK, update')
        confirm.wait_for()
        dialog.get_by_role('button',name='Later').click()
        assert page.evaluate('step(60000)')==[]
        assert not dialog.count()
        page.evaluate("document.dispatchEvent(new Event('visibilitychange'))")
        assert page.evaluate('checks')==1
        # A new target should be offered even while an older one is deferred.
        page.evaluate('native.target++')
        assert page.evaluate('step()')==[]
        dialog.get_by_text('3.7.19').wait_for()
        confirm.click()
        command='native-install-30719' if phone else 'native-apply-30719'
        page.wait_for_function('value=>sent[0]===value',arg=command)
        if not phone:
            page.evaluate("campEvent({type:'native-retry'})")
            dialog.get_by_text('Finish any pending work',exact=False).wait_for()
            assert confirm.is_enabled()
        page.evaluate("native.phase='current';sent=[]")
        assert page.evaluate('step()')==[]
        page.evaluate("location.hash='Focus'")
        page.locator('.timer').get_by_text('Start',exact=True).first.click()
        page.locator('.timer').get_by_text('Pause',exact=True).first.wait_for()
        page.evaluate("native.phase='ready';native.target=30720")
        assert page.evaluate('step()')==[]
        assert page.evaluate('step(35000)')==[]
        assert not dialog.count()
        page.locator('.timer').get_by_text('Pause',exact=True).first.click()
        page.locator('.timer').get_by_text('Resume',exact=True).first.wait_for()
        page.evaluate("location.hash='Camp'")
        page.evaluate("native.phase='current';step()")
        page.wait_for_function("()=>!document.querySelector('dialog.updatePrompt')")
        task.fill('Unsent draft')
        page.evaluate("native.phase='ready';step()")
        task.blur()
        assert page.evaluate('step(35000)')==[]
        assert not dialog.count()
        page.get_by_role('button',name='Review update').click()
        assert confirm.is_disabled()
        dialog.get_by_role('button',name='Later').click()
        page.evaluate("native.target++")
        task.fill('')
        task.blur()
        page.evaluate("window.question=document.createElement('div');question.className='bQuestion';document.body.append(question)")
        assert page.evaluate('step(35000)')==[]
        page.evaluate("question.remove();native.auto=false;native.manual=false")
        assert page.evaluate('step()')==[]
        dialog.get_by_text('Fully close' if phone else 'system tray',exact=False).wait_for()
        dialog.get_by_text('OK',exact=True).click()
        assert page.evaluate('step()')==[]
        page.evaluate("native.auto=true;native.target=native.current")
        assert page.evaluate('step()')==[]
        page.evaluate("native.target++")
        assert page.evaluate('step()')==[]
        assert page.evaluate('step(35000)')==['native-apply-30718']
        assert page.evaluate('step()')==['native-apply-30718']
        page.evaluate("native.phase='current';localStorage.setItem('progress','kept')")
        page.evaluate('step()')
        task.fill('Still writing')
        task.blur()
        assert page.evaluate('step(35000,10)')==['native-apply-30718']
        task.fill('')
        task.blur()
        page.evaluate('step(0,10)')
        dialog.get_by_text('Build 9').wait_for()
        dialog.get_by_text('Build 10').wait_for()
        # Refresh must be triggered by the idle gate, never by the test.
        with page.expect_navigation(wait_until='domcontentloaded'):
            page.evaluate("()=>{offset+=35000;campUpdates.test(10)}")
        task.wait_for()
        assert page.evaluate("localStorage.getItem('progress')")=='kept'
        print('Android' if phone else 'Windows','idle activation, focus, drafts, question, version check and reload passed')
        page.close()
    browser.close()
