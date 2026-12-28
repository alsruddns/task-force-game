"""Original seamless, low-contrast urban surfaces; no external source photographs."""
from pathlib import Path
import numpy as np
from PIL import Image

N = 512
rng = np.random.default_rng(59017)
Y, X = np.mgrid[0:N, 0:N].astype(np.float64) / N
OUT = Path('Game/Assets/TaskForce/Art/TFART59/Textures')

def field(freqs):
    out = np.zeros((N,N))
    for k, amp in freqs:
        for _ in range(4):
            a,b = rng.integers(1,k+1,size=2)
            phase = rng.uniform(0,2*np.pi)
            out += amp/4*np.cos(2*np.pi*(a*X+b*Y)+phase)
    return out

def grain():
    g=rng.normal(0,1,(N,N))
    return (g+np.roll(g,1,0)+np.roll(g,1,1)+np.roll(g,(1,1),(0,1)))*0.25

def save(name,color,variation,height):
    rgb=np.asarray(color)[None,None,:]+variation[:,:,None]
    Image.fromarray(np.clip(np.rint(rgb),0,255).astype(np.uint8)).save(OUT/f'{name}_Albedo.png')
    dx=(np.roll(height,-1,axis=1)-np.roll(height,1,axis=1))*0.5
    dy=(np.roll(height,-1,axis=0)-np.roll(height,1,axis=0))*0.5
    n=np.dstack((-dx,dy,np.ones_like(dx)))
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    Image.fromarray(np.rint((n*0.5+0.5)*255).astype(np.uint8)).save(OUT/f'{name}_Normal.png')

# Asphalt: muted cool neutral with very quiet large-scale aggregate and fine pores.
coarse=field([(3,15),(8,11),(23,5)])
g=grain()
save('Road',(122,125,126),coarse+4.0*g,coarse*.012+g*.055)
# Concrete paving: offset, slightly varied slabs separated by thin shallow inset joints.
# The 12x12 staggered lattice wraps exactly on both axes. Color and relief are deliberately subtle.
row=np.floor(Y*12).astype(int)
col=np.floor(X*12+(row%2)*.5).astype(int)%12
fx=(X*12+(row%2)*.5)%1
fy=(Y*12)%1
edge=np.minimum(np.minimum(fx,1-fx),np.minimum(fy,1-fy))
joint=np.clip((.032-edge)/.032,0,1)
slab=rng.uniform(-7,7,(12,12))[row,col]
noise=field([(3,16),(12,9),(26,4)])
g=grain()
save('Paving',(155,151,143),noise+slab+3.0*g-14*joint,noise*.008+g*.03-joint*.16)
# Solid concrete: low-frequency damp/aggregate variation without a printed brick grid.
coarse=field([(3,14),(9,7),(20,3)])
g=grain()
save('Concrete',(143,146,144),coarse+2.8*g,coarse*.009+g*.045)
