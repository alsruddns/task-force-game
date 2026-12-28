"""Retarget licensed CMU source-only skeletal capture onto original GNM 22-bone rig.
No external mesh, no raw captured motion committed. Work only on ordinary locomotion.
Inputs: original ART14 .blend and CodePawl CMU unchanged-joint skeleton GLB.
"""
import bpy,sys,math,json,struct,numpy as np
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
root=Path(sys.argv[sys.argv.index('--')+1]);src=Path(sys.argv[sys.argv.index('--')+2]);out=root/'ArtPipeline/TF-ART-15B'
basis=Quaternion((1,0,0),math.pi/2)
# glTF y-up, +z forward -> Blender z-up, -y forward.
def vec(v):return basis@Vector(v)
def rot(q):return basis@q@basis.inverted()
class Capture:
 def __init__(self,path):
  b=Path(path).read_bytes();l,_=struct.unpack_from('<II',b,12);self.j=json.loads(b[20:20+l]);self.bin=b[28+l:]
  a=self.j['animations'][0];self.data={(c['target']['node'],c['target']['path']):self.acc(a['samplers'][c['sampler']]['output']) for c in a['channels']}
  self.count=len(next(iter(self.data.values())));self.nodes=self.j['nodes'];self.id={n['name']:i for i,n in enumerate(self.nodes)}
  self.frames=[self.fk(f) for f in range(self.count)]
 def acc(self,i):
  a=self.j['accessors'][i];v=self.j['bufferViews'][a['bufferView']];n={'SCALAR':1,'VEC3':3,'VEC4':4,'MAT4':16}[a['type']]
  return np.frombuffer(self.bin,dtype='<f4',count=a['count']*n,offset=v.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,n)
 def fk(self,f):
  P={};Q={}
  def walk(i,p,q):
   n=self.nodes[i];v=Vector(self.data[i,'translation'][f] if (i,'translation') in self.data else n.get('translation',(0,0,0)));t=self.data[i,'rotation'][f] if (i,'rotation') in self.data else n.get('rotation',(0,0,0,1))
   r=Quaternion((t[3],t[0],t[1],t[2]));P[n['name']]=p+q@v;Q[n['name']]=q@r
   for child in n.get('children',[]):walk(child,P[n['name']],Q[n['name']])
  walk(0,Vector(),Quaternion());return {k:vec(v) for k,v in P.items()},{k:rot(v) for k,v in Q.items()}
 def rest_dir(self,child):return vec(self.nodes[self.id[child]]['translation']).normalized()
def reset(rig):
 for b in rig.pose.bones:b.rotation_mode='QUATERNION';b.rotation_quaternion=Quaternion();b.location=(0,0,0);b.scale=(1,1,1)
 bpy.context.view_layer.update()
def set_rotation(b,q,head=None):
 p=b.head.copy() if head is None else head
 b.matrix=Matrix.Translation(p)@q.to_matrix().to_4x4();bpy.context.view_layer.update()
def aim(b,target):
 orig=(b.bone.tail_local-b.bone.head_local).normalized();d=(target-b.head).normalized()
 q=orig.rotation_difference(d)@b.bone.matrix_local.to_quaternion()
 set_rotation(b,q)
def aligned(b,q,src_dir):
 d=(b.bone.tail_local-b.bone.head_local).normalized()
 return q@d.rotation_difference(src_dir)@b.bone.matrix_local.to_quaternion()
def solve_leg(rig,side,target,knee_direction,footq):
 thigh=rig.pose.bones[side+'_leg'];shin=rig.pose.bones[side+'_knee'];foot=rig.pose.bones[side+'_foot']
 hip=thigh.head.copy();delta=target-hip;distance=min(delta.length,thigh.bone.length+shin.bone.length-.001);d=delta.normalized()
 a,b=thigh.bone.length,shin.bone.length;along=(a*a-b*b+distance*distance)/(2*distance);h=math.sqrt(max(0,a*a-along*along))
 raw=knee_direction-d*knee_direction.dot(d)
 forward=Vector((0,-1,0))-d*Vector((0,-1,0)).dot(d);forward.normalize()
 # At near extension the measured bend plane can be ill-defined. Keep forward knee polarity
 # and blend a small captured lateral component instead of flipping the knee axis.
 if raw.length>.03 and raw.dot(forward)>0:perp=(forward*.76+raw.normalized()*.24).normalized()
 else:perp=forward
 knee=hip+d*along+perp*h;actual=hip+d*distance
 aim(thigh,knee);aim(shin,actual);set_rotation(foot,footq,actual)
 return (actual-target).length
