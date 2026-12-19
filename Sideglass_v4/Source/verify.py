import sys
native="--native" in sys.argv
import time,subprocess,pathlib,requests,io
from PIL import Image
p=pathlib.Path
for name in ['local-test','local-error','end-test']:
 if p(name).exists():p(name).unlink()
proc=subprocess.Popen(['Sideglass.exe','--test']+(['native'] if native else []))
try:
 for _ in range(60):
  if p('local-test').exists() or proc.poll()!=None:break
  time.sleep(.1)
 if p('local-error').exists():print(p('local-error').read_text())
 url,pin=p('local-test').read_text().split()
 import cv2,numpy as np
 decoded=cv2.QRCodeDetector().detectAndDecode(np.fromfile('qr.raw',dtype='uint8').reshape(222,222))[0]
 assert decoded==url+'#'+pin
 subprocess.run(['node','pair-test.js'],check=True,timeout=10)
 h={'X-Sideglass':'1'}
 page=requests.get(url).text
 assert 'Sideglass' in page
 subprocess.run(['node','--check','-'],input=page.split('<script>')[1].split('</script>')[0].encode(),check=True)
 assert requests.post(url+'join',data='bad',headers=h).status_code==403
 assert requests.post(url+'join',data=pin).status_code==403
 assert requests.get(url+'fake/live').status_code==403
 a=requests.post(url+'join',headers=h,data=pin).text.split();t=a[0]
 if native:assert a[4]=='png' and a[1]==a[5]
 base=url+t+'/'
 assert requests.post(base+'input',headers=h,data='c 0 0').status_code==403
 print('browser syntax, authentication and read-only checks passed')
 im=Image.open(io.BytesIO(requests.get(base+'still').content));im.load();print(im.size,im.format)
 if native:assert im.format=='PNG' and im.size==(int(a[1]),int(a[2]))
 with requests.get(base+'live',stream=True,timeout=4) as r:
  now=time.time()
  for i in range(20):
   assert r.raw.readline().strip()==b'--frame'
   r.raw.readline()
   size=int(r.raw.readline().split()[-1]);r.raw.readline()
   pic=Image.open(io.BytesIO(r.raw.read(size)));pic.load()
   if native:assert pic.format=='PNG'
   r.raw.readline()
  print('20 frames decoded in',time.time()-now)
 import runpy;runpy.run_path('fast-test.py')['check'](base,im.size if native else None)
 for i in range(8):r=requests.post(url+'join',headers=h,data='wrong')
 assert r.status_code==429
finally:
 p('end-test').touch();proc.wait(timeout=5)
try:requests.get(url,timeout=1);raise Exception('still listening')
except requests.ConnectionError:print('shutdown passed')

