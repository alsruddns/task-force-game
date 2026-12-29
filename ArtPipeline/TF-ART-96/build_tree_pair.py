"""Existing portable tree visual + original fictional stylized variant. Visual only."""
import bpy,bmesh,sys,math,json,hashlib,random
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);src=d/'base_assets';sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
expected={'Map01_Realism.fbx':'40f8e4fcb73a8509d9268777eba5a3b5ab0face2badd9bc6f579ee7e6061549f','Bark_Albedo.jpg':'4e0093f407b3a1120a36de49a48ebe5a465a9a9b77e361c7a3e66866e115e404','Bark_Normal.jpg':'9c83be074c950ea1b94c732c0c0291b53b9ba357f932d378bafe3ca3b4418871','LeafCard_Albedo.png':'ae7a3debc1480ff30ed3e9fc66d97e756ee750def41d89a4f24c8b81c7443954'}
assert all(sha(src/k)==v for k,v in expected.items());bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene;bpy.ops.import_scene.fbx(filepath=str(src/'Map01_Realism.fbx'),use_anim=False)
bark=bpy.data.objects['Env_RealTree_00_Bark'];leaves=bpy.data.objects['Env_RealTree_00_Leaves']
normal=bpy.data.collections.new('ART96 Normal tree candidate');infected=bpy.data.collections.new('ART96 Fictional altered tree candidate');st=bpy.data.collections.new('ART96 review only')
for c in (normal,infected,st):s.collection.children.link(c)
orig_pts=[bark.matrix_world@v.co for v in bark.data.vertices];ground=min(v.z for v in orig_pts);basev=[v for v in orig_pts if v.z<ground+.16]
pivot=Vector((sum(p.x for p in basev)/len(basev),sum(p.y for p in basev)/len(basev),ground))
for o in list(s.objects):
 if o not in (bark,leaves):bpy.data.objects.remove(o,do_unlink=True)
def link(o,c):
 for k in list(o.users_collection):k.objects.unlink(o)
 c.objects.link(o)
for o,name in [(bark,'ART96_Normal_Bark'),(leaves,'ART96_Normal_Leaves')]:
 M=o.matrix_world.copy()
 for v in o.data.vertices:v.co=M@v.co-pivot
 o.matrix_world.identity();o.name=name;link(o,normal);o.data.update()
# Remove unused imported image references; exact three authorized existing maps only.
for m in list(bpy.data.materials):
 if m.users==0:bpy.data.materials.remove(m)
for o in (bark,leaves):o.data.materials.clear()
for im in list(bpy.data.images):bpy.data.images.remove(im,do_unlink=True)
imgs={}
for name in ('Bark_Albedo.jpg','Bark_Normal.jpg','LeafCard_Albedo.png'):
 im=bpy.data.images.load(str(src/name));im.pack();imgs[name]=im
imgs['Bark_Normal.jpg'].colorspace_settings.name='Non-Color'
def plain(name,color,rough=.80):
 m=bpy.data.materials.new(name);m.use_nodes=True;m.diffuse_color=(*color,1);p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;return m
def barkmat(name,tint=None):
 m=plain(name,(.27,.22,.16),.87);n=m.node_tree.nodes;l=m.node_tree.links;p=n['Principled BSDF'];a=n.new('ShaderNodeTexImage');a.image=imgs['Bark_Albedo.jpg'];nm=n.new('ShaderNodeTexImage');nm.image=imgs['Bark_Normal.jpg'];nn=n.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.6;l.new(nm.outputs['Color'],nn.inputs['Color']);l.new(nn.outputs['Normal'],p.inputs['Normal'])
 if tint:
  mix=n.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.75;mix.inputs[2].default_value=(*tint,1);l.new(a.outputs['Color'],mix.inputs[1]);l.new(mix.outputs['Color'],p.inputs['Base Color'])
 else:l.new(a.outputs['Color'],p.inputs['Base Color'])
 return m
def leafmat(name,tint=False):
 m=plain(name,(.15,.25,.09),.89);n=m.node_tree.nodes;l=m.node_tree.links;p=n['Principled BSDF'];a=n.new('ShaderNodeTexImage');a.image=imgs['LeafCard_Albedo.png'];l.new(a.outputs['Alpha'],p.inputs['Alpha'])
 if tint:
  bw=n.new('ShaderNodeRGBToBW');r=n.new('ShaderNodeValToRGB');r.color_ramp.elements[0].color=(.014,.012,.025,1);r.color_ramp.elements[0].position=.03;r.color_ramp.elements[1].color=(.24,.10,.20,1);r.color_ramp.elements[1].position=.62;l.new(a.outputs['Color'],bw.inputs[0]);l.new(bw.outputs[0],r.inputs[0]);l.new(r.outputs['Color'],p.inputs['Base Color'])
 else:l.new(a.outputs['Color'],p.inputs['Base Color'])
 return m
nb=barkmat('ART96 exact existing bark review');nl=leafmat('ART96 exact existing foliage review');ib=barkmat('ART96 altered muted bark tint',(.43,.30,.48));il=leafmat('ART96 fictional muted violet foliage',True)
bark.data.materials.append(nb);leaves.data.materials.append(nl)
def clone(o,name,material):
 x=o.copy();x.data=o.data.copy();infected.objects.link(x);x.name=name;x.data.materials.clear();x.data.materials.append(material);return x
bi=clone(bark,'ART96_Altered_Bark',ib);li=clone(leaves,'ART96_Altered_Leaves',il);li.data.materials.append(nl)
# Keep shape and pivot, locally sparse irregular silhouette and localized muted color.
rng=random.Random(9601);bm=bmesh.new();bm.from_mesh(li.data);remove=[]
for face in list(bm.faces):
 c=face.calc_center_median();p=.12+.31*(c.x>.25 and c.z>2.0)+.13*(c.y>.55)
 if rng.random()<p:remove.append(face)
 else:face.material_index=1 if rng.random()<.095 else 0
