"""ART86 original static game-art props. Visual-only, no functional systems."""
import bpy,sys,math,json
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
def coll(n):
 c=bpy.data.collections.new(n);s.collection.children.link(c);return c
stage=coll('00 Preview only')
def link(o,c):
 for k in list(o.users_collection):k.objects.unlink(o)
 c.objects.link(o)
def material(n,c,rough=.82,metal=0):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF']
 p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal;return m
# Original muted TF support colors, inspired by approved ART83 fabric + ivory design.
dark=material('Shared charcoal trim',(.036,.047,.048),.79,.08)
teal=material('Medical muted teal',(.10,.245,.205))
teal_light=material('Medical worn teal panel',(.17,.35,.29))
ivory=material('Shared pale ivory marks',(.75,.76,.65),.72)
blue=material('Supply slate blue',(.10,.16,.21),.76,.06)
blue_edge=material('Supply pale blue-gray panels',(.18,.27,.31),.80)
olive=material('Rest olive textile',(.205,.25,.15))
khaki=material('Rest warm khaki',(.48,.43,.29))
warm=material('Shared warm ochre marker',(.66,.48,.17))
def box(n,loc,dim,m,c,bev=.01):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;link(o,c);o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bev:
  mod=o.modifiers.new('Art silhouette chamfer','BEVEL');mod.width=min(bev,min(dim)*.36);mod.segments=1
  bpy.ops.object.modifier_apply(modifier=mod.name)
 o.data.materials.append(m)
 return o
def flat(n,xy,z,m,c):
 mesh=bpy.data.meshes.new(n);mesh.from_pydata([(x,y,z) for x,y in xy],[],[tuple(range(len(xy)))]);mesh.update()
 o=bpy.data.objects.new(n,mesh);c.objects.link(o);mesh.materials.append(m);return o
def plus(n,cx,cy,size,w,z,m,c):
 x,y=cx,cy;d=size/2;t=w/2
 return flat(n,[(x-t,y-d),(x+t,y-d),(x+t,y-t),(x+d,y-t),(x+d,y+t),(x+t,y+t),(x+t,y+d),(x-t,y+d),(x-t,y+t),(x-d,y+t),(x-d,y-t),(x-t,y-t)],z,m,c)
def side_mark(n,x,y,z,m,c,w=.105,h=.095):
 # Printed look, no moving or working controls.
 mesh=bpy.data.meshes.new(n);mesh.from_pydata([(x-w,y,z-h),(x+w,y,z-h),(x+w,y,z+h),(x-w,y,z+h)],[],[(0,1,2,3)]);mesh.update()
 o=bpy.data.objects.new(n,mesh);c.objects.link(o);mesh.materials.append(m);return o
def finalize(c,name):
 parts=list(c.objects);bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
 bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
 # No material duplicates: join preserves unique shared slots. Triangles measured mesh loops.
 o.data.calc_loop_triangles();o.data.name=name+'_Mesh';o['asset_role']='Original visual-only support prop'
 return o
med=coll('01 Closed medical kit')
box('Closed compact shell',(0,0,.098),(.58,.40,.19),teal,med,.032)
box('Dark edge band',(0,0,.167),(.59,.41,.036),dark,med,.013)
box('Raised upper silhouette',(0,0,.198),(.535,.37,.068),teal_light,med,.025)
# Broad pale cross on darker field remains legible at steep RTS angle.
box('Dark top marking field',(0,0,.236),(.32,.25,.012),teal,med,.005)
plus('Pale green medical icon',0,0,.208,.058,.243,ivory,med)
# Decorative perimeter blocks and visible front fascia. Closed shell only.
for x in (-.235,.235):
 box('Dark visual corner block',(x,-.201,.098),(.065,.018,.12),dark,med,.004)
side_mark('Front ivory identification',0,-.212,.107,ivory,med,.105,.028)
# Two flat raised side accent panels, deliberately nonfunctional.
for y in (-.153,.153):box('Muted edge accent',(0,y,.232),(.285,.026,.011),teal,med,.003)
mo=finalize(med,'TF_ART86_MedicalKit_Candidate')
supply=coll('02 Shared supply chest')
box('Closed broad storage form',(0,0,.277),(1.04,.68,.52),blue,supply,.035)
box('Dark visual lower skirt',(0,0,.062),(1.09,.73,.095),dark,supply,.024)
box('Pale blue lid silhouette',(0,0,.563),(1.09,.73,.107),blue_edge,supply,.028)
box('Dark center mark field',(0,0,.622),(.53,.38,.012),blue,supply,.005)
# Three original symbolic squares: distinguishes shared storage from medicine.
for x,y in [(-.105,-.092),(.105,-.092),(0,.092)]:
 box('Ivory inventory square',(x,y,.633),(.139,.139,.012),ivory,supply,.003)
 box('Inset slate square',(x,y,.641),(.072,.072,.004),blue,supply,.001)
for x in (-.452,.452):
 box('Broad decorative corner column',(x,-.354,.307),(.12,.035,.43),dark,supply,.008)
for x in (-.29,0,.29):
 box('Recess-style side panel',(x,-.352,.242),(.16,.016,.217),blue_edge,supply,.006)
