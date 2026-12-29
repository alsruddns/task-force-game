from pathlib import Path
import sys,json,hashlib
import numpy as np
from PIL import Image
d=Path(sys.argv[1]);atlas=np.zeros((256,512,4),np.uint8);rows=[]
for k in range(8):
 p=d/f'Source_{k}.png';a=Image.open(p).convert('RGBA').resize((96,96),Image.Resampling.LANCZOS);img=np.array(a)
 # Extend RGB into fully transparent neighbors only; alpha is never extended.
 rgb=img[:,:,:3].copy();known=img[:,:,3]>0
 for _ in range(3):
  for dy,dx in ((1,0),(-1,0),(0,1),(0,-1)):
   shifted=np.roll(known,(dy,dx),(0,1));fill=shifted&~known
   if dy>0:fill[:dy,:]=False
   elif dy<0:fill[dy:,:]=False
   if dx>0:fill[:,:dx]=False
   elif dx<0:fill[:,dx:]=False
   shifted_rgb=np.roll(rgb,(dy,dx),(0,1));rgb[fill]=shifted_rgb[fill];known|=fill
 img[:,:,:3]=rgb
 row,col=divmod(k,4);x=col*128+16;y=row*128+16;atlas[y:y+96,x:x+96]=img
 yy,xx=np.nonzero(img[:,:,3]>=77);assert len(xx)>0
 bbox=[int(xx.min()),int(yy.min()),int(xx.max()),int(yy.max())];assert bbox[0]>1 and bbox[1]>1 and bbox[2]<94 and bbox[3]<94
 uv=[x/512,1-(y+96)/256,(x+96)/512,1-y/256]
 rows.append({'index':k,'azimuth_deg':k*45,'interior_xywh':[x,y,96,96],'uv_minmax':uv,'alpha_cutoff_77_bbox':bbox,'cutoff_pixels':len(xx),'source_png_sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'cell_rgba_sha256':hashlib.sha256(img.tobytes()).hexdigest()})
assert len({r['cell_rgba_sha256'] for r in rows})==8
p=d/'ART94_Crow_DirectionalAtlas.png';Image.fromarray(atlas,'RGBA').save(p)
for r in rows:
 x,y,w,h=r['interior_xywh'];assert hashlib.sha256(atlas[y:y+h,x:x+w].tobytes()).hexdigest()==r['cell_rgba_sha256']
 for X,Y in [(x-1,y),(x+96,y),(x,y-1),(x,y+96)]:assert atlas[Y,X,3]==0
checks={'dimensions':[512,256],'cell_size':[128,128],'interior_size':[96,96],'padding_px':16,'rgba32_uncompressed_bytes':512*256*4,'approx_full_mip_bytes':round(512*256*4*4/3),'atlas_sha256':hashlib.sha256(p.read_bytes()).hexdigest(),'png_bytes':p.stat().st_size,'direction_count':8,'distinct_cell_count':8,'alpha_cutoff':77,'rows':rows}
(d/'atlas_checks.json').write_text(json.dumps(checks,indent=2));print('ART94 atlas PASS')
