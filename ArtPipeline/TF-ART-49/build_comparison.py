from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
import numpy as np,json
d=Path("Docs/Art/TFART49")
font=ImageFont.truetype("C:/Windows/Fonts/malgun.ttf",22)
sheet=Image.new("RGB",(1160,680),(30,35,37));draw=ImageDraw.Draw(sheet)
draw.text((20,12),"HOUND  |  original far mesh and optional two-pose silhouette",font=font,fill="white")
metrics={}
for row,size in enumerate([48,6]):
    for col,(kind,phase) in enumerate([("Far",0),("Far",1),("Ultra",0),("Ultra",1)]):
        img=Image.open(d/f"{kind}_{size}_{phase}.png").convert("RGB")
        n=64 if size==48 else 256
        crop=img.crop((960-n//2,540-n//2,960+n//2,540+n//2))
        cell=crop.resize((256,256),Image.Resampling.NEAREST if size==48 else Image.Resampling.LANCZOS)
        x=20+col*284;y=70+row*306
        draw.text((x,y-26),f"{'64px ×4' if size==48 else 'diagnostic'} · {kind} {phase+1}",font=font,fill="white")
        sheet.paste(cell,(x,y))
        if size==48:sheet.paste(crop,(x+184,y+184))
    for kind in ["Far","Ultra"]:
        a,b=[np.asarray(Image.open(d/f"{kind}_{size}_{f}.png").convert("RGB").crop((960-n//2,540-n//2,960+n//2,540+n//2)),dtype=np.int16) for f in range(2)]
        diff=np.max(np.abs(a-b),axis=-1)
        metrics[f"{kind}_{size}"]={"crop_size":n,"pixels_delta_gt_8":int((diff>8).sum()),"max_channel_delta":int(diff.max()),"mean_abs_channel_delta":float(np.abs(a-b).mean())}
sheet.save(d/"Hound_Comparison.jpg",quality=94)
atlas=Image.open("Game/Assets/TaskForce/Art/TFART49/HoundImpostor.png");back=Image.new("RGBA",atlas.size,(62,64,60,255));back.alpha_composite(atlas);back.convert("RGB").save(d/"Directions_Two_Poses.jpg",quality=96)
(d/"pixel_metrics.json").write_text(json.dumps(metrics,indent=2))
