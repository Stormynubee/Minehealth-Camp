from playwright.sync_api import sync_playwright
from pathlib import Path
import os,hashlib,subprocess,base64
origin='https://camp.minehealth.invalid/'
key='4'*32
access=hashlib.sha256(('camp-cloud-access:'+key).encode()).hexdigest()
ticket={}
errors=[]
reject=False
def click(p,s):p.get_by_role('button',name=s,exact=True).click()
def api(route):
 req=route.request
 if '/camp_boss_sync?' in req.url:
  if reject or req.headers['x-camp-access']!=access:
   return route.fulfill(json=[],headers={'access-control-allow-origin':'*'})
  return route.fulfill(json=[{'revision':0}] if req.method=='GET' else [{'revision':req.post_data_json['revision']}],headers={'access-control-allow-origin':'*'})
 assert '/camp_phone_qr?' in req.url
 assert key not in (req.post_data or '')
 if req.method=='POST':
  assert req.headers['x-camp-access']==access
  ticket.update(req.post_data_json)
  return route.fulfill(status=201,headers={'access-control-allow-origin':'*'})
 match=hashlib.sha256(req.headers['x-camp-claim'].encode()).hexdigest()==ticket.get('ticket')
 result=[dict(ticket)] if match else []
 if match and req.method=='DELETE':ticket.clear()
 return route.fulfill(json=result,headers={'access-control-allow-origin':'*'})
