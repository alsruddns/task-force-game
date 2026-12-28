"""Verify approved Claire bone rest transforms, preserved face/hand points and ordinary animation
samples on the old native source and new garment source. No anatomy/character edits."""
import bpy,sys,json,numpy as np
from pathlib import Path
from mathutils.kdtree import KDTree
root=Path(sys.argv[sys.argv.index('--')+1]);result={}
def read(file):
 bpy.ops.wm.open_mainfile(filepath=str(file));scene=bpy.context.scene
 rig=next(o for o in scene.objects if o.type=='ARMATURE')
 rest={b.name:np.array(b.matrix_local) for b in rig.data.bones}
 body=bpy.data.objects['Base_MpfbClothedBody'];points=[v.co.copy() for v in body.data.vertices]
 poses={}
 for a in bpy.data.actions:
  rig.animation_data.action=a
  for s in (.0,.25,.5,.75,1):
   frame=round(a.frame_range[0]+s*(a.frame_range[1]-a.frame_range[0]))
   scene.frame_set(frame);bpy.context.view_layer.update()
   poses[(a.name,s)]={b.name:np.array(b.matrix) for b in rig.pose.bones}
 return rest,points,poses
a,p,q=read(root/'ArtPipeline/TF-ART-19/MPFB_Claire_Fitted.blend')
b,r,s=read(root/'ArtPipeline/TF-ART-25/Claire_OriginalMedicalOutfit.blend')
kd=KDTree(len(p))
for i,v in enumerate(p):kd.insert(v,i)
kd.balance()
res={'restBoneCount':len(a),'restBoneMaxMatrixDelta':max(float(abs(a[k]-b[k]).max()) for k in a),'retainedHeadHandsCount':len(r),'maxRetainedPointDistance':max(kd.find(v)[2] for v in r),'poseSamples':len(q),'maxPoseMatrixDelta':max(float(abs(q[k][n]-s[k][n]).max()) for k in q for n in q[k]),'actions':sorted(set(k[0] for k in q))}
assert res['restBoneMaxMatrixDelta']<1e-6 and res['maxRetainedPointDistance']<1e-6 and res['maxPoseMatrixDelta']<1e-6,res
(root/'Docs/Art/TFART25/approved_body_preservation.json').write_text(json.dumps(res,indent=2));print('TFART25_NATIVE_PRESERVATION_PASS',res)
