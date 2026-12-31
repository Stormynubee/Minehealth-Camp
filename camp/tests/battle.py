from board_preview import *

def run(page):
 return page.evaluate("""async () => {
  const db = await new Promise(resolve => {
   const req = indexedDB.open('minehealth.camp')
   req.onsuccess = () => resolve(req.result)
  })
  const row = db.transaction('records').objectStore('records').get('battle/current')
  db.close()
  return new Promise(resolve => row.onsuccess = () => resolve(row.result.v.run))
 }""")

def answer(p, right):
 p.locator('.duel .bChoices').wait_for()
 order = run(p)['order']
 index = next(i for i, choice in enumerate(order) if choice['correct'] == right)
 p.locator('.duel .bChoices button').nth(index).click()
 p.locator('.duelFinish').wait_for()

def click(p, name):
 p.get_by_role('button',name=name,exact=True).click()

with sync_playwright() as pl:
 br=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 for width in (1280,390,320):
  p=setup(br,width,844)
  p.locator('.trailLink').click()
  p.locator('.trailMap').wait_for()
  assert p.locator('.trailMap button:disabled').count()==3
  assert p.evaluate('document.documentElement.scrollWidth<=innerWidth')
  p.locator('.trailPrep select').select_option('Physics')
  click(p,'Start battle')
  p.locator('.duelScene').wait_for()
  assert p.evaluate('document.documentElement.scrollWidth<=innerWidth')
  answer(p,True)
  p.reload()
  p.locator('.duelFinish').wait_for()
  assert run(p)['hp']==4
  click(p,'Next turn')
  p.locator('.duelSkills button').nth(1).click()
  answer(p,False)
  assert run(p)['hearts']==3
  click(p,'Next turn')
  for _ in range(2):
   answer(p,True)
   click(p,'Next turn')
  p.locator('.duelSkills button').nth(2).click()
  answer(p,True)
  assert run(p)['hp']==0
  assert '+50 XP' in p.locator('.duelFinish').inner_text()
  click(p,'Trail map')
  p.locator('.trailMap').wait_for()
  assert p.locator('.trailMap button:disabled').count()==2
  p.locator('.trailMap button').first.click()
  assert '3 in a row' in p.locator('.earnedMedal').inner_text()
  p.locator('.trailMap button').nth(1).click()
  if width==1280:
   p.locator('.trailMap button').first.click()
   click(p,'Start battle')
   for _ in range(4):
    answer(p,True)
    click(p,'Next turn')
   answer(p,True)
   assert '+50 XP' not in p.locator('.duelFinish').inner_text()
   assert '50 / 500' in p.locator('.level').inner_text()
   click(p,'Trail map')
   click(p,'Start battle')
   for _ in range(2):
    answer(p,False)
    click(p,'Next turn')
   answer(p,False)
   click(p,'Try again')
   p.locator('.duelSkills').wait_for()
   assert run(p)['hearts']==3
  p.locator('.duel header a').click()
  p.locator('.bHP').wait_for()
  assert int(p.locator('.bHP').get_attribute('aria-valuenow'))== (11 if width==1280 else 16)
  p.close()
  print('Boss trail passed',width,flush=True)
 assert not errors,errors
 br.close()
