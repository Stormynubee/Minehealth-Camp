from playwright.sync_api import sync_playwright
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
import threading,os,json
from pathlib import Path
class Handler(SimpleHTTPRequestHandler):
 def __init__(self,*a,**k):super().__init__(*a,directory='web',**k)
 def log_message(self,*args):pass
http=ThreadingHTTPServer(('127.0.0.1',0),Handler)
threading.Thread(target=http.serve_forever,daemon=True).start()
url='http://127.0.0.1:'+str(http.server_port)
with sync_playwright() as pl:
 opts={}
 if os.environ.get('CHROME'):opts['executable_path']=os.environ['CHROME']
 br=pl.chromium.launch(**opts)
 errors=[]
 p=br.new_page(viewport={'width':390,'height':844})
 p.set_default_timeout(5500)
 p.on('pageerror',lambda e:errors.append(str(e)))
 p.clock.install(time="2026-12-25T04:30:00Z")
 p.goto(url+'/#Focus');p.get_by_text('Continue with current settings',exact=True).click()
 p.get_by_text('Enter focus room').click()
 room=p.locator('dialog[open]')
 assert room.locator('.digits').inner_text()=='90:00'
 room.get_by_text('Start',exact=True).click()
 room.get_by_text('Pause',exact=True).wait_for()
 # A timetable edit must leave this independent countdown running.
 p.get_by_label('Exit focus room').click()
 p.evaluate("location.hash='Focus/schedule'")
 p.get_by_role('button',name='Edit timetable').click()
 p.get_by_label('Block name').fill('Edited during focus')
 p.get_by_role('button',name='Preview changes',exact=False).click()
 p.get_by_role('button',name='Save timetable').click()
 p.locator('.planner summary',has_text='Edited during focus').wait_for()
 p.evaluate("location.hash='Focus'")
 p.get_by_text('Enter focus room').click()
 room.get_by_text('Pause',exact=True).wait_for()
 p.clock.fast_forward(10000)
 room.get_by_text('Pause',exact=True).click()
 room.get_by_text('Resume',exact=True).wait_for()
 frozen=room.locator('.digits').inner_text()
 p.clock.fast_forward(60000)
 assert room.locator('.digits').inner_text()==frozen
 room.get_by_text('Resume',exact=True).click()
 room.get_by_text('Pause',exact=True).wait_for()
 p.clock.fast_forward(5392000)
 room.get_by_text('Personal break',exact=True).wait_for()
 assert room.locator('.digits').inner_text().startswith('19:')
 p.clock.fast_forward(1201000)
 room.get_by_text('Personal focus',exact=True).wait_for()
 assert room.locator('.digits').inner_text()=='90:00'
 p.get_by_label('Exit focus room').click()
 p.goto(url+'/#Camp')
 p.get_by_text('90 min',exact=True).wait_for()
 p.reload()
 p.get_by_text('90 min',exact=True).wait_for()
 br.close()
 assert not errors,errors
 print('PASS 90 minutes, pause, resume, 20 minute break, reset and persistent log')
