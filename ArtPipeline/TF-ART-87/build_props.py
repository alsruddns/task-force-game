"""ART87 original static game-art props. Visual-only, no functional systems."""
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

# Stylized game signs and low-poly abstract visual objects; no functional parts.
amber=material('Lamp honey amber accent',(.72,.48,.13))
light=material('Lamp pale cyan glass stylization',(.49,.78,.77),.52)
light.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value=(.24,.68,.64,1)
light.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=.65
ember=material('Fire stylized burnt orange',(.55,.12,.035))
flame=material('Fire stylized amber',(.92,.29,.045),.68)
flame.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value=(.95,.20,.022,1)
flame.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=.50
gold=material('Fire pale amber inner silhouette',(.92,.65,.17),.68)
gold.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value=(1,.55,.10,1)
gold.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value=.80
stone=material('Firepit slate rim',(.21,.23,.24))
canvas=material('Infirmary weathered ivory canvas',(.46,.54,.46))
def disk(n,l,r,depth,m,c,verts=10):
 bpy.ops.mesh.primitive_cylinder_add(vertices=verts,radius=r,depth=depth,location=l)
 o=bpy.context.object;o.name=n;link(o,c);o.data.materials.append(m);return o
def ico(n,l,dim,m,c):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=l)
 o=bpy.context.object;o.name=n;link(o,c);o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m);return o
def cone(n,l,r,h,m,c,tilt=0):
 bpy.ops.mesh.primitive_cone_add(vertices=6,radius1=r,radius2=0,depth=h,location=l,rotation=(0,tilt,0))
 o=bpy.context.object;o.name=n;link(o,c);o.data.materials.append(m);return o
lamp=coll('01 Area lamp visual')
disk('Dark broad abstract foot',(0,0,.055),.32,.11,dark,lamp)
box('Muted visual pedestal',(0,0,.49),(.19,.19,.83),blue,lamp,.018)
box('Ochre stem marker',(0,-.105,.59),(.10,.027,.27),amber,lamp,.004)
# Distinct broad horizontal emissive sign; entirely cosmetic, no lighting system.
box('Angular lamp head',(0,0,1.03),(.79,.35,.26),dark,lamp,.045)
box('Pale stylized light face',(0,-.184,1.03),(.66,.025,.17),light,lamp,.009)
box('Pale top silhouette stripe',(0,0,1.173),(.55,.20,.020),light,lamp,.004)
for x in (-.292,.292):
 box('Ochre top marker',(x,0,1.165),(.062,.23,.024),amber,lamp,.004)
lo=finalize(lamp,'TF_ART87_AreaLamp_Candidate')
fire=coll('02 Static campfire visual')
disk('Low charcoal visual footprint',(0,0,.035),.48,.07,dark,fire,12)
for i in range(9):
 a=i*2*math.pi/9
 ico('Faceted perimeter shape',(.393*math.cos(a),.393*math.sin(a),.09),(.28,.23,.18),stone,fire)
disk('Static glowing sign base',(0,0,.085),.26,.10,ember,fire,9)
# Faceted orange and yellow silhouettes evoke a campfire; no fuel or fire physics.
for x,y,h,r,t in [(-.12,-.07,.48,.155,-.18),(.13,-.06,.40,.13,.21),(.02,.13,.56,.14,.12),(0,-.03,.62,.14,-.08)]:
 cone('Abstract outer flame silhouette',(x,y,.11+h/2),r,h,flame,fire,t)
cone('Small warm inner silhouette',(0,-.11,.32),.105,.40,gold,fire,-.13)
fo=finalize(fire,'TF_ART87_CampfireVisual_Candidate')
infirm=coll('03 Field aid station visual')
# Closed weathered fabric block and teal emblem convey a distinct support type.
box('Low aid station silhouette',(0,0,.11),(1.62,1.05,.22),dark,infirm,.045)
box('Canvas side mass',(0,0,.70),(1.45,.91,1.04),teal,infirm,.12)
box('Pale canvas upper silhouette',(0,0,1.26),(1.62,1.05,.22),canvas,infirm,.045)
for x in (-.63,.63):
 box('Dark graphic column',(x,-.466,.69),(.13,.035,.88),dark,infirm,.008)
box('Front teal shadow panel',(0,-.470,.71),(.81,.035,.58),teal_light,infirm,.012)
side_mark('Front ivory short bar',0,-.493,.75,ivory,infirm,.26,.05)
side_mark('Front ivory upright',0,-.494,.75,ivory,infirm,.048,.21)
box('Roof icon field',(0,0,1.382),(.77,.67,.025),teal,infirm,.008)
plus('Large roof identity mark',0,0,.53,.14,1.397,ivory,infirm)
for y in (-.459,.459):
 box('Roof muted ivory band',(0,y,1.37),(1.27,.055,.018),ivory,infirm,.003)
io=finalize(infirm,'TF_ART87_FieldAidStation_Candidate')
assets=[(lamp,lo,'AreaLamp'),(fire,fo,'Campfire'),(infirm,io,'FieldInfirmary')]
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
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=420;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.view_settings.view_transform='AgX'
for c,o,key in assets:c.hide_render=key!='AreaLamp';c.hide_viewport=key!='AreaLamp'
view('RTS',2.6,(0,0,.8))
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART87_FieldSupport.blend'),compress=True)
for c,o,key in assets:
 for cc,oo,kk in assets:cc.hide_render=kk!=key;cc.hide_viewport=False
 maxdim=max(o.dimensions)
 for v in ('RTS','Near'):
  scale=maxdim*(1.70 if v=='RTS' else 1.43);view(v,scale,(0,0,o.dimensions.z*.38));s.render.filepath=str(out/f'{key}_{v}.png');bpy.ops.render.render(write_still=True)
# Group at a common scale, purely for artistic proportion and silhouette comparison.
for pos,(c,o,key) in zip(((-2.15,0,0),(0,0,0),(2.3,0,0)),assets):c.hide_render=False;o.location=pos
view('RTS',8.2,(0,0,.65));s.render.resolution_x=960;s.render.resolution_y=540;s.render.filepath=str(out/'Group_RTS.png');bpy.ops.render.render(write_still=True)
report={'status':'VISUAL ASSET CANDIDATE','assets':records,'total_triangles':sum(v['triangles'] for v in records),'shared_unique_materials':sorted(set(x for v in records for x in v['material_names'])),'external_textures':0,'renderer':'Blender 4.3.2 Cycles CPU 2 threads 16 samples','render_count':7,'real_world_functionality':False,'unity_integration':False}
(out/'checks.json').write_text(json.dumps(report,indent=2));print('ART87 PASS',records,flush=True)
