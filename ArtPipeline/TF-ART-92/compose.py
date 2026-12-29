from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import sys,json
d=Path(sys.argv[1]);c=json.loads((d/'checks.json').read_text());font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
im=Image.new('RGB',(1736,830),(17,24,32));p=ImageDraw.Draw(im);fg=(234,239,245);mut=(176,191,203)
p.text((25,15),'TASK FORCE | ART92 INFECTED CROW',font=f(36,True),fill=fg)
p.text((26,61),f"Original static fantasy creature • actual Blender CPU renders • {c['triangles']:,} triangles / {c['material_slots']} slots • no gameplay",font=f(19),fill=mut)
for i,(name,label) in enumerate([('RTS','01 HIGH RTS'),('Near','02 CLOSE QUARTER'),('Head','03 HEAD DETAIL')]):
 x=24+i*568;p.text((x,105),label,font=f(23,True),fill=(192,205,218))
 with Image.open(d/(name+'.png')) as src:im.paste(src.convert('RGB'),(x,145))
with Image.open(d/'RTS.png') as src:
 for sz,x in [(48,25),(96,95)]:im.paste(src.convert('RGB').resize((sz,sz),Image.Resampling.LANCZOS),(x,716))
p.text((205,747),'48px / 96px qualitative thumbnails • not in-game screen size, shader or LOD validation',font=f(17),fill=mut)
im.save(d/'ART92_InfectedCrow_Review.png')
