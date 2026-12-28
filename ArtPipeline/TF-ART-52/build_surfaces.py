"""Original architectural surface atlas for fictional clinic. Deterministic, no external imagery."""
from pathlib import Path
from PIL import Image
import numpy as np
root=Path(__file__).resolve().parents[2];dst=root/'Game/Assets/TaskForce/Art/TFART52/Textures';rng=np.random.default_rng(5201)
def noise(n,c,seed):
 r=np.random.default_rng(seed).random((c,c));y,x=np.mgrid[:n,:n]*c/n;i=x.astype(int);j=y.astype(int);u=x-i;v=y-j;u=u*u*(3-2*u);v=v*v*(3-2*v)
 return (r[j%c,i%c]*(1-u)+r[j%c,(i+1)%c]*u)*(1-v)+(r[(j+1)%c,i%c]*(1-u)+r[(j+1)%c,(i+1)%c]*u)*v
def save(name,a):
 Image.fromarray(np.uint8(np.clip(a,0,1)*255+.5)).save(dst/(name+'.png'))
def normal(h,scale):
 dy=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*.5;dx=(np.roll(h,-1,axis=1)-np.roll(h,1,axis=1))*.5
 n=np.stack([-dx*scale,-dy*scale,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1)[...,None];return n*.5+.5
n=1024;y,x=np.mgrid[:n,:n]/n
macro=noise(n,4,481)*.48+noise(n,10,622)*.28+noise(n,27,837)*.17+noise(n,79,918)*.07
vertical=noise(n,53,12)*.35+np.sin(x*19*np.pi+noise(n,7,781)*2.4)*.12
shadow=np.clip((macro-.52)*.7+vertical*.13,-.20,.24)
grain=rng.normal(0,.018,(n,n));damp=np.clip((y-.60)*2.1,0,.55)*(.45+.55*noise(n,13,501));drips=np.zeros_like(x);
for cx,top,length,width in [(0.18,.13,.48,.021),(.38,.36,.43,.014),(.62,.18,.64,.018),(.83,.24,.36,.026),(.91,.52,.39,.012)]: drips+=np.exp(-((x-cx-.006*np.sin(y*17))/width)**2)*np.clip((y-top)*14,0,1)*np.clip((top+length-y)*6,0,1)
shade=np.clip(.96+shadow+grain-.19*damp-.12*drips,.60,1.18)
color=shade[...,None]*np.array([.64,.63,.55])+np.stack([.017*(macro-.5),.008*(macro-.5),-.018*(macro-.5)],axis=-1)
save('Masonry_Albedo',color);save('Masonry_Normal',normal(noise(n,154,818)*.13+noise(n,44,144)*.18+macro*.20,12))
macro=noise(n,3,779)*.55+noise(n,11,555)*.3+noise(n,31,879)*.15
stripe=np.abs(((x*13+.5)%1)-.5);seam=np.exp(-(stripe/.041)**2)
oxid=np.clip((noise(n,8,97)-.54)*2.5,0,.55)*np.clip(noise(n,27,1111),0,1)
fine=noise(n,77,124)*.23+rng.normal(0,.013,(n,n));tone=np.clip(.91+(macro-.5)*.38+fine*.15-.052*seam,.65,1.24)
roof=tone[...,None]*np.array([.42,.47,.45])+oxid[...,None]*np.array([.17,.06,-.045])
save('Roof_Albedo',roof);save('Roof_Normal',normal(seam*.14+macro*.13+noise(n,81,17)*.025,15))
# Eight opaque cards; actual original shaded interior hints and sky bands. No reflection simulation.
w=128;yy,xx=np.mgrid[:w,:w]/(w-1);atlas=np.zeros((256,512,3),np.float32)
for i in range(8):
 inside=[(.19,.24,.25),(.27,.31,.29),(.24,.28,.32),(.31,.29,.23),(.18,.23,.25),(.24,.26,.26),(.29,.31,.28),(.22,.25,.28)][i]
 glass=np.ones((w,w,3),np.float32)*np.array(inside)
 sky=np.clip((.74-yy)*.32,0,.18)+.055*np.exp(-((yy-.29-xx*.19)/.09)**2)
 glass+=sky[...,None]*np.array([.38,.62,.75])
 if i in (1,3,6):
  side=(xx<.35+.06*np.sin(yy*3)) if i!=3 else (xx>.58-.04*np.sin(yy*4))
  folds=.04*np.sin(xx*37*np.pi)+.012*np.sin(xx*67*np.pi)
  curtain=np.array([.43,.41,.33])+(folds-.1*yy)[...,None]
  glass=np.where(side[...,None],curtain,glass)
 elif i in (2,5):
  blind=(yy<(.26 if i==2 else .42))
  folds=.027*np.sin(yy*78*np.pi);curtain=np.array([.40,.40,.35])+folds[...,None]
  glass=np.where(blind[...,None],curtain,glass)
 edge=np.minimum.reduce([xx,1-xx,yy,1-yy]);glass*=np.clip(.70+edge*8,0,1)[...,None]
 glass*=np.clip(1-(np.maximum(yy-.86,0))*.7,0,1)[...,None]
 glass+=rng.normal(0,.004,(w,w,1))
 inner=np.clip(glass[6:122,6:122],0,1);tile=np.pad(inner,((6,6),(6,6),(0,0)),mode='edge')
 atlas[(i//4)*128:(i//4+1)*128,(i%4)*128:(i%4+1)*128]=tile
save('Window_Atlas',atlas)
