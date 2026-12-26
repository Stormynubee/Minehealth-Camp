import sys,os,tempfile,threading,http.client,secrets,base64
sys.path.insert(0,'server')
import relay
with tempfile.TemporaryDirectory() as root:
 token=secrets.token_urlsafe(32)
 db=root+'/camp.db'
 s=relay.create(token,db,('127.0.0.1',0))
 threading.Thread(target=s.serve_forever,daemon=True).start()
 def call(method,body=None,auth=token,rev=None):
  c=http.client.HTTPConnection(*s.server_address)
  headers={'Authorization':'Bearer '+auth}
  if rev:headers['If-Match']=rev
  c.request(method,'/v1/camp',body,headers)
  r=c.getresponse();d=(r.status,r.getheader('ETag'),r.read());c.close();return d
 assert call('OPTIONS')[0]==204
 assert call('GET',auth='bad')[0]==401
 assert call('GET')==(200,'"0"',b'')
 raw=b'MH2.'+b'.'.join(base64.b64encode(secrets.token_bytes(n)) for n in (16,12,300))
 assert call('PUT',raw)[0]==428
 assert call('PUT',b'x'*600,rev='"0"')[0]==400
 assert call('PUT',raw,rev='"0"')[0]==204
 assert call('GET')==(200,'"1"',raw)
 assert call('PUT',raw,rev='"0"')[0]==412
 s.shutdown();s.server_close()
 s=relay.create(token,db,('127.0.0.1',0))
 threading.Thread(target=s.serve_forever,daemon=True).start()
 assert call('GET')==(200,'"1"',raw)
 s.shutdown();s.server_close()
 print('PASS relay authorization, preflight, storage, validation, version conflicts, restart')
