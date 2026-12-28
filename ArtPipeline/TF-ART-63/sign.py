from pathlib import Path
from PIL import Image,ImageDraw,ImageFont

# Original generic fictional warehouse signage; no real company or logo.
out=Path('Game/Assets/TaskForce/Art/TFART63/Textures/Generic_Warehouse_Sign.png')
im=Image.new('RGB',(512,256),(40,55,62));d=ImageDraw.Draw(im)
bold=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',43)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',22)
number=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',62)
d.rounded_rectangle((5,5,506,250),radius=8,outline=(154,167,160),width=3)
d.rectangle((24,24,33,232),fill=(129,158,141))
d.text((53,33),'WAREHOUSE',font=bold,fill=(223,228,219))
d.text((54,94),'LOGISTICS / RECEIVING',font=small,fill=(181,201,193))
d.line((54,135,464,135),fill=(140,158,152),width=2)
d.text((56,151),'03',font=number,fill=(211,220,209))
d.text((160,174),'CIVILIAN STORAGE',font=small,fill=(181,201,193))
im.save(out)
