from playwright.sync_api import sync_playwright
import hashlib,os,secrets,json
from urllib.parse import urlsplit,parse_qs
from pathlib import Path
url='https://camp.minehealth.invalid/'
code=secrets.token_hex(16)
token=hashlib.sha256(('camp-cloud-access:'+code).encode()).hexdigest()
db=dict(envelope='',revision=0)
offline=[False]
with sync_playwright() as pl:
 browser=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 def serve(route):
  req=route.request
  if req.url.startswith(url):
   name=req.url.split('/')[-1] or 'index.html'
   if name=='app.js':
    codejs=Path('web/app.js').read_text(encoding='utf8')
    empty='{"url":"","publishableKey":""}'
    assert empty in codejs, 'Build the stock Camp client before testing'
    fixture='{"url":"https://example.supabase.co","publishableKey":"sb_publishable_test"}'
    return route.fulfill(content_type='application/javascript',body=codejs.replace(empty,fixture))
   return route.fulfill(path='web/'+name)
  assert urlsplit(req.url).path=='/rest/v1/camp_sync'
  if offline[0]:return route.abort()
  assert req.headers['apikey']=='sb_publishable_test'
  headers={'access-control-allow-origin':'*'}
  params=parse_qs(urlsplit(req.url).query)
  if req.headers.get('x-camp-access')!=token:return route.fulfill(headers=headers,json=[])
  if req.method=='PATCH':
   if params['revision'][0]!='eq.'+str(db['revision']):return route.fulfill(headers=headers,json=[])
   data=req.post_data_json
   assert data['revision']==db['revision']+1
   assert data['envelope'].startswith('MH2.') and 'Physics' not in req.post_data and code not in req.post_data
   db.update(data)
  return route.fulfill(headers=headers,json=[{k:db[k] for k in params['select'][0].split(',')}])
 def page(phone):
  p=browser.new_page(viewport={'width':390 if phone else 1250,'height':860})
  p.set_default_timeout(20000)
  p.route('https://**/*',serve)
  p.add_init_script('window.CampAndroid={post:()=>{}}' if phone else 'window.chrome={webview:{postMessage:()=>{},addEventListener:()=>{}}}')
  p.goto(url+'#Sync');p.get_by_text('Continue with current settings',exact=True).click()
  p.get_by_label('Connection',exact=True).select_option('paired')
  if phone:
   p.get_by_label('Minehealth pairing code').fill('f'*32)
   p.get_by_text('Save connection',exact=True).click()
   p.get_by_text('Code rejected.',exact=False).wait_for()
  p.get_by_label('Minehealth pairing code').fill(code)
  p.get_by_text('Save connection',exact=True).click()
  p.get_by_text('Minehealth cloud connected',exact=True).wait_for()
  p.goto(url+'#Miso')
  return p
 def refresh(p):p.get_by_label('Check Miso’s location').click()
 def see(p,s):p.get_by_text(s,exact=True).first.wait_for()
 pc=page(False)
 pc.goto(url+'#Camp')
 pc.get_by_placeholder('Add one clear task').fill('Physics')
 pc.get_by_label('Add quest').click()
 pc.goto(url+'#Miso')
 pc.get_by_text('Send to phone').click()
 see(pc,'On the way to your phone')
 pc.wait_for_timeout(2000)
 mobile=page(True)
 see(mobile,'Miso is here')
 refresh(pc)
 see(pc,'Miso is on your phone')
 for p,n in [(pc,'Desktop'),(mobile,'Android')]:
  p.wait_for_timeout(400)
  p.screenshot(path='../Travel34'+n+'.png')
 mobile.goto(url+'#Camp')
 mobile.get_by_label('Complete Physics').wait_for()
 mobile.goto(url+'#Miso')
 offline[0]=True
 mobile.get_by_text('Send to PC').click()
 see(mobile,'On the way to your PC')
 mobile.reload()
 see(mobile,'On the way to your PC')
 offline[0]=False
 refresh(mobile)
 mobile.wait_for_timeout(2000)
 refresh(pc)
 see(pc,'Miso is here')
 refresh(mobile)
 see(mobile,'Miso is on your PC')
 print('PASS paired cloud contract, bad code, encrypted records, PC to Android, offline return, restart and arrival confirmation.')
 browser.close()
