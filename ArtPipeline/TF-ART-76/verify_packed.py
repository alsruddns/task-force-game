from pathlib import Path
import bpy,sys,numpy as np,json
root=Path(sys.argv[sys.argv.index('--')+1]);src=root/'ArtPipeline/TF-ART-75/Hollow_Runner_Surface75.blend';dst=root/'ArtPipeline/TF-ART-76/Hollow_Runner_Surface76.blend'
def samples(p):
 bpy.ops.wm.open_mainfile(filepath=str(p));return {im.name:np.array(im.pixels[:],np.float32).reshape(256,256,4)[:,:,:3] for im in bpy.data.images if im.name.startswith('Study75_')}
a=samples(src);b=samples(dst);factors={'cloth':(1.22,1.40,1.47),'pants':(1.24,1.34,1.44),'trim':(1.10,1.18,1.25),'skin':(1.0,1.04,1.06),'eye':(1,1,1),'fold':(1.0,1.02,1.04)}
assert a.keys()==b.keys();err=0
for n,v in a.items():
 _,key,kind=n.split('_');expected=v if kind=='Normal' else np.clip(v*np.array(factors[key]),0,.44)
 err=max(err,float(np.max(np.abs(b[n]-expected))))
assert err<.005,err
(root/'Docs/Art/TFART76/packed_reopen.json').write_text(json.dumps({'maps':len(a),'maxPixelError':err,'normalUnchanged':all(np.array_equal(a[n],b[n]) for n in a if n.endswith('_Normal'))},indent=2));print('ART76 PACKED REOPEN PASS',err)
