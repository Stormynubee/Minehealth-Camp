"""Single-household Minehealth relay. Run behind an HTTPS reverse proxy."""
import os,sqlite3,secrets,re,sys
from http.server import ThreadingHTTPServer, BaseHTTPRequestHandler
from contextlib import closing
from pathlib import Path
MAX=12*1024*1024
def create(token,db,addr=('127.0.0.1',8080)):
 if not re.fullmatch('[a-zA-Z0-9_-]{32,160}',token):raise ValueError('Set CAMP_TOKEN to a random URL-safe secret, 32 or more characters.')
 with closing(sqlite3.connect(db)) as c:
  c.execute('CREATE TABLE IF NOT EXISTS camp (id INTEGER PRIMARY KEY, revision INTEGER NOT NULL, body BLOB NOT NULL)')
  c.execute('INSERT OR IGNORE INTO camp VALUES(1,0,?)',(b'',))
  c.commit()
 class Handler(BaseHTTPRequestHandler):
  def setup(self):
   super().setup();self.connection.settimeout(20)
  def log_message(self,*args):pass
  def result(self,status,body=b'',revision=None):
   self.send_response(status)
   self.send_header('Cache-Control','no-store')
   self.send_header('Content-Type','text/plain')
   self.send_header('X-Content-Type-Options','nosniff')
   self.send_header('Access-Control-Allow-Origin','https://camp.minehealth.invalid')
   self.send_header('Access-Control-Allow-Methods','GET,PUT,OPTIONS')
   self.send_header('Access-Control-Allow-Headers','Authorization,If-Match,Content-Type')
   self.send_header('Access-Control-Expose-Headers','ETag')
   if revision is not None:self.send_header('ETag','"%s"'%revision)
   self.send_header('Content-Length',str(len(body)))
   self.end_headers()
   if body:self.wfile.write(body)
  def do_OPTIONS(self):self.result(204)
  def denied(self):
   if self.path!='/v1/camp':self.result(404);return True
   if not secrets.compare_digest(self.headers.get('Authorization','').encode(),('Bearer '+token).encode()):
    self.result(401);return True
   return False
  def do_GET(self):
   if self.denied():return
   with closing(sqlite3.connect(db)) as c:
    rev,data=c.execute('SELECT revision,body FROM camp WHERE id=1').fetchone()
   self.result(200,data,rev)
  def do_PUT(self):
   if self.denied():return
   rev=re.fullmatch('"([0-9]{1,17})"',self.headers.get('If-Match',''))
   if not rev:return self.result(428)
   num=int(rev[1])
   size=self.headers.get('Content-Length','')
   if not re.fullmatch(r'[0-9]{1,8}',size) or not 60<=int(size)<=MAX:return self.result(413)
   data=self.rfile.read(int(size))
   if len(data)!=int(size) or not re.fullmatch(rb'MH2\.[a-zA-Z0-9+/]{22}==\.[a-zA-Z0-9+/]{16}\.[a-zA-Z0-9+/=]+',data):return self.result(400)
   with closing(sqlite3.connect(db)) as c:
    updated=c.execute('UPDATE camp SET revision=revision+1,body=? WHERE id=1 AND revision=?',(data,num)).rowcount
    c.commit()
   self.result(204,revision=num+1) if updated else self.result(412)
 return ThreadingHTTPServer(addr,Handler)
if __name__=='__main__':
 os.umask(0o077)
 path=Path(os.environ.get('CAMP_DB','camp.sqlite'))
 path.parent.mkdir(parents=True,exist_ok=True)
 with create(os.environ.get('CAMP_TOKEN',''),str(path),(os.environ.get('BIND','127.0.0.1'),int(os.environ.get('PORT',8080)))) as server:
  server.serve_forever()
