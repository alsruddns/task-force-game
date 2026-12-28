from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
import json

root=Path('Docs/Art/TFART60')
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',24)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',18)
for name in ['Claire','Raven']:
    box=(730,200,1180,980)
    page=Image.new('RGB',(1800,850),(20,27,31));d=ImageDraw.Draw(page)
    d.text((20,14),f'ART60 / {name.upper()} | ACTUAL UNITY FHD DETAIL CROPS | VISUAL ONLY',font=font,fill=(230,235,231))
    for col,(mode,variant) in enumerate([('Day','Before'),('Day','After'),('Night','Before'),('Night','After')]):
        src=Image.open(root/f'{name}_{mode}_{variant}.png').convert('RGB');assert src.size==(1920,1080)
        d.text((450*col+20,49),f'{mode.upper()} / {variant.upper()}',font=small,fill=(165,218,195) if variant=='After' else (211,214,211))
        page.paste(src.crop(box),(450*col,70))
    page.save(root/f'{name}_Comparison.jpg',quality=94,subsampling=0)
page=Image.new('RGB',(1920,1200),(20,27,31));d=ImageDraw.Draw(page)
d.text((20,10),'ART60 / MATCHED HIGH RTS VIEW | ACTUAL UNITY | VISUAL ONLY',font=font,fill=(230,235,231))
for row,mode in enumerate(['Day','Night']):
    y=60+row*570
    for col,variant in enumerate(['Before','After']):
        src=Image.open(root/f'RTS_{mode}_{variant}.png').convert('RGB');assert src.size==(1920,1080)
        d.text((960*col+20,y-22),f'{mode.upper()} / {variant.upper()}',font=small,fill=(165,218,195) if col else (211,214,211))
        page.paste(src.resize((960,540),Image.Resampling.LANCZOS),(960*col,y))
page.save(root/'RTS_Comparison.jpg',quality=94,subsampling=0)

# Matched fixed image crops include some background. These are purely pixel differences;
# they do not quantify aesthetic quality, real-world movement, or gameplay visibility.
regions={'Claire':('Claire',(730,200,1180,980)), 'Raven':('Raven',(730,200,1180,980)),
         'RTS_Claire':('RTS',(974,549,1009,601)), 'RTS_Raven':('RTS',(1183,575,1217,625))}
report={}
for name,(view,rect) in regions.items():
    report[name]={}
    for mode in ['Day','Night']:
        a=np.asarray(Image.open(root/f'{view}_{mode}_Before.png').convert('RGB').crop(rect),dtype=np.int16)
        b=np.asarray(Image.open(root/f'{view}_{mode}_After.png').convert('RGB').crop(rect),dtype=np.int16)
        diff=np.abs(a-b)
        report[name][mode]={'rect_xyxy':list(rect),'mean_absolute_channel_difference':round(float(diff.mean()),3),'pixels_any_channel_delta_gt_4':int((diff.max(axis=2)>4).sum()),'total_pixels':int(diff.shape[0]*diff.shape[1])}
(root/'pixel_difference.json').write_text(json.dumps(report,indent=2)+'\n')
