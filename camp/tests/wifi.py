from playwright.sync_api import sync_playwright
from pathlib import Path
from subprocess import Popen,PIPE
import http.client,os,json,queue
with sync_playwright() as pl,Popen(['../Wifi.exe'],stdin=PIPE,stdout=PIPE,text=True) as relay:
 browser=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 url='https://camp.minehealth.invalid/'
 host=browser.new_page(viewport={'width':1200,'height':810})
 phone=browser.new_page(viewport={'width':390,'height':844})
 offline=False
 pending=queue.Queue()
 def hostsend(m):
  if m['cmd']=='host':
   relay.stdin.write(m['route']+' '+m['body']+'\n');relay.stdin.flush()
   assert relay.stdout.readline().strip()=='ready'
   return {'type':'host','ip':'192.168.1.20'}
 def phonesend(m):
  if m['cmd']=='sync':
   if offline:return {'type':'response','body':''}
   c=http.client.HTTPConnection('127.0.0.1',48763,timeout=4)
   c.request('POST','/pair/'+m['route'],m['body'])
   r=c.getresponse();data=r.read().decode()
   assert r.status==200 and data.startswith('MH2.') and 'Host example' not in data
   pending.put(relay.stdout.readline().strip())
   c.close()
   return {'type':'response','body':data}
 for p,fn in [(host,hostsend),(phone,phonesend)]:
  p.set_default_timeout(9000)
  p.expose_function('sendFixture',fn)
  p.add_init_script("""const bridge=(m)=>window.sendFixture(m).then(v=>{if(v)window.campEvent(v)});"""+('window.chrome={webview:{postMessage:bridge,addEventListener:()=>{}}};' if p==host else 'window.CampAndroid={post:v=>bridge(JSON.parse(v))};'))
  p.route('https://camp.minehealth.invalid/**',lambda route:route.fulfill(path='web/'+(route.request.url.split('/')[-1] or 'index.html')))
  p.goto(url);p.get_by_text('Continue with current settings',exact=True).click()
  v='Host example' if p==host else 'Phone example'
  p.get_by_placeholder('Add one clear task').fill(v);p.get_by_label('Add quest').click()
  p.get_by_label('Complete '+v).wait_for()
  p.goto(url+'#Sync')
 host.get_by_label('Connection',exact=True).select_option('host')
 host.get_by_text('Save connection',exact=True).click()
 host.get_by_text('PC listening',exact=False).wait_for()
 host.get_by_text('Show connection details').click()
 key=host.locator('code').inner_text()
 phone.get_by_label('Connection',exact=True).select_option('join')
 phone.get_by_label('PC address').fill('192.168.1.20')
 phone.get_by_label('Pairing key').fill(key)
 phone.get_by_text('Save connection',exact=True).click()
 phone.get_by_text('Synced with PC').wait_for()
 host.evaluate('body=>window.campEvent({type:"incoming",body})',pending.get(timeout=4))
 host.get_by_text('Phone connected').wait_for()
 for p in [host,phone]:
  p.goto(url+'#Camp')
  p.get_by_label('Complete Phone example').wait_for()
  p.get_by_label('Complete Host example').wait_for()
 for p in [host,phone]:p.goto(url+'#Miso')
 def pulse(page,text,limit=9):
  for _ in range(limit):
   while not pending.empty():host.evaluate('body=>window.campEvent({type:"incoming",body})',pending.get())
   if page.get_by_text(text,exact=True).first.is_visible():return
   phone.get_by_label('Check Miso’s location').click()
   phone.wait_for_timeout(720)
  raise AssertionError(text+' was not shown '+page.locator('.trip').inner_text())
 def send_pet(p,target):
  p.get_by_role('button',name='Send to '+target).click()
  p.get_by_text('On the way to your '+target).wait_for()
  assert not p.locator('.den .cat').count()
 send_pet(host,'phone')
 pulse(phone,'Miso is here')
 pulse(host,'Miso is on your phone')
 assert phone.locator('.den .cat').count()==1
 send_pet(phone,'PC')
 pulse(host,'Miso is here')
 pulse(phone,'Miso is on your PC')
 phone.get_by_text('Call Miso here').click()
 pulse(phone,'Miso is here')
 pulse(host,'Miso is on your phone')
 print('PASS PC to Android, receipt, return to PC, remote call')
 print('PASS native bridge fixtures, real PC relay, paired two-way transfer')
 for p in (host,phone):
  p.goto(url+'#Battle')
  p.locator('.trailPrep').wait_for()
  p.locator('.battleSync .connected').wait_for()
  assert not p.locator('.battleSync button').count()
 def battle_exchange(page,selector):
  for _ in range(15):
   while not pending.empty():host.evaluate('body=>window.campEvent({type:"incoming",body})',pending.get())
   if page.locator(selector).count():return
   phone.wait_for_timeout(700)
  raise AssertionError(page.locator('.duel').inner_text())
 host.locator('.trailPrep button').click()
 battle_exchange(phone,'.duel .bChoices')
 assert host.locator('.bChoices').inner_text()==phone.locator('.bChoices').inner_text()
 phone.get_by_text('+0.40 m',exact=True).click()
 battle_exchange(host,'.duelFinish')
 assert host.locator('meter').get_attribute('value')=='4'
 host.get_by_role('button',name='Next turn').click()
 battle_exchange(phone,'.duel .bChoices')
 assert 'Turn 2' in phone.locator('.duelStatus').inner_text()
 assert host.locator('.bPrompt').inner_text()==phone.locator('.bPrompt').inner_text()
 offline=True
 phone.get_by_text('Retrying automatically').wait_for()
 host.locator('.duelSkills button').nth(1).click()
 offline=False
 battle_exchange(phone,'.duelSkills button:nth-of-type(2)[aria-pressed=true]')
 phone.get_by_text('Auto-sync on').wait_for()
 print('PASS automatic Wi-Fi battle handoff, PC next turn and reconnect')
 browser.close();relay.stdin.write("quit\n");relay.stdin.flush()
