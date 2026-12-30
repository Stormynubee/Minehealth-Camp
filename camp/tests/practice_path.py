from board_preview import *
with sync_playwright() as pl:
 br=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 for width in (1280,390,320):
  p=setup(br,width,840,'#Boards')
  p.locator('.bPrompt').wait_for()
  hp=p.locator('.bHP').get_attribute('aria-valuenow')
  p.get_by_label('Subject',exact=True).select_option('Physics')
  p.get_by_label('Chapter',exact=True).select_option('Ray optics')
  p.get_by_text('Learn first',exact=True).click()
  p.locator('.bMethod').wait_for()
  p.get_by_text('Try it myself').click()
  p.get_by_text('Skip ungraded').click()
  p.wait_for_timeout(300)
  assert p.locator('.bTopic').inner_text()=='Ray optics'
  assert p.locator('.bHP').get_attribute('aria-valuenow')==hp
  assert p.evaluate('document.documentElement.scrollWidth<=innerWidth')
  p.screenshot(path='../practice'+str(width)+'.png')
  print('Practice passed',width,flush=True)
  if width==1280:
   p.add_init_script("""window.chrome=window.chrome||{};window.chrome.webview={addEventListener:()=>{},postMessage:m=>{if(m.cmd==='bank-generate'){window.draft=m;setTimeout(()=>window.campEvent({type:'bank-draft',id:m.id,text:JSON.stringify({question:'Test prompt',solution:'Test solution'})}),200)}}}""")
   p.reload()
   p.get_by_role('button',name='Bank',exact=True).click()
   p.get_by_role('button',name='New',exact=True).click()
   p.get_by_label('Chapter or reference').fill('Ray optics')
   p.locator('.bGen summary').click()
   p.get_by_text('Generate one example').click()
   p.get_by_text('Draft ready.',exact=False).wait_for()
   assert p.locator('.bDrawer textarea').first.input_value()=='Test prompt'
   assert sorted(p.evaluate('Object.keys(window.draft)'))==['chapter','cmd','id','marks','subject']
   p.get_by_role('button',name='Save & practise').click()
   p.locator('.bPrompt').get_by_text('Test prompt').wait_for()
   print('Simulated AI draft, payload and save passed',flush=True)
  p.close()
 assert not errors,errors
 br.close()

