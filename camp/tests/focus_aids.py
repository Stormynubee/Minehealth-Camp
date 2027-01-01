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
 for width in (320,1280):
  p=br.new_page(viewport={'width':width,'height':760})
  p.set_default_timeout(5000)
  p.on('pageerror',lambda e:errors.append(str(e)))
  p.clock.install(time="2026-12-25T04:35:00Z")
  p.goto(url+'/#Focus')
  p.get_by_text('Continue with current settings',exact=True).click()
  p.get_by_label('Focus target').wait_for()
  assert not p.get_by_text('Start 60m ·',exact=False).count()
  p.evaluate("""async plan=>new Promise(resolve=>{
    const op=indexedDB.open('minehealth.camp')
    op.onsuccess=()=>{
     const tx=op.result.transaction('records','readwrite')
     tx.objectStore('records').put({v:plan,t:Date.now()},'config/studyPlan')
     tx.oncomplete=resolve.bind(null,true)
    }
  })""",[{**json.loads(Path('src/plan.json').read_text())[0],'edited':True}])
  p.reload()
  start=p.get_by_text('Start 60m ·',exact=False)
  start.wait_for()
  p.get_by_label('Focus target').fill('My own work')
  start.wait_for(state='hidden')
  p.get_by_label('Focus target').fill('')
  start.click()
  p.get_by_role('button',name='Pause',exact=True).wait_for()
  assert 'Light and lenses' in p.get_by_label('Focus target').input_value()
  p.get_by_text('Enter focus room').click()
  room=p.get_by_role('dialog',name='Focus room')
  room.get_by_text('Save a thought').click()
  note=p.get_by_role('textbox',name='Thought for later')
  note.fill('   ')
  assert p.get_by_role('button',name='Save & return').is_disabled()
  note.fill('Return the library book')
  note.press('Enter')
  note.wait_for(state='hidden')
  room.get_by_text('Pause',exact=True).wait_for()
  assert room.locator('.digits').inner_text().startswith(('60:','59:'))
  p.reload()
  p.clock.fast_forward(3601000)
  p.get_by_role('button',name='For later · 1').click()
  modal=p.get_by_role('dialog',name='For later')
  assert modal.evaluate('d=>d.scrollWidth<=d.clientWidth')
  modal.get_by_role('button',name='Clear Return the library book').click()
  modal.wait_for(state='hidden')
  p.reload()
  p.get_by_text('Personal break',exact=True).first.wait_for()
  assert not p.get_by_role('button',name='For later · 1').count()
  p.close()
 br.close()
 assert not errors,errors
 print('PASS planned start and device-local thought capture at 320 and 1280')
