import bpy,sys,json,hashlib
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);m=json.loads((d/'checks.json').read_text());s=bpy.context.scene
C=bpy.data.objects['Claire_Rig'];E=bpy.data.objects['Ethan_Rig'];R=[o for o in s.objects if o.name.startswith('Brief gold confirmation stroke')]
def vals(o):return [x for row in o.matrix_basis for x in row]+[x for b in o.pose.bones for row in b.matrix_basis for x in row]
def diff(a,b):return max(abs(x-y) for x,y in zip(a,b))
s.frame_set(m['variants'][0]['start']);bpy.context.view_layer.update();baseline=vals(E);max_d=0;actual_gold={}
for r in m['frames']:
 s.frame_set(r['frame']);bpy.context.view_layer.update()
 if r['gold_suppressed']:max_d=max(max_d,diff(vals(E),baseline));assert max(o.scale.x for o in R)<=.001001
 if max(o.scale.x for o in R)>.01:actual_gold.setdefault(r['variant'],[]).append(r['frame'])
assert max_d<1e-6 and actual_gold==m['gold_visible_frames'] and len(C.pose.bones)==len(E.pose.bones)==53
images={i.name:hashlib.sha256(i.packed_file.data).hexdigest() for i in bpy.data.images if i.users and i.packed_file};assert len(images)==15 and all(i.packed_file for i in bpy.data.images if i.users)
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','frozen_ally_pose_max_delta':max_d,'gold_visible_frames':actual_gold,'packed_images':images,'unity_validation':False},indent=2));print('ART102 REOPEN PASS',max_d,len(images))
