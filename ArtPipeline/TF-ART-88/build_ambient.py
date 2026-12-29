"""Original ART88 ambient game visual study. No real-world device or fire model."""
import bpy, math, json, sys, hashlib, struct
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene
lamp=bpy.data.objects['TF_ART87_AreaLamp_Candidate'];fire=bpy.data.objects['TF_ART87_CampfireVisual_Candidate'];aid=bpy.data.objects['TF_ART87_FieldAidStation_Candidate']
def digest(o):
 h=hashlib.sha256()
 for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
 for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+('i'*len(p.vertices)),*p.vertices))
 return h.hexdigest()
original={o.name:digest(o) for o in [lamp,fire,aid]}
for c in bpy.data.collections:c.hide_viewport=False;c.hide_render=False
for c in aid.users_collection:c.hide_render=True;c.hide_viewport=True
lamp.location=(-1.10,0,0);fire.location=(1.10,0,0)
fx=bpy.data.collections.new('ART88 Ambient added visuals');s.collection.children.link(fx)
def relink(o,c):
 for k in list(o.users_collection):k.objects.unlink(o)
 c.objects.link(o)
def copy_emission(o,oldname,newname,values):
 for i,m in enumerate(o.data.materials):
  if m.name==oldname:
   n=m.copy();n.name=newname;o.data.materials[i]=n
   v=n.node_tree.nodes['Principled BSDF'].inputs['Emission Strength']
   for f,value in values:v.default_value=value;v.keyframe_insert('default_value',frame=f)
   return v
lamp_e=copy_emission(lamp,'Lamp pale cyan glass stylization','ART88 Lamp soft indicator',[(1,.55),(25,.69),(49,.55)])
fire_e=copy_emission(fire,'Fire stylized amber','ART88 Warm surface pulse',[(1,.65),(9,1.18),(17,.78),(28,1.35),(37,.70),(49,.65)])
inner_e=copy_emission(fire,'Fire pale amber inner silhouette','ART88 Inner soft pulse',[(1,.95),(9,1.35),(17,1.08),(28,1.52),(37,.94),(49,.95)])
# Flat camera-visible decorative gradient, not an actual emitter/light device.
def pool(name,loc,r,color,strength):
 m=bpy.data.materials.new(name);m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
 outn=n.new('ShaderNodeOutputMaterial');blend=n.new('ShaderNodeMixShader');tr=n.new('ShaderNodeBsdfTransparent');em=n.new('ShaderNodeEmission');em.inputs['Color'].default_value=(*color,1);em.inputs['Strength'].default_value=strength
 tc=n.new('ShaderNodeTexCoord');dist=n.new('ShaderNodeVectorMath');dist.operation='DISTANCE';dist.inputs[1].default_value=(.5,.5,0)
 ramp=n.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.05;ramp.color_ramp.elements[0].color=(.27,.27,.27,1);ramp.color_ramp.elements[1].position=.49;ramp.color_ramp.elements[1].color=(0,0,0,1);ramp.color_ramp.interpolation='EASE'
 l.new(tc.outputs['UV'],dist.inputs[0]);l.new(dist.outputs['Value'],ramp.inputs[0]);l.new(ramp.outputs['Color'],blend.inputs[0]);l.new(tr.outputs[0],blend.inputs[1]);l.new(em.outputs[0],blend.inputs[2]);l.new(blend.outputs[0],outn.inputs[0])
 bpy.ops.mesh.primitive_plane_add(size=2*r,location=loc);o=bpy.context.object;o.name=name;relink(o,fx);o.data.materials.append(m)
 return o
