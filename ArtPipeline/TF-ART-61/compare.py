from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root=Path('Docs/Art/TFART61')
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',26)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',19)
page=Image.new('RGB',(1920,640),(19,27,30));d=ImageDraw.Draw(page)
d.text((24,12),'TASK FORCE / ORIGINAL ART PROGRESS | ACTUAL UNITY MATCHED CAMERA | NOT GAMEPLAY',font=font,fill=(230,235,231))
for i,(name,label) in enumerate([('ART50_Before_Same_Angle.png','ART50 / BEFORE'),('ART61_Urban_Day.png','ART61 / CURRENT')]):
    src=Image.open(root/name).convert('RGB');assert src.size==(1920,1080)
    d.text((i*960+24,50),label,font=small,fill=(161,216,193) if i else (211,214,210))
    page.paste(src.resize((960,540),Image.Resampling.LANCZOS),(i*960,80))
page.save(root/'ART50_vs_ART61_Same_Angle.jpg',quality=94,subsampling=0)
