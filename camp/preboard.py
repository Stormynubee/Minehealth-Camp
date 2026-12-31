"""Build a private Camp import from the supplied tracker and worked books.

python preboard.py PLAN_DIRECTORY BANK_DIRECTORY OUTPUT_DIRECTORY
Requires Node.js, openpyxl and PyMuPDF. No network or original files are modified.
"""
import base64
from collections import Counter
from datetime import timedelta
from html import unescape
import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import unicodedata
from zipfile import ZipFile

from openpyxl import load_workbook
import pymupdf


def plain(source):
    source = re.sub(r'<(sup|sub)>(.*?)</\1>', lambda m: ('^' if m[1]=='sup' else '_')+'('+m[2]+')', source)
    source = source.replace("<table>", "\n")
    source = re.sub(r'</t[dh]>(?=<t[dh]>)', '  |  ', source)
    source = re.sub(r'<br\s*/?>|</(?:div|tr|p)>', '\n', source)
    return unescape(re.sub('<[a-zA-Z/][^>]*>', '', source)).replace('\u3000', ' ').strip()


def books(folder, rows):
    pdf = pymupdf.open(folder/'PCM-300.pdf')
    pages = [p.get_text() for p in pdf]
    bank = []
    for subject in ('Physics','Chemistry','Maths'):
        source = (folder/(subject+'-100.html')).read_text()
        articles = dict(re.findall(r'<article[^>]*id="([qa]\d+)"[^>]*>(.*?)</article>', source, re.S))
        assert len(articles) == 200
        for i in range(1,101):
            code = subject[0]+str(i)
            _,sub,chapter,topic,marks,priority,session,qp,kp,_,_,_,_,note,retry = rows[code]
            q,a = articles['q'+str(i)],articles['a'+str(i)]
            assert subject == sub and f'href="#a{i}"' in q and f'href="#q{i}"' in a
            for letter,page in [('Q',qp),('A',kp)]:
                assert re.search(fr'\b{letter}{i}\b',pages[page-1]), (code,letter,page)
            meta = re.findall(r'<div class="meta">(.*?)</div>',q)
            assert f'{marks} mark' in meta[0] and plain(meta[0]).split(' · ')[0]==chapter
            printed = plain(q.split('</a>',1)[1].split('</h3>',1)[0])
            assert unicodedata.normalize('NFKC',printed)==unicodedata.normalize('NFKC',topic)
            prompt = plain(q.split('<p>',1)[1])
            if re.search(r'\bAR\b',meta[1]):
                before = source[:source.index(f'id="q{i}"')]
                prompt += '\n\n'+plain(re.findall('Assertion–reason</b>.*?</div>',before)[-1])
            solution = a.split('</h3>',1)[1]
            item = dict(code=code,subject=subject,chapter=chapter,topic=topic,marks=marks,
                        priority=priority,session=session,qPage=qp,keyPage=kp,note=note or '',
                        retry=retry or '',meta=plain(meta[1]),prompt=prompt)
            for svg in re.findall('<svg.*?</svg>',solution,re.S):
                assert 'plot' not in item and 'href=' not in svg
                with pymupdf.open(stream=svg.encode(),filetype='svg') as graph:
                    image = graph[0].get_pixmap(matrix=pymupdf.Matrix(2,2)).tobytes('png')
                item['plot'] = base64.b64encode(image).decode()
                solution = solution.replace(svg,'')
            item['answer'] = plain(solution)
            assert item['prompt'] and item['answer']
            bank.append(item)
    assert len(rows)==300 and sum('plot' in q for q in bank)==7
    assert Counter(q['priority'] for q in bank)==dict(Essential=41,Optional=45,Deferred=214)
    return bank


def minutes(t):
    h,m = map(int,t.split(':'))
    return 60*h+m


