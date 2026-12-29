from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys,json,numpy as np
d=Path(sys.argv[1]);c=json.loads((d/'checks.json').read_text());font=Path('/usr/share/fonts/truetype/dejavu');f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
bg=(17,24,32);fg=(234,240,246);mut=(175,190,201);neutral=(91,101,108,255);im=Image.new('RGB',(1512,1330),bg);p=ImageDraw.Draw(im)
p.text((22,14),'TASK FORCE | ART96 TREE VARIANTS',font=f(36,True),fill=fg)
p.text((23,63),'Original ART06 tree geometry • fictional altered foliage/shape • isolated visual candidates only',font=f(20),fill=mut)
for i,(key,label,tri,c0) in enumerate([('Normal','01 NORMAL',c['normal']['triangles'],(181,216,170)),('Altered','02 ALTERED',c['infected']['triangles'],(213,183,213)),('Fallback','03 REDUCED ALTERED',c['fallback']['triangles'],(185,202,226))]):
 x=20+i*494;p.text((x,106),f'{label} / {tri:,} TRI',font=f(19,True),fill=c0)
 for y,view in [(145,'RTS'),(662,'Near')]:
  im.paste(Image.open(d/f'{key}_{view}.png').convert('RGB'),(x,y));p.text((x,y+482),'HIGH RTS' if view=='RTS' else 'CLOSE QUARTER',font=f(15),fill=mut)
for i,key in enumerate(('Normal','Altered')):
 x=22+i*494;a=Image.open(d/f'{key}_Tiny.png').convert('RGBA');b=Image.new('RGBA',a.size,neutral);b.alpha_composite(a);im.paste(b.convert('RGB'),(x,1203));p.text((x+108,1226),'96px actual transparent render',font=f(16),fill=mut)
p.text((1008,1215),'Reduced: omit extra motifs;',font=f(17),fill=mut);p.text((1008,1240),'same altered leaf color/shape.',font=f(17),fill=mut);p.text((1008,1265),'No runtime LOD or placement.',font=f(17),fill=mut)
im.save(d/'ART96_TreeVariants_Review.png')
