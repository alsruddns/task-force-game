"""Contact sheets and descriptive image metrics; only captured Unity output, no generated image content."""
import json,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import numpy as np
root=Path(sys.argv[1]); d=root/'Docs/Art/TFART36';results={}; font=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',23)
for place in ('City','Clinic','Harbor'):
    canvas=Image.new('RGB',(1920,1080),(22,25,27));draw=ImageDraw.Draw(canvas)
    for row,light in enumerate(('Day','Night')):
        for col,look in enumerate(('Before','After')):
            img=Image.open(d/f'{place}_{light}_{look}.png').convert('RGB');arr=np.asarray(img,dtype=np.float32)/255;lum=arr@np.array([.2126,.7152,.0722],dtype=np.float32)
            results[f'{place}_{light}_{look}']={'meanDisplayLuma':round(float(lum.mean()),5),'stdDisplayLuma':round(float(lum.std()),5),'darkPixelFractionUnder05':round(float((lum<.05).mean()),5),'brightPixelFractionAbove95':round(float((lum>.95).mean()),5)}
            if place=='City':
                region=lum[210:330,1740:1840];results[f'{place}_{light}_{look}']['roadRegionStd']=round(float(region.std()),5)
            size=(960,540);canvas.paste(img.resize(size,Image.Resampling.LANCZOS),(col*960,row*540));x=col*960+15;y=row*540+15
            draw.rounded_rectangle((x,y,x+260,y+36),radius=5,fill=(12,15,18));draw.text((x+12,y+3),f'{light.upper()} | {look.upper()}',font=font,fill=(237,240,242))
    canvas.save(d/f'{place}_Comparison.jpg',quality=92,subsampling=0)
(d/'image_metrics.json').write_text(json.dumps({'notes':'Display luma statistics on identical camera captures; descriptive contrast only, not visual quality or performance measurements. Road region fixed pixel crop (1740,210)-(1840,330).','samples':results},indent=2),encoding='utf-8')