with sync_playwright() as pl:
 br=pl.chromium.launch(executable_path=os.environ.get('CHROME'))
 def page(phone):
  p=br.new_page(viewport={'width':390 if phone else 1280,'height':840})
  p.on('pageerror',lambda e:errors.append(str(e)))
  p.set_default_timeout(12000)
  folder=Path('web')
  def local(route):
   path=folder/(route.request.url.split('/')[-1] or 'index.html')
   if path.name=='app.js':
    return route.fulfill(content_type='application/javascript',body=path.read_text().replace('{"url":"","publishableKey":""}','{"url":"https://example.supabase.co","publishableKey":"sb_publishable_test","table":"camp_boss_sync"}'))
   return route.fulfill(path=path)
  p.route(origin+'**',local)
  p.route('https://*.supabase.co/**',api)
  if phone:
   p.add_init_script("window.CampAndroid={post:()=>{}}")
   p.add_init_script(path=Path(__file__).with_name('camera.js'))
  else:p.add_init_script("""window.chrome={webview:{addEventListener:()=>{},postMessage:m=>{if(m.cmd==='internet-code')setTimeout(()=>campEvent({type:m.cmd,value:window.saved}),5)}}}""")
  p.goto(origin+'#Sync')
  p.locator('.quickEntry').click()
  p.locator('.qrPair').wait_for()
  return p
 pc=page(False)
 pc.evaluate('v=>window.saved=v',key)
 click(pc,'Show pairing QR');click(pc,'Connect & show QR')
 pc.locator('.qrPair canvas').wait_for()
 pic=pc.locator('.qrPair canvas').evaluate('el=>el.toDataURL()')
 phone=page(True)
 click(phone,'Scan PC code')
 phone.get_by_text('Center the square',exact=False).wait_for()
 wrong=subprocess.check_output(['node','-e',"""const React=require('react')
 const {QRCodeSVG}=require('qrcode.react')
 process.stdout.write(require('react-dom/server').renderToStaticMarkup(React.createElement(QRCodeSVG,{xmlns:'http://www.w3.org/2000/svg',value:'https://example.invalid',marginSize:4,size:280})))"""])
 phone.evaluate('src=>drawCode(src)','data:image/svg+xml;base64,'+base64.b64encode(wrong).decode())
 phone.get_by_text('Use the pairing QR',exact=False).wait_for()
 assert phone.get_by_label('Connection',exact=True).input_value()=='off'
 click(phone,'Cancel')
 assert phone.evaluate("stream.getTracks()[0].readyState==='ended'")
 def scan():
  click(phone,'Scan PC code')
  phone.get_by_text('Center the square',exact=False).wait_for()
  phone.evaluate('src=>drawCode(src)',pic)
  phone.get_by_text('Pair with this PC?',exact=True).wait_for()
  assert phone.evaluate("stream.getTracks()[0].readyState==='ended'")
  click(phone,'Pair devices')
 scan()
 phone.get_by_text('Minehealth cloud connected',exact=True).wait_for()
 assert phone.get_by_label('Minehealth pairing code').input_value()==key
 pc.get_by_text('QR claimed.',exact=False).wait_for()
 scan()
 phone.get_by_text('Code expired or already used.',exact=False).wait_for()
 phone.evaluate("()=>{navigator.mediaDevices.getUserMedia=async()=>{throw Error('denied')}}")
 click(phone,'Scan PC code')
 phone.get_by_text('Camera unavailable.',exact=False).wait_for()
 click(phone,'Cancel')
 # Simulate an external camera opening the HTTPS link while Camp is running.
 # A previously accepted code can be revoked. The installer now has the replacement.
 reject=True
 pc.get_by_label('Minehealth pairing code').fill('b'*32)
 click(pc,'Save connection')
 pc.get_by_text('Code rejected.',exact=False).first.wait_for()
 reject=False
 key='7'*32
 access=hashlib.sha256(('camp-cloud-access:'+key).encode()).hexdigest()
 pc.evaluate('v=>window.saved=v',key)
 click(pc,'Show pairing QR')
 pc.get_by_text('Restore Device sync?').wait_for()
 click(pc,'Cancel')
 assert not ticket
 click(pc,'Show pairing QR')
 click(pc,'Use saved code & show QR')
 pc.locator('.qrPair canvas').wait_for()
 pic=pc.locator('.qrPair canvas').evaluate('el=>el.toDataURL()')
 reader=br.new_page(viewport={'width':390,'height':844})
 reader.add_script_tag(path='node_modules/jsqr/dist/jsQR.js')
 link=reader.evaluate("""async src=>{
  const image=new Image();image.src=src;await image.decode()
  const c=document.createElement('canvas');c.width=c.height=image.width
  const ctx=c.getContext('2d');ctx.drawImage(image,0,0)
  return jsQR(ctx.getImageData(0,0,c.width,c.height).data,c.width,c.height).data
 }""",pic)
 site='https://minehealth-pair.nearbyaccordion128.chatgpt.site/'
 assert link.startswith(site+'#pair=')
 secret=link.split('#pair=')[1]
 assert len(secret)==32 and secret!=key
 reader.route(site+'**',lambda r:r.fulfill(path='pairing/index.html') if r.request.resource_type=='document' else r.abort())
 reader.goto(link)
 assert reader.url==site
 assert reader.locator('#launch').get_attribute('href')=='intent://pair/'+secret+'#Intent;scheme=minehealthcamp;package=org.minehealth.bosstrail;end'
 reader.close()
 phone.goto(origin+'#Camp')
 phone.locator('.pageCamp').wait_for()
 phone.evaluate("""secret=>{
  window.CampAndroid.post=raw=>{
   if(JSON.parse(raw).cmd==='pair-take'&&secret){
    const text=secret; secret=null
    setTimeout(()=>campEvent({type:'pair-link',text}),0)
   }
  }
  campEvent({type:'pair-ready'})
 }""",secret)
 phone.get_by_text('Pair with this PC?',exact=True).wait_for()
 assert phone.url==origin+'#Sync'
 click(phone,'Pair devices')
 phone.get_by_text('Code accepted.',exact=False).wait_for()
 pc.get_by_text('QR claimed.',exact=False).wait_for()
 print('PASS external camera URL, browser fallback, Android handoff and confirmation')
 assert not errors,errors
 print('PASS QR creation, camera cleanup, decoding, confirmation, cloud settings and replay rejection')
 br.close()
