"""Exercise the hydrated dashboard using clean local profiles with no relay."""
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from playwright.sync_api import sync_playwright
import os, threading

class Page(SimpleHTTPRequestHandler):
    def __init__(self,*a,**kw): super().__init__(*a,directory='web',**kw)
    def log_message(self,*args): pass
server=ThreadingHTTPServer(('127.0.0.1',0),Page)
threading.Thread(target=server.serve_forever,daemon=True).start()
with sync_playwright() as pl:
    b=pl.chromium.launch(executable_path=os.getenv('CHROME') or None)
    for width in (1366,390,320):
        errors=[]
        p=b.new_page(viewport={'width':width,'height':880},has_touch=width<500,reduced_motion='no-preference')
        p.on("pageerror",lambda e:errors.append(str(e)))
        p.add_init_script("""window.effects=[];new MutationObserver(list=>list.forEach(x=>x.addedNodes.forEach(el=>{if(el.dataset?.effect)effects.push(el.dataset.effect)}))).observe(document,{childList:true,subtree:true})""")
        p.goto('http://127.0.0.1:'+str(server.server_port))
        p.get_by_text('Continue with current settings',exact=True).click()
        p.locator('#gate').wait_for(state='detached')
        def press(label):
            el=p.get_by_role("button",name=label,exact=True)
            if width<500:el.tap()
            else:el.click()
        def expect_number(n):
            p.locator('[data-hydration] strong').filter(has_text=str(n)+' glass').wait_for(timeout=5500)
        press('Log a glass')
        expect_number(1)
        assert p.evaluate("effects.includes('water')")
        press('Add water')
        expect_number(2)
        press('Undo water')
        expect_number(1)
        assert p.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
        p.wait_for_timeout(900)
        p.screenshot(path='../feedback-'+str(width)+'.png')
        for kind,dest in [('focus','Focus'),('clock','Alarms'),('flame','Awards')]:
            p.locator('.meterrow a').filter(has=p.locator('[data-item="'+kind+'"]')).click()
            assert p.evaluate('k=>effects.includes(k)',kind)
            assert p.evaluate('location.hash')=='#'+dest
            p.evaluate("location.hash='Camp'")
            p.locator('.waterStat').wait_for()
        p.wait_for_timeout(1000)
        assert not p.locator('.campFx').count()
        p.emulate_media(reduced_motion='reduce')
        p.evaluate('effects.length=0')
        press('Add water')
        expect_number(2)
        assert p.evaluate('effects.length===0')
        p.emulate_media(reduced_motion='no-preference')
        p.evaluate("document.documentElement.dataset.motion='false'")
        press('Undo water')
        expect_number(1)
        assert p.evaluate('effects.length===0') and not errors,errors
        p.close()
        print('PASS feedback, navigation, cleanup, reduced motion and water records',width,flush=True)
    b.close()
server.shutdown()
