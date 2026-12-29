from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import sys
d=Path(sys.argv[1]);font=Path('/usr/share/fonts/truetype/dejavu')
f=lambda n,b=False:ImageFont.truetype(str(font/('DejaVuSans'+('-Bold' if b else '')+'.ttf')),n)
im=Image.new('RGB',(1512,1100),(17,24,32));p=ImageDraw.Draw(im);fg=(236,242,246);mut=(179,193,204)
p.text((24,16),'TASK FORCE  |  ART88 AMBIENT SUPPORT VISUALS',font=f(34,True),fill=fg)
p.text((26,63),'Actual cloud Blender CPU renders • same meshes and perspective • no gameplay',font=f(20),fill=mut)
for i,(file,label,col) in enumerate([('Day_Standard.png','01 DAY / STANDARD',(180,223,224)),('Night_Static.png','02 NIGHT / STATIC FALLBACK',(180,199,207)),('Night_Quiet.png','03 NIGHT / SUBTLE PHASE',(221,177,112)),('Night_Bright.png','04 NIGHT / BRIGHTER PHASE',(241,203,138))]):
 x=24+(i%2)*744;y=110+(i//2)*488
 p.text((x,y),label,font=f(22,True),fill=col)
 with Image.open(d/file) as src: im.paste(src.convert('RGB'),(x,y+35))
im.save(d/'ART88_Ambient_Review.png')
