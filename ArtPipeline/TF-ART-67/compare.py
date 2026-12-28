"""Compare actual matched static/ART65/ART67 panels. Adds labels only."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont,ImageChops
import json,statistics
root=Path(__file__).resolve().parents[2];frames=root/'TestResults/TFART67Frames';out=root/'Docs/Art/TFART67';out.mkdir(exist_ok=True)
font=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',23);small=ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',18)
def compare(a,b):
    diff=ImageChops.difference(a,b).convert('L');hist=diff.histogram();n=sum(hist)
    return {'mean_abs_luma':sum(i*v for i,v in enumerate(hist))/n,'pixels_gt5':sum(hist[6:]),'pixels_gt20':sum(hist[21:])}
rows=[]
for day in ['day','night']:
    comp=Image.new('RGB',(2880,1080));draw=ImageDraw.Draw(comp)
    for row,scene in enumerate(['forest','city']):
        key=f'{scene}_{day}';load=lambda name:Image.open(frames/f'{key}_{name}.png').convert('RGB')
        base=load('static_2');zero=load('shader_zero');pairs=[]
        for i in range(4):
            stat=load(f'static_{i}');cpu=load(f'cpu_{i}');gpu=load(f'shader_{i}');pairs.append({'static_cpu':compare(stat,cpu),'static_shader':compare(stat,gpu),'cpu_shader':compare(cpu,gpu)})
        rows.append({'scope':scene,'lighting':day,'zero_shader_vs_static':compare(base,zero),'static_repeat_noise':compare(load('static_0'),base),'animation_pairs':pairs})
        for col,im,label in [(0,base,'Original static'),(1,load('cpu_2'),'ART65 CPU mesh'),(2,load('shader_2'),'ART67 shader')]:
            x,y=col*960,row*540;comp.paste(im,(x,y));draw.rectangle((x,y,x+959,y+36),fill=(15,22,27));draw.text((x+12,y+4),f'{scene.upper()} / {day.upper()} / {label}',font=font,fill='white');draw.text((x+675,y+7),'VISUAL STUDY • NOT GAMEPLAY',font=small,fill=(190,201,196))
    comp.save(out/f'Matched_{day.title()}.jpg',quality=93,subsampling=0)
(out/'pixel_metrics.json').write_text(json.dumps(rows,indent=2)+'\n')
for row in rows:
 print(row['scope'],row['lighting'],'zero',row['zero_shader_vs_static'],'noise',row['static_repeat_noise'],'pair mean',statistics.mean(x['cpu_shader']['mean_abs_luma'] for x in row['animation_pairs']),'motion',statistics.mean(x['static_shader']['mean_abs_luma'] for x in row['animation_pairs']))