# Plan pp. 2, 3 and 29. The windows include rest and buffer minutes.
def pacing(phase, start, end, active, first):
    learn = [(10,'Recall or pre-test'),(35,'NCERT or short lecture'),(25,'Worked examples'),
             (5,'Reset'),(25,'NCERT exercise, then essential practice'),(10,'Check and correct'),(10,'Buffer')]
    methods = {
        'Learn': learn,
        'Short': [(5,'Recall'),(15,'Targeted reading'),(15,'Model'),(5,'Reset'),(25,'Attempt'),
                  (15,'Correct'),(10,'Buffer'),(30,'Free time')],
        'Repair': [(10,'Cold recall'),(15,'Targeted reading'),(15,'Model'),(5,'Reset'),
                   (40,'Timed attempts'),(20,'Mark and rewrite'),(5,'Final recall'),(10,'Buffer')],
        'Split': [(5,'Chemistry baseline'),(15,'NCERT concentration units'),(10,'Model'),(15,'Try C61'),
                  (10,'Check'),(5,'Rest'),(18,'Maths screen'),(7,'Check'),(5,'Record slowest strand'),(30,'Free time')],
        'Mark': [(10,'Check attempts'),(40,'Compare with marking scheme'),(10,'Total losses and choose repairs')]
    }
    stages = methods.get(phase,[])
    if first:
        stages = [(3,'Check school notice, paper scope and English course'),(7,'Optics diagnostic'),
                  *learn[1:4],(25,'NCERT exercise, then P61. P94 only if time allows.'),*learn[5:]]
    if phase=='Retrieve' and active<end-start:
        stages = [(active,'Retrieve from memory'),(end-start-active,'Rest')]
    steps = []
    for duration,label in stages:
        steps.append(dict(start=start,end=start+duration,label=label))
        start += duration
    assert not steps or start==end
    return steps


def timetable(w, bank):
    def rows(sheet):
        return list(w[sheet].values)[1:]
    options = {date:(brief,behind) for date,brief,_,behind in rows('Block options')}
    mocks = {date:('Maths' if sub=='Mathematics' else sub,total) for date,sub,total,*_ in rows('Mocks')}
    exams = {date+timedelta(days=1):sub for date,(sub,_) in mocks.items()}
    assigned = {}
    days = {}
    for date,start,end,window,label,title,detail,first,extra,category,active,_ in rows('Daily'):
        stamp = date.date().isoformat()
        brief,behind = options[date]
        d = days.setdefault(stamp,dict(date=stamp,brief=brief,note=behind,entries=[]))
        if date in exams:
            d['exam'] = exams[date]
        if date in mocks:
            d['mock'],d['maximum'] = mocks[date]
        start,end = minutes(start),minutes(end)
        assert (end-start)%1440 == window
        core,opt = (first or '').split(),(extra or '').split()
        phase = label.split('/')[-1].strip()
        kind = 'study' if active else 'exam' if label=='Paper*' else 'break'
        subject = ''
        if category=='Session':
            session = f"{date.day} {date:%b} {label[0]}"
            for priority,codes in [('Essential',core),('Optional',opt)]:
                for code in codes:
                    assert code not in assigned
                    assigned[code] = priority,session
            subject = {'P':'Physics','C':'Chemistry','M':'Maths'}.get(
                (first or extra or ' ')[0],d.get('mock','Computer Science' if date.day==4 else 'English'))
            if phase=='Split':
                subject = 'Chemistry + Maths'
        elif category in ('Mock','Mark'):
            subject = d['mock']
        elif label in ('Recall','Paper*'):
            subject = d['exam']
        name = label.replace('  /  ',' · ')+' · '+title if detail else label
        task = detail or title
        if 'P61' in core:
            task += ' P94 only if time allows.'
        if label=='Sleep':
            task = 'Sleep from 22:00 to 06:30 IST. No catch-up work.'
        if category=='School':
            task += ' Provisional time. Follow the school notice.'
        if label=='Paper*':
            name = subject+' paper · provisional'
        if label=='Mock':
            name = subject+' · uninterrupted mock'
        def entry(lo,hi):
            return dict(id=f'custom-lecture-pb-{stamp}-{lo}',start=lo,end=hi,kind=kind,
                        subject=subject,name=name,shortName=title if detail else name,task=task,
                        ref='',keep=False,optional=False,phase=phase,questions=core,extras=opt,credit=active,
                        steps=pacing(phase,lo,hi,active,'P61' in core))
        if category=='Sleep':
            d['entries'].insert(0,entry(0,end))
            end = 1440
        d['entries'].append(entry(start,end))
    assert assigned == {q['code']:(q['priority'],q['session']) for q in bank if q['priority']!='Deferred'}
    for d in days.values():
        cursor = 0
        for b in d['entries']:
            assert cursor==b['start']<b['end']
            cursor = b['end']
        assert cursor==1440
    assert len(days)==16 and len(mocks)==5 and len(rows('Daily'))==248
    return list(days.values())


