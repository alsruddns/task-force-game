"""Compose four matched Unity frames. Only labels and layout are added; no image synthesis."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageChops
import json, subprocess, statistics
root=Path(__file__).resolve().parents[2]
frames=root/'TestResults/TFART65Frames'; out=root/'Docs/Art/TFART65'; montage=frames/'montage'; montage.mkdir(exist_ok=True)
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',20)
small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',15)
metrics=[]
for day in ['day','night']:
    static={scene: Image.open(frames/f'{scene}_{day}_static.png').convert('RGB') for scene in ['forest','city']}
    stats={key:[] for key in static}
    for n in range(36):
        comp=Image.new('RGB',(1920,1080));draw=ImageDraw.Draw(comp)
        for row,scene in enumerate(['forest','city']):
            moving=Image.open(frames/f'{scene}_{day}_{n:03}.png').convert('RGB'); base=static[scene]; diff=ImageChops.difference(base,moving).convert('L');hist=diff.histogram();stats[scene].append({'p_gt_5':sum(hist[6:]),'p_gt_20':sum(hist[21:]),'mean_abs_luma':sum(i*v for i,v in enumerate(hist))/sum(hist)})
            for col,im,label in [(0,base,'STATIC'),(1,moving,'SUBTLE FOLIAGE MOTION')]:
                pos=(col*960,row*540);comp.paste(im,pos);x,y=pos;draw.rectangle((x,y,x+959,y+32),fill=(14,21,26));draw.text((x+12,y+3),f'{scene.upper()} / {day.upper()} / {label}',font=font,fill=(239,243,240));draw.text((x+704,y+6),'VISUAL STUDY • NOT GAMEPLAY',font=small,fill=(178,191,190))
        comp.save(montage/f'{(0 if day=="day" else 36)+n:03}.png')
        if n==14:comp.save(out/f'Matched_{day.title()}.jpg',quality=93,subsampling=0)
    for scene,values in stats.items(): metrics.append({'scope':scene,'lighting':day,'frames':36,'mean_pixels_luma_delta_gt5':statistics.mean(v['p_gt_5'] for v in values),'mean_pixels_luma_delta_gt20':statistics.mean(v['p_gt_20'] for v in values),'mean_abs_luma':statistics.mean(v['mean_abs_luma'] for v in values)})
(out/'pixel_metrics.json').write_text(json.dumps(metrics,indent=2)+'\n')
subprocess.run(['ffmpeg','-hide_banner','-loglevel','error','-y','-framerate','12','-i',str(montage/'%03d.png'),'-c:v','libx264','-preset','fast','-crf','20','-pix_fmt','yuv420p','-an','-movflags','+faststart',str(out/'Foliage_Motion_AB.mp4')],check=True)
