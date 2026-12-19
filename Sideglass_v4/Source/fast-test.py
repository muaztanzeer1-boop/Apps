import base64,os,socket,struct,time,io
from PIL import Image
from urllib.parse import urlparse
def check(base,expected=None):
 u=urlparse(base)
 with socket.create_connection((u.hostname,u.port),timeout=4) as sock:
  s=sock.makefile('rb')
  k=base64.b64encode(os.urandom(16)).decode()
  sock.sendall(f'GET {u.path}fast HTTP/1.1\r\nHost: {u.netloc}\r\nOrigin: http://{u.netloc}\r\nConnection: Upgrade\r\nUpgrade: websocket\r\nSec-WebSocket-Version: 13\r\nSec-WebSocket-Key: {k}\r\n\r\n'.encode())
  assert b'101' in s.readline()
  while s.readline().strip():pass
  start=time.perf_counter();sizes=[]
  for i in range(50):
   mask=os.urandom(4)
   sock.sendall(bytes([130,129])+mask+bytes([mask[0]^1]))
   op,n=s.read(2);assert op==130
   if n==126:n=int.from_bytes(s.read(2),'big')
   elif n==127:n=int.from_bytes(s.read(8),'big')
   w,h,x,y=struct.unpack('>HHHH',s.read(8))
   frame=s.read(n-8)
   if expected:
    assert (w,h)==expected
    if i==1:time.sleep(.14)
    if frame:assert frame.startswith(b"\x89PNG")
   if i==0:assert frame
   if frame:
    part=Image.open(io.BytesIO(frame));part.load()
    assert x+part.width<=w and y+part.height<=h
    if i==0:print('First frame',w,h,len(frame));assert part.size==(w,h)
   sizes.append(n)
  print('50 viewer requests',round(time.perf_counter()-start,3),'seconds, bytes',sum(sizes),'unchanged',sizes.count(8))
  sock.settimeout(.25)
  try:
   assert not sock.recv(1),'backlog'
   raise RuntimeError('connection closed early')
  except socket.timeout:print('No queued frame while viewer stalled')

