from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path('Docs/Art/TFART63')
bold=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',24)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
for view in ['RTS','Close']:
    im=Image.new('RGB',(1920,1200),(19,27,30));d=ImageDraw.Draw(im)
    d.text((24,12),f'TF-ART-63 / CIVILIAN WAREHOUSE | {view.upper()} | ACTUAL UNITY | VISUAL STUDY - NOT GAMEPLAY',font=bold,fill=(230,235,231))
    for row,mode in enumerate(['Day','Night']):
        y=60+row*570
        for col,variant in enumerate(['Standard','Reduced']):
            x=col*960;source=Image.open(root/f'{view}_{mode}_{variant}.png').convert('RGB');assert source.size==(1920,1080)
            d.text((x+24,y-22),f'{mode.upper()} / {variant.upper()} | '+('4,284 TRIANGLES' if col==0 else '924 TRIANGLES'),font=small,fill=(161,216,192) if col else (212,216,211))
            im.paste(source.resize((960,540),Image.Resampling.LANCZOS),(x,y))
    im.save(root/f'{view}_Comparison.jpg',quality=94,subsampling=0)
