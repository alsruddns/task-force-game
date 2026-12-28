"""Rest coordinates only, fully clothed source; bone span and approximate torso section extents."""
import bpy,sys,json,math
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);result=[]
for label,path in [('Ethan18','ArtPipeline/TF-ART-18/MPFB_Ethan_Fitted.blend'),('Ethan20','ArtPipeline/TF-ART-20/MPFB_Ethan_Fitted.blend'),('Claire19','ArtPipeline/TF-ART-19/MPFB_Claire_Fitted.blend')]:
 bpy.ops.wm.open_mainfile(filepath=str(root/path));r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');m=bpy.data.objects['Base_MpfbClothedBody'];names={g.index:g.name for g in m.vertex_groups}
 def dom(v):return names[max(v.groups,key=lambda g:g.weight).group] if len(v.groups) else ''
 def cross(z,band,groups):
  vs=[v.co for v in m.data.vertices if abs(v.co.z-z)<band and dom(v).startswith(groups)]
  if not vs:return None
  return {'width':max(v.x for v in vs)-min(v.x for v in vs),'depth':max(v.y for v in vs)-min(v.y for v in vs),'centerZ':z,'vertices':len(vs)}
 b=r.data.bones;pel=b['pelvis'].head_local.z;neck=b['neck_01'].head_local.z
 q={'label':label,'shoulderJointSpan':(b['upperarm_l'].head_local-b['upperarm_r'].head_local).length,'hipJointSpan':(b['thigh_l'].head_local-b['thigh_r'].head_local).length,'neckHeight':neck,'shoulderHipJointRatio':(b['upperarm_l'].head_local-b['upperarm_r'].head_local).length/(b['thigh_l'].head_local-b['thigh_r'].head_local).length,'chest':cross(b['spine_03'].head_local.z+.075,.045,('spine','clavicle')),'waist':cross(pel+.10,.045,('spine','pelvis')),'hip':cross(pel-.05,.04,('pelvis','thigh')),'neck':cross(neck+.035,.035,('neck','head'))}
 result.append(q)
(root/'Docs/Art/TFART20/proportion_metrics.json').write_text(json.dumps(result,indent=2));print('PROPORTIONS',result)
