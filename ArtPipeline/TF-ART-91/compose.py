from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys,json,numpy as np
d=Path(sys.argv[1]);font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
im=Image.new('RGB',(1512,1100),(17,24,32));p=ImageDraw.Draw(im);fg=(236,242,245);mut=(177,194,205)
p.text((24,16),'TASK FORCE  |  ART91 STREET WEATHERING',font=f(34,True),fill=fg)
p.text((26,62),'Isolated visual fixture using original ART59 surface maps • optional 24 triangles • no gameplay',font=f(19),fill=mut)
metrics={}
for row,key in enumerate(['RTS','Near']):
 pair=[]
 for col,state in enumerate(['Before','After']):
  x=24+col*744;y=110+row*488;p.text((x,y),f'{key.upper()} / {state.upper()}'+(' (OPTIONAL)' if state=='After' else ''),font=f(22,True),fill=(183,206,211) if state=='Before' else (220,201,154))
  with Image.open(d/f'{key}_{state}.png') as src:
   a=src.convert('RGB');im.paste(a,(x,y+35));pair.append(np.asarray(a).astype(float))
 a,b=pair;diff=np.max(np.abs(a-b),axis=-1)
 metrics[key]={'dimensions':[720,440],'mean_max_channel_abs_difference':float(diff.mean()),'pixels_diff_ge_12':int((diff>=12).sum()),'pixel_fraction_diff_ge_12':float((diff>=12).mean()),'note':'Illustrative matched-image change includes renderer sampling differences; not visibility or performance.'}
im.save(d/'ART91_Weathering_Review.png');(d/'pixel_checks.json').write_text(json.dumps(metrics,indent=2));print(metrics)
