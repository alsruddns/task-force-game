from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys
d=Path(sys.argv[1]);font='/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf';bold='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
for k,title,sub in [('Wide','SUPPORT CORNER / HIGH RTS VIEW','Original six support props, two tree appearances, static Claire scale figure'),('Detail','SUPPORT CORNER / CLOSER VIEW','Original props and localized street surface, independently arranged')]:
 im=Image.open(d/f'ART98_{k}.png').convert('RGB');im.verify if False else None
 assert im.size==(960,640)
 x=Image.new('RGB',(1000,760),(20,27,30));x.paste(im,(20,69));p=ImageDraw.Draw(x)
 p.text((20,12),title,font=ImageFont.truetype(bold,23),fill=(230,239,239));p.text((20,43),'TASK FORCE  /  ART98   •   VISUAL STUDY / NOT GAMEPLAY',font=ImageFont.truetype(bold,16),fill=(123,201,197));p.text((20,721),sub,font=ImageFont.truetype(font,17),fill=(220,228,230));p.text((20,742),'Cloud Blender CPU render • isolated art composition, not actual Map01 geometry',font=ImageFont.truetype(font,13),fill=(147,169,173));x.save(d/f'ART98_{k}_Review.png')
