"""Recover original silhouettes from two Unity matte renders. No generated external art."""
from PIL import Image
import numpy as np
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
d=ROOT/"TestResults/art48-mattes"
atlas=Image.new("RGBA",(512,256),(0,0,0,0))
for i in range(8):
    black=np.asarray(Image.open(d/f"{i}_black.png").convert("RGB"),dtype=np.float32)/255
    white=np.asarray(Image.open(d/f"{i}_white.png").convert("RGB"),dtype=np.float32)/255
    # Colors captured in sRGB. Recover matte in display-linear space, then convert straight RGB to sRGB.
    def lin(a):return np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4)
    def srgb(a):return np.where(a<=.0031308,12.92*a,1.055*np.maximum(a,0)**(1/2.4)-.055)
    b,w=lin(black),lin(white)
    alpha=np.clip(1-np.median(w-b,axis=2),0,1)
    alpha[alpha<.025]=0
    rgb=np.clip(srgb(np.clip(b/np.maximum(alpha[:,:,None],.001),0,1)),0,1)
    rgba=np.uint8(np.clip(np.dstack([rgb,alpha])*255+.5,0,255))
    img=Image.fromarray(rgba,"RGBA").resize((96,96),Image.Resampling.LANCZOS)
    atlas.paste(img,(i%4*128+16,i//4*128+16))
atlas.save(ROOT/"Game/Assets/TaskForce/Art/TFART48/RunnerImpostor.png")
