from playwright.sync_api import sync_playwright
from pathlib import Path
import os,hashlib,subprocess,base64
origin='https://camp.minehealth.invalid/'
key='4'*32
access=hashlib.sha256(('camp-cloud-access:'+key).encode()).hexdigest()
ticket={}
errors=[]
room={}
claims=[]
host='a'*64
room_key='d'*32
def room_api(route):
 req=route.request
 data=req.post_data_json
 op,auth=data['op'],data['authkey']
 assert room_key not in req.post_data and key not in req.post_data
 def reply(**fields):
  return route.fulfill(json=dict(rev=0,paired=True,**fields),headers={'access-control-allow-origin':'*'})
 if req.url.endswith('camp_duo'):
  assert op=='read' and auth==host
  return reply()
 if op=='issue':
  assert auth==host and data['payload'].startswith('MH2.')
  if room.get('linked'):return reply(error='paired')
  room.update(ticket=data['ticket'],box=data['payload'])
  return reply()
 if op=='status':
  assert auth==host
  return reply(linked=bool(room.get('linked')))
 if op=='claim':
  assert data['ticket']==room['ticket'] and auth!=host
  claims.append(auth)
  if room.get('linked'):assert room['linked']==auth
  room['linked']=auth
  if room.pop('lose',False):return route.abort()
  return reply(box=room['box'])
 assert op in ('read','ack','write') and auth==room.get('linked'),op
 if op=='write':assert data['payload'].startswith('MH2.')
 return reply()

reject=False
def click(p,s):p.get_by_role('button',name=s,exact=True).click()
def api(route):
 req=route.request
 if '/rpc/' in req.url:return room_api(route)
 if '/camp_boss_sync?' in req.url:
  if reject or req.headers['x-camp-access']!=access:
   return route.fulfill(json=[],headers={'access-control-allow-origin':'*'})
  return route.fulfill(json=[{'revision':0}] if req.method=='GET' else [{'revision':req.post_data_json['revision']}],headers={'access-control-allow-origin':'*'})
 assert '/camp_phone_qr?' in req.url
 assert key not in (req.post_data or '')
 if req.method=='POST':
  assert req.headers['x-camp-access']==access
  assert 'PHONE-' not in req.post_data and room_key not in req.post_data
  assert len(req.post_data_json['box'])<=1024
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
    js=path.read_text().replace('{"url":"","publishableKey":"","guestOnly":false}','{"url":"https://example.supabase.co","publishableKey":"sb_publishable_test","guestOnly":false}')
    return route.fulfill(content_type='application/javascript',body=js.replace('{"url":"","publishableKey":""}','{"url":"https://example.supabase.co","publishableKey":"sb_publishable_test","table":"camp_boss_sync"}'))
   return route.fulfill(path=path)
  p.route(origin+'**',local)
  p.add_init_script('window.WebSocket=class {close(){}}')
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
 # A paired Windows host can wrap a one-time invitation in the existing QR.
 pc.evaluate("""([auth,secret])=>localStorage.setItem('camp.together.1',JSON.stringify({
   auth,secret,side:'host',paired:true,rev:0,queue:[],seen:[],data:{messages:[],tasks:[],focus:null}
 }))""",[host,room_key])
 pc.reload()
 pc.locator('.qrPair').wait_for()
 click(pc,'Show pairing QR')
 click(pc,'Device sync only')
 pc.locator('.qrPair canvas').wait_for()
 assert not room
 click(pc,'Hide code')
 def combined():
  click(pc,'Show pairing QR')
  click(pc,'Device sync + Room')
  return pc.locator('.qrPair canvas').evaluate('el=>el.toDataURL()')
 pic=combined()
 # An opt-out must leave Room untouched, even with a combined QR.
 phone.evaluate(Path(__file__).with_name('camera.js').read_text())
 click(phone,'Scan PC code')
 phone.get_by_text('Center the square',exact=False).wait_for()
 phone.evaluate('src=>drawCode(src)',pic)
 phone.get_by_role('checkbox',name='Link Room messages',exact=False).uncheck()
 click(phone,'Pair devices')
 phone.get_by_text('Your Room settings are unchanged.',exact=False).wait_for()
 assert not claims
 click(pc,'Hide code')
 # Losing the response after the server claimed the Room must be retryable.
 pic=combined()
 room['lose']=True
 scan()
 phone.get_by_text('Device sync configured',exact=True).wait_for()
 assert not ticket and len(claims)==1
 click(phone,'Retry Room link')
 phone.locator('.phoneLinked').wait_for()
 assert len(claims)==2 and claims[0]==claims[1]
 assert phone.evaluate("JSON.parse(localStorage.getItem('camp.together.1')).secret")==room_key
 assert phone.get_by_label('Minehealth pairing code').input_value()==key
 pc.get_by_text('Phone linked to Room.',exact=False).wait_for()
 phone.get_by_label('Quick access',exact=True).fill('cookie')
 click(phone,'Open quick access')
 phone.locator('dialog.moonPhone[open]').wait_for()
 click(phone,'Close Moonrise')
 click(pc,'Show pairing QR')
 click(pc,'Device sync + Room')
 pc.get_by_text('Unlink the previous device first.',exact=False).wait_for()
 assert not ticket
 phone.close()
 room.clear()
 # The same QR can be generated and scanned from Room on either device.
 pc.locator('.duoLink').click()
 click(pc,'My phone')
 click(pc,'Pair both with one QR')
 click(pc,'Device sync + Room')
 pic=pc.locator('.qrPair canvas').evaluate('el=>el.toDataURL()')
 phone=page(True)
 phone.set_viewport_size({'width':320,'height':720})
 phone.locator('.duoLink').click()
 click(phone,'Scan room QR')
 phone.get_by_text('Center the square',exact=False).wait_for()
 phone.evaluate('src=>drawCode(src)',pic)
 assert phone.locator('.qrPair dialog').evaluate('e=>e.scrollWidth<=e.clientWidth+1')
 click(phone,'Pair devices')
 phone.locator('.roomStatus').get_by_text('Phone linked',exact=False).wait_for()
 phone.locator('.settings').click()
 phone.get_by_text('Minehealth cloud connected',exact=True).wait_for()
 phone.locator('.phoneLinked').wait_for()
 pc.get_by_text('Your phone is linked.',exact=False).wait_for()
 assert len(claims)==3 and not ticket
 assert not errors,errors
 print('PASS combined QR from Sync and Room, opt-out, retry, linked status, existing device protection and chat access')
 br.close()
