from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys,json
d=Path(sys.argv[1]);c=json.loads((d/'checks.json').read_text());font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
im=Image.new('RGB',(1856,800),(17,24,32));p=ImageDraw.Draw(im);fg=(232,237,243);mut=(173,190,205)
p.text((26,14),'TASK FORCE | ART90 ABYSS WORM',font=f(37,True),fill=fg)
p.text((28,62),f"Original static fictional creature candidate • actual Blender CPU renders • {c['triangles']:,} triangles / {c['material_slots']} slots • no gameplay",font=f(21),fill=mut)
for i,(key,label) in enumerate([('RTS','01 HIGH RTS'),('Near','02 CLOSE QUARTER'),('Head','03 FACE DETAIL')]):
 x=24+i*612;p.text((x,107),label,font=f(24,True),fill=(193,185,209))
 with Image.open(d/(key+'.png')) as src:im.paste(src.convert('RGB'),(x,145))
with Image.open(d/'RTS.png') as src:im.paste(src.convert('RGB').resize((48,48),Image.Resampling.LANCZOS),(25,750))
p.text((86,761),'48px qualitative thumbnail • no Unity display or final material/LOD validation',font=f(17),fill=mut)
im.save(d/'ART90_AbyssWorm_Review.png')
