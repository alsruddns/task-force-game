import sys,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
d=Path(sys.argv[1]);m=json.loads((d/'checks.json').read_text());old=d.parent/'art101';x=Image.new('RGB',(1020,1132),(17,25,31));p=ImageDraw.Draw(x);font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
p.text((20,12),'ART102  |  SHORTER PREPARATION CANDIDATE',font=ImageFont.truetype(bold,25),fill=(236,240,242));p.text((20,46),'Actual Blender stills • visual mock, NOT GAMEPLAY • source duration only',font=ImageFont.truetype(font,16),fill=(131,214,204))
panels=[('ART101 HOLD  /  1.667s PREP',old/'shot_01.png'),('ART102 PREP MID',d/'shot_00.png'),('ART102 HOLD  /  1.133s PREP',d/'shot_01.png'),('MOCK SUCCESS / RISE',d/'shot_02.png'),('MOCK SUCCESS / ACCENT',d/'shot_03.png'),('CANCEL / FORWARD EXIT',d/'shot_04.png'),('CANCEL RETURNED / NO ACCENT',d/'shot_05.png')]
for i,(label,path) in enumerate(panels):
 xx=20+(i%3)*333;yy=84+(i//3)*344;im=Image.open(path).convert('RGB');assert im.size==(320,320);p.text((xx,yy),label,font=ImageFont.truetype(bold,12),fill=(229,235,236));x.paste(im,(xx,yy+20))
p.text((353,795),'PREP: 1.667 → 1.133s',font=ImageFont.truetype(bold,18),fill=(135,218,200));p.text((353,828),'Same source frame speed',font=ImageFont.truetype(font,15),fill=(200,211,215));p.text((353,853),'Simpler ordinary kneel',font=ImageFont.truetype(font,15),fill=(200,211,215));p.text((353,878),'No actual level timing verified',font=ImageFont.truetype(font,15),fill=(200,211,215));p.text((353,903),'Static hold / final quality pending',font=ImageFont.truetype(font,15),fill=(200,211,215));x.save(d/'ART102_ShortSupport_Review.png')
