"""HTTP integration workflow against the actual SQL Server started in CI."""
import http.cookiejar, urllib.request, urllib.parse, urllib.error, re, html, time, io, wave, uuid
base='http://127.0.0.1:5180'
jar=http.cookiejar.CookieJar(); client=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(jar))
def get(path):
 with client.open(base+path) as r:return r.status,r.read().decode()
def post(path,fields,form_path=None):
 _,page=get(form_path or path)
 token=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
 fields['__RequestVerificationToken']=token
 return client.open(base+path,urllib.parse.urlencode(fields).encode())
for attempt in range(60):
 try:get('/');break
 except (OSError,urllib.error.URLError):time.sleep(1)
else:raise RuntimeError('Application did not start')
checks=[]
email=uuid.uuid4().hex+'@example.test'
with post('/Account/Register',{'DisplayName':'CI Author','Email':email,'Password':'Ci!'+uuid.uuid4().hex+'Aa1','ConfirmPassword':'unused','IsCreator':'true'}) as r:
 # Invalid confirmation must keep the registration page.
 assert '/Account/Register' in r.url;checks.append('Registration validation')
password='Ci!'+uuid.uuid4().hex+'Aa1'
with post('/Account/Register',{'DisplayName':'CI Author','Email':email,'Password':password,'ConfirmPassword':password,'IsCreator':'true'}) as r:
 assert '/Studio' in r.url;checks.append('Creator registration and cookie login')
with post('/Studio/Create',{'Title':'SQL workflow '+uuid.uuid4().hex,'Description':'SQL Server CRUD verification','CategoryId':'1','Language':'bg','IsPublished':'true'}) as r:
 page=r.read().decode();podcast=int(re.search(r'/Studio/AddEpisode\?podcastId=(\d+)',page).group(1));checks.append('Create podcast in SQL Server')
_,page=get('/Studio/AddEpisode?podcastId='+str(podcast));token=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
buffer=io.BytesIO()
with wave.open(buffer,'wb') as w:w.setparams((1,2,8000,0,'NONE','not compressed'));w.writeframes(b'\x00\x00'*800)
boundary=uuid.uuid4().hex;body=bytearray()
for key,value in {'__RequestVerificationToken':token,'PodcastId':str(podcast),'Title':'SQL episode','Description':'Generated test tone','IsPublished':'true'}.items():body.extend(f'--{boundary}\r\nContent-Disposition: form-data; name="{key}"\r\n\r\n{value}\r\n'.encode())
body.extend(f'--{boundary}\r\nContent-Disposition: form-data; name="Audio"; filename="tone.wav"\r\nContent-Type: audio/wav\r\n\r\n'.encode()+buffer.getvalue()+f'\r\n--{boundary}--\r\n'.encode())
req=urllib.request.Request(base+'/Studio/AddEpisode',data=body,headers={'Content-Type':'multipart/form-data; boundary='+boundary})
with client.open(req) as r:assert '/Studio/Edit/' in r.url
_,page=get('/Podcasts/Details/'+str(podcast));episode=int(re.search(r'/Episodes/Details/(\d+)',page).group(1));checks.append('Upload and publish episode')
with client.open(urllib.request.Request(base+'/Episodes/Audio/'+str(episode),headers={'Range':'bytes=0-11'})) as r:assert r.status==206 and len(r.read())==12
checks.append('SQL-backed audio range response')
with post('/Episodes/Progress/'+str(episode),{'seconds':'1'},'/Episodes/Details/'+str(episode)) as r:assert r.status==200
with post('/Library/Follow/'+str(podcast),{},'/Podcasts/Details/'+str(podcast)) as r:assert '/Library' in r.url
checks.append('Persist progress and follow')
with post('/Studio/Edit/'+str(podcast),{'Title':'Updated SQL podcast','Description':'Updated','CategoryId':'2','Language':'en','IsPublished':'true'}) as r:assert r.status==200
checks.append('Update podcast')
with post('/Studio/Delete/'+str(podcast),{}) as r:assert r.status==200
try:get('/Podcasts/Details/'+str(podcast));raise AssertionError('Deleted podcast still visible')
except urllib.error.HTTPError as e:assert e.code==404
checks.append('Delete podcast with dependent records')
open('verification-results.txt','a').write('\n'.join('PASS '+x for x in checks)+'\n')
print('\n'.join('PASS '+x for x in checks))
