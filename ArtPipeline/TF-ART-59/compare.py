from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import numpy as np
import json

root=Path('Docs/Art/TFART59')
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',24)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',17)
for location in ['Urban','Harbor']:
    image=Image.new('RGB',(1920,1200),(19,27,30))
    draw=ImageDraw.Draw(image)
    draw.text((24,12),f'TF-ART-59 / {location.upper()}  |  ACTUAL UNITY RENDER  |  VISUAL STUDY',font=font,fill=(228,235,230))
    for row,mode in enumerate(['Day','Night']):
        y=60+row*570
        for col,label in enumerate(['Before','After']):
            x=col*960
            p=root/f'{location}_{mode}_{label}.png'
            original=Image.open(p).convert('RGB')
            assert original.size==(1920,1080)
            draw.text((x+24,y-23),f'{mode.upper()}  /  {label.upper()}',font=small,fill=(166,215,195) if col else (205,211,208))
            image.paste(original.resize((960,540),Image.Resampling.LANCZOS),(x,y))
    image.save(root/f'{location}_Comparison.jpg',quality=93,subsampling=0)

# Illustrative matched rectangular samples selected from unobstructed visible surface areas
# in the urban high-view shot. Not a scene-wide segmentation or gameplay visibility metric.
rects={'road':(1350,700,1400,730),'paving':(792,142,842,182)}
report={}
for mode in ['Day','Night']:
    report[mode]={}
    for label in ['Before','After']:
        im=np.asarray(Image.open(root/f'Urban_{mode}_{label}.png').convert('RGB'),dtype=np.float64)
        samples={}
        for name,(x0,y0,x1,y1) in rects.items():
            p=im[y0:y1,x0:x1]
            l=p@np.array([.2126,.7152,.0722])
            samples[name]={'mean_luma_255':round(float(l.mean()),2),'std_luma_255':round(float(l.std()),2),'rect_xyxy':[x0,y0,x1,y1]}
        samples['paving_minus_road_luma_255']=round(samples['paving']['mean_luma_255']-samples['road']['mean_luma_255'],2)
        report[mode][label]=samples
(root/'sample_luma.json').write_text(json.dumps(report,indent=2)+'\n')
