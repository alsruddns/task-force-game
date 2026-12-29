"""Original deterministic cosmetic weathering atlas, no external imagery."""
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from pathlib import Path
import sys,math
d=Path(sys.argv[1]);n=256;Y,X=np.mgrid[:n,:n]/(n-1);rng=np.random.default_rng(9101)
def noise(k):
 a=Image.fromarray(np.uint8(rng.random((k,k))*255));return np.asarray(a.resize((n,n),Image.Resampling.BICUBIC))/255.
def tile(kind):
 mask=np.zeros((n,n),np.float32)
 m=noise(11)*.55+noise(31)*.30+noise(84)*.15
 if kind in (0,1):
  # Irregular edge-darkening/soil color bands, soft outline, no cracks or hazards.
  ridge=.50+.11*np.sin(X*8.3+kind*2)+.045*np.sin(X*25+kind)
  shape=np.exp(-((Y-ridge)/(0.20 if kind==0 else .14))**2)*np.sin(np.pi*X)**1.9
  mask=np.clip((shape*(.25+.60*m))*(.62 if kind==0 else .51),0,.50)
  tint=np.array([62,51,39] if kind==0 else [56,58,54],dtype=float)
 elif kind==2:
  # Subtle broad concrete age stain with irregular feathered perimeter.
  dist=((X-.50+.04*np.sin(Y*21))/.37)**2+((Y-.51+.04*np.sin(X*13))/.33)**2
  mask=np.clip((1-dist)*.48*(.3+.7*m),0,.36)
  tint=np.array([67,65,54],dtype=float)
 else:
  # Hand-drawn tiny leaf silhouettes, not debris geometry.
  im=Image.new('L',(n,n));draw=ImageDraw.Draw(im)
  for _ in range(44):
   x=int(rng.normal(n*.5,n*.15));y=int(rng.normal(n*.5,n*.14));r=float(rng.uniform(2.3,7.0));a=float(rng.uniform(0,math.tau));u=np.array([math.cos(a),math.sin(a)]);v=np.array([-u[1],u[0]])
   p=np.array([x,y]);poly=[p-u*r,p-u*.22*r+v*.36*r,p+u*.25*r+v*.29*r,p+u*r,p+u*.10*r-v*.27*r,p-u*.35*r-v*.26*r]
   draw.polygon([tuple(w) for w in poly],fill=int(rng.uniform(115,210)))
  mask=np.asarray(im.filter(ImageFilter.GaussianBlur(.33)),dtype=float)/255.;tint=np.array([99,77,45],dtype=float)
 border=np.clip(np.minimum.reduce([X,Y,1-X,1-Y])*12,0,1);mask*=border
 rgb=np.clip(tint[None,None,:]*(.82+.25*m[...,None]),0,255)
 return np.uint8(np.dstack([rgb,mask*255]))
atlas=np.zeros((512,512,4),np.uint8)
for i in range(4):
 row=i//2;col=i%2;atlas[row*n:(row+1)*n,col*n:(col+1)*n]=tile(i)
Image.fromarray(atlas,'RGBA').save(d/'ART91_WeatheringAtlas.png')
