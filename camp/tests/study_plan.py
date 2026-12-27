"""Private schedule import, persistence, exam switch and safe fallback."""
import json
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

web = Path(__file__).resolve().parents[1] / 'web'
origin = 'https://camp.minehealth.invalid/'
days = [dict(date='2027-03-10', brief='Review session', note='Test note', exam='Maths', entries=[
    dict(id='custom-test-1', kind='study', start=400, end=465, name='Practice set',
         shortName='Practice set', subject='Maths', task='Write answers', ref='M01–05', keep=True, optional=False),
    dict(id='custom-test-2', kind='exam', start=540, end=720, name='Paper',
         shortName='Paper', subject='Maths', task='Check choices', ref='', keep=False, optional=False)])]
with sync_playwright() as pw:
    browser = pw.chromium.launch()
    for width in (360, 1280):
        page = browser.new_page(viewport=dict(width=width, height=800))
        page.set_default_timeout(5000)
        page.clock.set_fixed_time('2027-03-10T02:00:00Z')
        page.route('**/*', lambda r: r.fulfill(path=web / Path(urlparse(r.request.url).path).name)
                   if r.request.url.startswith(origin) else r.abort())
        page.on('dialog', lambda d: d.accept())
        page.goto(origin+'index.html')
        page.get_by_text('Continue with current settings').click()
        page.evaluate("location.hash='Focus/schedule'")
        page.get_by_text('Load study plan').click()
        def load(data):
            page.get_by_label('Import schedule').set_input_files(dict(
                name='plan.json', mimeType='application/json', buffer=json.dumps(data).encode()))
        load(days)
        page.get_by_text('Review session', exact=True).wait_for()
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
        load(days+days)
        page.get_by_text('Could not load', exact=False).first.wait_for()
        page.locator('.activeSlot summary').click()
        page.get_by_text('Mark done', exact=True).click()
        page.get_by_text('Reopen', exact=True).wait_for()
        page.reload()
        page.locator('.activeSlot summary', has_text='✓').wait_for()
        page.evaluate("location.hash='Boards'")
        page.get_by_text('Maths today', exact=True).wait_for()
        page.clock.set_fixed_time('2027-03-10T07:00:00Z')
        page.reload()
        page.get_by_text('Practice at your pace', exact=True).wait_for()
        page.evaluate("location.hash='Focus/schedule'")
        page.get_by_text('Load study plan').click()
        page.get_by_text('Restore bundled schedule').click()
        page.get_by_text('Review session', exact=True).wait_for(state='detached')
        page.close()
        print(width, 'schedule passed')
    browser.close()
