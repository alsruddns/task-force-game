"""ART83: cloud-only two-character nonclinical acting previsualization."""
import bpy,sys,math,json,hashlib
from pathlib import Path
from mathutils import Vector,Matrix
args=sys.argv[sys.argv.index('--')+1:]
if len(args)!=4:raise SystemExit('Usage ... -- CLAIRE_FBX ETHAN_FBX ART81_BLEND OUTPUT_DIR')
cf,ef,art81,out=map(Path,args);out.mkdir(parents=True,exist_ok=True)
def update():bpy.context.view_layer.update()
def sample(r):return {b.name:(b.location.copy(),b.rotation_quaternion.copy() if b.rotation_mode=='QUATERNION' else b.rotation_euler.to_quaternion(),b.scale.copy()) for b in r.pose.bones}
def put(r,pose):
 for b in r.pose.bones:
  p,q,s=pose[b.name];b.rotation_mode='QUATERNION';b.location=p;b.rotation_quaternion=q;b.scale=s
 update()
def blend(a,b,w):return {n:(a[n][0].lerp(b[n][0],w),a[n][1].slerp(b[n][1],w),a[n][2].lerp(b[n][2],w)) for n in a}
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
# Sample the existing original ART81 pose animation. No need to open the Windows-native ART80.
bpy.ops.wm.open_mainfile(filepath=str(art81));r=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');s=bpy.context.scene
p81={}
for f in range(1,86):s.frame_set(f);update();p81[f]=sample(r)
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
def imp(source,name):
 before=set(bpy.data.objects);bpy.ops.import_scene.fbx(filepath=str(source),use_anim=True)
 imported=set(bpy.data.objects)-before;r=next(o for o in imported if o.type=='ARMATURE');assert len(r.pose.bones)==53
 meshes=[o for o in imported if o.type=='MESH' and (o.name.startswith(('Base_','Light_')) or o.name.split('.')[0] in ('Face_Cover','Face_Hood','Face_Goggles'))]
 # Duplicate imports suffix names; name matching remains based on each original's component name.
 if not meshes:raise ValueError(name+' has no selected original wardrobes')
 for o in imported:
  if o.type=='MESH' and o not in meshes:bpy.data.objects.remove(o,do_unlink=True)
 r.name=name+'_Rig'
 return r,meshes
claire,cm=imp(cf,'Claire');s.frame_set(1);update();idle_c=sample(claire)
walk=next(a for a in bpy.data.actions if 'NaturalWalk' in a.name and a.name.startswith('MPFB_GameEngine_Rig'))
claire.animation_data.action=walk
walkposes={}
for i in range(1,63):s.frame_set(i);update();walkposes[i]=sample(claire)
claire.animation_data_clear()
ethan,em=imp(ef,'Ethan');s.frame_set(1);update();idle_e=sample(ethan);ethan.animation_data_clear()
assert set(p81[1])==set(idle_c)==set(idle_e)
# Motion-only fallback for absent FBX external maps, not a final outfit/material change.
fallback=[]
for m in set(m for ob in cm+em for m in ob.data.materials if m):
 if m.node_tree and any(n.type=='TEX_IMAGE' and n.image and n.image.size[0]==0 for n in m.node_tree.nodes):
  fallback.append(m.name);bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
  for socket in ('Base Color','Normal','Roughness'):
   for link in list(bs.inputs[socket].links):m.node_tree.links.remove(link)
  color=bpy.data.materials['Tailored_Jacket'].diffuse_color if m.name.startswith('Art22_JacketBaked') else m.diffuse_color
  bs.inputs['Base Color'].default_value=color;bs.inputs['Roughness'].default_value=.8
  for n in list(m.node_tree.nodes):
   if n.type=='TEX_IMAGE' and n.image and n.image.size[0]==0:m.node_tree.nodes.remove(n)
for im in list(bpy.data.images):
 if im.size[0]==0:bpy.data.images.remove(im,do_unlink=True)

for r in (claire,ethan):
 for b in r.pose.bones:b.rotation_mode='QUATERNION'
def aim(r,n,d):
 b=r.pose.bones[n];m=b.matrix.copy();q=(m.to_quaternion()@Vector((0,1,0))).normalized().rotation_difference(Vector(d).normalized());m=q.to_matrix().to_4x4()@m;m.translation=b.head.copy();b.matrix=m;update()
def solve(r,side,ankle,foot):
 a=r.pose.bones['thigh_'+side];b=r.pose.bones['calf_'+side];H=a.head.copy();A=Vector(ankle);d=A-H
 dist=max(.001,min(d.length,a.length+b.length-.0005));u=d.normalized();pole=Vector((0,-1,0));pole=(pole-u*pole.dot(u)).normalized()
 L,M=a.length,b.length;x=(L*L-M*M+dist*dist)/(2*dist);h=math.sqrt(max(0,L*L-x*x));K=H+u*x+pole*h
 aim(r,'thigh_'+side,K-H);aim(r,'calf_'+side,A-r.pose.bones['calf_'+side].head);aim(r,'foot_'+side,foot)
