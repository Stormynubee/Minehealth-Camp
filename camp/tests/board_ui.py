from board_preview import *
import re
def verify(p,test):
 for n in range(80):
  if p.evaluate(test):return
  p.wait_for_timeout(120)
 raise AssertionError(test)
def click(p,word):p.get_by_role("button",name=word,exact=True).first.click()
def text(p,word):p.get_by_text(word,exact=False).first.wait_for()
with sync_playwright() as pl:
 br=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 p=setup(br,1280,850)
 p.locator('.bPrompt').wait_for()
 assert p.locator('.bPrompt').inner_text().startswith('Two thin')
 p.get_by_text('+0.40 m',exact=True).click()
 text(p,'Correct · −1 HP')
 assert p.locator('.bHP').get_attribute('aria-valuenow')=='19'
 click(p,'Next question')
 p.get_by_label('Subject',exact=True).select_option("Chemistry")
 p.get_by_label('Question type').select_option('Quick')
 verify(p,"()=>document.querySelector('.bMeta b')?.textContent==='Chemistry'&&document.querySelector('select[aria-label=\"Subject\"]')?.value==='Chemistry'&&document.querySelector('select[aria-label=\"Question type\"]')?.value==='Quick'")
 click(p,'Bank');p.get_by_label('Find a question').fill('Q2-1')
 p.locator('.bDrawer .bList button').first.click()
 text(p,'Bromoethane')
 p.get_by_text('Ethene',exact=True).click()
 text(p,'Try this again later');click(p,'Memory')
 p.get_by_label('Trigger clue').fill('Water gives the alcohol')
 click(p,'Save');text(p,'Saved')
 photo(p,'miss')
 click(p,'Next question')
 click(p,'Review 1')
 p.locator('.bDrawer .bList button').first.click()
 assert p.locator('.bQuestion').inner_text().find('Water gives')<0
 p.get_by_text('Ethanol',exact=True).click();text(p,'Water gives the alcohol')
 click(p,'Next question')
 click(p,'Bank');p.get_by_label('Find a question').fill('M02')
 p.locator('.bDrawer .bList button').first.click();p.locator('.bMatrix').first.wait_for()
 click(p,'Bank');p.get_by_label('Find a question').fill('W04')
 p.locator('.bDrawer .bList button').first.click()
 p.get_by_label('Working').fill('Snell')
 click(p,'Compare my answer');text(p,'triangles');click(p,'I got it')
 click(p,'Next question');click(p,'Bank');click(p,'New')
 p.locator('.bDrawer textarea').first.fill('What is a capacitor?')
 p.locator('.bDrawer textarea').last.fill('Two conductors separated by an insulator.')
 click(p,'Save & practise');text(p,'What is a capacitor?')
 click(p,'Edit this question');p.locator('.bDrawer textarea').first.fill('Define a capacitor.')
 click(p,'Save & practise');text(p,'Define a capacitor.')
 p.locator('.bDrawer').wait_for(state='detached');assert p.locator('.bPrompt').inner_text()=='Define a capacitor.'
 p.reload();text(p,'Define a capacitor.')
 click(p,'Edit target');click(p,'5');click(p,'Save target')
 verify(p,"document.querySelector('.bHP').getAttribute('aria-valuemax')==='5'")
 click(p,'Start 90s');text(p,'Just start')
 assert p.get_by_role('button',name='Quit with zero guilt').is_disabled()
 click(p,'End timer')
 print('PASS correct/wrong, review, spaced clue, paper, matrix, editor, persistence, target and 90s',flush=True)
 for name in ['Rain','Forest','River','Fireplace']:
  click(p,name)
  verify(p,"()=>{const a=document.querySelector('audio');return !a.paused&&a.currentTime>.08&&a.duration>25&&a.loop}")
  print('audio',name,p.locator('audio').evaluate('a=>[a.duration,a.currentTime,a.dataset.clip]'),flush=True)
 p.get_by_text('Guided rest',exact=True).click()
 p.locator('.bGuide a').first.wait_for()
 assert p.locator('audio').evaluate('a=>!a.paused')
 hrefs=p.locator('.bGuide a').evaluate_all('a=>a.map(i=>i.href)')
 assert 'https://www.youtube.com/watch?v=AKGrmY8OSHM&t=167s' in hrefs and 'https://www.youtube.com/watch?v=N_nYA4rCM28&t=13s' in hrefs
 click(p,'Fireplace');assert p.locator('audio').evaluate('a=>a.paused')
 p.goto(url+'#Study');text(p,'Board chapters')
 assert 'JEE' not in p.locator('body').inner_text()
 p.close()
 p=setup(br,390,844)
 p.evaluate("""()=>campEvent({type:'board-state',text:JSON.stringify({events:[{id:'shorts-1',kind:'shorts',at:Date.now()}],enabled:true,running:true})})""")
 text(p,'Guard on')
 verify(p,"document.querySelector('.bHP').getAttribute('aria-valuenow')==='21'")
 p.evaluate("""()=>campEvent({type:'board-state',text:JSON.stringify({events:[{id:'shorts-1',kind:'shorts',at:Date.now()}],enabled:true,running:true})})""")
 p.wait_for_timeout(250)
 assert p.locator('.bHP').get_attribute('aria-valuenow')=='21'
 click(p,'Guard on');click(p,'Manage Android access')
 assert p.evaluate("nativeLog.some(x=>x.cmd==='board-access')")
 p.keyboard.press('Escape')
 p.evaluate("""()=>campEvent({type:'board-state',text:JSON.stringify({events:[{id:'000000-test',kind:'toll',at:Date.now()}],pending:'000000-test',enabled:true,running:true})})""")
 text(p,'Scroll toll');p.get_by_text('+0.40 m',exact=True).click()
 verify(p,"nativeLog.some(x=>x.release==='000000-test')")
 print('PASS links, chapter tracker, guard status, event deduplication, offline toll and release',errors)
 assert not errors
 br.close()