def cycle(cap,start,end,rig,name):
 # Travel detrending and endpoint easing maintain a locally continuous loop; source rotation, including foot roll, retained.
 data=cap.frames;P0,Q0=data[start];P1,Q1=data[end];n=end-start;delta=P1['root']-P0['root']
 rootx=sum(data[f][0]['root'].x for f in range(start,end+1))/(n+1)
 meanz=sum(data[f][0]['root'].z-delta.z*((f-start)/n) for f in range(start,end+1))/(n+1)
 # Floor based on lower captured toe; remove drift over loop, not the actual toe lift.
 floor0=min(min(data[f][0][s+'toes'].z for s in ('l','r'))-delta.z*((f-start)/n) for f in range(start,end+1))
 legscale=.98
 act=bpy.data.actions.new(name);act.use_fake_user=True;rig.animation_data.action=act
 metrics={'maxIKResidual':0,'maxHandClearance':0,'minHandToTorso':1e9,'maxStride':0,'minToe':1e9,'maxToe':-1e9,'rootTravel':abs(delta.y)*legscale,'seconds':n/60,'maxArmSwing':0}
 previous={}
 for i in range(n+1):
  f=start+i;t=i/n;P,Q=data[f]
  # Blend loop seam over last 12% using offset correction; pose coordinates are interpolated in root-relative space.
  taper=(max(0,(t-.88)/.12))**2
  def sq(k):return Q[k].slerp(Q0[k],taper)
  def point(k):return P[k] + (P0[k]+delta-P1[k])*taper
  reset(rig)
  hips=rig.pose.bones['hips'];hipPos=hips.bone.head_local.copy()+Vector(((point('root').x-rootx)*legscale, (point('root').y-(P0['root'].y+delta.y*t))*legscale, (point('root').z-delta.z*t-meanz)*legscale+.012))
  hipq=sq('root')@hips.bone.matrix_local.to_quaternion()
  set_rotation(hips,hipq,hipPos)
  # Upper body world rotations preserve real reciprocal counter-rotation.
  for target,source in [('spine_1','lowerback'),('spine_2','upperback'),('spine_3','thorax'),('neck','lowerneck'),('head','head')]:
   b=rig.pose.bones[target];set_rotation(b,sq(source)@b.bone.matrix_local.to_quaternion())
  # Keep shoulders articulated and actual captured upper/lower arm swing.
  for side,s,sg in [('left','l',1),('right','r',-1)]:
   b=rig.pose.bones[side+'_shoulder'];set_rotation(b,sq(s+'clavicle')@b.bone.matrix_local.to_quaternion())
   # A modest outward clearance adaptation for the clothed GNM body and its broader garment sleeves.
   abduction=Quaternion((0,1,0),-sg*(.23 if 'Jog' in name else .17))
   for dst,source,child in [(side+'_arm',s+'humerus',s+'radius'),(side+'_elbow',s+'radius',s+'wrist'),(side+'_hand',s+'wrist',s+'hand')]:
    b=rig.pose.bones[dst];q=abduction@aligned(b,sq(source),cap.rest_dir(child))
    if dst.endswith('_elbow'):
     arm=rig.pose.bones[side+'_arm'];u=(arm.tail-arm.head).normalized()
     v=q@Vector((0,1,0));angle=u.angle(v)
     # Preserve captured bend but soften extreme flex in bulky costume, keeping hands away from chest.
     limit=math.radians(96 if 'Jog' in name else 68)
     if angle>limit:
      axis=v.cross(u)
      if axis.length>.001:q=Quaternion(axis.normalized(),angle-limit)@q
    set_rotation(b,q)
  # Retarget actual captured foot roll from world rotations. Keep target ball of foot at scaled captured location.
  goals=[]
  for side,s,sg in [('left','l',1),('right','r',-1)]:
   foot=rig.pose.bones[side+'_foot'];targetToe=point(s+'toes')
   toe=Vector(((targetToe.x-rootx)*legscale*1.12+sg*.025,(targetToe.y-(P0['root'].y+delta.y*t))*legscale,(targetToe.z-delta.z*t-floor0)*legscale+.02))
   fq=sq(s+'foot')@foot.bone.matrix_local.to_quaternion()
   toeVector=foot.bone.matrix_local.to_quaternion().inverted()@(foot.bone.tail_local-foot.bone.head_local)
   target=toe-fq@toeVector
   knee=point(s+'tibia')-point(s+'femur')
   goals.append((side,s,target,knee,fq,toe))
  # Lower pelvis only if target foot is unreachable; preserve realistic source knee extension, avoid snapping.
  extra=0
  for side,s,target,knee,fq,toe in goals:
   h=rig.pose.bones[side+'_leg'].head.copy();lim=rig.pose.bones[side+'_leg'].bone.length+rig.pose.bones[side+'_knee'].bone.length-.003
   dx=(h-target);horizontal=math.hypot(dx.x,dx.y);needed=dx.z-math.sqrt(max(.01,lim*lim-horizontal*horizontal));extra=max(extra,needed)
  if extra>0:
   set_rotation(hips,hipq,hipPos-Vector((0,0,min(extra,.12))))
   # Child rotations remain intact when parent translation changes.
  for side,s,target,knee,fq,toe in goals:
   err=solve_leg(rig,side,target,knee,fq);metrics['maxIKResidual']=max(metrics['maxIKResidual'],err)
   t=rig.pose.bones[side+'_toe_base'];set_rotation(t,sq(s+'toes')@t.bone.matrix_local.to_quaternion())
   actual=rig.pose.bones[side+'_foot'].tail
   metrics['minToe']=min(metrics['minToe'],actual.z);metrics['maxToe']=max(metrics['maxToe'],actual.z)
   hand=rig.pose.bones[side+'_hand'].head;torso=rig.pose.bones['spine_2'].head
   metrics['minHandToTorso']=min(metrics['minHandToTorso'],(hand-torso).length)
   metrics['maxArmSwing']=max(metrics['maxArmSwing'],abs((rig.pose.bones[side+'_elbow'].head-rig.pose.bones[side+'_arm'].head).y))
  metrics['maxStride']=max(metrics['maxStride'],abs(rig.pose.bones['left_foot'].head.y-rig.pose.bones['right_foot'].head.y))
  for b in rig.pose.bones:
   q=b.rotation_quaternion.copy()
   if b.name in previous and q.dot(previous[b.name])<0:q.negate();b.rotation_quaternion=q
   previous[b.name]=q
   b.keyframe_insert('rotation_quaternion',frame=i+1,group=b.name)
   b.keyframe_insert('location',frame=i+1,group=b.name)
 return act,metrics
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-14/Ethan_Tailored.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
for a in list(bpy.data.actions):bpy.data.actions.remove(a)
bpy.context.scene.render.fps=60
walk=Capture(src/'08_01-walk_skeleton.glb')
run=Capture(src/'09_01-run_skeleton.glb')
# One central walk stride and one run cycle, choose fixed explicit source indices.
wa,wm=cycle(walk,42,103,rig,'NaturalWalk')
ra,rm=cycle(run,5,49,rig,'NaturalJog')
rig.animation_data.action=wa;bpy.context.scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Ethan_Mocap_Walk.blend'),compress=True)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(root/'Game/Assets/TaskForce/Art/TFART15B/Clips/RetargetedLocomotion.fbx'),use_selection=True,object_types={'ARMATURE'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
result={'walk':wm,'jog':rm,'bones':len(rig.data.bones)}
(root/'Docs/Art/TFART15B/source_motion_metrics.json').write_text(json.dumps(result,indent=2));print('TFART15B_SOURCE_PASS',result)
