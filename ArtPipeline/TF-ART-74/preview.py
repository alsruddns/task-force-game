"""CPU painter preview of actual Blender evaluated mesh projections; no GPU/engine image."""
from pathlib import Path
import json,math
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2];src=root/'ArtPipeline/TF-ART-74/projected_faces.json';out=root/'Docs/Art/TFART74'
d=json.loads(src.read_text());font=ImageFont.truetype('arial.ttf',24);sm=ImageFont.truetype('arial.ttf',16)
BG=(81,87,89)
def bounds(faces):
 p=[p for _,tri,_ in faces for p in tri];return min(x for x,y in p),min(y for x,y in p),max(x for x,y in p),max(y for x,y in p)
def union(a,b):return min(a[0],b[0]),min(a[1],b[1]),max(a[2],b[2]),max(a[3],b[3])
def draw_model(faces,box,width,height,pixels):
 x0,y0,x1,y1=box;scale=pixels/(y1-y0);cx=(x0+x1)/2;cy=(y0+y1)/2
 # 3x supersample so the final crop remains truly unscaled 12/18 px.
 aa=3;im=Image.new('RGB',(width*aa,height*aa),BG);draw=ImageDraw.Draw(im)
 for _,tri,rgb in sorted(faces,key=lambda f:f[0]):
  draw.polygon([((x-cx)*scale*aa+width*aa/2,(y-cy)*scale*aa+height*aa/2) for x,y in tri],fill=tuple(rgb))
 return im.resize((width,height),Image.Resampling.LANCZOS)
def txt(draw,xy,s,f=font):draw.text(xy,s,font=f,fill=(232,235,235))
for view in ('RTS','Side'):
 im=Image.new('RGB',(1440,900),(29,34,36));p=ImageDraw.Draw(im)
 txt(p,(35,25),'ART74 | Actual mesh projection - '+view+' | flat CPU shading, NOT UNITY')
 for row,(name,items) in enumerate(d.items()):
  box=union(bounds(items['Original'][view]),bounds(items['Study'][view]))
  for col,kind in enumerate(('Original','Study')):
   pos=(35+col*690,105+row*385);txt(p,(pos[0],pos[1]-34),name+' / '+kind)
   im.paste(draw_model(items[kind][view],box,660,335,290),pos)
 im.save(out/(view+'_Mesh_AB.png'))
metrics=[]
im=Image.new('RGB',(1050,480),(29,34,36));p=ImageDraw.Draw(im)
txt(p,(24,18),'ART74 | actual-size far crops; same camera scale per pair')
txt(p,(24,47),'No glow. Actual 1x crops on left; 4x nearest-neighbor inspection on right.',sm)
for i,(name,items) in enumerate(d.items()):
 for j,h in enumerate((12,18)):
  y=92+i*180+j*78;box=union(bounds(items['Original']['RTS']),bounds(items['Study']['RTS']))
  txt(p,(24,y+6),name+' '+str(h)+'px target',sm)
  for k,kind in enumerate(('Original','Study')):
   tile=draw_model(items[kind]['RTS'],box,52,32,h)
   coords=[(x,y) for y in range(tile.height) for x in range(tile.width) if max(abs(a-b) for a,b in zip(tile.getpixel((x,y)),BG))>=8]
   metrics.append(dict(actor=name,kind=kind,targetPx=h,visiblePixels=len(coords),bboxHeight=max(y for x,y in coords)-min(y for x,y in coords)+1 if coords else 0))
   im.paste(tile,(230+k*80,y+5));txt(p,(220+k*80,y+40),kind,sm)
   # 4x enlargement for inspection, independent from true-size original
   im.paste(tile.resize((208,128),Image.Resampling.NEAREST),(500+k*250,82+i*180)) if j==1 else None
im.save(out/'Far_True_Pixel_AB.png')
(out/'far_pixels.json').write_text(json.dumps(metrics,indent=2))
