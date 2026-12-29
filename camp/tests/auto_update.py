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
        page = browser.new_page()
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
          window.sent=[]
          window.native={auto:true,current:30717,target:30718,phase:'ready'}
          const clock=Date.now
          window.offset=0
          Date.now=()=>clock()+offset
          const listeners=new Set()
          let state={revision:9}
          window.campUpdates={
            subscribe(fn){listeners.add(fn);return ()=>listeners.delete(fn)},
            snapshot:()=>state,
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
            if(m.cmd==='native-apply')sent.push(m.target)
            if(m.cmd==='native-status')campEvent({type:'native-status',status:native})
          }
          """+('window.CampAndroid={post:s=>bridge(JSON.parse(s))}' if phone else
               'window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage:bridge}'))
        page.goto(origin+'index.html#Camp')
        page.get_by_text('Continue with current settings',exact=True).click()
        task=page.get_by_placeholder('Add one clear task')
        task.wait_for()
        assert page.evaluate('step()')==[]
        page.evaluate("location.hash='Focus'")
        page.locator('.timer').get_by_text('Start',exact=True).first.click()
        page.locator('.timer').get_by_text('Pause',exact=True).first.wait_for()
        assert page.evaluate('step(35000)')==[]
        page.locator('.timer').get_by_text('Pause',exact=True).first.click()
        page.locator('.timer').get_by_text('Resume',exact=True).first.wait_for()
        page.evaluate("location.hash='Camp'")
        task.fill('Unsent draft')
        task.blur()
        assert page.evaluate('step(35000)')==[]
        task.fill('')
        task.blur()
        page.evaluate("window.question=document.createElement('div');question.className='bQuestion';document.body.append(question)")
        assert page.evaluate('step(35000)')==[]
        page.evaluate("question.remove();native.auto=false")
        assert page.evaluate('step()')==[]
        page.evaluate("native.auto=true;native.target=native.current")
        assert page.evaluate('step()')==[]
        page.evaluate("native.target++")
        assert page.evaluate('step()')==[30718]
        assert page.evaluate('step()')==[30718]
        page.evaluate("native.phase='current';localStorage.setItem('progress','kept')")
        task.fill('Still writing')
        task.blur()
        assert page.evaluate('step(35000,10)')==[30718]
        task.fill('')
        task.blur()
        # Refresh must be triggered by the idle gate, never by the test.
        with page.expect_navigation(wait_until='domcontentloaded'):
            page.evaluate("()=>{offset+=35000;campUpdates.test(10)}")
        task.wait_for()
        assert page.evaluate("localStorage.getItem('progress')")=='kept'
        print('Android' if phone else 'Windows','idle activation, focus, drafts, question, version check and reload passed')
        page.close()
    browser.close()