def retries(days, bank):
    # Bank column O uses either a block letter or the day's retrieval period.
    windows = {}
    for d in days:
        date = int(d['date'][-2:])
        for b in d['entries']:
            b['retryCodes'] = []
            if b['phase'] in ('Learn','Repair','Short','Split','Retrieve'):
                windows[date,'review' if b['phase']=='Retrieve' else b['name'][0]] = b
    for q in bank:
        if not q['retry']:
            continue
        for part in q['retry'].replace('evening cue','review').split(' • then '):
            date,letters = part.split(' Jan ')
            for letter in letters.split(' or '):
                windows[int(date),letter]['retryCodes'].append(q['code'])


def later_start(days):
    """Move study days to 09:30 IST without moving school or changing progress IDs."""
    def fmt(t):
        return f'{t//60:02}:{t%60:02}'

    def shift(text, delta):
        return re.sub(r'\b\d{2}:\d{2}\b',lambda m:fmt(minutes(m[0])+delta),text)

    for d in days:
        if d.get('exam'):
            continue
        sleep,breakfast,a,pause,b,walk,c,lunch,dblock,snack,e,dinner,review,buffer,routine,wind,night = d['entries']
        assert a['phase'] in ('Learn','Repair','Mock') and e['phase'] in ('Learn','Short','Split')
        morning = dict(breakfast,id=breakfast['id']+'-free',phase='Free',name='Morning',shortName='Morning',
                       task='Free time. Keep breakfast and set out the material for 09:30.')
        if a['phase']=='Mock':
            pause['task'] = pause['task'].replace('10:20','12:50')
        if e['phase']=='Learn':
            e.update(phase='Short',name=e['name'].replace('Learn','Short'),credit=75)
        if e['phase']=='Split':
            e['task'] = shift(e['task'].split('18:20–18:50')[0].strip(),160)
        review['credit']=20
        review['task']=review['task'].replace('30 min','20 min')
        routine['task']='Set out tomorrow’s materials and wash up.'
        breakfast['task']='Finish breakfast, fill your bottle and check the day’s plan.'
        d['entries']=[sleep,morning,breakfast,a,pause,b,lunch,c,walk,dblock,dinner,e,review,buffer,routine,wind,night]
        first_end=750 if d.get('mock') else 690
        ends=[390,540,570,first_end,first_end+20,830,870,990,1010,1130,1170,1260,1280,1290,1300,1320,1440]
        for task,lo,hi in zip(d['entries'],[0]+ends[:-1],ends,strict=True):
            task.update(start=lo,end=hi)
            if task is e:
                # The final half-hour of the source Short / Split window is free.
                task['steps']=pacing(task['phase'],lo,hi+30,task['credit'],False)[:-1]
            else:
                task['steps']=pacing(task['phase'],lo,hi,task['credit'],'P61' in task['questions'])
            assert task['credit']<=hi-lo and (not task['steps'] or task['steps'][-1]['end']==hi)
    pack=days[0]['pcm']
    for i,s in enumerate(pack['starters']):
        s['body']=shift(s['body'],150 if i==0 else 160).replace('Take the remaining 30 min off.','Stop for evening retrieval.')
    for g in pack['guide']:
        if g['title']=='Time audit':
            g['body']='Planned active study, excluding breaks, buffers and school. Sleep stays at 22:00–06:30 IST.\n\n'+'\n'.join(
                d['date']+' · '+fmt(sum(b['credit'] for b in d['entries'])) for d in days)
        else:
            g['body']=g['body'].replace('19:30','21:00 (19:30 on school days)').replace('07:00','09:30').replace('07:03','09:33').replace('10:00','12:30').replace('10:20','12:50').replace('11:20','13:50')
    pack['guide'].insert(0,dict(title='09:30 timetable · IST',body=(
        'Study and mock days start at 09:30. School days keep the original recall, travel and exam windows. '
        'On study days lunch follows B, dinner follows D and E uses 90 minutes. Stop after the buffer or the Maths screen. '
        'Keep evening retrieval to 20 minutes. If tired, cut optional work. The original PDF and workbook retain the earlier times.')))


