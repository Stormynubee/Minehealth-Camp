from board_preview import *
with sync_playwright() as pl:
 br=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 p=setup(br,390,844)
 p.clock.install();p.reload();p.locator('.bFilters').wait_for()
 p.locator('.bFilters button').click()
 btn=p.get_by_role('button',name='Quit with zero guilt')
 assert btn.is_disabled()
 p.clock.fast_forward(91000)
 p.wait_for_timeout(1200);btn.wait_for();print(p.locator(".bSprint").inner_text())
 assert btn.is_enabled()
 btn.click()
 p.locator('.pageCamp').wait_for()
 p.goto(url+'#Boards')
 p.get_by_label('Question type').select_option('Paper')
 p.get_by_label('Working').fill('angle = 30')
 p.get_by_role('button',name='15 min away').click()
 p.locator('.bBreak').wait_for()
 assert not p.get_by_label('Working').is_visible()
 p.get_by_role('button',name='Back to practice').click()
 assert p.get_by_label('Working').input_value()=='angle = 30'
 assert not errors,errors
 print('PASS 90-second unlock, quit, rest and restore of written work')
 br.close()

