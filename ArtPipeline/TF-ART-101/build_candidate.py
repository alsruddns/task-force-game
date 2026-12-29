"""Isolated visual storyboard timeline. No game events or actual action durations."""
import bpy,sys,hashlib,json
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;source=Path(bpy.data.filepath)
assert hashlib.sha256(source.read_bytes()).hexdigest()=='009710fdda12fc481b71e6607513d626b16a71c355eea8429273d4997b8b3ae9'
C=bpy.data.objects['Claire_Rig'];E=bpy.data.objects['Ethan_Rig'];P=bpy.data.objects['Abstract closed support pouch'];R=sorted([o for o in s.objects if o.name.startswith('Brief gold confirmation stroke')],key=lambda o:o.name)
assert len(R)==3 and len(C.pose.bones)==len(E.pose.bones)==53
def sample(o):
 return (o.matrix_basis.copy(),{b.name:b.matrix_basis.copy() for b in o.pose.bones} if o.type=='ARMATURE' else {})
A=[C,E,P]+R;S={}
for f in range(25,142):
 s.frame_set(f);bpy.context.view_layer.update();S[f]={o.name:sample(o) for o in A}
for o in A:o.animation_data_clear()
def pose(o,source_frame,out_frame,hide=False):
 m,bones=S[source_frame][o.name];o.matrix_basis=m.copy()
 if hide:o.scale=(.001,.001,.001)
 for prop in ('location','rotation_quaternion' if o.rotation_mode=='QUATERNION' else 'rotation_euler','scale'):o.keyframe_insert(prop,frame=out_frame)
 for name,m in bones.items():
  b=o.pose.bones[name];b.matrix_basis=m
  for prop in ('location','rotation_quaternion' if b.rotation_mode=='QUATERNION' else 'rotation_euler','scale'):b.keyframe_insert(prop,frame=out_frame)
variants=[];frames=[];n=1
# Illustrative holds only, deliberately not game skill level timings.
for label,h,cancel in [('SHORT HOLD',15,False),('LONG HOLD',60,False),('CANCELLED',30,True)]:
 start=n
 def add(cf,ef,gf,phase,hidden):
  global n
  for o,f in [(C,cf),(P,cf),(E,ef)]:pose(o,f,n)
  for o in R:pose(o,gf,n,hidden)
  frames.append({'frame':n,'variant':label,'phase':phase,'Claire_source':cf,'Ethan_source':ef,'gold_source':gf,'gold_suppressed':hidden});n+=1
 for f in range(25,76):add(f,53,119,'PREP',True)
 hold_start=n
 for q in range(h):add(75,53,119,'HOLD',True)
 gate=n
 if cancel:
  for f in range(74,24,-1):add(f,53,119,'CANCEL RETURN',True)
 else:
  for j in range(1,89):add(min(141,75+j),53+j,53+j,'AFTER MOCK SUCCESS',False)
 end=n-1
 variants.append({'label':label,'source_prep_frames':[25,75],'start':start,'hold_start':hold_start,'hold_frames':h,'hold_s':h/30,'mock_gate':gate,'end':end,'cancel':cancel})
 n+=5 # explicit shot gap; not a continuous animation.
for a in bpy.data.actions:
 if a.users:
  try:
   for fc in a.fcurves:
    for k in fc.keyframe_points:k.interpolation='LINEAR'
  except AttributeError:pass
s.frame_start=1;s.frame_end=variants[-1]['end'];s.render.fps=30
for m in list(s.timeline_markers):s.timeline_markers.remove(m)
for v in variants:
 for name,f in [('PREP',v['start']),('HOLD',v['hold_start']),('MOCK CANCEL' if v['cancel'] else 'MOCK SUCCESS',v['mock_gate']),('END',v['end'])]:s.timeline_markers.new(v['label']+' / '+name,frame=f)
# Verify actual evaluated pose matrix basis against intended snapshots, not merely authored keys.
def diff(m,n):return max(abs(a-b) for row1,row2 in zip(m,n) for a,b in zip(row1,row2))
max_err=0;pre_gold=0;cancel_gold=0;pre_ethan=0;gold_visible={}
for r in frames:
 s.frame_set(r['frame']);bpy.context.view_layer.update()
 for o,f in [(C,r['Claire_source']),(P,r['Claire_source']),(E,r['Ethan_source'])]:
  actual=sample(o);expect=S[f][o.name];err=max(diff(actual[0],expect[0]),max([diff(actual[1][k],v) for k,v in expect[1].items()] or [0]));max_err=max(max_err,err)
 if r['phase'] in ('PREP','HOLD','CANCEL RETURN'):pre_ethan=max(pre_ethan,diff(E.matrix_basis,S[53][E.name][0]),max(diff(b.matrix_basis,S[53][E.name][1][b.name]) for b in E.pose.bones))
 g=max(o.scale.x for o in R)
 if r['gold_suppressed']:pre_gold=max(pre_gold,g)
 if r['variant']=='CANCELLED':cancel_gold=max(cancel_gold,g)
 if g>.01:gold_visible.setdefault(r['variant'],[]).append(r['frame'])
assert max_err<1e-4 and pre_ethan<1e-5 and pre_gold<=.001001 and cancel_gold<=.001001
for v in variants:
 if v['cancel']:assert v['label'] not in gold_visible
 else:assert min(gold_visible[v['label']])>v['mock_gate']
# Exact source speed for the copied post-gate ally progression.
assert len(gold_visible['SHORT HOLD'])==len(gold_visible['LONG HOLD'])==16
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.use_denoising=False;s.cycles.samples=16;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=s.render.resolution_y=320;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
cam=s.camera;center=Vector((0,.07,.63));vec=Vector((-.66,-1.4,1.55)).normalized();cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.48
s.frame_set(variants[0]['hold_start']);bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART101_MockSupportPhase.blend'),compress=True)
shots=[]
for v in variants:
 shots.append((v['label']+' / HOLD END',v['mock_gate']-1))
 if v['cancel']:shots.append(('CANCELLED / RETURNED',v['end']))
 else:
  shots.extend([(v['label']+' / AFTER MARKER RISE',v['mock_gate']+27),(v['label']+' / ACCENT',min(gold_visible[v['label']])+5)])
# Add prep once, then 3+3+2 matching actual panels.
shots.insert(0,('COMMON PREP',variants[0]['start']+17))
for i,(label,f) in enumerate(shots):
 s.frame_set(f);s.render.filepath=str(d/f'shot_{i:02}.png');bpy.ops.render.render(write_still=True)
manifest={'status':'OFFLINE visual mock candidate','source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'fps':30,'variants':variants,'frames':frames,'source_phase_pose_max_abs_error':max_err,'pre_success_and_cancel_Ethan_pose_max_delta':pre_ethan,'suppressed_gold_max_scale':pre_gold,'cancel_gold_max_scale':cancel_gold,'gold_visible_frames':gold_visible,'shots':[{'label':x,'frame':f,'file':f'shot_{i:02}.png'} for i,(x,f) in enumerate(shots)],'actual_game_timing':False,'unity_validation':False,'integration':False}
(d/'checks.json').write_text(json.dumps(manifest,indent=2));print('ART101 PASS',max_err,pre_ethan,pre_gold,[(k,min(v),max(v)) for k,v in gold_visible.items()])
