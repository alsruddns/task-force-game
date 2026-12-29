"""ART76 isolated FBX/texture export and one Runner surface correction.
No topology, bone, action, UV or source material asset overwrite.
"""
from pathlib import Path
import bpy,sys,json,numpy as np,hashlib
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-76';game=root/'Game/Assets/TaskForce/Art/TFART76'
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def snapshot():
 d={}
 for o in bpy.context.scene.objects:
  if o.type=='MESH':
   m=o.data;d[o.name]=[tuple((tuple(v.co),tuple((g.group,g.weight) for g in v.groups)) for v in m.vertices),tuple(tuple(p.vertices) for p in m.polygons),tuple(tuple(v.uv) for v in m.uv_layers.active.data)]
  elif o.type=='ARMATURE':d[o.name]=tuple((b.name,tuple(b.head_local),tuple(b.tail_local),tuple(tuple(m) for m in b.matrix_local)) for b in o.data.bones)
 return d
def linear_to_srgb(x):return np.where(x<=.0031308,x*12.92,1.055*np.maximum(x,0)**(1/2.4)-.055)
def export_png(name,arr,normal):
 # Pixel arrays are explicit byte values for Unity: sRGB albedo, linear normal.
 im=bpy.data.images.new('temp_'+name,width=256,height=256,alpha=False,float_buffer=False)
 im.colorspace_settings.name='Non-Color';rgba=np.concatenate([arr,np.ones((256,256,1))],axis=2).astype(np.float32)
 im.pixels.foreach_set(rgba.ravel());im.filepath_raw=str(game/'Textures'/(name+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
rows=[]
for name,stem in [('Hollow_Runner','Runner'),('Hive_Mother','Hive')]:
 path=root/'ArtPipeline/TF-ART-75'/(name+'_Surface75.blend');before=sha(path)
 bpy.ops.wm.open_mainfile(filepath=str(path));scene=bpy.context.scene;scene.frame_set(1);bpy.context.view_layer.update();a=snapshot()
 for im in list(bpy.data.images):
  if not im.name.startswith('Study75_'):continue
  _,key,kind=im.name.split('_');normal=kind=='Normal';arr=np.array(im.pixels[:],np.float32).reshape(256,256,4)[:,:,:3]
  export_png(stem+'75_'+key+'_'+kind,arr if normal else linear_to_srgb(arr),normal)
  if stem=='Runner' and not normal:
   # Day-gray contrast correction: clear blue-gray fabric rather than near-background gray.
   # Preserve visible human skin; broad color correction only, retain all authored pattern.
   factor={'cloth':(1.22,1.40,1.47),'pants':(1.24,1.34,1.44),'trim':(1.10,1.18,1.25),'skin':(1.0,1.04,1.06),'eye':(1,1,1),'fold':(1.0,1.02,1.04)}[key]
   corrected=np.clip(arr*np.array(factor,np.float32),0,.44)
   export_png('Runner76_'+key+'_Color',linear_to_srgb(corrected),False)
   im.pixels.foreach_set(np.concatenate([corrected,np.ones((256,256,1))],axis=2).astype(np.float32).ravel());im.pack()
 # Only correction stored on runner, original source file remains untouched.
 assert snapshot()==a
 if stem=='Runner':bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_Surface76.blend')),compress=True)
 bpy.ops.object.select_all(action='DESELECT')
 for o in scene.objects:
  if o.type in ('ARMATURE','MESH'):o.select_set(True)
 rig=next(o for o in scene.objects if o.type=='ARMATURE');bpy.context.view_layer.objects.active=rig
 bpy.ops.export_scene.fbx(filepath=str(game/'Models'/(stem+'_Study76.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
 assert sha(path)==before
 rows.append(dict(actor=stem,sourceSHA256=before,meshRigUVExact=True,bones=len(rig.data.bones),meshCount=sum(o.type=='MESH' for o in scene.objects),triangleCount=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in scene.objects if o.type=='MESH')))
(root/'Docs/Art/TFART76/export_checks.json').write_text(json.dumps(rows,indent=2));print('ART76 EXPORT PASS',rows)
