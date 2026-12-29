from pathlib import Path
import bpy,sys,json
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);d=root/'Docs/Art/TFART74'
def sample(path,cut):
 bpy.ops.wm.open_mainfile(filepath=str(path))
 scene=bpy.context.scene;rig=next(o for o in scene.objects if o.type=='ARMATURE')
 lower={o.name:[v.index for v in o.data.vertices if v.co.z<cut] for o in scene.objects if o.type=='MESH'}
 lower={k:v for k,v in lower.items() if v}
 result={}
 # Current saved source clip only, same five source frames. No action/pose modifications.
 for f in (1,13,25,37,49):
  scene.frame_set(f);bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get()
  vv={}
  for name,ids in lower.items():
   o=bpy.data.objects[name].evaluated_get(dg);m=o.to_mesh()
   for i in ids:vv[(name,i)]=tuple(o.matrix_world@m.vertices[i].co)
   o.to_mesh_clear()
  result[f]=(vv,{b.name:tuple(tuple(v) for v in b.matrix) for b in rig.pose.bones})
 return result
summary=[]
for name,folder,cut in [('Hollow_Runner','TF-ART-16',.25),('Hive_Mother','TF-ART-27',.8)]:
 a=sample(root/'ArtPipeline'/folder/(name+'.blend'),cut);b=sample(root/'ArtPipeline/TF-ART-74'/(name+'_Study74.blend'),cut)
 md=0.0
 for f,(v,m) in a.items():
  assert m==b[f][1] and set(v)==set(b[f][0])
  md=max(md,max((Vector(p)-Vector(b[f][0][k])).length for k,p in v.items()))
 assert md<1e-6
 summary.append(dict(name=name,frames=list(a),lowerVertices=len(a[1][0]),maxLowerPosedDelta=md,boneMatricesExact=True))
(d/'source_pose_checks.json').write_text(json.dumps(summary,indent=2))
print('ART74 source clip poses PASS',summary)
