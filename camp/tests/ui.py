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
 for w,h in [(1280,850),(390,844)]:
  p=br.new_page(viewport={'width':w,'height':h})
  p.on('pageerror',lambda e:errors.append(str(e)))
  p.on('console',lambda m:errors.append(m.text[:170]) if m.type=='error' and 'favicon' not in m.text else None)
  p.set_default_timeout(14500)
  p.goto(url);p.get_by_text('Continue with current settings',exact=True).click();p.get_by_role('heading',name='Quests',exact=True).wait_for();p.locator('#gate').wait_for(state='detached')
  p.screenshot(path=f'../camp{w}.png')
  p.get_by_placeholder('Add one clear task').fill('Finish a diagram')
  p.get_by_label('Add quest').click()
  p.get_by_label('Complete Finish a diagram').click()
  p.get_by_label('Add water').click()
  p.get_by_text('1 glass today').wait_for()
  p.reload()
  p.get_by_text('1 glass today').wait_for()
  p.get_by_text('Done · 1').wait_for()
  for name in ['Health','Focus','Alarms','More','Study','Creative','Code','Career','Awards','Miso','Distractions','Journal','Sync']:
   p.goto(url+'/#'+name)
   p.wait_for_timeout(320)
   content=p.locator('main').inner_text()
   if 'could not load' in content or not content:errors.append(name+' failed')
   if p.evaluate('document.documentElement.scrollWidth')>w+1:errors.append(f'{name} overflows {w} {p.evaluate("document.documentElement.scrollWidth")}')
   if name in ['Study','Alarms','More']:p.screenshot(path=f'../{name}{w}.png')
   if name=='Alarms':
    p.get_by_placeholder('Alarm name').fill('Wake up')
    p.get_by_role('button',name='Add reminder').first.click()
    p.get_by_label('Toggle Wake up').click()
    p.get_by_text('Off',exact=True).first.wait_for()
   if name=='Journal':
    p.get_by_placeholder('Journal password').fill('Test only passphrase 5867447')
    p.get_by_text('Create journal',exact=True).click()
    p.get_by_placeholder('Write a private note').fill('Fixture')
    p.get_by_text('Save entry',exact=True).click()
    p.get_by_text('Fixture',exact=False).last.wait_for()
    p.get_by_text('Lock',exact=True).click()
    assert 'Fixture' not in p.locator('main').inner_text()
   if name=='Sync':
    p.get_by_label('Backup password').fill('Temporary backup word')
    with p.expect_download() as file:p.get_by_text('Save encrypted backup').click()
    raw=file.value.path().read_text()
    assert raw.startswith('MH2.') and 'Fixture' not in raw and 'diagram' not in raw
    p.on('dialog',lambda d:d.accept())
    p.get_by_label('Import backup').set_input_files(str(file.value.path()))
    p.get_by_text('0 records merged').wait_for()
  print(w,'finished',errors)
 br.close()
 assert not errors,errors



