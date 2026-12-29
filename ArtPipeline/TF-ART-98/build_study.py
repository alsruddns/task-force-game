"""Original support-corner visual montage. Existing sources remain untouched."""
import bpy,sys,json,hashlib,math
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);root=d.parent;s=bpy.context.scene
sources={'ART86':root/'art86/ART86_SupportProps.blend','ART87':root/'art87/ART87_FieldSupport.blend','ART91':root/'art91/ART91_WeatheringCandidate.blend','ART96':root/'art96/ART96_TreeVariants_Candidate.blend','ART85':root/'art85/ART85_ExactMaterial_Portable.blend'}
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
groups={}
def append(key,source,names):
 c=bpy.data.collections.new('ART98 '+key);s.collection.children.link(c)
 with bpy.data.libraries.load(str(source),link=False) as (f,t):
  assert all(n in f.objects for n in names);t.objects=names
 for o in t.objects:
  c.objects.link(o);o.hide_render=False;o.hide_viewport=False;o.hide_set(False)
 groups[key]=t.objects
 return t.objects
def place(o,x,y,z,angle=0):
 o.location=(x,y,z);o.rotation_euler=(0,0,math.radians(angle))
# Keep original street swatch and its original decorative atlas.
props86=append('ART86 original support props',sources['ART86'],['TF_ART86_MedicalKit_Candidate','TF_ART86_SharedSupplyChest_Candidate','TF_ART86_FieldRestStation_Candidate'])
props87=append('ART87 original support props',sources['ART87'],['TF_ART87_AreaLamp_Candidate','TF_ART87_CampfireVisual_Candidate','TF_ART87_FieldAidStation_Candidate'])
for o,p in zip(props86,[(-.8,1.45,.105,-12),(-2.3,2.45,.105,3),(1.65,2.7,.105,90)]):place(o,*p)
for o,p in zip(props87,[(-3.4,.85,.105,0),(2.8,1.45,.105,0),(-.15,2.8,.105,5)]):place(o,*p)
trees=append('ART96 normal and reduced altered',sources['ART96'],['ART96_Normal_Bark','ART96_Normal_Leaves','ART96_Altered_Bark','ART96_Altered_Leaves'])
for o in trees[:2]:place(o,-3.8,5.55,0,18)
for o in trees[2:]:place(o,3.85,5.6,0,-21)
avatars=append('ART85 existing frozen visual scale figures',d/'FrozenAvatars.blend',['ART98_Standing_Claire'])
place(avatars[0],-1.5,.85,.105,-12)
# Original paving swatch continued just behind the masonry strip, no new asset texture.
m=bpy.data.materials['ART59 source paving in isolated review']
mesh=bpy.data.meshes.new('ART98 rear paving extension');mesh.from_pydata([(-6,3.9,0),(6,3.9,0),(6,8.4,0),(-6,8.4,0)],[],[(0,1,2,3)]);mesh.update();uv=mesh.uv_layers.new()
for i,v in enumerate([(0,0),(1,0),(1,.375),(0,.375)]):uv.data[i].uv=v
o=bpy.data.objects.new('ART98 rear paving extension',mesh);s.collection.objects.link(o);o.data.materials.append(m)
# Negative stage edge hidden by camera, wider neutral street continuation uses exact road material.
# Separate source composition, not actual map.
s.world.node_tree.nodes['Background'].inputs[1].default_value=.60
for ob in s.objects:
 if ob.type=='LIGHT':ob.data.energy*=1.15
cam=s.camera;cd=cam.data
def camera(vec,center,scale):
 p=Vector(center);cam.location=p+Vector(vec).normalized()*22;cam.rotation_euler=(p-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=scale
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=20;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_percentage=100;s.render.resolution_x=960;s.render.resolution_y=640;s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGB';s.cycles.seed=98
# Pack exact original sources inherited; unused images do not count.
bpy.context.view_layer.update()
def count(objs):
 objs=[o for o in objs if o.type=='MESH' and not o.hide_render];tri=0
 for o in objs:o.data.calc_loop_triangles();tri+=len(o.data.loop_triangles)
 return {'meshes':len(objs),'triangles':tri,'material_slots':sum(len(o.data.materials) for o in objs),'unique_materials':len({m.name for o in objs for m in o.data.materials if m})}
rec={'source_sha256':{k:sha(p) for k,p in sources.items()},'frozen_source_frame':126,'groups':{k:count(v) for k,v in groups.items()},'scene_counts':count(s.objects),'packed_images':{i.name:hashlib.sha256(i.packed_file.data).hexdigest() for i in bpy.data.images if i.users and i.packed_file},'actual_map':False,'unity_validation':False}
assert all(i.packed_file for i in bpy.data.images if i.users)
camera((-.16,-.80,1.50),(0,3.6,1.3),15.2);bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART98_SupportCorner_VisualStudy.blend'),compress=True)
for name,vec,cen,scale in [('Wide',(-.16,-.80,1.50),(0,3.6,1.3),15.2),('Detail',(-.15,-.90,1.35),(-.15,1.7,.55),8.2)]:
 camera(vec,cen,scale);s.render.filepath=str(d/f'ART98_{name}.png');bpy.ops.render.render(write_still=True)
(d/'checks.json').write_text(json.dumps(rec,indent=2));print('ART98 PASS',rec['scene_counts'])
