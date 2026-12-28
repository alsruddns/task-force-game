"""Original garment colour/normal maps for ART14; no external source."""
from pathlib import Path
import numpy as np
from PIL import Image
root=Path(__file__).resolve().parents[2];p=root/'Game/Assets/TaskForce/Art/TFART14/Textures';n=512
y,x=np.mgrid[0:n,0:n]/n;rng=np.random.default_rng(140)
weave=np.sin(2*np.pi*(x*118+y*6))*np.sin(2*np.pi*(y*108-x*5))
grain=rng.normal(0,.035,(n,n));wrinkle=.5*np.sin(2*np.pi*(x*4+y*6)+1.1*np.sin(2*np.pi*y*2))+.25*np.cos(2*np.pi*(x*8-y*3))
for role,tint,amp in [('Olive',(79,86,65),.16),('OlivePants',(67,73,52),.17),('Slate',(75,89,92),.15),('SlatePants',(59,70,77),.16),('Webbing',(48,52,43),.08),('Helmet',(61,68,53),.14),('Boot',(30,35,33),.05),('Glove',(40,44,40),.07),('Hood',(32,37,35),.07)]:
 shade=.98+amp*wrinkle+.035*weave+grain
 a=np.clip(np.array(tint)[None,None,:]*shade[:,:,None],0,255).astype('uint8')
 Image.fromarray(a,'RGB').save(p/(role+'_Albedo.png'))
 height=.16*weave+.46*wrinkle+.04*grain
 dy,dx=np.gradient(height);norm=np.stack([-dx*1.4,-dy*1.4,np.ones_like(dx)],axis=-1);norm/=np.linalg.norm(norm,axis=-1)[...,None]
 Image.fromarray(np.uint8((norm*.5+.5)*255),'RGB').save(p/(role+'_Normal.png'))
