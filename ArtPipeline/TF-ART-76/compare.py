from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np,json
p=Path(__file__).resolve().parents[2]/'Docs/Art/TFART76'
font=ImageFont.truetype('arial.ttf',26);small=ImageFont.truetype('arial.ttf',16)
def mask(im):
 a=np.array(im.convert('RGB')).astype(int);bg=a[0,0];delta=np.max(np.abs(a-bg),axis=2);return delta,delta>=8
def info(im):
 d,m=mask(im);ys,xs=np.where(m)
 return dict(pixels=int(m.sum()),height=int(ys.max()-ys.min()+1) if len(ys) else 0,width=int(xs.max()-xs.min()+1) if len(xs) else 0,contrast=round(float(d[m].mean()),2) if len(ys) else 0)
def label(d,xy,s,smallfont=False):d.text(xy,s,font=small if smallfont else font,fill=(233,236,237))
actors=[('Runner','Original75','Corrected76'),('Hive','Flat74','Material75')]
rows=[]
for a,b,c in actors:
 for view in ('RTS','Near','FarDay','FarNight'):
  for v in (b,c):
   im=Image.open(p/f'{a}_{v}_{view}.png')
   assert im.size==(1920,1080)
   row=info(im);row.update(actor=a,variant=v,view=view);rows.append(row)
(p/'pixel_checks.json').write_text(json.dumps(rows,indent=2))
# Close framing kept exact within each pair; crop around original camera center.
im=Image.new('RGB',(1440,1240),(24,29,31));d=ImageDraw.Draw(im)
label(d,(22,16),'ART76 | actual Unity D3D11 near view / isolated art only')
label(d,(22,50),'Same pose, camera, geometry and light in each pair. Back-quarter view of material folds.',True)
for i,(a,b,c) in enumerate(actors):
 for j,v in enumerate((b,c)):
  s=Image.open(p/f'{a}_{v}_Near.png').convert('RGB');x=24+j*705;y=110+i*570
  label(d,(x,y-30),a+' / '+v);im.paste(s.crop((400,100,1520,980)).resize((681,535),Image.Resampling.LANCZOS),(x,y))
im.save(p/'Near_Actual_AB.jpg',quality=94)
im=Image.new('RGB',(1440,850),(24,29,31));d=ImageDraw.Draw(im)
label(d,(22,16),'ART76 | actual Unity high view / 18px actual-size art crop')
label(d,(22,50),'Day high-angle 1:1 crops at left; day/night 18px crops and 2x view at right.',True)
for i,(a,b,c) in enumerate(actors):
 for j,v in enumerate((b,c)):
  y=118+i*350;x=20+j*360;label(d,(x,y-30),a+' / '+v)
  s=Image.open(p/f'{a}_{v}_RTS.png').convert('RGB');im.paste(s.crop((795,375,1125,705)),(x,y))
  for z,view in enumerate(('FarDay','FarNight')):
   s=Image.open(p/f'{a}_{v}_{view}.png').convert('RGB');tile=s.crop((928,508,992,572));xx=770+j*330;yy=y+z*160
   label(d,(xx,yy-19),v+' '+view.replace('Far',''),True);im.paste(tile,(xx,yy));im.paste(tile.resize((128,128),Image.Resampling.NEAREST),(xx+75,yy))
im.save(p/'RTS_Far_Actual_AB.jpg',quality=94)
print(json.dumps([x for x in rows if x['view'].startswith('Far')],indent=2))
