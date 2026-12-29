"""ART84: bounded cloud-only refinement of the original ART83 visual scene."""
import bpy,sys,json,math,hashlib
from pathlib import Path
from mathutils import Vector,Matrix
source,out=map(Path,sys.argv[sys.argv.index('--')+1:]);out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(source));s=bpy.context.scene
C=bpy.data.objects['Claire_Rig'];E=bpy.data.objects['Ethan_Rig'];bag=bpy.data.objects['Abstract closed support pouch']
def update():bpy.context.view_layer.update()
def bind(r):return [o for o in s.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)]
cm,em=bind(C),bind(E)
def sample(r):return {b.name:b.matrix_basis.copy() for b in r.pose.bones}
def put(r,pose,loc,rot):
 r.location=loc;r.rotation_euler=rot
 for b in r.pose.bones:b.matrix_basis=pose[b.name]
 update()
def aim(r,n,d):
 b=r.pose.bones[n];m=b.matrix.copy();q=(m.to_quaternion()@Vector((0,1,0))).normalized().rotation_difference(Vector(d).normalized());m=q.to_matrix().to_4x4()@m;m.translation=b.head.copy();b.matrix=m;update()
def solve(r,side,target,leg=True,pole=(0,-1,0)):
 names=('thigh_','calf_') if leg else ('upperarm_','lowerarm_')
 a=r.pose.bones[names[0]+side];b=r.pose.bones[names[1]+side];H=a.head.copy();A=Vector(target);d=A-H
 dist=max(.001,min(d.length,a.length+b.length-.0005));u=d.normalized();p=Vector(pole);p=(p-u*p.dot(u)).normalized()
 L,M=a.length,b.length;x=(L*L-M*M+dist*dist)/(2*dist);h=math.sqrt(max(0,L*L-x*x));K=H+u*x+p*h
 aim(r,names[0]+side,K-H);aim(r,names[1]+side,A-r.pose.bones[names[1]+side].head)
def low(meshes,seat=False):
 deps=bpy.context.evaluated_depsgraph_get();z=math.inf
 for o in meshes:
  if seat and 'OriginalTrouser' not in o.name:continue
  e=o.evaluated_get(deps);m=e.to_mesh()
  if seat:
   indices=[v.index for v in o.data.vertices if any(o.vertex_groups[g.group].name=='pelvis' and g.weight>.30 for g in v.groups)]
  else:indices=range(len(m.vertices))
  if len(indices):z=min(z,min((e.matrix_world@m.vertices[i].co).z for i in indices))
  e.to_mesh_clear()
 return z
def ground(r,mesh):
 z=low(mesh);r.location.z+=.002-z;update();return low(mesh)
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def palm(r):return r.matrix_world@(r.pose.bones['hand_l'].head.lerp(r.pose.bones['hand_l'].tail,.55))
def handle():return bag.matrix_world@Vector((0,0,.077))
def key(r,f):
 r.keyframe_insert('location',frame=f);r.keyframe_insert('rotation_euler',frame=f)
 for b in r.pose.bones:
  for prop in ('location','rotation_quaternion','scale'):b.keyframe_insert(prop,frame=f)
# Snapshot the existing source before altering any keyframes.
snap={};base_metrics=[]
for f in range(1,142,2):
 s.frame_set(f);update();snap[f]={r.name:(sample(r),r.location.copy(),r.rotation_euler.copy()) for r in (C,E)}
 base_metrics.append({'frame':f,'seat_region_min_z':low(em,True),'ethan_mesh_min_z':low(em),'claire_mesh_min_z':low(cm),'palm_handle_gap_m':(palm(C)-handle()).length,'bag_bottom_z':bag.location.z-.06,'ethan_pelvis_z':(E.matrix_world@E.pose.bones['pelvis'].head).z})
# In the revised seated-to-standing section, feet remain on original staged anchors;
# the pelvis begins lower and gradually shifts under shoulders as legs straighten.
def revise_ethan(f):
 put(E,*snap[f][E.name]);a=min(1,1-smooth((f-55)/30))
 if a>.0001 or 55<=f<113:
  ankles={side:E.pose.bones['foot_'+side].head.copy() for side in ('l','r')}
  feet={side:(E.pose.bones['foot_'+side].matrix.to_quaternion()@Vector((0,1,0))).normalized() for side in ('l','r')}
  p=E.pose.bones['pelvis'];m=p.matrix.copy();m.translation+=Vector((0,-.035*a,-.225*a));
  if 55<=f<113:
   # A longer eased lift profile rather than the earlier steep local ramp.
   world_height=.162+(.916-.162)*smooth((f-55)/58)
   m.translation.z=world_height-E.location.z
  p.matrix=m;update()
  for side,sg in [('l',1),('r',-1)]:
   solve(E,side,ankles[side]);aim(E,'foot_'+side,feet[side])
   # Bring hands near the character's own knees while seated, with a natural elbow bend.
   wrist=E.pose.bones['hand_'+side].head.copy()
   kneep=E.pose.bones['calf_'+side].head.copy()
   target=kneep+Vector((sg*.035,-.04,.09))
   solve(E,side,wrist.lerp(target,a),False,(sg,0,-.45))
   aim(E,'hand_'+side,Vector((sg*.02,-.45,-1)))
 ground(E,em)