def reset(r):
 for b in r.pose.bones:b.matrix_basis=Matrix.Identity(4)
 update()
def floor_z(meshes):
 deps=bpy.context.evaluated_depsgraph_get();z=math.inf
 for o in meshes:
  e=o.evaluated_get(deps);m=e.to_mesh()
  if m.vertices:z=min(z,min((e.matrix_world@v.co).z for v in m.vertices))
  e.to_mesh_clear()
 return z
def ground(r,meshes):
 z=floor_z(meshes);r.location.z+=.006-z;update();return floor_z(meshes)
def key(r,f):
 r.keyframe_insert('location',frame=f);r.keyframe_insert('rotation_euler',frame=f)
 for b in r.pose.bones:
  b.keyframe_insert('location',frame=f);b.keyframe_insert('rotation_quaternion',frame=f);b.keyframe_insert('scale',frame=f)
# Claire's short approach is a separate authored visual movement (not a runtime route).
# The original walk sampled pose is eased to the existing ART81 standing pose before kneeling.
def c_pose(f):
 claire.rotation_euler=(0,0,0)
 if f<=25:
  t=(f-1)/24;w=min(smooth(t*4),smooth((1-t)*4))
  walkf=1+round(t*61)
  put(claire,blend(p81[1],walkposes[walkf],w))
  claire.location=(-.16,.93-.49*smooth(t),0)
 elif f<=59:
  k=1+round((f-25)*34/34);put(claire,p81[k]);claire.location=(-.16,.44,0)
 elif f<=90:
  k=35+round((f-59)*8/31);put(claire,p81[k]);claire.location=(-.16,.44,0)
 else:
  k=min(85,43+round((f-90)*42/36));put(claire,p81[k]);claire.location=(-.16,.44,0)
 update()
# Ethan: resting seated pose, slight forward shift, natural bent knees and a gradual extension.
# Parameters: pelvis height, fore-aft shift, lean, ankle Y, arm balance.
ek=[(1,(.29,.04,-14,-.47,.75)),(54,(.29,.04,-14,-.47,.75)),(65,(.31,-.02,18,-.37,.92)),(77,(.48,-.09,26,-.26,1)),(89,(.71,-.06,15,-.12,.55)),(108,(.925,-.004,0,-.025,0)),(141,(.925,-.004,0,-.025,0))]
def eval_keys(f,keys):
 for (a,v),(b,w) in zip(keys,keys[1:]):
  if a<=f<=b:
   t=smooth((f-a)/(b-a));return tuple(x+(y-x)*t for x,y in zip(v,w))
 return keys[-1][1]
def e_pose(f):
 reset(ethan);ethan.rotation_euler=(0,0,math.pi/2);ethan.location=(.28,-.45,0)
 h,y,tilt,ank,arm=eval_keys(f,ek)
 p=ethan.pose.bones['pelvis'];m=Matrix.Rotation(math.radians(tilt),4,'X')@p.bone.matrix_local;m.translation=Vector((.035*arm,y,h));p.matrix=m;update()
 for side,sgn in [('l',1),('r',-1)]:
  solve(ethan,side,(sgn*.20,ank,.075),(0,-1,-.48))
  aim(ethan,'upperarm_'+side,(sgn*(.16+.09*arm),-.13-.25*arm,-1))
  aim(ethan,'lowerarm_'+side,(sgn*.03,-.14-.49*arm,-1+.2*arm))
  aim(ethan,'hand_'+side,(sgn*.04,-.12-.22*arm,-1))
 aim(ethan,'head',(0,-.15-.30*arm,1))
 if f>=98:
  put(ethan,blend(sample(ethan),idle_e,smooth((f-98)/14)))
 update()
def mat(n,c,em=0):
 m=bpy.data.materials.new(n);m.use_nodes=True;bs=m.node_tree.nodes['Principled BSDF'];bs.inputs['Base Color'].default_value=(*c,1);bs.inputs['Roughness'].default_value=.8
 if em:bs.inputs['Emission Color'].default_value=(*c,1);bs.inputs['Emission Strength'].default_value=em
 return m
def box(n,loc,scale,m,bev=.02):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if bev:mod=o.modifiers.new('Rounded visual corners','BEVEL');mod.width=bev;mod.segments=2
 o.data.materials.append(m);return o
