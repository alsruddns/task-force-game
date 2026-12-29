"""Original mesh CPU raster preview with actual UV samples, depth test and interpolated normals.
Not a Blender/Unity engine render. Same geometry and view in each material pair.
"""
from pathlib import Path
import json, math, numpy as np
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2];src=root/'ArtPipeline/TF-ART-75';out=root/'Docs/Art/TFART75'
data=json.loads((src/'projected_faces.json').read_text());maps={}
for p in src.glob('*_preview.npz'):
 with np.load(p) as f:maps[p.stem.removesuffix('_preview')]=(f['color'].astype(np.float32),f['normal'].astype(np.float32))
BG=(80,86,88); NIGHT=(32,39,46)
font=ImageFont.truetype('arial.ttf',26);sm=ImageFont.truetype('arial.ttf',16)
def box(faces):
 a=np.array([p[:2] for face in faces for p in face[0]]);return a.min(0),a.max(0)
def norm(v):
 return v/np.maximum(1e-9,np.linalg.norm(v,axis=-1,keepdims=True))
def draw(faces,bounds,W,H,px,view,night=False,aa=1):
 lo,hi=bounds;scale=px/(hi[1]-lo[1])*aa;mid=(lo+hi)/2
 ww=W*aa;hh=H*aa;bg=NIGHT if night else BG
 img=np.broadcast_to(np.array(bg,np.uint8),(hh,ww,3)).copy();depth=np.full((hh,ww),-np.inf,np.float32)
 cam=norm(np.array((-.62,-.80,1.20) if view=='RTS' else (1,-.10,.33)))
 right=norm(np.cross((0,0,1),cam));up=np.cross(cam,right);basis=np.stack((right,-up,cam),axis=0)
 light=norm(np.array((-.35,-.42,.84)));fill=norm(np.array((.72,.36,.6)))
 for p,ns,uv,c,key in faces:
  q=np.array(p,np.float32);coord=(q[:,:2]-mid)*scale+np.array((ww/2,hh/2));minx=max(0,int(np.floor(coord[:,0].min())));maxx=min(ww-1,int(np.ceil(coord[:,0].max())))
  miny=max(0,int(np.floor(coord[:,1].min())));maxy=min(hh-1,int(np.ceil(coord[:,1].max())))
  if maxx<minx or maxy<miny:continue
  a,b,c0=coord;den=(b[1]-c0[1])*(a[0]-c0[0])+(c0[0]-b[0])*(a[1]-c0[1])
  if abs(den)<1e-8:continue
  yy,xx=np.mgrid[miny:maxy+1,minx:maxx+1];xx=xx+.5;yy=yy+.5
  u=((b[1]-c0[1])*(xx-c0[0])+(c0[0]-b[0])*(yy-c0[1]))/den
  v=((c0[1]-a[1])*(xx-c0[0])+(a[0]-c0[0])*(yy-c0[1]))/den;w=1-u-v
  z=u*q[0,2]+v*q[1,2]+w*q[2,2];ds=depth[miny:maxy+1,minx:maxx+1];hit=(u>=-1e-5)&(v>=-1e-5)&(w>=-1e-5)&(z>ds)
  if not hit.any():continue
  ds[hit]=z[hit];weights=np.stack((u[hit],v[hit],w[hit]),axis=1);n=norm(weights@np.array(ns,np.float32))
  if key in maps:
   tuv=weights@np.array(uv);color,normal=maps[key];idx=(np.floor(tuv*256).astype(int))%256
   base=color[idx[:,1],idx[:,0]];ts=normal[idx[:,1],idx[:,0]]*2-1
   # Derive tangent from actual triangle coordinates/UVs, transform into world.
   t1=q[1]-q[0];t2=q[2]-q[0];a1=np.array(uv[1])-uv[0];a2=np.array(uv[2])-uv[0];det=a1[0]*a2[1]-a1[1]*a2[0]
   if abs(det)>1e-7:
    raw=((t1*a2[1]-t2*a1[1])/det)@basis;t=norm(raw-n*(n@raw)[:,None]);bt=norm(np.cross(n,t))*np.sign(det)
    strength=.32 if key=='fold' else .25;n=norm(n*ts[:,2,None]+strength*(t*ts[:,0,None]+bt*ts[:,1,None]))
  else:base=np.broadcast_to(np.array(c),(len(weights),3))
  diffuse=np.clip(n@light,0,1);rim=np.clip(n@fill,0,1)
  factor=(.48+.62*diffuse+.10*rim) if not night else (.37+.36*diffuse+.18*rim)
  tint=np.array((1,1,1)) if not night else np.array((.72,.86,1.06))
  rgb=np.clip(base*factor[:,None]*tint,0,1)**(1/2.2)
  img[miny:maxy+1,minx:maxx+1][hit]=(rgb*255+.5).astype(np.uint8)
 im=Image.fromarray(img)
 return im.resize((W,H),Image.Resampling.LANCZOS) if aa>1 else im
def txt(p,xy,s,f=font):p.text(xy,s,font=f,fill=(231,235,236))
for view in ('RTS','Side'):
 for night in (False,True) if view=='RTS' else (False,):
  im=Image.new('RGB',(1440,1040),(25,30,33));p=ImageDraw.Draw(im)
  txt(p,(28,18),'ART75 | '+view+' | '+('low-light' if night else 'day')+' | actual mesh CPU material preview, NOT UNITY')
  txt(p,(28,51),'Same geometry, lights and pose. ART74 diffuse base vs ART75 sampled original textures.',sm)
  for i,(name,items) in enumerate(data.items()):
   bounds=box(items['ART75'][view])
   for j,stage in enumerate(('ART74','ART75')):
    pos=(28+j*700,116+i*456);txt(p,(pos[0],pos[1]-30),name+' / '+stage)
    im.paste(draw(items[stage][view],bounds,680,420,390,view,night),pos)
  im.save(out/(view+('_LowLight' if night else '_Day')+'_Material_AB.png'))
im=Image.new('RGB',(1200,510),(25,30,33));p=ImageDraw.Draw(im);txt(p,(20,18),'ART75 | 12/18px actual-size crop | no emission')
txt(p,(20,49),'Matched mesh, day and low-light. 1x samples on left; 3x inspect of 18px on right.',sm)
txt(p,(250,76),'ART74',sm);txt(p,(470,76),'ART75',sm);txt(p,(700,76),'ART74',sm);txt(p,(890,76),'ART75',sm)
stats=[]
for i,(name,items) in enumerate(data.items()):
 bounds=box(items['ART75']['RTS'])
 for l,night in enumerate((False,True)):
  y=100+i*200+l*99;txt(p,(20,y),name+' '+('night' if night else 'day'),sm)
  for j,stage in enumerate(('ART74','ART75')):
   for k,h in enumerate((12,18)):
    tile=draw(items[stage]['RTS'],bounds,48,32,h,'RTS',night,aa=3)
    bg=np.array(NIGHT if night else BG);pix=np.array(tile);delta=np.max(np.abs(pix.astype(int)-bg),axis=2);mask=delta>=8
    stats.append(dict(actor=name,light='night' if night else 'day',stage=stage,targetPx=h,visiblePixels=int(mask.sum()),meanContrast=round(float(delta[mask].mean()),2) if mask.any() else 0))
    x=240+j*220+k*82;im.paste(tile,(x,y));txt(p,(x,y+34),str(h)+'px',sm)
    if h==18:im.paste(tile.resize((144,96),Image.Resampling.NEAREST),(700+j*190,y))
im.save(out/'Far_Material_AB.png');(out/'far_readability.json').write_text(json.dumps(stats,indent=2))
