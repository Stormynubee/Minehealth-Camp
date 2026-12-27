"""Run against a freshly packed release with a simulated older installed shell."""
import sys, json, os
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

root = Path(sys.argv[1])
origin = 'https://camp.minehealth.invalid/'
with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=os.environ.get('CHROME'))
    for platform in ['windows','android']:
        web = (root if platform=='windows' else root/'androidbuild')/'web'
        revision = json.loads((root/'feed'/(platform+'.json')).read_text())['revision']
        def serve(route):
            name = Path(urlparse(route.request.url).path).name
            if route.request.url.startswith(origin):
                if name == 'updates.js':
                    code = (web/name).read_text().replace(f'"revision":{revision},','"revision":0,',1)
                    return route.fulfill(body=code,content_type='application/javascript')
                if name == 'index.html' and mode == 'crash':
                    return route.fulfill(body=(web/name).read_text().replace("script-src 'self' blob:", "script-src 'self'"),content_type='text/html')
                return route.fulfill(path=web/name)
            if mode=='offline' or not route.request.url.startswith('https://raw.githubusercontent.com/'):
                return route.abort()
            if mode=='live':
                return route.continue_()
            if mode=='wrong':
                name = ('android' if platform=='windows' else 'windows')+Path(name).suffix
            body = (root/'feed'/name).read_bytes()
            if mode=='broken' and name.endswith('.bin'):
                body = body[:-1]
            return route.fulfill(body=body,headers={'access-control-allow-origin':'*'})
        for failure in [False, True]:
            page = browser.new_page()
            page.set_default_timeout(15000)
            page.route('**/*',serve)
            mode='wrong'
            page.goto(origin+'index.html#Sync')
            page.get_by_text("Continue with current settings").click()
            page.evaluate("location.hash='Sync'")
            page.get_by_text('Update unavailable',exact=False).first.wait_for()
            page.evaluate("localStorage.setItem('test-progress','kept')")
            mode='broken'
            page.evaluate('campUpdates.check()')
            assert not page.evaluate('campUpdates.snapshot().pending')
            mode='live' if '--live' in sys.argv else 'normal'
            def reconnect():
                page.evaluate('''() => new Promise(resolve => {
                    const unsubscribe = campUpdates.subscribe(() => {
                        if (!campUpdates.snapshot().busy) { unsubscribe(); resolve() }
                    })
                    window.dispatchEvent(new Event('online'))
                })''')
            reconnect()
            if mode=='live' and not page.evaluate('campUpdates.snapshot().pending'):
                print(platform,'retrying after reconnect')
                reconnect()
            assert page.evaluate('campUpdates.snapshot().pending') == revision, page.evaluate('campUpdates.snapshot()')
            assert page.evaluate('campUpdates.snapshot().revision') == 0
            mode='crash' if failure else 'offline'
            page.reload(wait_until='commit')
            page.get_by_text('Skipped a build' if failure else 'Update unavailable',exact=False).first.wait_for()
            assert page.evaluate('campUpdates.snapshot().revision') == (0 if failure else revision)
            assert page.evaluate("localStorage.getItem('test-progress')") == 'kept'
            page.close()
        print(platform,'passed')
    browser.close()
