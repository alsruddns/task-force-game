"""Shorter original neutral pose sequence; standalone art mock, not gameplay."""
import bpy,sys,hashlib,json,math
from pathlib import Path
from mathutils import Vector,Matrix
d=Path(sys.argv[sys.argv.index('--')+1]);root=d.parent
source83=root/'art83/ART83_TwoAvatar_Candidate.blend';source85=root/'art85/ART85_ExactMaterial_Portable.blend'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(source83)=='1a77a5e7f0bddca2bb23127c08f6bc30c686c156061338316c839233e0fca9da' and sha(source85)=='009710fdda12fc481b71e6607513d626b16a71c355eea8429273d4997b8b3ae9'
def sample(o):return(o.matrix_basis.copy(),{b.name:b.matrix_basis.copy() for b in o.pose.bones} if o.type=='ARMATURE' else {})
def diff(a,b):return max(abs(x-y) for u,v in zip(a,b) for x,y in zip(u,v))
bpy.ops.wm.open_mainfile(filepath=str(source83));s=bpy.context.scene;C=bpy.data.objects['Claire_Rig'];rest={b.name:b.bone.matrix_local.copy() for b in C.pose.bones};SC={}
for f in range(25,127):
 s.frame_set(f);bpy.context.view_layer.update();SC[f]=sample(C)
bpy.ops.wm.open_mainfile(filepath=str(source85));s=bpy.context.scene;C=bpy.data.objects['Claire_Rig'];E=bpy.data.objects['Ethan_Rig'];P=bpy.data.objects['Abstract closed support pouch'];R=sorted([o for o in s.objects if o.name.startswith('Brief gold confirmation stroke')],key=lambda o:o.name)
assert len(rest)==len(C.pose.bones)==53 and set(rest)=={b.name for b in C.pose.bones}
resterr=max(diff(rest[b.name],b.bone.matrix_local) for b in C.pose.bones);assert resterr<1e-6
SE={};old=[]
def meshes(r):return [o for o in s.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object==r for m in o.modifiers) and not o.hide_render]
cm=meshes(C)
def ground_min():
 deps=bpy.context.evaluated_depsgraph_get();z=math.inf
 for o in cm:
  ev=o.evaluated_get(deps);m=ev.to_mesh();z=min(z,min((ev.matrix_world@v.co).z for v in m.vertices));ev.to_mesh_clear()
 return z
def metric(f):
 return {'frame':f,'pelvis_z':(C.matrix_world@C.pose.bones['pelvis'].head).z,'root_xy':list(C.matrix_world.translation)[:2],'mesh_min_z':ground_min(),'foot_heads':{k:list(C.matrix_world@C.pose.bones['foot_'+k].head) for k in ('l','r')}}
for f in range(25,142):
 s.frame_set(f);bpy.context.view_layer.update();SE[f]={o.name:sample(o) for o in [E,P]+R}
 if f<=75:old.append(metric(f))
fixed=SE[75][P.name]
for o in [C,E,P]+R:o.animation_data_clear()
# Pose-space blend only between two nearby original kneeling poses, then play original forward rising motion.
def blend_m(a,b,t):
 la,qa,sa=a.decompose();lb,qb,sb=b.decompose();return Matrix.LocRotScale(la.lerp(lb,t),qa.slerp(qb,t),sa.lerp(sb,t))
def blend_pose(a,b,t):return(blend_m(a[0],b[0],t),{k:blend_m(v,b[1][k],t) for k,v in a[1].items()})
def key(o,p,n,hide=False):
 o.matrix_basis=p[0].copy()
 if hide:o.scale=(.001,.001,.001)
 for k in ('location','rotation_quaternion' if o.rotation_mode=='QUATERNION' else 'rotation_euler','scale'):o.keyframe_insert(k,frame=n)
 for name,m in p[1].items():
  b=o.pose.bones[name];b.matrix_basis=m
  for k in ('location','rotation_quaternion' if b.rotation_mode=='QUATERNION' else 'rotation_euler','scale'):b.keyframe_insert(k,frame=n)
rec=[];variants=[];n=1
for label,cancel in [('SHORT SUCCESS',False),('SHORT CANCEL',True)]:
 start=n
 def add(cp,ef,gf,phase,hidden):
  global n
  key(C,cp,n);key(E,SE[ef][E.name],n);key(P,fixed,n)
  for o in R:key(o,SE[gf][o.name],n,hidden)
  rec.append({'frame':n,'variant':label,'phase':phase,'Ethan_source_frame':ef,'gold_source_frame':gf,'gold_suppressed':hidden});n+=1
 for f in range(25,60):add(SC[f],53,119,'PREP',True)
 hs=n
 for _ in range(15):add(SC[59],53,119,'HOLD',True)
 gate=n
 # Independent forward exit: ease from same hold to original later kneel reference over 8 frames.
 for j in range(1,89 if not cancel else 45):
  if j<=8:
   t=j/8;t=t*t*(3-2*t);p=blend_pose(SC[59],SC[90],t)
  else:p=SC[min(126,90+j-8)]
  add(p,53 if cancel else 53+j,119 if cancel else 53+j,'CANCEL FORWARD EXIT' if cancel else 'AFTER MOCK SUCCESS',cancel)
 variants.append({'label':label,'start':start,'hold_start':hs,'hold_frames':15,'mock_gate':gate,'end':n-1,'cancel':cancel});n+=5