def build(plan, folder, out, start_0930=False):
    w = load_workbook(plan/'Study-tracker.xlsx')
    bank = books(folder,{r[0]:r for r in list(w['Bank'].values)[1:]})
    days = timetable(w,bank)
    retries(days,bank)
    pdf = pymupdf.open(plan/'Preboard-plan.pdf')
    def page(i):
        return pdf[i-1].get_text().split('\n',2)[2].split('\nStart\nFirst session')[0].strip()
    diagnostic = page(3)
    intro,answers = page(29).split('Cover until after attempting')
    optics,rest = diagnostic.split('What to check after the optics attempt')
    check,other = rest.split('1 JAN',1)
    lens,maths = answers.split('Maths —')
    lens,chem = re.split(r'Chemistry\s+—',lens)
    guide = [dict(title='Tracker rules',body='\n\n'.join(k+' · '+v for k,v in list(w['Start'].values)[2:] if k and v))]
    guide.append(dict(title='Reading the book references',body=(folder/'Start-here.txt').read_text()))
    guide += [dict(title=t,body=page(i)) for i,t in [(2,'Study methods and time limits'),
             (20,'Priorities if behind'),(21,'Marking and corrections'),(22,'Scope and assumptions'),
             (23,'Time audit'),(28,'Evidence and limits')]]
    papers = []
    with ZipFile(plan/'CBSE-mocks.zip') as archive:
        names = {Path(n).name:n for n in archive.namelist() if n.endswith('.pdf')}
        assert len(names)==12 and archive.testzip() is None
        for row in list(w['Sources'].rows)[1:7]:
            urls = [cell.hyperlink.target for cell in row[1:4]]
            assert all(url.startswith('https://cbseacademic.nic.in/') for url in urls)
            for url in urls[:2]:
                with pymupdf.open(stream=archive.read(names[Path(url).name]),filetype='pdf') as paper:
                    assert len(paper)>0
            papers.append(dict(subject=row[0].value,paper=urls[0],scheme=urls[1],syllabus=urls[2]))
    starter,screen = intro.split('1 January',1)
    days[0]['pcm'] = dict(bank=bank,papers=papers,guide=guide,starters=[
        dict(title='Optics diagnostic and lens model',body=optics+'\n'+starter,
             check=check+'\nLens model —'+lens.split('Lens model —')[1]),
        dict(title='Chemistry baseline',body='1 JAN'+other.split('1 JAN')[0],check=chem),
        dict(title='Maths screen',body='1 JAN'+other.split('1 JAN')[1].split('Score\n')[0]+'\n1 January'+screen,
             check=maths+'\nScore\n'+other.split('Score\n')[1])])
    if start_0930:
        later_start(days)
    raw = json.dumps(days,ensure_ascii=False,separators=(',',':')).encode()
    assert len(raw)<=1048576
    out.mkdir(parents=True,exist_ok=True)
    (out/'lecture-plan.json').write_bytes(raw)
    # Build the existing portable Focusdesk view with local PDF targets.
    templates = Path(__file__).parent/'companion'
    subprocess.run(['node','prepare.cjs','--private',str(out.resolve())],cwd=templates,check=True)
    (out/'Mocks').mkdir(exist_ok=True)
    with ZipFile(plan/'CBSE-mocks.zip') as archive:
        for name,member in names.items():
            (out/'Mocks'/name).write_bytes(archive.read(member))
    for path in [plan/'Preboard-plan.pdf',plan/'Study-tracker.xlsx',plan/'CBSE-mocks.zip',
                 folder/'PCM-300.pdf',folder/'PCM-Study-Pack.zip',folder/'Start-here.txt',
                 *folder.glob('*-Practice.pdf'),*(folder/(s+'-100.'+ext) for s in ['Physics','Maths','Chemistry'] for ext in ['html','pdf'])]:
        shutil.copyfile(path,out/path.name)
    print(len(raw),'bytes',Counter(b['phase'] for d in days for b in d['entries']))


if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser(description=__doc__)
    for name in ('plan','folder','out'):
        parser.add_argument(name,type=Path)
    parser.add_argument('--start-0930',action='store_true',help='Use a 09:30 start except on school exam days')
    build(**vars(parser.parse_args()))
