"""Opt-in integration test using the private, uncommitted import."""
import json
import os
from pathlib import Path
from urllib.parse import urlparse
from playwright.sync_api import sync_playwright

root = Path(__file__).resolve().parents[1]
fixture = Path(os.environ.get('PCM_PLAN',root.parent/'artifacts/Preboard/lecture-plan.json'))
if not fixture.is_file():
    print('Private PCM integration skipped. Set PCM_PLAN to the generated schedule.')
    raise SystemExit()
days = json.loads(fixture.read_bytes())
pack = days[0]['pcm']
late = next(b for b in days[0]['entries'] if b['kind']=='study')['start']==570
start = 570 if late else 420
linked = all(item.get('blockId') for item in pack['starters'])
def at(block,offset=3):
    minute=block['start']+offset
    return f'{minute//60:02}:{minute%60:02}'
def first_study(day):
    return next(b for b in day['entries'] if b['kind']=='study')
bank = {q['code']:q for q in pack['bank']}
assert len(days)==16 and len(bank)==300
assert [d['exam'] for d in days if d.get('exam')]==['Physics','Computer Science','Chemistry','Maths','English']
for d in days:
    assert sum(b['end']-b['start'] for b in d['entries'])==1440
    sleep=sum(b['end']-b['start'] for b in d['entries'] if b['phase']=='Sleep')
    if linked:
        assert sleep>=480 and sum(b['credit'] for b in d['entries'])<=450
        start=first_study(d)['start']
    else:
        assert sleep==510
    if not d.get('exam'):
        assert next(b for b in d['entries'] if b['kind']=='study')['start']==start
    else:
        assert next(b for b in d['entries'] if b['kind']=='exam')['start']==510
    assert [0]+[b['end'] for b in d['entries']]==[b['start'] for b in d['entries']]+[1440]
    for b in d['entries']:
        if b['steps']:
            assert b['steps'][0]['start']==b['start'] and b['steps'][-1]['end']==b['end']
        if b['phase']=='Mock':
            assert (b['start'],b['end'])==(start,start+180)
        if b['phase']=='Mark':
            assert (b['start'],b['end'])==(start+200,start+260)
        for codes,priority in [('questions','Essential'),('extras','Optional')]:
            assert all(bank[c]['priority']==priority for c in b[codes])
