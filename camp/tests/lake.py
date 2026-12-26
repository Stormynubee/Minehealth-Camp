"""Stillwater regression tests. Temporary browser profiles and synthetic counts only."""
import os
import threading
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from playwright.sync_api import sync_playwright, expect


class Assets(SimpleHTTPRequestHandler):
    def __init__(self, *args, **kw):
        super().__init__(*args, directory='web', **kw)

    def log_message(self, *args):
        pass


http = ThreadingHTTPServer(('127.0.0.1', 0), Assets)
threading.Thread(target=http.serve_forever, daemon=True).start()
url = 'http://127.0.0.1:' + str(http.server_port) + '/'
with sync_playwright() as engine:
    browser = engine.chromium.launch(executable_path=os.getenv('CHROME') or None)
    for width, height in [(1366, 800), (390, 844), (320, 720)]:
        errors = []
        p = browser.new_page(viewport={'width': width, 'height': height}, reduced_motion='reduce')
        p.set_default_timeout(12000)
        p.on('pageerror', lambda e: errors.append(str(e)))
        p.clock.install(time='2026-12-26T05:10:00Z')
        p.add_init_script("""window.frames36=[];
        window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage(m){
          if(m.cmd==='fullscreen'||m.cmd==='fullscreen-state'){
            if(m.cmd==='fullscreen')window.mockFull=!!m.on
            window.campEvent({type:'fullscreen',on:!!window.mockFull})
          }
          if(m.cmd==='forest-frame')frames36.push(JSON.parse(m.model))
        }}""")
        p.goto(url)
        def until(condition):
            for _ in range(120):
                if p.evaluate(condition):
                    return
                p.wait_for_timeout(80)
            raise AssertionError(condition)
        def button(text):
            p.get_by_role('button', name=text, exact=True).first.click()

        def shot(name):
            p.wait_for_timeout(300)
            assert p.evaluate('document.documentElement.scrollWidth') <= width + 1, (width, name)
            p.screenshot(path=f'../lake-{name}-{width}.png')

        p.locator('.arrivalCard').wait_for()
        p.locator('#gate').wait_for(state='detached')
        def preview():
            trigger=p.get_by_role('button',name='Preview shared numbers')
            trigger.evaluate("el=>el.scrollIntoView({block:'center',behavior:'instant'})")
            p.wait_for_timeout(120)
            def layout():
                return p.evaluate('''()=>[scrollY,...['.arrivalCard','.arrivalActions'].map(sel=>{
                    const {x,y,width,height}=document.querySelector(sel).getBoundingClientRect()
                    return [x,y,width,height].map(Math.round)
                })]''')
            initial=layout()
            trigger.click()
            dialog=p.get_by_role('dialog',name='Daily totals',exact=True)
            dialog.wait_for()
            assert initial==layout(),(initial,layout())
            assert dialog.locator('dd').count()==16
            assert dialog.locator('.previewBody').evaluate('el=>el.scrollWidth<=el.clientWidth')
            p.keyboard.press('Escape')
            dialog.wait_for(state='hidden')
            assert initial==layout()
            expect(trigger).to_be_focused()
            trigger.press('Enter')
            button('Done')
            assert initial==layout()
        shot('start')
        p.keyboard.press('F11')
        expect(p.locator('.expand')).to_have_attribute('aria-label','Exit full screen')
        p.get_by_placeholder('Name or nickname').fill('Sam')
        p.get_by_label('Device password (optional)').fill('demotesting')
        p.get_by_label('Repeat password').fill('demotesting')
        button('Choose daily goals')
        button('More Glasses of water')
        p.get_by_label('Water breaks per day',exact=False).select_option('5')
        shot('goals')
        preview()
        expect(p.locator('.expand')).to_have_attribute('aria-label','Exit full screen')
        p.keyboard.press('Escape')
        expect(p.locator('.expand')).to_have_attribute('aria-label','Full screen')
        button('Enter camp')
        p.locator('.footpath').wait_for()
        until('frames36.length > 0')
        assert 'totals' not in p.evaluate('frames36.at(-1)')
        shot('camp')
        button('Add water')
        p.get_by_text('1 glass today').wait_for()
        p.locator('.footpath a[href="#Tasks"]').click()
        p.locator('#todoTitle').fill('Private diagrams')
        button('Add to list')
        button('Prioritize Private diagrams')
        button('Edit Private diagrams')
        p.locator('#todoTitle').fill('Three ray diagrams')
        button('Save task')
        shot('tasks')
        p.get_by_label('Complete Three ray diagrams').click()
        expect(p.locator('.earned')).to_contain_text('+25 XP')
        button('Done 1')
        p.get_by_label('Reopen Three ray diagrams').click()
        button('Open 1')
        p.get_by_label('Complete Three ray diagrams').click()
        expect(p.locator('.level')).to_contain_text('25 / 500')
        p.goto(url+'#Rest')
        button('Yoga nidra')
        button('5m')
        shot('choice')
        button('Begin Yoga nidra')
        p.clock.fast_forward(32000)
        button('Pause')
        # Wait until the persisted pause has updated the rendered controls.
        expect(p.get_by_role('button', name='Resume', exact=True)).to_be_visible()
        expect(p.locator('.quietClock.flow')).to_have_count(0)
        frozen = p.locator('.quietClock').inner_text()
        p.clock.fast_forward(400000)
        assert frozen == p.locator('.quietClock').inner_text()
        shot('rest')
        if width < 500:
            controls=p.locator('.quietFocus .row').bounding_box()
            assert controls['y']+controls['height']<height-65
        button('Resume')
        p.clock.fast_forward(270000)
        expect(p.locator('.level')).to_contain_text('35 / 500')
        for mode, label in [('Meditation', 'One breath at a time'), ('NSDR', 'Non-sleep deep rest')]:
            button(mode)
            button('5m')
            button('Begin '+mode)
            p.clock.fast_forward(302000)
            p.get_by_text('Begin '+mode,exact=True).wait_for()
        expect(p.locator('.level')).to_contain_text('65 / 500')
        p.goto(url+'#Profile')
        button('Choose daily goals')
        p.get_by_label('Include daily totals',exact=False).check()
        preview()
        button('Save changes')
        until('frames36.at(-1).totals?.length === 20')
        nums=p.evaluate('frames36.at(-1).totals')
        assert nums[:8]==[1,7,1,3,0,2,15,10] and nums[12]==5 and nums[14:17]==[5,5,5] and nums[-1]==65, nums
        assert all(isinstance(x,int) for x in nums)
        assert 'diagrams' not in p.evaluate('JSON.stringify(frames36)')
        p.goto(url+'#Focus')
        button('Enter focus room')
        shot('focus')
        button('Exit focus room')
        p.goto(url+'#Profile')
        button('Choose daily goals')
        p.get_by_label('Include daily totals',exact=False).uncheck()
        button('Save changes')
        until('!frames36.at(-1).totals')
        p.reload()
        p.get_by_label('Camp password').fill('wrong')
        button('Unlock camp')
        p.get_by_role('alert').wait_for()
        assert not p.locator('main').count()
        p.get_by_label('Camp password').fill('demotesting')
        button('Unlock camp')
        expect(p.locator('.level')).to_contain_text('65 / 500')
        assert not errors, errors
        p.close()
        print('PASS', width, 'sign-in, goals, task edit, XP, guided rest, sharing on/off, persistence')
    browser.close()
http.shutdown()
