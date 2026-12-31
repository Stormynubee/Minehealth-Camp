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
 # Play the same fight from separate IndexedDB profiles.
 def exchange(p,selector):
  for _ in range(14):
   if p.locator(selector).count():return
   p.wait_for_timeout(700)
  raise AssertionError((selector,p.locator('.duel').inner_text()))
 def next_turn(p):
  p.get_by_role('button',name='Next turn').click()
  p.locator('.duel .bChoices').wait_for()
 for p in (pc,mobile):
  p.goto(url+'#Battle')
  p.locator('.trailPrep').wait_for()
  p.locator('.battleSync .connected').wait_for()
  assert not p.locator('.battleSync button').count()
 pc.locator('.trailPrep select').select_option('Physics')
 pc.locator('.trailPrep button').click()
 pc.locator('.duel .bChoices').wait_for()
 exchange(mobile,'.duel .bChoices')
 assert pc.locator('.bChoices').inner_text()==mobile.locator('.bChoices').inner_text()
 mobile.get_by_text('+0.40 m',exact=True).click()
 exchange(pc,'.duelFinish')
 assert pc.locator('meter').get_attribute('value')=='4'
 next_turn(pc)
 pc.locator('.duelSkills button').nth(1).click()
 exchange(mobile,'.duelSkills button:nth-of-type(2)[aria-pressed=true]')
 mobile.reload()
 mobile.locator('.duelSkills button[aria-pressed=true]').wait_for()
 assert mobile.locator('.duelSkills button').nth(1).get_attribute('aria-pressed')=='true'
 assert pc.locator('.bPrompt').inner_text()==mobile.locator('.bPrompt').inner_text()
 offline[0]=True
 for p in (pc,mobile):
  p.locator('.bChoices button').first.click()
  p.locator('.duelFinish').wait_for()
 next_turn(mobile)
 offline[0]=False
 exchange(pc,'.duel .bChoices')
 assert 'Turn 3' in pc.locator('.duelStatus').inner_text()
 assert pc.locator('.bPrompt').inner_text()==mobile.locator('.bPrompt').inner_text()
 assert pc.locator('.bChoices').inner_text()==mobile.locator('.bChoices').inner_text()
 pc.on('dialog',lambda d:d.accept())
 pc.get_by_role('button',name='End battle').click()
 exchange(mobile,'.trailMap')
 for p in (pc,mobile):
  p.goto(url+'#Boards')
  p.locator('.bStats').wait_for(state='attached')
  assert p.locator('.bStats b').first.text_content()=='2'
 print('PASS encrypted battle handoff, move, reload, offline duplicate, reconnect and close')
 # Optional private schedule. The fake paired endpoint above only sees ciphertext.
 fixture=Path(os.environ.get('PCM_PLAN','../artifacts/Preboard/lecture-plan.json'))
 if fixture.is_file():
  pc.goto(url+'#Focus/schedule')
  pc.get_by_text('Load study plan').click()
  pc.get_by_label('Import schedule').set_input_files(fixture)
  see(pc,'Study plan loaded')
  mobile.goto(url+'#PCM')
  mobile.get_by_text('0 / 300 attempted').wait_for()
  mobile.get_by_label('Search PCM').fill('P61')
  mobile.locator('.pcmRow').click()
  mobile.get_by_label('Before checking').select_option('Confident')
  mobile.get_by_text('Reveal worked solution').click()
  mobile.get_by_label('Marks out of').fill('1')
  mobile.get_by_text('Save attempt').click()
  mobile.get_by_text('Attempt saved',exact=False).wait_for()
  pc.goto(url+'#PCM')
  pc.get_by_text('1 / 300 attempted').wait_for()
  pc.goto(url+'#Camp')
  pc.get_by_label('Complete Physics').wait_for()
  print('PASS private schedule, all questions and scored phone attempt merged into existing PC records')
  for p in (pc,mobile):
   p.goto(url+'#Battle')
   p.locator('.studySwitch').wait_for()
  pc.locator('.studySwitch button').last.click()
  pc.get_by_role('button',name='Start battle').click()
  exchange(mobile,'.studyRatings')
  assert pc.locator('.studyTurn .bMeta').inner_text()==mobile.locator('.studyTurn .bMeta').inner_text()
  mobile.get_by_role('button',name='Confident',exact=True).click()
  mobile.get_by_text('Reveal worked solution').click()
  exchange(pc,'.studySolution[open]')
  marks=pc.locator('.studyTurn select')
  marks.select_option(index=marks.locator('option').count()-1)
  pc.get_by_text('Save attempt · Strike').click()
  exchange(mobile,'.duelFinish')
  assert mobile.locator('meter').get_attribute('value')=='4'
  mobile.goto(url+'#PCM')
  mobile.get_by_text('2 / 300 attempted').wait_for()
  print('PASS paired PCM battle, reveal, scoring and study progress')
  mobile.goto(url+'#Focus/schedule')
  mobile.get_by_role('button',name='Edit timetable').click()
  mobile.get_by_label('Block name').fill('New calendar label')
  mobile.get_by_text('Preview changes →').click()
  mobile.get_by_text('Save timetable',exact=True).click()
  mobile.locator('.ttDialog').wait_for(state='detached')
  pc.goto(url+'#Focus/schedule')
  pc.locator('.planner summary',has_text='New calendar label').wait_for()
  pc.goto(url+'#Battle')
  pc.locator('.duelFinish').wait_for()
  mobile.goto(url+'#PCM')
  mobile.get_by_text('2 / 300 attempted').wait_for()
  print('PASS paired timetable change keeps PCM progress and active battle')
 browser.close()