origin='https://camp.minehealth.invalid/'
with sync_playwright() as pw:
    browser=pw.chromium.launch(executable_path=os.environ.get('CHROME'))
    for width in (320,1280):
        page=browser.new_page(viewport=dict(width=width,height=900))
        page.set_default_timeout(6000)
        errors=[]
        page.on('pageerror',lambda e:errors.append(str(e)))
        page.on('dialog',lambda d:d.accept())
        page.route('**/*',lambda r:r.fulfill(path=root/'web'/Path(urlparse(r.request.url).path).name)
                   if r.request.url.startswith(origin) else r.abort())
        def clock(index,time):
            page.clock.set_fixed_time(days[index]['date']+'T'+time+':00+05:30')
        clock(0,at(first_study(days[0])))
        if width>600:
            page.add_init_script("window.chrome=window.chrome||{};window.chrome.webview={addEventListener(){},postMessage(){}}")
        page.goto(origin+'index.html')
        page.get_by_text('Continue with current settings').click()
        def go(path):
            page.evaluate('path=>location.hash=path',path)
        def fits():
            assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
        if width>600:
            page.evaluate("days=>window.campEvent({type:'lecture-plan',version:'PCM',days})",days)
        else:
            go('Focus/schedule')
            page.get_by_text('Load study plan').click()
            inp=page.get_by_label('Import schedule')
            bad=json.loads(fixture.read_bytes())
            bad[0]['pcm']['bank'][0]['answer']=''
            inp.set_input_files(dict(name='bad.json',mimeType='application/json',buffer=json.dumps(bad).encode()))
            page.get_by_text('Could not load',exact=False).wait_for()
            inp.set_input_files(fixture)
            page.get_by_text('Study plan loaded').wait_for()
            go('Camp')
        card=page.get_by_label('Study plan now')
        card.get_by_text('Now · Optics diagnostic',exact=False).wait_for()
        fits()
        card.get_by_text('Optics diagnostic and lens model').click()
        assert not card.get_by_text('Lens model —',exact=False).is_visible()
        card.get_by_text('Check after attempting').click()
        card.get_by_text('Lens model —',exact=False).wait_for()
        card.get_by_text('Mark block done',exact=False).click()
        card.get_by_text('Done · undo',exact=False).wait_for()
        card.locator('a[href="#PCM/P61"]').click()
        page.get_by_text(bank['P61']['prompt'][:35],exact=False).wait_for()
        assert not page.get_by_text(bank['P61']['answer'][:30],exact=False).count()
        page.get_by_label('Before checking').select_option('Guessed')
        page.get_by_text('Reveal worked solution').click()
        page.get_by_text(bank['P61']['answer'][:30],exact=False).wait_for()
        page.get_by_label('Marks out of').fill('1')
        page.get_by_text('Save attempt').click()
        page.get_by_text('Attempt saved',exact=False).wait_for()
        fits()
        page.reload()
        page.get_by_text('← Bank',exact=True).click()
        page.get_by_text('1 / 300 attempted').wait_for()
        order=page.locator('.pcmDay')
        order.locator('summary').click()
        assert order.locator('a').evaluate_all('(links)=>links.map(a=>a.hash)')==[
            '#PCM/'+code for b in days[0]['entries'] for code in b['questions']]
        assert 'P61 · attempted' in order.inner_text() and '✓ Done' in order.inner_text()
        assert order.locator('[aria-current=time]').count()==1
        fits()
        order.locator('summary').click()
        counts=[sum(q['priority']==p for q in bank.values()) for p in ('Essential','Optional','Deferred')]
        if not linked:
            assert counts==[41,45,214]
        for priority,count in zip(['Essential','Optional','Deferred',''],counts+[300]):
            page.get_by_label('Priority',exact=True).select_option(priority)
            assert page.locator('.pcmRow').count()==count
        page.get_by_label('Search PCM').fill('M22')
        page.locator('.pcmRow').click()
        page.get_by_text('Redraw axes.',exact=False).wait_for()
        page.get_by_label('Before checking').select_option('Unsure')
        page.get_by_text('Reveal worked solution').click()
        page.wait_for_function("document.querySelector('.pcmText img')?.naturalWidth>100")
        fits()
        if width>600:
            page.evaluate("window.campEvent({type:'forest-command',action:{cmd:'pcm-C4',session:''}})")
            page.get_by_role('heading',name='C4 · Initial rates').wait_for()
        go('Camp')
        card.get_by_text('Done · undo',exact=False).wait_for()
        clock(1,at(next(b for b in days[1]['entries'] if 'P61' in b['retryCodes'])))
        page.reload()
        card.get_by_text('Cold retry',exact=False).wait_for()
        card.locator('a[href="#PCM/P61"]').wait_for()
        if width>600:
            page.evaluate("window.campEvent({type:'forest-command',action:{cmd:'boss-trail',session:''}})")
        else:
            go('Battle')
        page.locator('.studySwitch').get_by_text('PCM 300').click()
        filters=page.locator('.battleDeck select')
        filters.nth(0).select_option('Physics')
        filters.nth(1).select_option('Today')
        filters.nth(2).select_option('Essential')
        fits()
        filters.nth(1).select_option('Retry')
        page.get_by_role('button',name='Start battle').click()
        turn=page.locator('.studyTurn')
        turn.get_by_text('P61 · Physics').wait_for()
        def solve(confidence,reload=False):
            assert not turn.locator('details').count()
            turn.get_by_role('button',name=confidence,exact=True).click()
            turn.get_by_text('Reveal worked solution').click()
            turn.locator('details[open]').wait_for()
            if reload:
                page.reload()
                turn.get_by_text('Confidence locked · '+confidence).wait_for()
                assert page.locator('.duelSkills button:enabled').count()==0
            fits()
            score=turn.locator('select')
            score.select_option(index=score.locator('option').count()-1)
            turn.get_by_text('Save attempt ·',exact=False).click()
            page.locator('.duelFinish').wait_for()
            fits()
        solve('Confident',True)
        assert page.locator('meter').get_attribute('value')=='4'
        page.get_by_text('Set complete',exact=False).wait_for()
        page.get_by_text('Continue · Full bank').click()
        turn.get_by_text('Confident',exact=True).wait_for()
        assert page.locator('meter').get_attribute('value')=='4'
        assert 'P61 · Physics' not in turn.locator('.bMeta b').inner_text()
        first=turn.locator('.bMeta b').inner_text()
        solve('Guessed')
        turn.get_by_text('Saved for retry',exact=False).wait_for()
        assert page.locator('meter').get_attribute('value')=='4'
        page.get_by_role('button',name='Next turn').click()
        turn.get_by_text('Confident',exact=True).wait_for()
        assert first!=turn.locator('.bMeta b').inner_text()
        page.get_by_role('button',name='End battle').click()
        page.locator('.trailMap').wait_for()
        go('PCM')
        page.get_by_text('2 / 300 attempted').wait_for()
        go('Camp')
        card.wait_for()
        if linked:
            for guide in pack['starters'][1:]:
                idx,b=next((i,b) for i,d in enumerate(days) for b in d['entries'] if b['id']==guide['blockId'])
                clock(idx,at(b))
                page.reload()
                card.get_by_text(guide['title'],exact=True).click()
                assert card.locator('.pcmText').count()==1
                card.get_by_text('Check after attempting').click()
                fits()
            for label in ('Meditation','NSDR','Yoga nidra'):
                idx,b=next((i,b) for i,d in enumerate(days) for b in d['entries']
                           if label.lower() in b['name'].lower() and b['kind']=='break')
                clock(idx,at(b))
                page.reload()
                card.get_by_role('button',name=label+' ·').wait_for()
        else:
            clock(1,'20:30' if late else '17:50')
            page.reload()
            card.get_by_text('Now · Maths screen',exact=False).wait_for()
        clock(3,at(first_study(days[3]),75))
        page.reload()
        card.get_by_text('Sample paper',exact=False).wait_for()
        assert not card.get_by_role('link',name='Marking scheme').count()
        assert card.locator('a[target="_blank"]').get_attribute('href')==pack['papers'][0]['paper']
        clock(3,at(first_study(days[3]),203))
        page.reload()
        card.get_by_role('link',name='Marking scheme').wait_for()
        card.get_by_text('Record mock score',exact=False).click()
        card.get_by_label('Earned').fill('52')
        card.get_by_label('Blank marks').fill('3')
        card.get_by_text('Save mock').click()
        card.get_by_text('Marked · 52 / 70').wait_for()
        clock(4,'00:03')
        page.reload()
        card.get_by_text('Sleep',exact=True).wait_for()
        assert not card.get_by_role('button').count()
        # Create a fresh miss after the successful battle retry. The next
        # day its cue should stay hidden until the student checks the work.
        go('PCM/P61')
        page.get_by_label('Before checking').select_option('Guessed')
        page.get_by_text('Reveal worked solution').click()
        page.get_by_label('Marks out of').fill('0')
        page.get_by_label('Cause',exact=True).fill('units')
        page.get_by_text('Save attempt').click()
        page.get_by_text('Attempt saved',exact=False).wait_for()
        clock(5,'07:00')
        page.reload()
        page.get_by_text('← Bank',exact=True).click()
        page.get_by_label('Search PCM').fill('P61')
        def start_round(label):
            box=page.locator('.pcmRounds')
            box.locator('summary').click()
            box.locator('div').filter(has=page.get_by_text(label,exact=True)).first.get_by_role('button').click()
            page.get_by_text('Write your method first',exact=False).wait_for()
            assert not page.get_by_text(bank['P61']['answer'][:30],exact=False).count()
            fits()
        start_round('Cold recall')
        page.get_by_text('End round').click()
        start_round('Repair a mistake')
        page.get_by_label('Before checking').select_option('Unsure')
        page.get_by_text('Reveal worked solution').click()
        page.locator('.pcmCue').wait_for()
        page.get_by_label('Marks out of').fill('1')
        page.get_by_text('Save attempt').click()
        page.get_by_text('See round score').click()
        page.get_by_text('Repair · Complete',exact=True).wait_for()
        page.get_by_text('Back to bank',exact=True).click()
        page.get_by_label('Search PCM').fill('')
        start_round('Mixed set')
        page.get_by_text('Mixed set · Question 1 of 4').wait_for()
        page.get_by_text('End round').click()
        print(width,'PCM recall, repair cue, saved score and mixed set passed')
        go('Together')
        page.locator('main.pageTogether').wait_for()
        assert not errors,errors
        print(width,'PCM import, reader, scoring, handoff, mock and rest passed')
        page.close()
    # Optional standalone exports from the same build, with no network.
    for name,width in [('Miso-Pocket',320),('Focusdesk',1280)]:
        html=fixture.with_name(name+'.html')
        if not html.exists():
            continue
        page=browser.new_page(viewport=dict(width=width,height=800))
        page.set_default_timeout(6000)
        page.route('https://**/*',lambda r:r.abort())
        page.clock.set_fixed_time(days[0]['date']+'T'+at(first_study(days[0]))+':00+05:30')
        page.goto(html.resolve().as_uri())
        if name=='Miso-Pocket':
            page.locator('[data-go=plan]').click()
        page.get_by_text('PCM 300 · questions',exact=False).click()
        page.get_by_label('Search PCM').fill('M22')
        page.get_by_text('M22 · Parabola',exact=False).click()
        page.get_by_text('Check after attempting · M22').click()
        page.wait_for_function("document.querySelector('.pcmBook img')?.naturalWidth>100")
        page.get_by_text('Papers and resources').click()
        links=page.locator('.pcmBook a').evaluate_all('(links)=>links.map(a=>a.getAttribute("href"))')
        assert len(set(x for x in links if x.startswith('Mocks/')))==12
        assert all((html.parent/x.split('#')[0]).is_file() for x in links if not x.startswith('https'))
        assert page.evaluate('document.documentElement.scrollWidth<=innerWidth+1')
        print(name,'offline questions, plot and resource paths passed')
        page.close()
    browser.close()
