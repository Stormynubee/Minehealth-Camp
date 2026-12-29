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
 for w,h in [(1280,930),(390,844),(320,720),(768,960)]:
  p=br.new_page(viewport={'width':w,'height':h})
  p.on('pageerror',lambda e:errors.append(str(e)))
  p.on('console',lambda m:errors.append(m.text[:170]) if m.type=='error' and 'favicon' not in m.text else None)
  p.set_default_timeout(14500)
  p.clock.set_fixed_time("2026-12-25T13:05:00Z")
  def shot(name):
   p.wait_for_timeout(200)
   if p.evaluate('document.documentElement.scrollWidth')>w+1:errors.append(f'{name} overflows {w}')
   if w!=768:p.screenshot(path=f'../{name}{w}.png')
  def button(name):p.get_by_role("button",name=name,exact=True).first.click()
  def go(page):
   p.goto(url+'/#'+page)
   p.locator('.page'+page).wait_for()
  p.goto(url);p.get_by_text('Continue with current settings',exact=True).click();p.get_by_role('heading',name='Quests',exact=True).wait_for();p.locator('#gate').wait_for(state='detached')
  p.evaluate('document.fonts.ready')
  assert p.evaluate("document.fonts.check('20px Campfire')")
  pet=p.locator('.scene .cat')
  assert pet.locator('.sprite').evaluate("el=>getComputedStyle(el).animationDuration.split(',')[0]")=='2.52s'
  p.emulate_media(reduced_motion='reduce')
  assert pet.evaluate("el=>el.getAnimations({subtree:true}).length")==0
  p.emulate_media(reduced_motion='no-preference')
  shot('Sunset')
  p.get_by_text('Open schedule',exact=True).click()
  p.get_by_label('Plan date').wait_for()
  assert p.locator('.planner details.activeSlot').count()==1
  p.get_by_text('Reveal answer').click()
  button('Next day')
  assert p.get_by_label('Plan date').input_value()=='2026-12-26'
  button('Previous day')
  p.locator('.jumpTo').click()
  assert p.locator('.activeSlot[open]').count()==1
  go('Camp')
  button('Customize camp')
  shot('Looks')
  button('Cherry valley')
  button('sky')
  button('Animate Miso and fireflies')
  button('Close')
  p.reload()
  p.locator('html[data-accent=sky][data-motion=false] .scene.spring').wait_for()
  assert pet.locator('.visitor').evaluate("el=>getComputedStyle(el).opacity")=='0'
  assert pet.evaluate("el=>el.getAnimations({subtree:true}).length")==0
  button('Pat Miso')
  shot('Day')
  button('Customize camp')
  button('Moonlit cabin')
  button('Close')
  shot('Night')
  go('Miso')
  button('Ginger')
  button('Butterfly')
  assert p.locator('.den .visitor').evaluate("el=>getComputedStyle(el).opacity")=='1'
  assert p.locator('.den .cat').evaluate("el=>el.getAnimations({subtree:true}).length")==0
  button('Read')
  assert p.locator('.den .visitor').count()==0
  shot('Pet')
  go('Focus')
  shot('Schedule')
  if w<=875:
   p.locator('.switcher a').first.click()
   shot('Chart')
   p.locator('.switcher a').last.click()
  p.get_by_label('Focus target').fill('Draw a ray diagram')
  button('Enter focus room')
  room=p.locator('dialog[open]')
  room.get_by_role('button',name='Start').click()
  room.get_by_text('Pause',exact=True).wait_for()
  shot('Room')
  room.get_by_text('Pause',exact=True).click()
  button('Exit focus room')
  go('Camp')
  p.get_by_text('Return to timer').wait_for()
  button('Add water')
  button('Take a walk')
  for title in ['Complete the worksheet','Review yesterday’s notes','Write down one doubt']:
   p.get_by_placeholder('Add one clear task').fill(title)
   button('Add quest')
   p.get_by_label('Complete '+title).wait_for()
  shot('Filled')
  for k in ['Awards','More','Health','Alarms','Sync','Study','Creative','Career','Distractions','Code','Journal']:
   go(k)
   shot('Extra'+k)
  print('Checked',w,errors)
  p.close()
 br.close()
 assert not errors,errors