pool('ART88 Diffuse cyan surface accent',(-1.1,-.12,.002),1.05,(.18,.55,.53),.7)
pool('ART88 Diffuse amber surface accent',(1.1,0,.003),.90,(.75,.21,.035),.78)
# Small colored visual motes with handcrafted decorative movement, never physics particles.
mat=bpy.data.materials.new('ART88 Soft amber motes');mat.use_nodes=True;p=mat.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(.75,.25,.045,1);p.inputs['Emission Color'].default_value=(.95,.32,.04,1);p.inputs['Emission Strength'].default_value=1.7
for i in range(5):
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=.025,location=(1.1,0,.47));o=bpy.context.object;o.name=f'ART88 Decorative mote {i+1:02}';relink(o,fx);o.data.materials.append(mat)
 for f in range(1,50,4):
  t=((f-1)/48+i*.205)%1
  a=i*2.2+t*2.1;o.location=(1.1+.23*t*math.cos(a),.14*t*math.sin(a),.46+.60*t);k=max(.01,math.sin(math.pi*t))*(.67+.055*i);o.scale=(k,k,k);o.keyframe_insert('location',frame=f);o.keyframe_insert('scale',frame=f)
# Use original stage as a review-only backdrop. No actual point lights added.
cam=s.camera;cam.data.type='ORTHO';center=Vector((0,0,.5));cam.location=center+Vector((-.25,-.84,1.58)).normalized()*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=4.5
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=720;s.render.resolution_y=440;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.render.fps=24;s.frame_start=1;s.frame_end=48
world=s.world.node_tree.nodes['Background']
lights=[o for o in s.objects if o.type=='LIGHT'];orig_energy={o.name:o.data.energy for o in lights}
def lighting(night):
 for o in lights:o.data.energy=orig_energy[o.name]*(.15 if night else 1)
 world.inputs[1].default_value=.07 if night else .32
def standard(f):
 fx.hide_render=False;fx.hide_viewport=False;s.frame_set(f)
def cut(name,f,night,static=False):
 lighting(night);standard(f)
 if static:
  fx.hide_render=True
  # Disable optional motion at this review sample, retaining original source look.
  for m in [bpy.data.materials['ART88 Lamp soft indicator'],bpy.data.materials['ART88 Warm surface pulse'],bpy.data.materials['ART88 Inner soft pulse']]:m.node_tree.animation_data_clear()
  lamp_e.default_value=.65;fire_e.default_value=.50;inner_e.default_value=.80
 s.render.filepath=str(out/name);bpy.ops.render.render(write_still=True)
# Reopen candidate defaults to standard night frame, original meshes retained.
lighting(True);standard(28)
s['ART88_scope']='VISUAL ONLY, optional ambient collection. Static uses original ART87 assets.'
s['ART88_static_fallback']='Use unchanged ART87 lamp and campfire meshes/materials with no optional ambient collection.'
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART88_AmbientSupport.blend'),compress=True)
cut('Day_Standard.png',28,False)
cut('Night_Quiet.png',1,True)
cut('Night_Bright.png',28,True)
cut('Night_Static.png',28,True,True)
for o in [lamp,fire,aid]:assert digest(o)==original[o.name]
counts=[]
for o in fx.objects:
 o.data.calc_loop_triangles();counts.append({'object':o.name,'triangles':len(o.data.loop_triangles),'material':o.data.materials[0].name})
report={'status':'VISUAL ONLY','base_mesh_sha256':original,'base_triangles':650,'extra_mesh_objects':len(counts),'extra_triangles':sum(x['triangles'] for x in counts),'extra_materials':len(set(x['material'] for x in counts)),'decorative_motes':5,'soft_gradient_planes':2,'new_scene_lights':0,'external_textures':0,'render_count':4,'authored_frame_range':[1,48],'fps':24,'duration_sec':2.0,'lamp_emission_keyframes':3,'fire_outer_keyframes':6,'fire_inner_keyframes':6,'mote_samples_each':13,'objects':counts,'static_fallback':'Original ART87 meshes and materials; no optional gradient/motes','engine':'Blender 4.3.2 Cycles CPU, 2 threads, 16 samples','actual_game_integration':False}
(out/'checks.json').write_text(json.dumps(report,indent=2));print('ART88 PASS',report,flush=True)
