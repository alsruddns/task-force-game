"""Original UV-aware cosmetic cloth maps for existing Claire-based material slots.
No rig, geometry, body, face, garment weights, or role-color changes.
"""
from pathlib import Path
import numpy as np
from PIL import Image

N=1024
Y,X=np.mgrid[0:N,0:N]/N
src=Path('Game/Assets/TaskForce/Art/TFART25/Textures')
dst=Path('Game/Assets/TaskForce/Art/TFART60/Textures')

def gauss(d,s): return np.exp(-0.5*(d/s)**2)
def seamdist(x,c): return (x-c+.5)%1-.5

def fold(u0,v0,arc,span,width,amplitude,phase):
    u=seamdist(X,u0)
    curve=v0+arc*np.sin(2*np.pi*(u+phase))+.018*np.sin(4*np.pi*(u+phase))
    d=Y-curve
    envelope=gauss(u,span)
    # Gentle fabric ridge beside a shaded compressed valley; finite width and tapered ends.
    return amplitude*envelope*(gauss(d,width)-.58*gauss(d-width*1.65,width*1.20))

def build(role,fold_params):
    base=np.asarray(Image.open(src/f'Art25_{role}_Albedo.png').convert('RGB'),dtype=np.float64)/255
    oldn=np.asarray(Image.open(src/f'Art25_{role}_Normal.png').convert('RGB'),dtype=np.float64)/255*2-1
    folds=sum(fold(*p) for p in fold_params)
    # Subtle flat textile variation retained from original. Broad crease highlight/shadow only,
    # decoratively baked into color in addition to tangent normals for high RTS readability.
    tex=base*1.18*(1+np.clip(folds*.88,-.36,.48))[:,:,None]
    # Small yarn crosshatch at the UV scale; no separate silhouette or seam geometry.
    yarn=.012*np.sin(2*np.pi*X*152)*np.sin(2*np.pi*Y*128)
    h=folds*.48+yarn
    dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*0.5
    dy=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*0.5
    detail=np.dstack((-dx*21,dy*21,np.ones_like(h)))
    # Preserve the existing original fine cloth normal detail while adding mild directional relief.
    n=np.dstack((oldn[:,:,0]*.62+detail[:,:,0],oldn[:,:,1]*.62+detail[:,:,1],np.maximum(.5,oldn[:,:,2])))
    n/=np.linalg.norm(n,axis=2,keepdims=True)
    Image.fromarray(np.rint(np.clip(tex,0,1)*255).astype(np.uint8)).save(dst/f'{role}_Albedo.png')
    Image.fromarray(np.rint((n*.5+.5)*255).astype(np.uint8)).save(dst/f'{role}_Normal.png')

# The pre-existing pattern UV has circumferential U and longitudinal V, shared by
# the torso/sleeves and each trouser leg. Tapered curves avoid a hard repeating stripe.
build('Jacket',[
    (.20,.15,.025,.15,.022,.44,.17),(.70,.21,-.034,.14,.021,.36,.31),
    (.39,.46,.047,.15,.025,.45,.10),(.91,.49,-.035,.19,.020,.39,.43),
    (.17,.72,-.036,.13,.021,.31,.25),(.65,.79,.028,.14,.018,.37,.17),
])
build('Trousers',[
    (.28,.12,.019,.16,.022,.42,.14),(.77,.17,-.018,.12,.017,.42,.29),
    (.17,.43,.043,.14,.024,.47,.22),(.66,.50,-.034,.17,.020,.48,.12),
    (.27,.63,-.038,.14,.024,.34,.46),(.83,.78,.026,.13,.018,.28,.18),
])

# Original softer inset fabric and discrete decorative thread detail on the existing
# panel UV islands. This removes the overly obvious synthetic checker without changing color identity.
base=np.asarray(Image.open(src/'Art25_Panel_Albedo.png').convert('RGB'),dtype=np.float64)/255
color=base.mean(axis=(0,1))
distance=np.minimum(np.minimum(X,1-X),np.minimum(Y,1-Y))
thread=gauss(distance-.046,.006)
along=np.where(np.minimum(X,1-X)<np.minimum(Y,1-Y),Y,X)
stitch=thread*(.25+.75*(np.cos(2*np.pi*along*44)>.1))
edge=gauss(distance-.016,.012)
weave=np.sin(2*np.pi*X*92)*np.sin(2*np.pi*Y*113)
flow=.07*np.sin(2*np.pi*(X+Y*1.4))+.04*np.cos(2*np.pi*(Y*2-X))
shade=1.07+flow+.045*weave-.16*edge+.43*stitch
tex=np.clip(color[None,None,:]*shade[:,:,None],0,1)
h=.07*stitch-.035*edge+.012*weave
x=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*.5
y=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*.5
n=np.dstack((-x*14,y*14,np.ones_like(h)));n/=np.linalg.norm(n,axis=2,keepdims=True)
Image.fromarray(np.rint(tex*255).astype(np.uint8)).save(dst/'Panel_Albedo.png')
Image.fromarray(np.rint((n*.5+.5)*255).astype(np.uint8)).save(dst/'Panel_Normal.png')
