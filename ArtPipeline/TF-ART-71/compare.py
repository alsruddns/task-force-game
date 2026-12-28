from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
root=Path(__file__).resolve().parents[2];d=root/'Docs/Art/TFART71'
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',20);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',16)
for pose in ['Idle','Walk','Turn','Seated']:
    comp=Image.new('RGB',(1920,1080),(20,27,32));draw=ImageDraw.Draw(comp)
    for row,view in enumerate(['RTS','Close']):
        for col,style in enumerate(['Basic','Light','Padded']):
            im=Image.open(d/f'{view}_{pose}_{style}.png').convert('RGB');assert im.size==(1920,1080)
            # Same crop within each camera row; no geometry edit.
            if view=='Close':im=im.crop((280,170,1640,940))
            else:im=im.crop((340,245,1580,875))
            im.thumbnail((640,476),Image.Resampling.LANCZOS);x=col*640;y=row*540;comp.paste(im,(x+(640-im.width)//2,y+48+(476-im.height)//2));draw.text((x+14,y+8),f'{pose.upper()} / {view.upper()} / {style.upper()}',font=font,fill='white');draw.text((x+14,y+32),'Ethan • Claire • Raven / actual crop',font=small,fill=(177,194,190))
    comp.save(d/f'{pose}_Comparison.jpg',quality=94,subsampling=0)
