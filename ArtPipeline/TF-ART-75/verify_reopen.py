from pathlib import Path
import bpy,sys,json,hashlib,numpy as np
root=Path(sys.argv[sys.argv.index('--')+1]);p=root/'ArtPipeline/TF-ART-75'
def geometry():
 result={}
 for o in bpy.context.scene.objects:
  if o.type=='MESH':
   m=o.data
   result[o.name]=[tuple(tuple(v.co)+tuple((g.group,g.weight) for g in v.groups) for v in m.vertices),tuple(tuple(x.vertices) for x in m.polygons),tuple(tuple(x.uv) for x in m.uv_layers.active.data),tuple(tuple(v) for v in o.matrix_world)]
  elif o.type=='ARMATURE':
   result[o.name]=[tuple((b.name,tuple(b.head_local),tuple(b.tail_local),tuple(tuple(v) for v in b.matrix_local)) for b in o.data.bones)]
 return result
summary=[]
for name in ('Hollow_Runner','Hive_Mother'):
 bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-74'/(name+'_Study74.blend')));bpy.context.scene.frame_set(1);bpy.context.view_layer.update();a=geometry()
 bpy.ops.wm.open_mainfile(filepath=str(p/(name+'_Surface75.blend')));bpy.context.scene.frame_set(1);bpy.context.view_layer.update();assert a==geometry()
 errors=[];n=0
 for im in bpy.data.images:
  if not im.name.startswith('Study75_'):continue
  assert im.packed_file and tuple(im.size)==(256,256)
  _,key,kind=im.name.split('_');src=np.load(p/(key+'_preview.npz'));expected=src['normal' if kind=='Normal' else 'color']
  actual=np.array(im.pixels[:],np.float32).reshape(256,256,4)[:,:,:3]
  # Blender image API returns normalized stored pixel values of byte buffers.
  error=float(np.max(np.abs(actual-expected)));errors.append(error);n+=1
  assert error<.012,(im.name,error)
 summary.append(dict(actor=name,exactGeometryUVSkinRig=True,packedImages=n,maxPixelDelta=max(errors)))
(root/'Docs/Art/TFART75/reopen_checks.json').write_text(json.dumps(summary,indent=2))
print('ART75 REOPEN PASS',summary)