# Closed stylized medical pouch is a decorative prop only, no operation or mechanism.
bag=box('Abstract closed support pouch',(0,0,0),(.20,.15,.12),mat('Pouch teal cloth',(.12,.28,.25)),.024)
for n,l,sc,m in [('Pouch pale identification label',(0,-.077,.0),(.08,.006,.04),mat('Pale fabric',(.75,.76,.65))),('Pouch handle',(0,0,.077),(.085,.035,.024),mat('Handle trim',(.10,.12,.11)))]:
 o=box(n,l,sc,m,.007);o.parent=bag
# Three tiny gold graphic ribbons in the restrained ART78 style, only after the ally stands.
gold=mat('ART78-style pale gold status confirmation',(.9,.69,.23),1.1)
ribbons=[]
for j in range(3):
 o=box('Brief gold confirmation stroke',(0,0,0),(.014,.014,.14),gold,.003);ribbons.append(o)
s.frame_start=1;s.frame_end=141;s.render.fps=30
metrics=[]
for f in range(1,142,2):
 s.frame_set(f);c_pose(f);e_pose(f)
 cz=ground(claire,cm);ez=ground(ethan,em)
 grip=claire.matrix_world@claire.pose.bones['hand_l'].head
 # Keep the prop separate from the ally. It accompanies Claire's own hand then rests on studio floor.
 carry=grip+Vector((.025,-.025,-.095));rest=Vector((-.52,.22,.067))
 if f<=50 or f>=111:w=0
 elif f<60:w=smooth((f-50)/10)
 elif f<=100:w=1
 else:w=1-smooth((f-100)/11)
 bag.location=carry.lerp(rest,w);bag.rotation_euler=(0,0,-.16*(1-w));bag.keyframe_insert('location',frame=f);bag.keyframe_insert('rotation_euler',frame=f)
 for j,o in enumerate(ribbons):
  q=(smooth((f-119)/5)*(1-smooth((f-127)/9))) if f>=119 else 0
  ang=j*math.tau/3+.2;o.location=(.28+.27*math.cos(ang),-.45+.27*math.sin(ang),.15+max(0,f-119)*.015);o.scale=(max(.001,q),)*3
  o.keyframe_insert('scale',frame=f);o.keyframe_insert('location',frame=f)
 key(claire,f);key(ethan,f)
 metrics.append({'frame':f,'claire_mesh_min_z':cz,'ethan_mesh_min_z':ez,'pouch_bottom_z':bag.location.z-.06,'pouch_hand_handle_gap_m':(bag.location+Vector((0,0,.077))-grip).length,'pouch_rest_weight':w,'ethan_pelvis_z':(ethan.matrix_world@ethan.pose.bones['pelvis'].head).z,'gold_scale':max(o.scale.x for o in ribbons)})
floor=box('Studio floor',(0,0,-.035),(18,18,.046),mat('Studio slate',(.048,.063,.075)),0)
def area(n,l,e,col,z):
 d=bpy.data.lights.new(n,'AREA');d.energy=e;d.color=col;d.size=z;o=bpy.data.objects.new(n,d);s.collection.objects.link(o);o.location=l;o.rotation_euler=(Vector((0,0,.65))-o.location).to_track_quat('-Z','Y').to_euler()
area('Soft key',(-4,-4,6),620,(.92,.96,1),5);area('Fill',(3,3,4),225,(.80,.88,1),4)
s.world=bpy.data.worlds.new('Studio world');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.10,.14,.18,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.32
d=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',d);s.collection.objects.link(cam);s.camera=cam;d.type='ORTHO'
def view(v):
 center=Vector((0,.07,.63));vec=Vector((-.66,-1.4,1.55) if v=='RTS' else (-.38,-1.8,.64)).normalized();cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();d.ortho_scale=3.48 if v=='RTS' else 3.28
view('RTS');s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=12;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=320;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.view_settings.view_transform='AgX';s.frame_set(59)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART83_TwoAvatar_Candidate.blend'),compress=True)
frames=list(range(1,142,4))
for i,f in enumerate(frames):
 s.frame_set(f);s.render.filepath=str(out/f'frame_{i:03d}.png');bpy.ops.render.render(write_still=True)
view('Near')
for f in (25,59,81,109,125):
 s.frame_set(f);s.render.filepath=str(out/f'Near_{f:03d}.png');bpy.ops.render.render(write_still=True)
check={'status':'VISUAL CANDIDATE ONLY','source_sha256':{p.name:hashlib.sha256(p.read_bytes()).hexdigest() for p in (cf,ef,art81)},'bones':[len(claire.pose.bones),len(ethan.pose.bones)],'mesh_counts':[len(cm),len(em)],'source_samples':metrics,'render_frames':frames,'near_frames':[25,59,81,109,125],'device':'CPU','threads':2,'samples':12,'clinical_or_gameplay':False,'missing_texture_fallback_materials':sorted(fallback)}
(out/'checks.json').write_text(json.dumps(check,indent=2));print('ART83 COMPLETE',len(frames))
