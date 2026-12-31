"""Exercise the schedule editor on a phone and a simulated WebView."""
import json, os
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

web=Path(__file__).resolve().parents[1]/'web'
fixture=Path(os.getenv('PCM_PLAN',web.parents[1]/'artifacts/Preboard-0930/lecture-plan.json'))
origin='https://camp.minehealth.invalid/'
with sync_playwright() as pw:
    browser=pw.chromium.launch(executable_path=os.getenv('CHROME'))
    for width in (320,1280):
        p=browser.new_page(viewport={'width':width,'height':810})
        p.set_default_timeout(10000)
        errors=[]
        p.on('pageerror',lambda e:errors.append(str(e)))
        p.on('dialog',lambda d:d.accept())
        p.route('**/*',lambda r:r.fulfill(path=web/Path(urlparse(r.request.url).path).name)
                if r.request.url.startswith(origin) else r.abort())
        if width>600:
            p.add_init_script("""window.messages=[];window.chrome=window.chrome||{};
                window.chrome.webview={postMessage:m=>{if(m.cmd==='timetable-copy')messages.push(m)},addEventListener(){}}""")
        p.clock.set_fixed_time('2026-12-31T04:10:00Z')
        p.goto(origin+'index.html#Focus/schedule')
        def click(name):
            p.get_by_role('button',name=name,exact=True).click()
        def fits():
            assert p.locator('.ttScroll').evaluate('e=>e.scrollWidth<=e.clientWidth+1')
            assert p.locator('.ttDialog').evaluate('e=>e.scrollWidth<=e.clientWidth+1')
        def save():
            click('Preview changes →')
            p.locator('.ttPreview').wait_for()
            fits()
            click('Save timetable')
            p.locator('.ttDialog').wait_for(state='detached')
        p.get_by_text('Continue with current settings').click()
        click('Edit timetable')
        click('Add block')
        p.get_by_label('Block name').fill('Extra practice')
        p.get_by_label('Starts at').fill('06:15')
        fits()
        save()
        p.reload()
        p.locator('.planner summary',has_text='Extra practice').wait_for()
        click('Undo edit')
        p.locator('.planner summary',has_text='Extra practice').wait_for(state='detached')
        if fixture.is_file():
            days=json.loads(fixture.read_bytes())
            block=next(b for b in days[0]['entries'] if b['kind']=='study')
            if width>600:
                p.evaluate("days=>window.campEvent({type:'lecture-plan',days,version:'test1'})",days)
            else:
                p.get_by_text('Load study plan').click()
                p.get_by_label('Import schedule').set_input_files(fixture)
            p.locator('.planner summary',has_text=block['name']).wait_for()
            p.locator('.planner summary',has_text=block['name']).click()
            p.locator('.planner details[open]').get_by_text('Mark done',exact=True).first.click()
            p.evaluate("location.hash='Camp'")
            p.get_by_label('Study plan now').wait_for()
            if width>600:
                p.evaluate("window.campEvent({type:'forest-command',action:{session:'',cmd:'edit-plan'}})")
            else:
                click('Adjust schedule')
            p.locator('.ttDialog select').first.select_option(block['id'])
            fits()
            if os.getenv('TT_SHOTS'):p.screenshot(path=f'/tmp/editor{width}.png')
            click('Day start')
            p.get_by_label('First study start').fill('10:00')
            p.get_by_label('Apply to').select_option('future')
            click('Preview changes →')
            p.locator('.ttDialog [role=alert]').wait_for()
            p.get_by_label('Allow shorter').check()
            save()
            p.locator('.planner summary',has_text='10:00–12:00').first.wait_for()
            assert '✓' in p.locator('.planner summary',has_text=block['name']).inner_text()
            if width>600:
                copy=p.evaluate('messages.at(-1)')
                assert copy['source']=='test1'
                edited=json.loads(copy['body'])
                assert edited[0]['pcm']==days[0]['pcm']
                assert all(x==y for x,y in zip(days,edited) if x.get('exam'))
            p.reload()
            p.locator('.planner summary',has_text='10:00–12:00').first.wait_for()
            click('Edit timetable')
            click('Add block')
            p.get_by_label('Block type').select_option('break')
            p.get_by_label('Starts at').fill('10:30')
            p.get_by_label('Block name').fill('Walk')
            p.get_by_label('Allow shorter').check()
            save()
            p.clock.set_fixed_time('2026-12-31T05:05:00Z')
            p.reload()
            p.get_by_label('Study plan now').get_by_text('Walk',exact=True).wait_for()
            click('Undo edit')
            p.get_by_label('Study plan now').get_by_text(block['name'],exact=True).wait_for()
            click('Undo edit')
            p.get_by_role('button',name='Undo edit').wait_for(state='detached')
            p.locator('.planner summary',has_text=block['name']).wait_for()
            assert '✓' in p.locator('.planner summary',has_text=block['name']).inner_text()
            click('Edit timetable')
            click('Add block')
            p.get_by_label('Calendar date').fill('2027-01-20')
            p.get_by_label('Block name').fill('New study date')
            p.get_by_label('Starts at').fill('09:00')
            save()
            assert p.get_by_label('Plan date').input_value()=='2027-01-20'
            p.locator('.planner summary',has_text='New study date').wait_for()
            if width>600:
                click('Edit timetable')
                p.evaluate("days=>window.campEvent({type:'lecture-plan',days,version:'test2'})",days)
                p.get_by_text('This timetable changed elsewhere',exact=False).wait_for()
                assert p.get_by_role('button',name='Preview changes →').is_disabled()
                click('Cancel')
        assert not errors,errors
        print(width,'timetable edits, preview, persistence and undo passed')
        p.close()
    browser.close()
