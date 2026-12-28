"""Original weathered paint, opaque glass and wooden grain for fictional civilian scenery."""
from pathlib import Path
from PIL import Image
import numpy as np
r=Path(__file__).resolve().parents[2]/'Game/Assets/TaskForce/Art/TFART53/Textures'
def noise(n,c,seed):
 q=np.random.default_rng(seed).random((c,c));y,x=np.mgrid[:n,:n]*c/n;i=x.astype(int);j=y.astype(int);u=x-i;v=y-j;u=u*u*(3-2*u);v=v*v*(3-2*v)
 return (q[j%c,i%c]*(1-u)+q[j%c,(i+1)%c]*u)*(1-v)+(q[(j+1)%c,i%c]*(1-u)+q[(j+1)%c,(i+1)%c]*u)*v
def save(name,a):Image.fromarray(np.uint8(np.clip(a,0,1)*255+.5)).save(r/(name+'.png'))
def normal(h,f):
 dx=(np.roll(h,-1,1)-np.roll(h,1,1))*.5;dy=(np.roll(h,-1,0)-np.roll(h,1,0))*.5
 n=np.stack([-dx*f,-dy*f,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=2)[...,None];return n*.5+.5
n=1024;y,x=np.mgrid[:n,:n]/n;rng=np.random.default_rng(53)
macro=noise(n,4,51)*.5+noise(n,17,53)*.28+noise(n,63,25)*.22
dust=np.clip((y-.65)*1.7,0,.58)*(.4+.6*noise(n,21,8))
flecks=np.clip((noise(n,95,105)-.88)*7,0,.4)*noise(n,14,18)
shade=np.clip(.89+(macro-.5)*.4-.30*dust+.02*rng.normal(0,1,(n,n)),.58,1.18)
paint=shade[...,None]*np.array([.75,.69,.48])+flecks[...,None]*np.array([-.16,-.18,-.10]);save('VanPaint_Albedo',paint)
save('VanPaint_Normal',normal(noise(n,81,5)*.08+macro*.06+flecks*.16,8))
# Neutral gradient and a broad original sky reflection painted on an opaque surface; not an actual reflective simulation.
n=512;y,x=np.mgrid[:n,:n]/n
v=.055+.05*(1-y)+.075*np.exp(-((y-.35+.24*x)/.13)**2)+.018*noise(n,8,203)
glass=v[...,None]*np.array([.61,.86,1.0])+np.array([.018,.027,.032]);glass+=np.exp(-((y-.16+.10*x)/.05)**2)[...,None]*np.array([.09,.112,.12])
save('VanGlass_Albedo',glass)
# Warm grey wooden planks with anisotropic grain, knots suggested by original analytic curves.
n=512;y,x=np.mgrid[:n,:n]/n
distort=noise(n,13,34)*.035+.015*np.sin(y*14*np.pi)
grain=.50+.13*np.sin((x+distort)*80*np.pi)+.07*np.sin((x+distort)*143*np.pi)+.1*noise(n,39,322)
knots=np.exp(-(((x-.37)/.055)**2+((y-.62)/.13)**2))+.55*np.exp(-(((x-.81)/.038)**2+((y-.22)/.09)**2))
tone=np.clip(.83+.31*(grain-.5)-.22*knots+.12*(noise(n,7,83)-.5),.53,1.1)
save('Wood_Albedo',tone[...,None]*np.array([.63,.48,.32]));save('Wood_Normal',normal(grain*.16+knots*.14,10))