# Placement/pickup is strictly closed decorative pouch manipulation.
# Add forward torso lean for the two reach intervals and maintain original leg anchors.
def c_reach(f):
 return max(smooth((f-43)/13)*(1-smooth((f-59)/13)),smooth((f-87)/12)*(1-smooth((f-101)/14)))
def revise_claire_body(f):
 put(C,*snap[f][C.name]);w=c_reach(f)
 if w>.0001:
  ankles={side:C.pose.bones['foot_'+side].head.copy() for side in ('l','r')}
  feet={side:(C.pose.bones['foot_'+side].matrix.to_quaternion()@Vector((0,1,0))).normalized() for side in ('l','r')}
  p=C.pose.bones['pelvis'];m=p.matrix.copy();rot=Matrix.Rotation(math.radians(46*w),4,'X')
  m=rot@m;m.translation=p.head+Vector((0,-.035*w,-.085*w));p.matrix=m;update()
  for side in ('l','r'):solve(C,side,ankles[side]);aim(C,'foot_'+side,feet[side])
  # Visual counterbalance only.
  aim(C,'head',(0,-.50,.87))
 ground(C,cm)
# Establish one fixed, ground-level resting prop location near Claire's left shoulder
# at the reach midpoint, not across the body. Choose reachable projected shoulder x/y.
s.frame_set(57);revise_claire_body(57)
shoulder=C.matrix_world@C.pose.bones['upperarm_l'].head
rest=Vector((shoulder.x+.035,shoulder.y-.08,.050))
print('ART84 prop rest',tuple(rest),'shoulder',tuple(shoulder),flush=True)
metrics=[]
for f in range(1,142,2):
 s.frame_set(f);revise_ethan(f);revise_claire_body(f)
 # Carry the bag by its illustrated handle. During set-down/retrieval guide hand toward handle.
 # Reach targets blend at the same intervals as the decorative hand motion.
 place=smooth((f-45)/12);pickup=smooth((f-99)/12)
 w=place*(1-pickup)
 carrying=(f<57 or f>99)
 reach=c_reach(f)
 # At release and retrieval, use a reachable closed-pouch handle target; no device operation.
 if reach>.0001:
  desired=rest+Vector((0,0,.077))
  current=palm(C)
  target=current.lerp(desired,reach)
  hand=C.pose.bones['hand_l'];offset=C.matrix_world.to_3x3()@((hand.tail-hand.head)*.55)
  solve(C,'l',C.matrix_world.inverted()@(target-offset),False,(1,0,-.25))
  aim(C,'hand_l',(0,-.15,-1))
  ground(C,cm)
 grip=palm(C);carry=grip-Vector((0,0,.077))
 # Ground phase and carry phase use same fixed prop; preserve exact position while released.
 if f<=57:bag.location=carry.lerp(rest,place)
 elif f<99:bag.location=rest
 else:bag.location=rest.lerp(carry,pickup)
 bag.rotation_euler=(0,0,0);bag.keyframe_insert('location',frame=f);bag.keyframe_insert('rotation_euler',frame=f);update()
 key(C,f);key(E,f)
 metrics.append({'frame':f,'seat_region_min_z':low(em,True),'ethan_mesh_min_z':low(em),'claire_mesh_min_z':low(cm),'palm_handle_gap_m':(palm(C)-handle()).length,'bag_bottom_z':bag.location.z-.06,'ethan_pelvis_z':(E.matrix_world@E.pose.bones['pelvis'].head).z})
# Preserve original effect animation and exact camera configuration; only the two avatar/prop poses changed.
s.frame_set(59)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'ART84_TwoAvatar_Refinement.blend'),compress=True)
report={'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'status':'VISUAL CANDIDATE REVIEW','before':base_metrics,'after':metrics,'bones':[len(C.pose.bones),len(E.pose.bones)],'render_device':'CPU','threads':2}
(out/'checks.json').write_text(json.dumps(report,indent=2))
# Matched ART83 near camera and exact existing source-frame numbers.
cam=s.camera;center=Vector((0,.07,.63));vec=Vector((-.38,-1.8,.64)).normalized();cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.28
for f in (25,59,81,109,125):
 s.frame_set(f);s.render.filepath=str(out/f'Near_{f:03d}.png');bpy.ops.render.render(write_still=True)
print('ART84 INITIAL REVIEW RENDER DONE',flush=True)
