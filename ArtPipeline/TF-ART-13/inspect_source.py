import bpy,sys,json
from pathlib import Path
from mathutils import Vector
r=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.open_mainfile(filepath=str(r/'ArtPipeline/TF-ART-07/Rifleman_Ethan_Motion.blend'))
info=[]
for o in bpy.context.scene.objects:
 if o.type=='MESH':
  vs=[v.co for v in o.data.vertices]; p=sum(vs,Vector())/len(vs)
  info.append({'name':o.name,'verts':len(vs),'center':[round(x,3) for x in p],'bounds':[round(max(v[k] for v in vs)-min(v[k] for v in vs),3) for k in range(3)],'mats':[m.name for m in o.data.materials]})
print(json.dumps(info,indent=1));print('bones:',[b.name for b in next(o for o in bpy.context.scene.objects if o.type=='ARMATURE').data.bones])
