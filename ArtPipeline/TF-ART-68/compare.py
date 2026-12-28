"""Compose actual FHD Unity captures, adding only labels/layout."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2];d=root/'Docs/Art/TFART68'
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',22);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
for angle in ['RTS','Close']:
    comp=Image.new('RGB',(1920,1080));draw=ImageDraw.Draw(comp)
    for row,light in enumerate(['Day','Night']):
        for col,lod in enumerate(['Standard','Reduced']):
            src=Image.open(d/f'{angle}_{light}_{lod}.png').convert('RGB');assert src.size==(1920,1080);im=src.resize((960,540),Image.Resampling.LANCZOS);x,y=col*960,row*540;comp.paste(im,(x,y));draw.rectangle((x,y,x+959,y+34),fill=(17,24,29));draw.text((x+12,y+3),f'ART68 / {angle.upper()} / {light.upper()} / {lod.upper()}',font=font,fill=(240,243,240));draw.text((x+681,y+6),'VISUAL STUDY • NOT GAMEPLAY',font=small,fill=(185,198,194))
    comp.save(d/f'{angle}_Comparison.jpg',quality=93,subsampling=0)
