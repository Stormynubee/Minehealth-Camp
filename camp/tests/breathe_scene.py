"""Offline visual layout, exercise navigation and real CC0 audio decoding."""
import os
from pathlib import Path
from playwright.sync_api import sync_playwright, expect

base = Path(__file__).resolve().parents[1]
origin = 'https://breathe.minehealth.invalid/'
errors = []


def serve(route):
    name = route.request.url[len(origin):]
    if name == 'index.html':
        return route.fulfill(content_type='text/html', body='<style>body{margin:0}#root{height:100vh}</style><div id="root"></div>')
    if name == 'breatheScene.js':
        return route.fulfill(path=base/'src'/name)
    assert name in ('rain.ogg','waves.ogg','forest.ogg'),name
    route.fulfill(path=base/'web'/name)


with sync_playwright() as playwright:
    browser=playwright.chromium.launch(executable_path=os.environ.get('CHROME'))
    page=browser.new_page(reduced_motion='reduce')
    page.set_default_timeout(5000)
    page.route('**/*',serve)
    page.on('pageerror',lambda e:errors.append(str(e)))
    page.goto(origin+'index.html')
    page.evaluate("""async ()=>{
      const {mountBreathe}=await import('./breatheScene.js')
      window.t=0; Date.now=()=>t
      window.closedScene=false
      window.contexts=[]
      window.AudioContext=class extends AudioContext{
        constructor(){super();contexts.push(this)}
        createBufferSource(){
          const source=super.createBufferSource()
          window.latest=source
          return source
        }
      }
      window.dispose=mountBreathe(document.querySelector('#root'),{
        remote:true,shared:true,start:0,close:()=>window.closedScene=true,quiet:()=>{}})
      window.find=s=>document.querySelector('#root').shadowRoot.querySelector(s)
      window.move=ms=>{t=ms;return new Promise(r=>requestAnimationFrame(()=>requestAnimationFrame(()=>r(true))))}
    }""")
    assert page.evaluate('contexts.length')==0
    page.evaluate("window.initial=find('.glow').toDataURL();true")
    page.evaluate('move(4000)')
    expect(page.locator('h1')).to_have_text('Breathe out')
    assert page.evaluate("initial===find('.glow').toDataURL()")
    page.locator('.sound').click()
    for track in ('waves','rain','forest'):
        button=page.locator(f'[data-track="{track}"]')
        button.click()
        expect(button).to_have_attribute('aria-pressed','true')
        assert page.evaluate("""()=>{
          const b=latest.buffer, data=b.getChannelData(0)
          return contexts.length===1&&contexts[0].state==='running'&&latest.loop&&b.duration>1&&
            data.some(x=>Math.abs(x)>.005)
        }""")
    page.locator('input').fill('15')
    expect(page.locator('output')).to_have_text('15%')
    page.locator('[data-track=""]').click()
    page.keyboard.press('Escape')
    assert not page.evaluate('closedScene')
    print('PASS all three recordings decode, loop and play locally, volume and silence')
    for width,height in [(320,520),(360,640),(390,844),(490,320),(568,320),(844,390),(800,600),(1366,768),(1920,1080)]:
        page.set_viewport_size({'width':width,'height':height})
        page.evaluate('move(t+8000)')
        def layout():
            issues=page.evaluate("""()=>{
              const box=s=>find(s).getBoundingClientRect(), issues=[]
              for(const s of ['.cue','.support','.actions','.sound','.close','.quiet']){
                const r=box(s)
                if(r.left<0||r.right>innerWidth+.5||r.bottom>innerHeight+.5||r.top<0||
                   find(s).scrollWidth>find(s).clientWidth+1)issues.push(s)
              }
              if(box('.quiet').right>box('.sound').left)issues.push('header')
              if(box('.cue').bottom>box('.support').top)issues.push('text')
              return issues
            }""")
            assert not issues,(width,height,issues,page.locator('h1').inner_text())
        layout()
        for i,count in enumerate([5,3,4,3]):
            page.locator('.paths').click()
            page.locator(f'[data-path="{i}"]').click()
            page.evaluate('move(t+62000)')
            for step in range(count):
                layout()
                if step==1:
                    page.locator('.previous').click()
                    page.locator('.mode').click()
                page.locator('.mode').click()
            expect(page.locator('h1')).to_have_text('Take your time')
            layout()
            page.locator('.again').click()
    page.evaluate('dispose()')
    page.wait_for_function('contexts[0].state==="closed"')
    assert not errors,errors
    browser.close()
    print('PASS reduced motion, untimed paths, navigation, replay, nine screen sizes and cleanup')
