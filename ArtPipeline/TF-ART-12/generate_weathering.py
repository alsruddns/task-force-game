"""Deterministic original weathering over already licensed CC0 local albedo images.
No external retrieval. 3x3 source image tiles retain fine detail inside wider macro variation.
"""
from pathlib import Path
from PIL import Image
import numpy as np, json
root=Path(__file__).resolve().parents[2]
src=root/'Game/Assets/TaskForce/Art/TFART06/Textures'
dst=root/'Game/Assets/TaskForce/Art/TFART12/Textures'
N=1024
y,x=np.mgrid[0:N,0:N]/N
rng=np.random.default_rng(1201)
def noise(seed, freqs):
    rr=np.random.default_rng(seed);a=np.zeros((N,N))
    for f in freqs:
        for _ in range(4):
            k=int(rr.integers(1,f+1));l=int(rr.integers(1,f+1))
            a+=np.sin(2*np.pi*(k*x+l*y)+rr.uniform(0,2*np.pi))/(f**.65)
    return (a-a.min())/(a.max()-a.min())
def periodic_dist(cx,cy,rx,ry):
    dx=np.minimum(abs(x-cx),1-abs(x-cx))/rx;dy=np.minimum(abs(y-cy),1-abs(y-cy))/ry
    return np.exp(-(dx*dx+dy*dy)*2)
roles={
    "Asphalt":("FineAsphalt",.29,.48,[.96,.97,.98]),
    "Pavement":("Pavement",.35,.56,[1.02,.99,.94]),
    "Wall":("WeatheredWall",.36,.60,[.99,.98,.95]),
    "Ground":("Ground",.50,.70,[.94,1.02,.83]),
    "Roof":("Roof",.28,.52,[1,.97,.93]),
}
report={}
for idx,(role,(name,amount,stain,tone)) in enumerate(roles.items()):
    source=src/(name+"_Albedo.jpg")
    im=np.asarray(Image.open(source).convert("RGB").resize((342,342),Image.Resampling.LANCZOS)).astype(np.float32)/255
    # wrap by 3 repeats, preserve local texture scale and generate bigger non-uniform repeat.
    a=np.tile(im,(3,3,1))[:N,:N]
    broad=noise(33+idx,[2,4,9]);fine=noise(31+idx,[16,32])
    mod=1+amount*(broad-.5)+.07*(fine-.5)
    mask=np.zeros((N,N))
    for i in range(9):
        cx,cy=rng.uniform(0,1,2);rx,ry=rng.uniform(.035,.15),rng.uniform(.045,.20)
        if role=="Wall":rx*=.46;ry*=1.7 # rain streaks, subdued vertical variation
        mask=np.maximum(mask,periodic_dist(cx,cy,rx,ry)*(0.45+.55*fine))
    mod*=1-mask*stain*.57
    if role=="Ground":
        mud=np.clip((broad-.54)*2.5,0,1)
        # subtle dry grass / earth pattern without painting artificial black stains
        a=a*(1-mud[:,:,None]*.36)+np.array([.37,.32,.24])*mud[:,:,None]*.36
    elif role=="Pavement":
        # softened paver patch variation on a macro grid, not repeating a single concrete color
        blocks=np.floor(x*9)+np.floor(y*9)*9
        values=rng.uniform(.90,1.08,81);mod*=values[np.clip(blocks.astype(int),0,80)]
    a=np.clip(a*mod[:,:,None]*np.array(tone),0,1)
    path=dst/(role+"_Weathered.jpg");Image.fromarray(np.uint8(a*255+.5),'RGB').save(path,quality=91,subsampling=0)
    report[role]={"local_source":str(source.relative_to(root)).replace("\\","/"),"output":str(path.relative_to(root)).replace("\\","/"),"resolution":[N,N],"derived_from":"existing CC0 photograph; original deterministic macro weathering and color variation","texture_scale":1/3}
(root/'Docs/Art/TFART12/weathering_provenance.json').write_text(json.dumps(report,indent=2))