bmesh.ops.delete(bm,geom=remove,context='FACES');bm.to_mesh(li.data);bm.free();li.data.update()
# Original fantastic sculptural lobes on the trunk, not a real plant-disease depiction.
growth=plain('ART96 fictional dark violet organic motifs',(.075,.025,.085),.66)
ridge=plain('ART96 fictional pale-violet edge motifs',(.20,.10,.19),.72)
def organic(n,center,dim,rot,mat):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=8,radius=1,location=center,rotation=rot);o=bpy.context.object;o.name=n;link(o,infected);o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 for k,v in enumerate(o.data.vertices):
  v.co.x*=1+.12*math.sin(k*.71);v.co.y*=1+.09*math.cos(k*.83)
 o.data.materials.append(mat)
 for p in o.data.polygons:p.use_smooth=True
 return o
# Uneven hugging shapes keep the original trunk recognizable and stay inside canopy width.
growths=[]
for i,(x,y,z,w,h,t) in enumerate([(-.07,-.18,.65,.22,.94,.20),(-.19,-.06,1.13,.22,1.13,-.26),(.16,-.07,1.46,.20,.90,.31),(.17,.12,2.03,.18,.78,-.33),(-.36,-.14,2.47,.19,.60,-.55),(.43,.02,2.80,.17,.55,.72)]):
 growths.append(organic(f'Fictional surface fold {i}',(x,y,z),(w,w*.68,h),(0,t,.15*i),growth if i%2==0 else ridge))
# Join only the new organic shapes into one visual mesh, no original deletion.
bpy.ops.object.select_all(action='DESELECT')
for o in growths:o.select_set(True)
bpy.context.view_layer.objects.active=growths[0];bpy.ops.object.join();g=bpy.context.object;g.name='ART96_FictionalSurfaceMotifs';s.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
def counts(c):
 objs=[o for o in c.objects if o.type=='MESH'];pts=[o.matrix_world@v.co for o in objs for v in o.data.vertices]
 for o in objs:o.data.calc_loop_triangles()
 return {'meshes':len(objs),'vertices':sum(len(o.data.vertices) for o in objs),'triangles':sum(len(o.data.loop_triangles) for o in objs),'material_slots':sum(len(o.data.materials) for o in objs),'unique_materials':sorted({m.name for o in objs for m in o.data.materials}),'bounds_min':[min(v[j] for v in pts) for j in range(3)],'bounds_max':[max(v[j] for v in pts) for j in range(3)],'origins':[list(o.location) for o in objs]}
rec={'source_files':expected,'source_commit':'bc91346516b30dadc864e308aef2ed6552993a02','portable_source_objects':['Env_RealTree_00_Bark','Env_RealTree_00_Leaves'],'source_pivot_world':list(pivot),'normal':counts(normal),'infected':counts(infected),'removed_leaf_faces':len(remove),'new_external_images':0,'packed_images':{k:sha(src/k) for k in imgs},'source_geometry_normal_tris':1704,'game_integration':False}
assert rec['normal']['triangles']==1704
# New source and original geometry independent.
floor=plain('ART96 neutral studio ground',(.075,.085,.088),.89);bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.012));ground_o=bpy.context.object;ground_o.name='ART96 review floor';link(ground_o,st);ground_o.data.materials.append(floor)
def area(n,l,e,c,size):
 q=bpy.data.lights.new(n,'AREA');q.energy=e;q.color=c;q.size=size;o=bpy.data.objects.new(n,q);st.objects.link(o);o.location=l;o.rotation_euler=(Vector((0,0,2.2))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-4,-6,9),1650,(.93,.96,1),7);area('Warm fill',(4,4,7),900,(1,.90,.78),5);area('Side fill',(4,-2,5),420,(.80,.90,1),4)
s.world=bpy.data.worlds.new('ART96 studio world');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.15,.19,.22,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.46
camd=bpy.data.cameras.new('ART96 review camera');cam=bpy.data.objects.new('ART96 review camera',camd);st.objects.link(cam);s.camera=cam;camd.type='ORTHO'
def view(v,center,sc):
 p=Vector(center);cam.location=p+Vector(v).normalized()*12;cam.rotation_euler=(p-cam.location).to_track_quat('-Z','Y').to_euler();camd.ortho_scale=sc
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=20;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA';s.cycles.seed=96
def pick(which):
 for c,k in ((normal,'Normal'),(infected,'Altered')):c.hide_render=k!=which;c.hide_viewport=k!=which
view((-.56,-.85,1.68),(0,0,2.4),6.25);pick('Normal');s.render.resolution_x=s.render.resolution_y=480;bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART96_TreeVariants_Candidate.blend'),compress=True)
for which in ('Normal','Altered'):
 pick(which)
 for mode,v,center,sc,px in [('RTS',(-.56,-.85,1.68),(0,0,2.4),6.25,480),('Near',(-.65,-1.5,.72),(0,0,2.4),5.75,480),('Tiny',(-.56,-.85,1.68),(0,0,2.4),6.25,96)]:
  view(v,center,sc);s.render.resolution_x=s.render.resolution_y=px;ground_o.hide_render=mode=='Tiny';s.render.film_transparent=mode=='Tiny';s.render.filepath=str(d/f'{which}_{mode}.png');bpy.ops.render.render(write_still=True)
rec['render_count']=6;(d/'checks.json').write_text(json.dumps(rec,indent=2));print('ART96 PASS',rec)
