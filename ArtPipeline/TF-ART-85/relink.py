"""ART85: restore exact original FBX material graphs using authorized original PNG bytes."""
import bpy,sys,json,hashlib,zipfile
from pathlib import Path
from mathutils import Vector
cf,ef,src,archive,out=map(Path,sys.argv[sys.argv.index('--')+1:])
out.mkdir(parents=True,exist_ok=True);td=out/'textures';td.mkdir(exist_ok=True)
expected=['Art22_JacketBaked','Complexion','Complexion.001','Iris_Dark','Iris_Dark.001','Pupil_Dark','Pupil_Dark.001','Tailored_Boot','Tailored_Boot.001','Tailored_Jacket','Tailored_Jacket.001','Tailored_Trousers','Tailored_Trousers.001']
with zipfile.ZipFile(archive) as z:
 manifest=json.loads(z.read('texture_manifest.json'));assert len(manifest)==15
 for record in manifest:
  n=record['name'];assert Path(n).name==n and n.endswith('.png')
  data=z.read(n);assert len(data)==record['bytes'] and hashlib.sha256(data).hexdigest()==record['sha256']
  (td/n).write_bytes(data)
by_name={x['name']:x for x in manifest}
bpy.ops.wm.read_factory_settings(use_empty=True)
for file in (cf,ef):bpy.ops.import_scene.fbx(filepath=str(file),use_anim=False)
original={n:bpy.data.materials[n] for n in expected}
def signature(m):
 return {'nodes':sorted((n.name,n.type) for n in m.node_tree.nodes),'links':sorted((l.from_node.name,l.from_socket.name,l.to_node.name,l.to_socket.name) for l in m.node_tree.links)}
orig_sig={n:signature(m) for n,m in original.items()}
matched=[];missing=[];cache={}
for n,m in original.items():
 for node in m.node_tree.nodes:
  if node.type!='TEX_IMAGE':continue
  old=node.image
  if old is None:
   missing.append({'material':n,'node':node.name,'reason':'no original image'});continue
  name=Path(old.filepath.replace('\\','/')).name
  if name not in by_name:
   missing.append({'material':n,'node':node.name,'reference':name});continue
  cs=old.colorspace_settings.name;key=(name,cs)
  if key not in cache:
   im=bpy.data.images.load(str((td/name).resolve()),check_existing=False)
   im.colorspace_settings.name=cs;im.alpha_mode=old.alpha_mode
   assert im.size[0]>0 and im.size[1]>0
   im.pack()
   assert im.packed_file and hashlib.sha256(im.packed_file.data).hexdigest()==by_name[name]['sha256']
   im.filepath='//OriginalTextures/'+name
   cache[key]=im
  node.image=cache[key]
  matched.append({'material':n,'node':node.name,'reference':name,'colorspace':cs,'size':list(node.image.size),'sha256':by_name[name]['sha256']})
 assert orig_sig[n]==signature(m)
assert not missing,missing
assert set(x['reference'] for x in matched)==set(by_name)
library=out/'exact_material_library.blend'
bpy.data.libraries.write(str(library),set(original.values()),fake_user=True,compress=True)
# Open the actual ART84 source and replace exactly the known fallback slots.
bpy.ops.wm.open_mainfile(filepath=str(src));s=bpy.context.scene
rigs=[o for o in s.objects if o.type=='ARMATURE'];assert len(rigs)==2
mesh=[o for o in s.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object in rigs for m in o.modifiers)]
def pose_digest():
 result=[]
 for f in (1,25,59,81,109,125,141):
  s.frame_set(f);bpy.context.view_layer.update()
  for r in sorted(rigs,key=lambda o:o.name):
   result.append([f,r.name,[[round(v,7) for row in r.matrix_world for v in row]],[(b.name,[round(v,7) for row in b.matrix for v in row]) for b in r.pose.bones]])
  for o in sorted([bpy.data.objects['Abstract closed support pouch']]+[o for o in s.objects if o.name.startswith('Brief gold confirmation')],key=lambda x:x.name):
   result.append([f,o.name,[round(v,7) for row in o.matrix_world for v in row]])
 return hashlib.sha256(json.dumps(result,separators=(',',':')).encode()).hexdigest()
