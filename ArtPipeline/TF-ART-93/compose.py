from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import numpy as np,json,sys
d=Path(sys.argv[1]);checks=json.loads((d/'comparison_checks.json').read_text());font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
bg=(21,28,36);fg=(236,242,245);mut=(183,198,210);im=Image.new('RGB',(1060,1000),bg);p=ImageDraw.Draw(im)
p.text((24,16),'TASK FORCE | ART93 CROWD CROW STUDY',font=f(30,True),fill=fg)
p.text((25,58),'Actual matched Blender CPU renders • static visual candidates only',font=f(18),fill=mut)
for i,k in enumerate(('Original','Reduced')):
 x=24+i*518;z=checks[k];p.text((x,105),f'{k.upper()} / {z["triangles"]:,} triangles · {z["material_slots"]} slots',font=f(21,True),fill=(180,203,222) if i==0 else (185,222,192))
 with Image.open(d/f'{k}_420.png') as src:im.paste(src.convert('RGB'),(x,139))
 for j,px in enumerate([96,48]):
  with Image.open(d/f'{k}_{px}.png') as src:
   a=src.convert('RGBA');b=Image.new('RGBA',a.size,(95,105,112,255));b.alpha_composite(a);b=b.convert('RGB')
   yy=632 if j==0 else 858;p.text((x,yy-27),f'ACTUAL {px}×{px} px render / 2× inspected',font=f(15,True),fill=mut);im.paste(b,(x,yy))
   im.paste(b.resize((px*2,px*2),Image.Resampling.NEAREST),(x+116,yy))
metrics={}
for px in (96,48):
 aa=np.array(Image.open(d/f'Original_{px}.png').convert('RGBA'));bb=np.array(Image.open(d/f'Reduced_{px}.png').convert('RGBA'))
 a=aa[:,:,3]>=128;b=bb[:,:,3]>=128;union=a|b;inter=a&b
 def bbox(m):
  y,x=np.nonzero(m);return [int(x.min()),int(y.min()),int(x.max()),int(y.max())]
 metrics[str(px)]={'original_mask_pixels':int(a.sum()),'reduced_mask_pixels':int(b.sum()),'mask_iou':float(inter.sum()/union.sum()),'original_bbox':bbox(a),'reduced_bbox':bbox(b),'threshold_alpha':128,'mean_rgb_abs_difference_on_intersection':float(np.abs(aa[:,:,:3].astype(float)-bb[:,:,:3].astype(float))[inter].mean())}
p.text((24,570),f"Geometry −{checks['reduction_pct']:.1f}% · original preserved · no texture/atlas or engine integration",font=f(17,True),fill=fg)
p.text((24,968),'True pixel images above; enlarged views use nearest-neighbor only. Not game FPS or actual LOD thresholds.',font=f(15),fill=mut)
im.save(d/'ART93_Crow_Reduced_Review.png');(d/'pixel_checks.json').write_text(json.dumps(metrics,indent=2));print(metrics)
