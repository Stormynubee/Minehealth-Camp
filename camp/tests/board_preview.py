from playwright.sync_api import sync_playwright
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
import threading, os
class Serve(SimpleHTTPRequestHandler):
 def __init__(self,*a,**k):super().__init__(*a,directory='web',**k)
 def log_message(self,*a):pass
server=ThreadingHTTPServer(('127.0.0.1',0),Serve)
threading.Thread(target=server.serve_forever,daemon=True).start()
url='http://127.0.0.1:'+str(server.server_port)+'/index.html'
errors=[]
def setup(br,w,h,route=''):
 p=br.new_page(viewport={'width':w,'height':h})
 p.on('pageerror',lambda err:errors.append(str(err)))
 p.set_default_timeout(5500)
 p.route('https://**/*',lambda r:r.abort())
 if w<800:p.add_init_script('window.nativeLog=[];window.CampAndroid={post:m=>nativeLog.push(JSON.parse(m))}')
 p.goto(url+(route or '#Boards'));p.locator('.quickEntry').click()
 p.locator('.skybar').wait_for()
 return p
def photo(p,name):
 p.wait_for_timeout(250)
 p.screenshot(path='../'+name+'.png',full_page=True)
 issues=p.evaluate("()=>[document.documentElement.scrollWidth,innerWidth,[...document.querySelectorAll('.bDesk button,.bDesk select,.bDesk span,.bDrawer button')].filter(b=>b.clientWidth>0&&b.scrollWidth>b.clientWidth+5).map(b=>b.innerText.slice(0,25))]")
 print(name,issues,flush=True)
if __name__=='__main__':
 with sync_playwright() as pl:
  br=pl.chromium.launch(executable_path=os.environ.get("CHROME"))
  for w,h in [(1366,820),(390,844),(320,700),(768,940)]:
   p=setup(br,w,h)
   photo(p,'board'+str(w))
   print(p.url,p.locator('body').inner_text()[:115].encode('ascii','replace'),errors)
   if w==390:
    p.get_by_role('button',name='Guard off').click()
    photo(p,'guard')
    p.keyboard.press('Escape')
    p.goto(url+'#Rest')
    photo(p,'rest')
   p.close()
  br.close()

