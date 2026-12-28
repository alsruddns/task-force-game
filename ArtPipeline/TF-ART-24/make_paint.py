"""Local original matte neglected paint; blend existing licensed CC0 steel texture with
subtle pigment, oxidation islands and fine non-gate surface noise. No external input."""
from pathlib import Path
from PIL import Image
import numpy as np
p=Path(__file__).resolve().parents[2]
src=p/'Game/Assets/TaskForce/Art/TFART06/Textures/PaintedSteel_Albedo.jpg'
out=p/'Game/Assets/TaskForce/Art/TFART24/Textures'
rng=np.random.default_rng(246)
N=1024
def noise(k):
 a=(rng.random((k,k))*255).astype('uint8')
 return np.asarray(Image.fromarray(a).resize((N,N),Image.Resampling.BICUBIC),dtype=np.float32)/255
scan=np.asarray(Image.open(src).convert('RGB').resize((N,N),Image.Resampling.LANCZOS),dtype=np.float32)/255
lum=scan.mean(2)
macro=noise(13)*.6+noise(57)*.3+noise(180)*.1
micro=(rng.random((N,N),dtype=np.float32)-.5)*.023
rust=np.clip((macro-.64)*2.2,0,.28)
base=np.clip(.60+(lum-.5)*.13+(macro-.5)*.19+micro,.32,.83)
albedo=np.repeat(base[:,:,None],3,axis=2)*(1-rust[:,:,None])+np.array([.39,.23,.13])[None,None,:]*rust[:,:,None]
Image.fromarray((albedo*255).astype('uint8')).save(out/'NeglectedPaint_Albedo.jpg',quality=94)
height=noise(200)*.006+micro*.02
dy,dx=np.gradient(height)
normal=np.stack([np.clip(.5-dx*12,0,1),np.clip(.5-dy*12,0,1),np.ones((N,N))],axis=2)
Image.fromarray((normal*255).astype('uint8')).save(out/'NeglectedPaint_Normal.png')
mask=np.zeros((N,N,4),dtype='uint8');mask[:,:,0]=20;mask[:,:,1:3]=255;mask[:,:,3]=60
Image.fromarray(mask).save(out/'NeglectedPaint_Mask.png')
