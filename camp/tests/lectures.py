"""Lecture before practice, exact break boundaries, private import and starter clock."""
import json
import os
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

web = Path(__file__).resolve().parents[1] / 'web'
origin = 'https://camp.minehealth.invalid/'
def block(start, kind, name):
    return dict(id=f'custom-lecture-test-{start}', kind=kind, start=start, end=start+(120 if kind=='study' else 20),
                name=name, shortName=name, subject='Physics', task='Draw the lens.', ref='', keep=True, optional=False,
                phase='learn', questions=['PCMP01'])

days = [dict(date='2031-03-10', brief='Physics timetable', note='Lesson first', entries=[
    block(480,'study','Lens lecture'), block(600,'break','Yoga nidra'), block(620,'study','Wave lesson')])]
with sync_playwright() as pw:
    browser = pw.chromium.launch(**({'executable_path':os.environ['CHROME']} if os.getenv('CHROME') else {}))
    for width in (320, 1280):
        page=browser.new_page(viewport=dict(width=width,height=850))
        errors=[]
        page.on('pageerror',lambda err:errors.append(str(err)))
        page.on('dialog',lambda dialog:dialog.accept())
        page.set_default_timeout(6000)
        page.route('**/*',lambda r:r.fulfill(path=web / Path(urlparse(r.request.url).path).name)
                   if r.request.url.startswith(origin) else r.abort())
        page.clock.install(time='2031-03-10T02:30:00Z')
        page.add_init_script("""window.chrome=window.chrome||{};window.chrome.webview={
         addEventListener(){},postMessage(m){if(m.cmd==='lecture-plan')window.campEvent({
          type:'lecture-plan',version:'1',days:"""+json.dumps(days)+"})}}")
        page.goto(origin+'index.html')
        page.get_by_text('Continue with current settings').click()
        card=page.get_by_label('Study plan now')
        card.get_by_text('Lens lecture',exact=True).wait_for()
        assert not page.get_by_text('Chat opens at',exact=False).count()
        page.get_by_label('Log a glass',exact=True).click()
        page.locator('.waterCount').get_by_text('1 glass',exact=False).click()
        page.get_by_text('Today’s water log · 1').click()
        page.get_by_text('Glass 1 · 08:00').wait_for()
        page.get_by_label('Undo water').click()
        page.get_by_text('Today’s water log · 0').wait_for()
        page.evaluate("location.hash='Camp'")
        page.locator('.footpath a[href="#Creative"]').click()
        page.locator('main.pageCreative').wait_for()
        page.evaluate("location.hash='Camp'")
        card.get_by_text('Lens lecture',exact=True).wait_for()
        assert not page.get_by_label('Answer from memory').count()
        assert not card.get_by_text('Ray optics',exact=False).count()
        card.get_by_text('Lecture watched').click()
        card.get_by_text('Example followed').click()
        card.get_by_text('Ray optics',exact=False).click()
        page.get_by_text('Today’s lesson · Physics').wait_for()
        page.get_by_text('A 2 cm upright object',exact=False).first.wait_for()
        page.evaluate("location.hash='Focus'")
        page.get_by_text('120:00',exact=True).first.wait_for()
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
        page.evaluate("location.hash='Camp'")
        card.get_by_text('I tried it').click()
        card.get_by_text('I checked my work').click()
        card.get_by_text('Mark block done',exact=False).click()
        card.get_by_text('1 of 2 blocks done').wait_for()
        page.reload()
        card.get_by_text('1 of 2 blocks done').wait_for()
        page.clock.fast_forward(7200000)
        card.get_by_role('button',name='Yoga nidra',exact=False).click()
        page.get_by_text('End early').click()
        page.evaluate("location.hash='Camp'")
        page.clock.fast_forward(1200000)
        card.get_by_text('Wave lesson',exact=True).wait_for()
        card.get_by_text('Lecture watched').wait_for()
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
        page.evaluate("location.hash='Focus/schedule'")
        page.get_by_text('Load study plan').click()
        page.get_by_text('Restore bundled schedule').click()
        card.wait_for(state='detached')
        page.reload()
        page.get_by_text('Load study plan').wait_for()
        assert not card.count() and not errors, errors
        page.close()
        print(width,'lecture plan passed')
    browser.close()
