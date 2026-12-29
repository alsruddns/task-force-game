"""ART81 cloud-only neutral one-character kneel/rise acting study."""
import bpy,math,json,sys
from pathlib import Path
from mathutils import Vector,Matrix
args=sys.argv[sys.argv.index('--')+1:]
if len(args)!=2: raise SystemExit('Usage: blender -b --threads 2 --python build.py -- SOURCE_FBX OUTPUT_DIRECTORY')
source,out=map(Path,args)
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(source),use_anim=False)
s=bpy.context.scene
rig=next(o for o in s.objects if o.type=='ARMATURE');assert len(rig.pose.bones)==53
rig.animation_data_clear()
for ob in list(s.objects):
 if ob.type=='MESH' and not (ob.name.startswith(('Base_','Light_')) or ob.name in ('Face_Cover','Face_Hood','Face_Goggles')): bpy.data.objects.remove(ob,do_unlink=True)
meshes=[o for o in s.objects if o.type=='MESH']
for b in rig.pose.bones:b.rotation_mode='QUATERNION'
def update():bpy.context.view_layer.update()
def aim(n,d):
 b=rig.pose.bones[n];m=b.matrix.copy();q=(m.to_quaternion()@Vector((0,1,0))).normalized().rotation_difference(Vector(d).normalized())
 m=q.to_matrix().to_4x4()@m;m.translation=b.head.copy();b.matrix=m;update()
def solve_leg(side,ankle,foot):
 a=rig.pose.bones['thigh_'+side];b=rig.pose.bones['calf_'+side]
 H=a.head.copy();A=Vector(ankle);d=A-H;dist=max(.001,min(d.length,a.length+b.length-.0005));u=d.normalized()
 # Knee bend plane for ordinary neutral character acting.
 pole=Vector((0,-1,0));pole=(pole-u*pole.dot(u)).normalized()
 L,M=a.length,b.length;x=(L*L-M*M+dist*dist)/(2*dist);h=math.sqrt(max(0,L*L-x*x))
 K=H+u*x+pole*h
 aim('thigh_'+side,K-H);aim('calf_'+side,A-rig.pose.bones['calf_'+side].head);aim('foot_'+side,foot)
def floor_z():
 deps=bpy.context.evaluated_depsgraph_get();z=math.inf
 for o in meshes:
  e=o.evaluated_get(deps);m=e.to_mesh()
  if m.vertices:z=min(z,min((e.matrix_world@v.co).z for v in m.vertices))
  e.to_mesh_clear()
 return z
# State: pelvis height, lateral shift, front/back shift, torso lean, right ankle Y/Z, left ankle Y,
# arm counterbalance amplitude. Timing is visual only, unrelated to game state.
keys=[
 (1,(.841,0,-.02,0,-.027,.068,-.027,0)),
 (9,(.79,.035,-.025,7,.10,.135,-.06,.20)),
 (17,(.68,.065,-.035,13,.30,.115,-.18,.47)),
 (27,(.51,.065,-.035,22,.39,.105,-.30,.80)),
 (35,(.43,.04,-.015,22,.40,.105,-.30,1)),
 (43,(.44,.035,-.016,18,.40,.105,-.30,.90)),
 (51,(.53,.065,-.055,26,.39,.12,-.30,.70)),
 (61,(.70,.06,-.055,14,.24,.16,-.24,.35)),
 (73,(.81,.015,-.025,4,.02,.08,-.075,.08)),
 (85,(.841,0,-.02,0,-.027,.068,-.027,0))]
def vals(f):
 for (a,v),(b,w) in zip(keys,keys[1:]):
  if a<=f<=b:
   t=(f-a)/(b-a);t=t*t*(3-2*t);return tuple(x+(y-x)*t for x,y in zip(v,w))
 return keys[-1][1]
def pose(f):
 h,x,y,tilt,ry,rz,ly,arms=vals(f)
 rig.location=(0,0,0)
 for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
 update();p=rig.pose.bones['pelvis'];m=Matrix.Rotation(math.radians(tilt),4,'X')@p.bone.matrix_local;m.translation=Vector((x,y,h));p.matrix=m;update()
 # Foot movement is eased separately rather than rotating the whole body rigidly.
 solve_leg('l',(.168,ly,.068),(0,-1,-.47))
 solve_leg('r',(-.168,ry,rz),(0,-1+1.32*arms,-.48-.52*arms))
 for side,sgn in [('l',1),('r',-1)]:
  aim('upperarm_'+side,(sgn*(.13+.06*arms),-.04-.26*arms,-1))
  aim('lowerarm_'+side,(sgn*(.04-.06*arms),-.15-.55*arms,-1+.22*arms))
  aim('hand_'+side,(sgn*.05,-.14-.24*arms,-1))
 aim('head',(0,-.16-.25*arms,1))
 # Keep the evaluated visible mesh just above the studio floor. Not a runtime movement algorithm.
 z=floor_z();rig.location.z+=.006-z;update()
 clearance=floor_z()
 rig.keyframe_insert('location',frame=f)
 for b in rig.pose.bones:
  b.keyframe_insert('location',frame=f);b.keyframe_insert('rotation_quaternion',frame=f);b.keyframe_insert('scale',frame=f)
 return {'frame':f,'mesh_min_z':clearance,'pelvis_height':(rig.matrix_world@p.head).z}
s.frame_start=1;s.frame_end=85;s.render.fps=30
# Sample smooth poses every 3 frames; 10 Hz source samples.
metrics=[]
for f in range(1,86,3):s.frame_set(f);metrics.append(pose(f))
def mat(n,c):
 m=bpy.data.materials.new(n);m.use_nodes=True;m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(*c,1);m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.82;return m
bpy.ops.mesh.primitive_plane_add(size=20,location=(0,0,-.012));bpy.context.object.data.materials.append(mat('Review slate',(.047,.061,.073)))
def light(n,loc,energy,col,size):
 d=bpy.data.lights.new(n,'AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new(n,d);s.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.7))-o.location).to_track_quat('-Z','Y').to_euler()
light('Key',(-3,-4,5),500,(.92,.96,1),4);light('Fill',(3,2,4),200,(.80,.88,1),4)
s.world=bpy.data.worlds.new('Slate review');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.11,.14,.18,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.3
d=bpy.data.cameras.new('Camera');cam=bpy.data.objects.new('Camera',d);s.collection.objects.link(cam);s.camera=cam;d.type='ORTHO';d.ortho_scale=2.65
center=Vector((0,0,.65));cam.location=center+Vector((-.65,-1.5,1.02)).normalized()*6;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler()
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2
s.render.resolution_x=320;s.render.resolution_y=320;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.view_settings.view_transform='AgX'
s.frame_set(35);bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART81_Cloud_Kneel_Candidate.blend'),compress=True)
frames=list(range(1,86,4))
for i,f in enumerate(frames):
 s.frame_set(f);s.render.filepath=str(out/f'frame_{i:03d}.png');bpy.ops.render.render(write_still=True)
(out/'checks.json').write_text(json.dumps({'source':'ART26 original Claire FBX commit 6ab5fda','bones':53,'mesh_count':len(meshes),'source_samples':metrics,'render_frames':frames,'sample_count':len(frames),'render_threads':2,'render_device':'CPU','blender':bpy.app.version_string,'status':'visual candidate'},indent=2))
print('ART81 render candidate complete',flush=True)
