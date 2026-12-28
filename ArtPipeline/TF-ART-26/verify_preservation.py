import bpy,sys,json,numpy as np
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);res=[]
def read(file):
 bpy.ops.wm.open_mainfile(filepath=str(file));scene=bpy.context.scene;rig=next(o for o in scene.objects if o.type=='ARMATURE')
 rest={b.name:np.array(b.matrix_local) for b in rig.data.bones}
 fixed={o.name:np.array([v.co[:] for v in o.data.vertices]) for o in scene.objects if o.type=='MESH' and not any(k in o.name for k in ('Face_Hood','Face_Goggles','Helmet','HighDetail_'))}
 poses={}
 for a in bpy.data.actions:
  rig.animation_data.action=a
  for t in (0,.25,.5,.75,1):
   scene.frame_set(round(a.frame_range[0]+t*(a.frame_range[1]-a.frame_range[0])));bpy.context.view_layer.update()
   poses[(a.name,t)]={b.name:np.array(b.matrix) for b in rig.pose.bones}
 return rest,fixed,poses
for who,rel in [('Ethan','TF-ART-22/Ethan_HighToLow_Cloth.blend'),('Claire','TF-ART-25/Claire_OriginalMedicalOutfit.blend')]:
 a,p,q=read(root/'ArtPipeline'/rel);b,r,s=read(root/'ArtPipeline/TF-ART-26'/(who+'_OriginalCosmetics.blend'))
 result={'character':who,'bones':len(a),'fixedMeshCount':len(p),'fixedVertexCount':sum(len(v) for v in p.values()),'fixedMeshMaxCoordinateDelta':max(float(abs(v-r[k]).max()) for k,v in p.items()),'restBoneMaxDelta':max(float(abs(v-b[k]).max()) for k,v in a.items()),'poseSamples':len(q),'poseMaxDelta':max(float(abs(q[k][n]-s[k][n]).max()) for k in q for n in q[k])}
 assert max(result['fixedMeshMaxCoordinateDelta'],result['restBoneMaxDelta'],result['poseMaxDelta'])<1e-6,result
 res.append(result)
(root/'Docs/Art/TFART26/preservation.json').write_text(json.dumps(res,indent=2));print('TFART26_SOURCE_EXACT_PASS',res)
