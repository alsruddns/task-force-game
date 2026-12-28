"""Original 512px textile/rough-surface maps; no images or outside models."""
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[2]
p=root/'Game/Assets/TaskForce/Art/TFART13/Textures';n=512
y,x=np.mgrid[0:n,0:n]/n
rng=np.random.default_rng(13)
weave=np.sin(2*np.pi*(x*120+y*8))*np.sin(2*np.pi*(y*110-x*7))
drape=.5*np.sin(2*np.pi*(x*3+y*5)+.9*np.sin(2*np.pi*y*2))+.28*np.cos(2*np.pi*(x*6-y*4))
rnd=rng.normal(0,.035,(n,n))
for name,tint,amp in [('Olive',(63,73,57),.09),('Slate',(59,70,76),.08),('Webbing',(47,52,46),.10),('Helmet',(50,58,52),.04),('Hood',(32,37,35),.07)]:
    m=.94+amp*drape+.027*weave+rnd
    a=np.clip(np.array(tint)[None,None,:]*m[:,:,None],0,255).astype('uint8')
    Image.fromarray(a,'RGB').save(p/(name+'_Albedo.png'))
    height=.035*weave+.14*drape+.018*rnd
    dy,dx=np.gradient(height);norm=np.stack([-dx*.65,-dy*.65,np.ones_like(dx)],axis=-1);norm/=np.linalg.norm(norm,axis=-1)[...,None]
    Image.fromarray(np.uint8((norm*.5+.5)*255),'RGB').save(p/(name+'_Normal.png'))
