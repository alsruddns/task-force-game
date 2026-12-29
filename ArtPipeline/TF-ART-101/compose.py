import json,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
d=Path(sys.argv[1]);m=json.loads((d/'checks.json').read_text());font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
x=Image.new('RGB',(1020,1203),(17,25,31));p=ImageDraw.Draw(x)
p.text((20,12),'ART101  |  MOCK SUPPORT PHASE COMPARISON',font=ImageFont.truetype(bold,26),fill=(230,238,239));p.text((20,46),'Standalone visual mock • NOT GAMEPLAY • original source pose timing preserved',font=ImageFont.truetype(font,16),fill=(132,211,204))
# Rows short/long/cancel. Last cancel cell is common prep.
order=[1,2,3,4,5,6,7,8,0]
for j,i in enumerate(order):
 r=m['shots'][i];row=j//3;col=j%3;xx=20+col*333;yy=95+row*357
 im=Image.open(d/r['file']).convert('RGB');assert im.size==(320,320)
 label=r['label'].replace('SHORT HOLD / ','0.5s HOLD / ').replace('LONG HOLD / ','2.0s HOLD / ')
 p.text((xx,yy),label,font=ImageFont.truetype(bold,12),fill=(226,240,236));x.paste(im,(xx,yy+22))
p.text((20,1172),'Hold lengths are illustrative, not level durations. Cancelled path: no ally rise or gold accent.',font=ImageFont.truetype(font,15),fill=(180,195,198));x.save(d/'ART101_MockSupportPhase_Review.png')
