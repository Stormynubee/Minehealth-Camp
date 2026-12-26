from playwright.sync_api import sync_playwright
from http.server import ThreadingHTTPServer,SimpleHTTPRequestHandler
from pathlib import Path
import os,threading,json,sys,secrets,tempfile
sys.path.insert(0,'server')
import relay
from http.client import HTTPConnection
class Handler(SimpleHTTPRequestHandler):
 def __init__(self,*a,**k):super().__init__(*a,directory='web',**k)
 def log_message(self,*args):pass
s=ThreadingHTTPServer(('127.0.0.1',0),Handler)
threading.Thread(target=s.serve_forever,daemon=True).start()
url='https://camp.minehealth.invalid/'
with sync_playwright() as pl,tempfile.TemporaryDirectory() as tmp:
 key=secrets.token_urlsafe(32)
 r=relay.create(key,tmp+'/db',('127.0.0.1',0));threading.Thread(target=r.serve_forever,daemon=True).start()
 b=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 def handler(route):
  req=route.request
  if req.url.startswith(url):
   return route.fulfill(path='web/'+(req.url.split('/')[-1] or 'index.html'))
  if req.url.startswith('https://old.example/'):
   if req.url.endswith('/auth/login'):return route.fulfill(headers={'access-control-allow-origin':url[:-1]},json={'token':'fixture'})
   if req.url.endswith('/ai/chat'):return route.fulfill(headers={'access-control-allow-origin':url[:-1]},json={'reply':'Mock online reply'})
   return route.fulfill(headers={'access-control-allow-origin':url[:-1]},json={'profile':[],'tasks':[{'title':'Previous quest','id':'test','xp':10}]})
  c=HTTPConnection(*r.server_address)
  h={k:v for k,v in req.headers.items() if k in ('authorization','if-match')}
  c.request(req.method,'/v1/camp',req.post_data,h);a=c.getresponse()
  raw=a.read()
  if raw: assert b'PC task' not in raw and b'Phone task' not in raw
  print(req.method,a.status,len(raw));route.fulfill(status=a.status,headers=dict(a.getheaders()),body=raw)
  c.close()
 def new():
  p=b.new_page();p.on('console',lambda m:print(m.type,m.text[:160]));p.set_default_timeout(10000);p.route('https://**/*',handler);p.goto(url);p.get_by_text('Continue with current settings',exact=True).click()
  return p
 def task(p,v):
  p.get_by_placeholder('Add one clear task').fill(v);p.get_by_label('Add quest').click();p.get_by_label('Complete '+v).wait_for()
 def setup(p):
  p.goto(url+'#Sync');p.get_by_label('Connection',exact=True).select_option('cloud')
  p.get_by_label('HTTPS server address').fill('https://camp.example')
  p.get_by_label('Server token').fill(key)
  p.get_by_label('Separate encryption password').fill('Temporary fixture passphrase!')
  p.get_by_text('Save connection',exact=True).click();p.get_by_text('Cloud synced').wait_for()
 a=new();z=new()
 task(a,'PC task');task(z,'Phone task');setup(a);setup(z)
 z.goto(url+'#Camp');z.get_by_label('Complete PC task').wait_for()
 a.get_by_text('Sync now',exact=True).click();a.get_by_text('1 changes synced').wait_for()
 a.goto(url+'#Camp');a.get_by_label('Complete Phone task').wait_for()
 print('PASS two separate browser stores, encrypted server sync, offline edits merged')
 a.goto(url+'#Miso');a.get_by_text('Original Minehealth server',exact=False).click()
 a.get_by_placeholder('https://your-server.example').fill('https://old.example')
 a.get_by_placeholder('Existing app password').fill('test')
 a.get_by_text('Connect',exact=True).click();a.get_by_placeholder('Message online Blocky').fill('Hello')
 a.get_by_text('Send',exact=True).click();a.get_by_text('Mock online reply').wait_for()
 a.on('dialog',lambda d:d.accept());a.get_by_text('Import original tracking data').click()
 a.get_by_text('1 records imported').wait_for();a.goto(url+'#Camp');a.get_by_label('Complete Previous quest').wait_for()
 print('PASS mocked legacy sign-in, chat and import')
 b.close()
 r.shutdown();r.server_close()
