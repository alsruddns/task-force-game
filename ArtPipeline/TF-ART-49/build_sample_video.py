from PIL import Image,ImageDraw,ImageFont
from pathlib import Path
d=Path("Docs/Art/TFART49");o=Path("TestResults/art49-video");o.mkdir(exist_ok=True)
f=ImageFont.truetype("C:/Windows/Fonts/malgun.ttf",25)
small=ImageFont.truetype("C:/Windows/Fonts/malgun.ttf",19)
for i in range(64):
    phase=(i//16)%2
    out=Image.new("RGB",(1280,720),(26,30,32));draw=ImageDraw.Draw(out)
    draw.text((35,25),"HOUND | ultra-distance pose sample comparison",font=f,fill="white")
    draw.text((35,60),"Actual Unity poses at fixed camera/position. Samples held for 0.8 s; not continuous gait.",font=small,fill="white")
    for col,(title,p) in enumerate([("Static (recommended)",0),("Optional 2-pose flipbook",phase)]):
        x=80+col*640
        draw.text((x,119),title,font=f,fill="white")
        pic=Image.open(d/f"Ultra_48_{p}.png").convert("RGB").crop((928,508,992,572))
        out.paste(pic,(x,165));draw.text((x+80,185),"actual pixels",font=small,fill="white")
        out.paste(pic.resize((384,384),Image.Resampling.NEAREST),(x,260))
        draw.text((x,650),"6× magnified diagnostic",font=small,fill="white")
    out.save(o/f"{i:03}.png")