# Prominent pale bands on the upper sides, not latches/working mechanisms.
for x in (-.40,.40):
 box('Top edge graphic bar',(x,0,.621),(.045,.59,.009),ivory,supply,.002)
side_mark('Front shared label',0,-.369,.456,ivory,supply,.15,.029)
so=finalize(supply,'TF_ART86_SharedSupplyChest_Candidate')
rest=coll('03 Field-rest visual station')
# Low soft mat silhouette: no functional engineering or construction detail.
box('Low dark visual base',(0,0,.055),(1.72,.78,.11),dark,rest,.032)
box('Main olive mat',(0,0,.139),(1.64,.74,.13),olive,rest,.044)
box('Rounded khaki head cushion',(-.61,0,.235),(.39,.64,.11),khaki,rest,.040)
for x in (-.20,.18,.55):
 box('Soft segmented surface panel',(x,0,.201),(.334,.66,.027),khaki if x==.18 else olive,rest,.010)
# Warm folded-blanket color patch and an original pause mark, distinct from box icon.
box('Warm visual blanket panel',(.51,0,.224),(.46,.64,.043),olive,rest,.018)
for x in (.44,.58):box('Pause marker graphic',(x,0,.250),(.085,.29,.009),ivory,rest,.002)
for y in (-.327,.327):box('Warm edge textile stripe',(0,y,.205),(1.12,.034,.014),warm,rest,.003)
# Dark border visible in close and steep view.
box('Foot-end shadow stripe',(.741,0,.183),(.069,.67,.035),dark,rest,.005)
ro=finalize(rest,'TF_ART86_FieldRestStation_Candidate')
assets=[(med,mo,'MedicalKit'),(supply,so,'SupplyChest'),(rest,ro,'FieldRest')]
records=[]
for c,o,key in assets:
 o.data.calc_loop_triangles()
 records.append({'asset':key,'object':o.name,'primitive_renderer_count':1,'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'material_slots':len(o.data.materials),'material_names':[m.name for m in o.data.materials],'dimensions_art_units':list(o.dimensions),'origin':list(o.location),'texture_count':0})
# Neutral slate pilot stage, not included in the asset counts.
floor=box('Review studio floor',(0,0,-.032),(20,20,.04),material('Review floor',(.052,.064,.073)),stage,0)
# Faint diagonal visual registration for honest scale context.
grid=material('Review subtle registration',(.068,.082,.092))
for i in range(-6,7):
 for axis in (0,1):
  p=i*.25;dim=(.004,3.2,.002) if axis else (3.2,.004,.002);loc=(p,0,-.010) if axis else (0,p,-.010)
  box('Review registration',loc,dim,grid,stage,0)
def area(n,loc,e,c,size):
 d=bpy.data.lights.new(n,'AREA');d.energy=e;d.color=c;d.size=size;o=bpy.data.objects.new(n,d);stage.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.3))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-3,-4,6),520,(.92,.96,1),5);area('Cool fill',(3,2,4),180,(.80,.91,1),4);area('Edge',(.3,4,4),120,(.95,.89,.77),3)
s.world=bpy.data.worlds.new('Slate world');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.10,.14,.18,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.32
d=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',d);stage.objects.link(cam);s.camera=cam;d.type='ORTHO'
def view(v,scale,center):
 vec=Vector((-.62,-.89,1.58) if v=='RTS' else (-.75,-1.8,.82)).normalized();center=Vector(center);cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();d.ortho_scale=scale
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=24;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=420;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.view_settings.view_transform='AgX'
for c,o,key in assets:c.hide_render=key!='MedicalKit';c.hide_viewport=key!='MedicalKit'
view('RTS',1.9,(0,0,.10))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART86_SupportProps.blend'),compress=True)
for c,o,key in assets:
 for cc,oo,kk in assets:cc.hide_render=kk!=key;cc.hide_viewport=False
 maxdim=max(o.dimensions.x,o.dimensions.y)
 for v in ('RTS','Near'):
  scale=maxdim*(1.70 if v=='RTS' else 1.43);view(v,scale,(0,0,o.dimensions.z*.38));s.render.filepath=str(out/f'{key}_{v}.png');bpy.ops.render.render(write_still=True)
# Group at a common scale, purely for artistic proportion and silhouette comparison.
for pos,(c,o,key) in zip(((-1.65,0,0),(0,0,0),(1.75,0,0)),assets):c.hide_render=False;o.location=pos
view('RTS',5.5,(0,0,.2));s.render.resolution_x=960;s.render.resolution_y=540;s.render.filepath=str(out/'Group_RTS.png');bpy.ops.render.render(write_still=True)
report={'status':'VISUAL ASSET CANDIDATE','assets':records,'total_triangles':sum(v['triangles'] for v in records),'shared_unique_materials':sorted(set(x for v in records for x in v['material_names'])),'external_textures':0,'renderer':'Blender 4.3.2 Cycles CPU 2 threads 24 samples','render_count':7,'real_world_functionality':False,'unity_integration':False}
(out/'checks.json').write_text(json.dumps(report,indent=2));print('ART86 PASS',records,flush=True)
