"""Pack original Hound dual matte render pairs, two ordinary pose samples at eight views."""
from PIL import Image
import numpy as np
from pathlib import Path
import hashlib,json
root=Path(__file__).resolve().parents[2]
d=root/'TestResults/art49-mattes'
atlas=Image.new('RGBA',(512,512),(0,0,0,0))
def lin(a):return np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4)
def srgb(a):return np.where(a<=.0031308,12.92*a,1.055*np.maximum(a,0)**(1/2.4)-.055)
cells=[]
for f in range(2):
    for i in range(8):
        b,w=[lin(np.asarray(Image.open(d/f'{f}_{i}_{bg}.png').convert('RGB'),dtype=np.float32)/255) for bg in ('black','white')]
        a=np.clip(1-np.median(w-b,axis=2),0,1);a[a<.025]=0
        rgb=np.clip(srgb(np.clip(b/np.maximum(a[:,:,None],.001),0,1)),0,1)
        img=Image.fromarray(np.uint8(np.clip(np.dstack([rgb,a])*255+.5,0,255)),'RGBA').resize((96,96),Image.Resampling.LANCZOS)
        j=f*8+i
        atlas.paste(img,(j%4*128+16,j//4*128+16))
        bounds=img.getchannel('A').point(lambda v:255 if v>=77 else 0).getbbox()
        assert bounds and bounds[0]>0 and bounds[1]>0 and bounds[2]<96 and bounds[3]<96,(f,i,bounds)
        cells.append({'frame':f,'direction':i,'bounds':bounds,'sha256':hashlib.sha256(img.tobytes()).hexdigest()})
assert len(set(c['sha256'] for c in cells))==16
atlas.save(root/'Game/Assets/TaskForce/Art/TFART49/HoundImpostor.png')
(root/'Docs/Art/TFART49/atlas_validation.json').write_text(json.dumps({'size':[512,512],'cells':cells},indent=2))
