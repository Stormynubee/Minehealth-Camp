"""Publish either web or native release files on an isolated, fast-forward-only branch."""
import base64
import json
from pathlib import Path
import shutil
import subprocess
import sys
from release_source import source_commit, push_source

repo = 'repos/Stormynubee/Minehealth-Camp/'
ref = 'heads/camp-updates'
feed = Path(sys.argv[1]).resolve() / 'feed'
cli = shutil.which('gh') or shutil.which('gh.exe')

def api(endpoint, body=None, method='POST'):
    args = [cli,'api',repo+endpoint]
    if body is not None:
        args.extend(['-X',method,'--input','-'])
    return json.loads(subprocess.check_output(args,input=None if body is None else json.dumps(body).encode()))

if sys.argv[2:] not in ([], ['--initial'], ['--android-native'], ['--windows-native'], ['--miso-native'], ['--desktop-native'], ['--camp-native'], ['--native']):
    raise SystemExit('Unknown release mode')
source = source_commit(feed.parent)
initial = sys.argv[2:] == ['--initial']
parent = None if initial else api('git/ref/'+ref)['object']['sha']
base = {} if initial else {'base_tree':api('git/commits/'+parent)['tree']['sha']}
channels = {'--android-native':['android'], '--windows-native':['windows'], '--camp-native':['windows','android'],
            '--miso-native':['miso'], '--desktop-native':['windows','miso'], '--native':['windows','miso','android']}
native = channels.get(sys.argv[2] if len(sys.argv)>2 else '')
tree = []
if native:
    for channel in native:
        name = 'native-'+channel+'.txt'
        revision = int((feed/name).read_text().splitlines()[0])
        listing = api('git/trees/'+base['base_tree'])['tree']
        if any(item['path']==name for item in listing):
            old = api('contents/'+name+'?ref='+parent)
            if revision <= int(base64.b64decode(old['content']).splitlines()[0]):
                raise SystemExit('Native release number must increase')
        for file in [name,'native-'+channel+'.bin']:
            data = (feed/file).read_bytes()
            blob = api('git/blobs',dict(content=base64.b64encode(data).decode(),encoding='base64'))
            tree.append(dict(path=file,mode='100644',type='blob',sha=blob['sha']))

for platform in ([] if native else ['android','windows']):
    name = platform+'.json'
    current = json.loads((feed/name).read_bytes())
    if not initial:
        old = api('contents/'+name+'?ref='+parent)
        if current['revision'] <= json.loads(base64.b64decode(old['content']))['revision']:
            raise SystemExit('Release number must increase')
    for file in [name,platform+'.bin']:
        data = (feed/file).read_bytes()
        blob = api('git/blobs',dict(content=base64.b64encode(data).decode(),encoding='base64'))
        tree.append(dict(path=file,mode='100644',type='blob',sha=blob['sha']))
push_source(source, cli)
root = api('git/trees',dict(tree=tree,**base))
commit = api('git/commits',dict(message=('Native Camp update '+str(revision) if native else 'Camp update '+str(current['revision'])) + '\n\nSource: '+source,tree=root['sha'],
                               parents=[] if initial else [parent]))
if initial:
    api('git/refs',dict(ref='refs/'+ref,sha=commit['sha']))
else:
    api('git/refs/'+ref,dict(sha=commit['sha'],force=False),'PATCH')
print(commit['sha'])
