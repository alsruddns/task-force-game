"""Download explicitly selected CC0 maps via official Poly Haven API, verify MD5. No third party model binaries."""
import urllib.request,json,hashlib,concurrent.futures
from pathlib import Path
root=Path.cwd();out=root/'Game/Assets/TaskForce/Art/TFART06/Textures';docs=root/'Docs/Art/TFART06'
headers={'User-Agent':'TaskForceGraphicsPreview/1.0 (local art project)'}
def read(url):
 with urllib.request.urlopen(urllib.request.Request(url,headers=headers),timeout=45) as r:return r.read()
assets={'DamagedAsphalt':'road_damaged_clean','Pavement':'concrete_pavement','Roof':'rusty_painted_metal','Ground':'aerial_grass_rock','Soil':'forest_floor','WeatheredWall':'concrete_wall_007','PaintedSteel':'painted_rusty_metal_gate','FineAsphalt':'asphalt_01'}
jobs=[];records=[]
for role,a in assets.items():
 d=json.loads(read('https://api.polyhaven.com/files/'+a));info=json.loads(read('https://api.polyhaven.com/info/'+a))
 for kind,key in [('Albedo','Diffuse'),('Normal','nor_gl'),('Rough','Rough')]:
  if '1k' not in d[key]:continue
  desc=d[key]['1k'].get('jpg')
  if not desc:continue
  jobs.append((a,role+'_'+kind+'.jpg',desc,info.get('authors',{})))
# Tree leaf/branch images only (not 2M-triangle upstream mesh).
a='tree_small_02';d=json.loads(read('https://api.polyhaven.com/files/'+a));info=json.loads(read('https://api.polyhaven.com/info/'+a))
for name,key in [('Leaf_Albedo','leaves_diff'),('Leaf_Alpha','leaves_alpha'),('Bark_Albedo','Diffuse'),('Bark_Normal','nor_gl')]:
 formats=d[key]['1k'];ext='png' if key=='leaves_alpha' and 'png' in formats else 'jpg'
 if ext not in formats:ext=list(formats)[0]
 jobs.append((a,name+'.'+ext,formats[ext],info.get('authors',{})))
def download(job):
 a,n,d,authors=job;raw=read(d['url']);assert hashlib.md5(raw).hexdigest()==d['md5'],n
 (out/n).write_bytes(raw);return dict(asset=a,filename=n,source=d['url'],md5=d['md5'],bytes=len(raw),authors=authors,license='CC0 1.0',assetPage='https://polyhaven.com/a/'+a)
with concurrent.futures.ThreadPoolExecutor(max_workers=6) as ex:records=list(ex.map(download,jobs))
(docs/'cc0_provenance.json').write_text(json.dumps(records,indent=2));print('CC0 downloads verified',len(records),sum(r['bytes'] for r in records))
