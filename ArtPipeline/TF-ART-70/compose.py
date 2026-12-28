"""Actual offscreen frame comparison; labels and layout only, no synthetic frame generation."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import subprocess, json, statistics
root=Path(__file__).resolve().parents[2];frames=root/'TestResults/TFART70Frames';out=root/'Docs/Art/TFART70';mont=frames/'Montage';mont.mkdir(exist_ok=True)
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',19);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',15)
for i in range(180):
    comp=Image.new('RGB',(1280,720));draw=ImageDraw.Draw(comp);mode='HIGH RTS' if i<90 else 'CLOSER VIEW'
    for col,kind,label in [(0,'baseline','ORIGINAL • SAME PHASE'),(1,'variation','NEW • INDEPENDENT IDLE VARIATION')]:
        im=Image.open(frames/f'{kind}_{i:03}.png').convert('RGB');assert im.size==(640,720);x=col*640;comp.paste(im,(x,0));draw.rectangle((x,0,x+639,48),fill=(15,22,26));draw.text((x+12,5),f'{mode} / {label}',font=font,fill=(241,244,240));draw.text((x+12,26),'Ethan • Claire • Noah',font=small,fill=(175,194,190));draw.rectangle((x,680,x+639,719),fill=(15,22,26));draw.text((x+12,687),'VISUAL STUDY • NOT GAMEPLAY',font=small,fill=(187,203,196));draw.text((x+535,687),f'{i/20:04.1f}s',font=small,fill=(187,203,196))
    comp.save(mont/f'{i:03}.png')
    if i in (35,122,151): comp.save(out/f'Comparison_{i:03}.jpg',quality=94,subsampling=0)
subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-framerate','20','-i',str(mont/'%03d.png'),'-c:v','libx264','-preset','fast','-crf','19','-pix_fmt','yuv420p','-an','-movflags','+faststart',str(out/'Idle_Variation_AB.mp4')],check=True)
