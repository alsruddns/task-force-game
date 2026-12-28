"""Original macro-weathering overlays from previously licensed CC0 ART06 sources.
Produces correlated albedo, tangent normal and metallic/smoothness textures;
coordinates are a repeating 48m world tile for asphalt, 12m for pavement.
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
r=Path(__file__).resolve().parents[2]
src=r/'Game/Assets/TaskForce/Art/TFART06/Textures'
out=r/'Game/Assets/TaskForce/Art/TFART23/Textures'
N=2048
rng=np.random.default_rng(2315)
y,x=np.mgrid[:N,:N].astype(np.float32)/N
def noise(k):
    a=rng.uniform(0,255,(k,k)).astype('uint8')
    return np.array(Image.fromarray(a).resize((N,N),Image.Resampling.BICUBIC),dtype=np.float32)/255
def tiled(role,kind,count):
    arr=np.asarray(Image.open(src/f'{role}_{kind}.jpg').convert('RGB').resize((N//count,N//count),Image.Resampling.LANCZOS),dtype=np.float32)/255
    return np.tile(arr,(count,count,1))[:N,:N]
def write(name,role,count,variation,damage):
    col=tiled(role,'Albedo',count)
    normal=tiled(role,'Normal',count)
    rough=tiled(role,'Rough',count)[:,:,0]
    mult=1+variation
    col=(col*mult[:,:,None]*(1-damage[:,:,None]*.15))
    col=np.clip(col,0,1)
    # Broad height perturbation from damage masks; preserve scan normal microvariation.
    dy,dx=np.gradient(damage)
    normal[:,:,0]=np.clip(normal[:,:,0]+dx*.34,0,1);normal[:,:,1]=np.clip(normal[:,:,1]+dy*.34,0,1)
    smooth=np.clip(1-rough-.13*damage,.04,.48)
    mask=np.zeros((N,N,4),dtype='uint8');mask[:,:,3]=(smooth*255).astype('uint8');mask[:,:,1:3]=255
    Image.fromarray((col*255).astype('uint8')).save(out/f'{name}_Albedo.jpg',quality=93,subsampling=0)
    Image.fromarray((normal*255).astype('uint8')).save(out/f'{name}_Normal.png')
    Image.fromarray(mask).save(out/f'{name}_Mask.png')
macro=noise(8)*.64+noise(24)*.24+noise(80)*.12
damage=np.clip((macro-.48)*4,0,1)
# Broken irregular repair areas & branching cracks, softened edges, contrasting dark repairs.
im=Image.new('L',(N,N));d=ImageDraw.Draw(im)
for _ in range(36):
    cx,cy=rng.integers(20,N-20,2);w,h=rng.integers(18,70),rng.integers(8,26)
    d.polygon([(int(cx+np.cos(a)*w*rng.uniform(.75,1.2)),int(cy+np.sin(a)*h*rng.uniform(.75,1.2))) for a in np.arange(0,6.28,.7)],fill=int(rng.integers(35,100)))
for _ in range(100):
    px,py=rng.integers(0,N,2);pts=[(px,py)]
    for j in range(4):
        px+=int(rng.integers(-15,28));py+=int(rng.integers(-23,21));pts.append((px,py))
    d.line(pts,fill=int(rng.integers(65,130)),width=1)
patch=np.array(im.filter(ImageFilter.GaussianBlur(.75)),dtype=np.float32)/255
write('UrbanAsphalt','FineAsphalt',16,(macro-.5)*.50-patch*.23,np.maximum(damage*.38,patch))
macro2=noise(12)*.58+noise(48)*.30+noise(96)*.12
write('UrbanPaving','Pavement',8,(macro2-.5)*.62,np.clip((macro2-.44)*2,0,.62))
macro3=noise(8)*.4+noise(24)*.4+noise(64)*.2
streak=np.asarray(Image.fromarray(rng.integers(0,255,(6,128),dtype=np.uint8)).resize((N,N),Image.Resampling.BICUBIC),dtype=np.float32)/255
stain=np.clip((streak-.42)*2.3,0,.76)*np.clip((1-y)*1.7,0,1)
write('UrbanFacade','WeatheredWall',4,(macro3-.5)*.42-stain*.08,stain*.25)
# Brick cladding: original staggered masonry courses using CC0 concrete scan,
# nonuniform warm brick pigment, fine recessed mortar and height-derived normal.
rows=(y*28).astype(int);bx=(x*16+.5*(rows%2))%1;by=(y*28)%1
mortar=np.clip(np.minimum(np.minimum(bx,1-bx)*12,np.minimum(by,1-by)*16),0,1)
col=tiled('WeatheredWall','Albedo',8)
tone=noise(28)
pigment=np.stack([.54+tone*.22,.36+tone*.15,.27+tone*.10],axis=2)
col=np.clip(col*pigment*mortar[:,:,None]+np.array([.32,.29,.24])[None,None,:]*(1-mortar[:,:,None]),0,1)
norm=tiled('WeatheredWall','Normal',8);dy,dx=np.gradient(mortar);norm[:,:,0]=np.clip(norm[:,:,0]+dx*.65,0,1);norm[:,:,1]=np.clip(norm[:,:,1]+dy*.65,0,1)
mask=np.zeros((N,N,4),dtype='uint8');mask[:,:,1:3]=255;mask[:,:,3]=35
Image.fromarray((col*255).astype('uint8')).save(out/'UrbanBrick_Albedo.jpg',quality=93,subsampling=0)
Image.fromarray((norm*255).astype('uint8')).save(out/'UrbanBrick_Normal.png')
Image.fromarray(mask).save(out/'UrbanBrick_Mask.png')
print('Original urban PBR macro maps complete.')
