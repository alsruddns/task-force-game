import bpy,sys,json,hashlib
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);m=json.loads((d/'checks.json').read_text());s=bpy.context.scene
C=bpy.data.objects['Claire_Rig'];E=bpy.data.objects['Ethan_Rig'];P=bpy.data.objects['Abstract closed support pouch'];R=[o for o in s.objects if o.name.startswith('Brief gold confirmation stroke')]
def pose(f):
 s.frame_set(f);bpy.context.view_layer.update()
 return [v for o in [C,E,P]+R for row in o.matrix_basis for v in row]+[v for o in [C,E] for b in o.pose.bones for row in b.matrix_basis for v in row]
def diff(a,b):return max(abs(x-y) for x,y in zip(a,b))
short,long,cancel=m['variants'];a=pose(short['hold_start']);hold_d=max(diff(a,pose(f)) for v in m['variants'] for f in range(v['hold_start'],v['mock_gate']))
post_d=max(diff(pose(short['mock_gate']+j),pose(long['mock_gate']+j)) for j in range(88))
assert hold_d<1e-6 and post_d<1e-6
visible={}
for v in m['variants']:
 seen=[]
 for f in range(v['start'],v['end']+1):
  s.frame_set(f);bpy.context.view_layer.update();g=max(o.scale.x for o in R)
  if g>.01:seen.append(f)
 assert seen==m['gold_visible_frames'].get(v['label'],[])
 visible[v['label']]=seen
assert len(C.pose.bones)==len(E.pose.bones)==53 and len(s.timeline_markers)==12
images={i.name:hashlib.sha256(i.packed_file.data).hexdigest() for i in bpy.data.images if i.users and i.packed_file}
assert images and all(i.packed_file for i in bpy.data.images if i.users)
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','hold_pose_delta':hold_d,'short_long_post_success_pose_delta':post_d,'gold_visible':visible,'packed_images':images,'markers':len(s.timeline_markers),'source_sha256':m['source_sha256'],'actual_game_timing':False},indent=2));print('ART101 REOPEN PASS',hold_d,post_d,len(images))
