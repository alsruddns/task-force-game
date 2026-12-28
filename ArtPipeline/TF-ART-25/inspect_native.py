import bpy,sys,json,numpy as np
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1])
out={}
for name,stage in [('Claire',19),('Ethan',20)]:
 bpy.ops.wm.open_mainfile(filepath=str(root/f'ArtPipeline/TF-ART-{stage}/MPFB_{name}_Fitted.blend'))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
 body=bpy.data.objects['Base_MpfbClothedBody'];v=np.array([tuple(x.co) for x in body.data.vertices]);d=[max(x.groups,key=lambda g:g.weight).group if x.groups else -1 for x in body.data.vertices];names=[body.vertex_groups[i].name if i>=0 else '' for i in d]
 torso=np.array([x.startswith(('pelvis','spine','neck','clavicle')) for x in names])
 profile=[]
 for z in np.linspace(.88,1.49,21):
  c=v[torso&(abs(v[:,2]-z)<.035)]
  if len(c):profile.append([round(z,4),*(np.round([abs(c[:,0]).max(),-c[:,1].min(),c[:,1].max()],4).tolist())])
 out[name]={'bones':{b.name:{'head':list(b.head_local),'tail':list(b.tail_local)} for b in rig.data.bones if b.name in ['pelvis','spine_01','spine_02','spine_03','neck_01','head','upperarm_l','lowerarm_l','thigh_l','calf_l','foot_l']},'profile':profile,'parts':[(o.name,len(o.data.vertices)) for o in bpy.context.scene.objects if o.type=='MESH'],'bodyBounds':[v.min(0).tolist(),v.max(0).tolist()]}
(root/'Docs/Art/TFART25/native_dimensions.json').write_text(json.dumps(out,indent=2))