def mesh_digest():
 info=[]
 for ob in sorted(mesh,key=lambda o:o.name):
  info.append((ob.name,len(ob.data.vertices),len(ob.data.polygons),[(round(v.co.x,7),round(v.co.y,7),round(v.co.z,7)) for v in ob.data.vertices]))
 return hashlib.sha256(json.dumps(info,separators=(',',':')).encode()).hexdigest()
before_pose=pose_digest();before_mesh=mesh_digest()
old={n:bpy.data.materials[n] for n in expected}
# Rename old fallback material datablocks before append; original names then restore without collision.
for n,m in old.items():m.name='ART84_Fallback_'+n
names=tuple(expected)
with bpy.data.libraries.load(str(library),link=False) as (a,b):b.materials=list(names)
new={n:m for n,m in zip(names,b.materials)};assert all(new.values())
replaced=[]
for ob in mesh:
 for i,slot in enumerate(ob.material_slots):
  n=next((n for n,m in old.items() if slot.material==m),None)
  if n:
   slot.material=new[n];replaced.append({'mesh':ob.name,'slot':i,'material':n})
assert set(x['material'] for x in replaced)==set(expected)
for n,m in new.items():assert signature(m)==orig_sig[n]
assert pose_digest()==before_pose and mesh_digest()==before_mesh
for m in old.values():
 if m.users==0:bpy.data.materials.remove(m)
s.frame_set(125)
candidate=out/'ART85_ExactMaterial_Portable.blend'
bpy.ops.wm.save_as_mainfile(filepath=str(candidate),compress=True)
# Reopen and verify only actual active image-node references, packed bytes and unchanged pose.
bpy.ops.wm.open_mainfile(filepath=str(candidate));s=bpy.context.scene;rigs=[o for o in s.objects if o.type=='ARMATURE'];mesh=[o for o in s.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object in rigs for m in o.modifiers)]
assert pose_digest()==before_pose and mesh_digest()==before_mesh
packed=[]
active=set(slot.material for o in mesh for slot in o.material_slots if slot.material)
for m in active:
 if not m.node_tree:continue
 for node in m.node_tree.nodes:
  if node.type!='TEX_IMAGE':continue
  im=node.image;assert im and im.packed_file and im.size[0]>0
  name=Path(im.filepath).name;assert name in by_name
  h=hashlib.sha256(im.packed_file.data).hexdigest();assert h==by_name[name]['sha256']
  packed.append({'material':m.name,'node':node.name,'name':name,'sha256':h,'size':list(im.size)})
assert len(packed)==len(matched) and set(x['name'] for x in packed)==set(by_name)
assert len(rigs)==2 and all(len(r.pose.bones)==53 for r in rigs)
# Two matched frames only, same camera/resolution and unchanged pose/lighting.
cam=s.camera;center=Vector((0,.07,.63))
for view,f in [('RTS',126),('Near',125)]:
 vec=Vector((-.66,-1.4,1.55) if view=='RTS' else (-.38,-1.8,.64)).normalized()
 cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.48 if view=='RTS' else 3.28
 s.frame_set(f);s.render.filepath=str(out/f'{view}_{f:03d}.png');bpy.ops.render.render(write_still=True)
report={'status':'PASS: EXACT ORIGINAL FBX GRAPH AND PACKED TEXTURE PORTABILITY; UNITY NOT VERIFIED','source_hashes':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (cf,ef,src)},'manifest':manifest,'matched_nodes':matched,'missing':missing,'matched_materials':expected,'replaced_slots':replaced,'packed_active_nodes':packed,'pose_sha256_before_after':before_pose,'geometry_sha256_before_after':before_mesh,'rig_count':2,'bones_each':53,'render_count':2,'render_device':'CPU','render_threads':s.render.threads,'blender':bpy.app.version_string}
(out/'checks.json').write_text(json.dumps(report,indent=2));print('ART85 PASS',len(expected),len(matched),len(replaced),len(packed),flush=True)
