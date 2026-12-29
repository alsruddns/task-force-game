from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import json,sys
d=Path(sys.argv[1]);fontdir=Path(sys.argv[2]) if len(sys.argv)>2 else Path('/usr/share/fonts/truetype/dejavu')
f=lambda n,b=False:ImageFont.truetype(str(fontdir/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
c=json.loads((d/'checks.json').read_text())
bg=(17,24,32);fg=(234,241,245);mut=(175,191,201)
labels=[('AreaLamp','01 AREA LAMP',(160,219,235)),('Campfire','02 CAMPFIRE',(236,176,102)),('FieldInfirmary','03 FIELD AID',(134,222,184))]
im=Image.new('RGB',(1352,1120),bg);p=ImageDraw.Draw(im)
p.text((26,18),'TASK FORCE  |  ART87 FIELD SUPPORT PROPS',font=f(34,True),fill=fg)
p.text((28,66),'Original static game-art candidate • actual Blender CPU renders, no gameplay',font=f(20),fill=mut)
for i,(key,label,col) in enumerate(labels):
 x=28+443*i;r=c['assets'][i]
 p.text((x,113),label,font=f(22,True),fill=col)
 p.text((x,145),f"{r['triangles']} triangles • {r['material_slots']} shared slots",font=f(16),fill=mut)
 for y,v in [(181,'RTS'),(650,'Near')]:
  with Image.open(d/f'{key}_{v}.png') as src:
   im.paste(src.convert('RGB').resize((412,412),Image.Resampling.LANCZOS),(x,y))
  p.text((x,y+417),'HIGH RTS (individual framing)' if v=='RTS' else 'CLOSE VIEW',font=f(15),fill=mut)
im.save(d/'ART87_FieldSupport_Review.png')
im=Image.new('RGB',(1016,768),bg);p=ImageDraw.Draw(im)
p.text((26,15),'ART87  |  SHARED-SCALE RTS REVIEW',font=f(28,True),fill=fg)
p.text((26,54),'Actual common-scale render • individual thumbnails below for readability',font=f(16),fill=mut)
with Image.open(d/'Group_RTS.png') as src:im.paste(src.convert('RGB'),(28,89))
for i,(key,label,col) in enumerate(labels):
 x=28+i*326
 with Image.open(d/f'{key}_RTS.png') as src:im.paste(src.convert('RGB').resize((64,64),Image.Resampling.LANCZOS),(x,648))
 p.text((x+75,660),label,font=f(14,True),fill=col)
 p.text((x+75,682),'64px review',font=f(13),fill=mut)
im.save(d/'ART87_SharedScale_Review.png')
