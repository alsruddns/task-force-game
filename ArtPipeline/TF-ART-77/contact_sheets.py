"""Compose review sheets from actual Blender render outputs; no synthetic replacements."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
import json
root=Path(__file__).resolve().parents[2];d=root/'Docs/Art/TFART77'
effects=[('Recovery','01  RECOVERY','Mint / soft cross motif',(132,232,189)),('Energy','02  ENERGY','Blue-violet / floating facets',(149,166,252)),('Comms','03  COMMUNICATION','Cyan / segmented ripple',(120,217,240))]
font=ImageFont.truetype('arial.ttf',30); title=ImageFont.truetype('arialbd.ttf',43); mid=ImageFont.truetype('arialbd.ttf',24); small=ImageFont.truetype('arial.ttf',18)
bg=(17,24,32); fg=(237,242,246); dim=(163,182,194)
def composition(size,heading,subtitle):
 im=Image.new('RGB',size,bg);p=ImageDraw.Draw(im);p.text((28,21),heading,font=title,fill=fg);p.text((30,77),subtitle,font=small,fill=dim);return im,p
def tile(im,p,path,pos,size):
 with Image.open(path) as src:
  q=src.convert('RGB');assert q.size==(420,420),path
  if size!=(420,420):q=q.resize(size,Image.Resampling.LANCZOS)
  im.paste(q,pos);p.rectangle((pos[0]-1,pos[1]-1,pos[0]+size[0],pos[1]+size[1]),outline=(79,104,118),width=1)
im,p=composition((1352,1083),'TASK FORCE  |  ART77  SUPPORT SKILL VFX','Original Blender CPU renders • visual study, not game capture • neutral stand-in, no weapon assets')
for i,(key,label,sub,color) in enumerate(effects):
 x=29+i*441;p.text((x,118),label,font=mid,fill=color);p.text((x,150),sub,font=small,fill=dim)
 tile(im,p,d/(key+'_RTS_18.png'),(x,185),(412,412));p.text((x+8,605),'HIGH RTS VIEW',font=small,fill=dim)
 tile(im,p,d/(key+'_Near_18.png'),(x,632),(412,412));p.text((x+8,1050),'NEAR VIEW',font=small,fill=dim)
im.save(d/'ART77_SupportSkill_Overview.png')
im,p=composition((1256,1343),'ART77  |  SUPPORT EFFECT MOTION STUDY','Three original visual effects, at 30 FPS source keyframe samples • colors and silhouettes designed to remain distinct')
for i,(key,label,sub,color) in enumerate(effects):
 y=143+i*397;p.text((29,y),label,font=mid,fill=color);p.text((310,y+3),sub,font=small,fill=dim)
 for j,(f,caption) in enumerate([(8,'GATHER  /  0.23s'),(18,'PEAK  /  0.57s'),(30,'SETTLE  /  0.97s')]):
  x=29+j*409;p.text((x+2,y+40),caption,font=small,fill=dim)
  tile(im,p,d/('%s_RTS_%02d.png'%(key,f)),(x,y+66),(320,320))
  # small antialiased thumbnail uses the same source render, no redrawing.
  with Image.open(d/('%s_RTS_%02d.png'%(key,f))) as src:
   t=src.convert('RGB').resize((70,70),Image.Resampling.LANCZOS);im.paste(t,(x+328,y+66))
im.save(d/'ART77_SupportSkill_Sequence.png')
print('ART77 contact sheets PASS')
