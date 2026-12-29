from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import sys
before,out=map(Path,sys.argv[1:3]);fontdir=Path(sys.argv[3]) if len(sys.argv)>3 else Path('/usr/share/fonts/truetype/dejavu')
f=lambda n,b=False:ImageFont.truetype(str(fontdir/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
im=Image.new('RGB',(704,856),(17,24,32));d=ImageDraw.Draw(im);fg=(233,241,246);mut=(176,192,201);col=(124,222,192)
d.text((20,15),'ART85  |  EXACT MATERIAL PORTABILITY',font=f(24,True),fill=fg)
d.text((20,49),'Matched camera / identical pose • cloud CPU candidate',font=f(15),fill=mut)
d.text((20,80),'ART84 FALLBACK COLOR',font=f(16,True),fill=mut);d.text((364,80),'ART85 ORIGINAL TEXTURES',font=f(16,True),fill=col)
for y,label,a,b in [(112,'HIGH RTS',before/'frame_025.png',out/'RTS_126.png'),(477,'NEAR',before/'Near_125.png',out/'Near_125.png')]:
 d.text((20,y),label,font=f(14,True),fill=fg)
 for x,path in [(20,a),(364,b)]:
  with Image.open(path) as src:
   assert src.size==(320,320);im.paste(src.convert('RGB'),(x,y+23))
im.save(out/'ART85_ExactMaterial_Review.png')