for a in bpy.data.actions:
 if a.users:
  try:
   for fc in a.fcurves:
    for k in fc.keyframe_points:k.interpolation='LINEAR'
  except AttributeError:pass
s.frame_start=1;s.frame_end=variants[-1]['end'];s.render.fps=30
for m in list(s.timeline_markers):s.timeline_markers.remove(m)
for v in variants:
 for label,f in [('PREP',v['start']),('HOLD',v['hold_start']),('MOCK CANCEL' if v['cancel'] else 'MOCK SUCCESS',v['mock_gate']),('END',v['end'])]:s.timeline_markers.new(v['label']+' / '+label,frame=f)
# Exact frozen ally pose through prep/hold/cancel.
ethan_delta=0;gold={};new=[];cancel_met=[]
for r in rec:
 f=r['frame'];s.frame_set(f);bpy.context.view_layer.update()
 if r['gold_suppressed']:
  a=sample(E);b=SE[53][E.name];ethan_delta=max(ethan_delta,diff(a[0],b[0]),max(diff(a[1][k],v) for k,v in b[1].items()))
  assert max(o.scale.x for o in R)<=.001001
 if max(o.scale.x for o in R)>.01:gold.setdefault(r['variant'],[]).append(f)
 if r['phase']=='PREP' and r['variant']=='SHORT SUCCESS':new.append(metric(f))
 if r['variant']=='SHORT CANCEL' and r['phase']=='CANCEL FORWARD EXIT':cancel_met.append(metric(f))
assert ethan_delta<1e-5 and 'SHORT CANCEL' not in gold and len(gold['SHORT SUCCESS'])==16
def summary(m):
 z=[x['pelvis_z'] for x in m];v=[30*(b-a) for a,b in zip(z,z[1:])]
 xy=m[0]['root_xy']
 feet={k:[x['foot_heads'][k] for x in m] for k in ('l','r')}
 return {'frames':len(m),'elapsed_s':(len(m)-1)/30,'pelvis_vertical_peak_abs_speed_art_units_s':max(abs(x) for x in v),'pelvis_vertical_peak_abs_accel_art_units_s2':max(abs((a-b)*30) for a,b in zip(v,v[1:])), 'root_xy_max_delta':max(math.dist(x['root_xy'],xy) for x in m),'mesh_min_z_range':[min(x['mesh_min_z'] for x in m),max(x['mesh_min_z'] for x in m)],'foot_head_max_step_art_units':{k:max(math.dist(a,b) for a,b in zip(arr,arr[1:])) for k,arr in feet.items()}}
print('METRICS',summary(old),summary(new),summary(cancel_met),flush=True)
# Verify that shorter variant has no more than small ground penetration in sampled frames.
assert min(x['mesh_min_z'] for x in new+cancel_met)>-.04
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.use_denoising=False;s.cycles.samples=16;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=320;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
cam=s.camera;center=Vector((0,.07,.63));vec=Vector((-.66,-1.4,1.55)).normalized();cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.48
s.frame_set(variants[0]['hold_start']);bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART102_ShortSupportCandidate.blend'),compress=True)
a,b=variants;shots=[('PREP MID',a['start']+17),('NEUTRAL HOLD',a['mock_gate']-1),('AFTER SUCCESS RISE',a['mock_gate']+27),('SUCCESS ACCENT',min(gold[a['label']])+5),('CANCEL FORWARD EXIT',b['mock_gate']+25),('CANCEL RETURNED',b['end'])]
for i,(label,f) in enumerate(shots):
 s.frame_set(f);s.render.filepath=str(d/f'shot_{i:02}.png');bpy.ops.render.render(write_still=True)
m={'status':'Offline visual candidate; no gameplay timing','sources':{'ART83':sha(source83),'ART85':sha(source85)},'source_rig_rest_matrix_max_error':resterr,'fps':30,'variants':variants,'frames':rec,'old_ART101_prep_metrics':summary(old),'new_prep_metrics':summary(new),'cancel_forward_exit_metrics':summary(cancel_met),'ethan_pre_and_cancel_pose_delta':ethan_delta,'gold_visible_frames':gold,'shots':[{'label':x,'frame':f,'file':f'shot_{i:02}.png'} for i,(x,f) in enumerate(shots)],'actual_game_timing':False,'unity_validation':False}
(d/'checks.json').write_text(json.dumps(m,indent=2));print('ART102 PASS')
