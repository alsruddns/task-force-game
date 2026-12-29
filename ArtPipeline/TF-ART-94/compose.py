from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys,json,numpy as np
d=Path(sys.argv[1]);font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
bg=(17,24,32);fg=(235,241,246);mut=(182,195,208);neutral=(96,105,113,255)
def picture(p,size=None):
 a=Image.open(p).convert('RGBA')
 if size:a=a.resize((size,size),Image.Resampling.NEAREST)
 b=Image.new('RGBA',a.size,neutral);b.alpha_composite(a);return b.convert('RGB')
def compare(a,b):
 a=np.array(a.convert('RGBA'));b=np.array(b.convert('RGBA'));x=a[:,:,3]>=128;y=b[:,:,3]>=128;inter=x&y
 def bbox(m):
  yy,xx=np.nonzero(m);return [int(xx.min()),int(yy.min()),int(xx.max()),int(yy.max())]
 return {'mask_iou':float(inter.sum()/(x|y).sum()),'reference_pixels':int(x.sum()),'quad_pixels':int(y.sum()),'reference_bbox':bbox(x),'quad_bbox':bbox(y),'mean_rgb_abs_on_intersection':float(np.abs(a[:,:,:3].astype(float)-b[:,:,:3].astype(float))[inter].mean()),'alpha_threshold':128}
all8=[]
for i in range(8):
 a=Image.open(d/f'Source_{i}.png').convert('RGBA').resize((96,96),Image.Resampling.LANCZOS);b=Image.open(d/f'Quad_{i}_96.png');all8.append({'direction':i,**compare(a,b)})
tiny=[]
for direction in (0,3):
 for px in (16,24):
  for k in ('Original','Reduced'):
   a=Image.open(d/f'{k}_{direction}_{px}.png');b=Image.open(d/f'Quad_{direction}_{px}.png')
   tiny.append({'direction':direction,'render_px':px,'reference':k,**compare(a,b)})
(d/'pixel_checks.json').write_text(json.dumps({'all_8_96px':all8,'tiny_samples':tiny,'scope':'Actual transparent renders, one fixed pose/elevation, sampled lighting; no game threshold or runtime performance'},indent=2))
# Atlas and actual per-direction quad 96px checks.
im=Image.new('RGB',(1072,675),bg);p=ImageDraw.Draw(im)
p.text((24,16),'TASK FORCE | ART94 STATIC CROW DIRECTIONS',font=f(29,True),fill=fg)
p.text((25,55),'8 padded 96px cells | 512×256 RGBA | actual cloud Blender render',font=f(18),fill=mut)
atlas=Image.open(d/'ART94_Crow_DirectionalAtlas.png').convert('RGBA');b=Image.new('RGBA',atlas.size,neutral);b.alpha_composite(atlas);im.paste(b.convert('RGB'),(24,98))
p.text((560,110),'ONE ACTIVE DIRECTION',font=f(20,True),fill=fg)
p.text((560,146),'2 triangles / 4 vertices',font=f(18),fill=mut)
p.text((560,176),'8 static quad meshes / 1 shared atlas',font=f(17),fill=mut)
p.text((560,210),'Fixed pose, fixed light, no shadow',font=f(17),fill=mut)
p.text((560,246),'Alpha-mask match at 96px: '+f"{min(x['mask_iou'] for x in all8)*100:.1f}–{max(x['mask_iou'] for x in all8)*100:.1f}%",font=f(17),fill=mut)
p.text((24,378),'ACTUAL 96px QUAD RENDERS — DIRECTION ORDER',font=f(20,True),fill=fg)
for i in range(8):
 x=24+i*130;p.text((x,423),f'{i} / {45*i}°',font=f(15,True),fill=mut);im.paste(picture(d/f'Quad_{i}_96.png'),(x,449))
p.text((24,578),'Static candidate only. No game integration, automatic switch, world lighting, animation or FPS claims.',font=f(16),fill=mut)
im.save(d/'ART94_Directional_Atlas_Review.png')
im=Image.new('RGB',(1160,700),bg);p=ImageDraw.Draw(im);p.text((24,17),'ART94 | ACTUAL SMALL-PIXEL STATIC COMPARISON',font=f(29,True),fill=fg);p.text((24,58),'Original 8,220 tris / Reduced 3,452 tris / Quad 2 tris • actual pixels, 4× inspection',font=f(18),fill=mut)
for r,(i,px) in enumerate([(0,16),(0,24),(3,16),(3,24)]):
 y=105+r*141;p.text((24,y+30),f'{45*i}° / {px}px',font=f(19,True),fill=fg)
 for j,k in enumerate(('Original','Reduced','Quad')):
  x=220+j*310
  if r==0:p.text((x,90),k.upper(),font=f(17,True),fill=mut)
  im.paste(picture(d/f'{k}_{i}_{px}.png'),(x,y+37));im.paste(picture(d/f'{k}_{i}_{px}.png',px*4),(x+55,y+24))
p.text((24,670),'Intended as a very distant static fallback only. Angle quantization, lighting and actual LOD transitions untested.',font=f(15),fill=mut)
im.save(d/'ART94_Tiny_Comparison.png')
print('ART94 PIXEL CHECKS',min(x['mask_iou'] for x in all8),max(x['mask_iou'] for x in all8),tiny)
