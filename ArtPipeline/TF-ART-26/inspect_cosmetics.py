import bpy,sys,json,numpy as np
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);out={}
for name,file in [('Ethan','TF-ART-22/Ethan_HighToLow_Cloth.blend'),('Claire','TF-ART-25/Claire_OriginalMedicalOutfit.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline'/file))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
 stuff=[]
 for o in bpy.context.scene.objects:
  if o.type!='MESH' or not any(s in o.name for s in ['Face_','Helmet','FittedBoot','Pupil','Iris','MpfbClothedBody','HoodNeck']):continue
  v=np.array([tuple(x.co) for x in o.data.vertices])
  stuff.append({'name':o.name,'verts':len(v),'min':v.min(0).tolist(),'max':v.max(0).tolist(),'materials':[m.name if m else '' for m in o.data.materials],'groups':[g.name for g in o.vertex_groups if any(vg.group==g.index for ve in o.data.vertices for vg in ve.groups)][:15]})
 out[name]={'parts':stuff,'head':list(rig.data.bones['head'].head_local),'headTail':list(rig.data.bones['head'].tail_local),'foot':list(rig.data.bones['foot_l'].head_local)}
(root/'Docs/Art/TFART26/old_cosmetics.json').write_text(json.dumps(out,indent=2))
