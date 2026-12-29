"""ART82: rig-only FBX handoff candidate, offline Blender check, not Unity replay."""
import bpy,sys,json,math,hashlib
from pathlib import Path
from mathutils import Matrix,Vector,Quaternion
args=sys.argv[sys.argv.index('--')+1:]
if len(args)!=3:raise SystemExit('Usage: blender -b --threads 2 --python export_clip.py -- ORIGINAL_FBX ART81_BLEND OUTPUT_DIR')
source,candidate,out=map(Path,args);out.mkdir(parents=True,exist_ok=True)
def paths(r):
 def path(b):
  return path(b.parent)+'/'+b.name if b.parent else b.name
 return {b.name:path(b) for b in r.data.bones}
def rest(r):return {b.name:b.matrix_local.copy() for b in r.data.bones}
def err(a,b):return max(abs(a[i][j]-b[i][j]) for i in range(4) for j in range(4))
def update():bpy.context.view_layer.update()
def rig():return next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
def mesh_bindings(r):
 return {o.name:{'parent':o.parent.name if o.parent else None,'bones':sorted(g.name for g in o.vertex_groups if g.name in r.data.bones),'modifier':any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)} for o in bpy.context.scene.objects if o.type=='MESH' and any(m.type=='ARMATURE' and m.object==r for m in o.modifiers)}
def samples(r):
 return {b.name:(b.location.copy(),b.rotation_quaternion.copy() if b.rotation_mode=='QUATERNION' else b.rotation_euler.to_quaternion(),b.scale.copy()) for b in r.pose.bones}
def floor_z(meshes):
 deps=bpy.context.evaluated_depsgraph_get();z=math.inf
 for o in meshes:
  e=o.evaluated_get(deps);m=e.to_mesh()
  if m.vertices:z=min(z,min((e.matrix_world@v.co).z for v in m.vertices))
  e.to_mesh_clear()
 return z
# Capture ART81 visual data in its imported original bone basis. Pose only.
bpy.ops.wm.open_mainfile(filepath=str(candidate));r=rig();s=bpy.context.scene
cp=paths(r);cr=rest(r);cb=mesh_bindings(r);assert len(cp)==53
candidate_data={}
for f in range(1,86):
 s.frame_set(f);update();candidate_data[f]=(samples(r),r.location.copy())
# Reopen actual original model and take its own Idle frame 1 as the endpoint.
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(source),use_anim=True)
r=rig();s=bpy.context.scene;op=paths(r);orr=rest(r);ob=mesh_bindings(r)
assert cp==op and len(op)==53
assert max(err(cr[n],orr[n]) for n in op)<1e-5
assert set(cb)<=set(ob) and all(cb[n]==ob[n] for n in cb)
assert r.animation_data and 'Idle' in r.animation_data.action.name
idle_name=r.animation_data.action.name
s.frame_set(1);update()
for b in r.pose.bones:
 q=b.rotation_euler.to_quaternion() if b.rotation_mode!='QUATERNION' else b.rotation_quaternion.copy();b.rotation_mode='QUATERNION';b.rotation_quaternion=q
idle=samples(r);idle_obj=r.matrix_world.copy();idle_root=r.pose.bones['Root'].matrix.copy();idle_pose={b.name:b.matrix.copy() for b in r.pose.bones}
meshes=[o for o in s.objects if o.name in cb];assert len(meshes)==len(cb)
idle_floor=floor_z(meshes)
r.animation_data_clear();r.matrix_world=idle_obj
for b in r.pose.bones:b.rotation_mode='QUATERNION'
s.frame_start=1;s.frame_end=85;s.render.fps=30;s.render.fps_base=1
root_names=['Root'];records=[];expected={}
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def basis_vec(b,delta):
 # Convert display offset into this skeletal translation only; actor transform stays caller owned.
 par=b.parent
 base=(par.matrix@par.bone.matrix_local.inverted()@b.bone.matrix_local) if par else b.bone.matrix_local
 return base.to_3x3().inverted()@delta
for f in range(1,86):
 s.frame_set(f);r.matrix_world=idle_obj
 pose,offset=candidate_data[f];w=min(smooth((f-1)/12),smooth((85-f)/12))
 for b in r.pose.bones:
  n=b.name;P,Q,S=idle[n];p,q,z=pose[n]
  if n in root_names:b.location=P;b.rotation_quaternion=Q;b.scale=S
  else:b.location=P.lerp(p,w);b.rotation_quaternion=Q.slerp(q,w);b.scale=S.lerp(z,w)
 update()
 pelvis=r.pose.bones['pelvis'];pelvis.location+=basis_vec(pelvis,offset*w);update()
 # Only add small pelvis correction if interpolation would cross original visible floor.
 # No changes to exact Idle endpoints or the actor/root object.
 before=floor_z(meshes);baseline=min(idle_floor,.006)
 if f not in (1,85) and before<baseline:
  pelvis.location+=basis_vec(pelvis,Vector((0,0,baseline-before)));update()
 after=floor_z(meshes);expected[f]={b.name:b.matrix.copy() for b in r.pose.bones}
 assert err(r.matrix_world,idle_obj)<1e-6 and err(r.pose.bones['Root'].matrix,idle_root)<1e-6
 for b in r.pose.bones:
  b.keyframe_insert('location',frame=f);b.keyframe_insert('rotation_quaternion',frame=f);b.keyframe_insert('scale',frame=f)
 records.append({'frame':f,'blend_weight':w,'min_mesh_z':after,'pelvis_z':(r.matrix_world@pelvis.head).z})
assert max(err(expected[1][n],expected[85][n]) for n in op)<1e-6
assert max(err(expected[1][n],idle_pose[n]) for n in op)<1e-5
assert min(v['min_mesh_z'] for v in records)>min(idle_floor,.006)-.0001
a=r.animation_data.action;a.name='ART82_Claire_KneelRise'
for fc in a.fcurves:
 for k in fc.keyframe_points:k.interpolation='LINEAR'
assert all(fc.data_path.startswith('pose.bones') for fc in a.fcurves)
bpy.ops.object.select_all(action='DESELECT');r.select_set(True);bpy.context.view_layer.objects.active=r
fbx=out/'ART82_Claire_KneelRise_RigOnly.fbx'
bpy.ops.export_scene.fbx(filepath=str(fbx),use_selection=True,object_types={'ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_bones=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=False,bake_anim_force_startend_keying=True,bake_anim_step=1,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y')
# Fresh import verifies transfer artifact rather than merely source state.
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(fbx),use_anim=True)
r=rig();s=bpy.context.scene;ep=paths(r);er=rest(r);assert ep==op
assert not any(o.type=='MESH' for o in s.objects)
assert r.animation_data and r.animation_data.action
ex=r.animation_data.action;start,end=ex.frame_range
assert abs((end-start)-84)<.001 and s.render.fps==30
reimport_errors=[];direct_errors=[];head_errors=[];parent_errors=[];original_bind_errors=[];root_error=0;obj_error=0
s.frame_set(round(start));update();fixed=r.matrix_world.copy();fixedroot=r.pose.bones['Root'].matrix.copy()
for f in range(1,86):
 s.frame_set(round(start)+f-1);update()
 # Imported FBX rest may choose different roll; compare rest-relative deformation matrices in armature coordinates.
 for n in op:
  want=expected[f][n]@orr[n].inverted();actual=r.pose.bones[n].matrix@er[n].inverted()
  reimport_errors.append(err(want,actual));direct_errors.append((err(expected[f][n],r.pose.bones[n].matrix),f,n));head_errors.append(((expected[f][n].translation-r.pose.bones[n].head).length,f,n))
  b=r.pose.bones[n]; parent=b.parent
  want_local=expected[f][parent.name].inverted()@expected[f][n] if parent else expected[f][n]
  actual_local=parent.matrix.inverted()@b.matrix if parent else b.matrix
  parent_errors.append(err(want_local,actual_local))
  original_bind_errors.append(err(want,b.matrix@orr[n].inverted()))
 root_error=max(root_error,err(r.pose.bones['Root'].matrix,fixedroot));obj_error=max(obj_error,err(r.matrix_world,fixed))
assert root_error<.0001 and obj_error<.0001
assert max(x[0] for x in direct_errors)<.0001 and max(parent_errors)<.0001 and max(original_bind_errors)<.0001
# Rig-only FBX has no skin BindPose. Its inferred rest matrices differ; do NOT apply relative-to-export-rest deltas.
# Absolute parent-relative transforms / original bind basis match and must be verified again in Unity.
check={'status':'OFFLINE BLENDER TRANSFER PASS; UNITY REPLAY PENDING','source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'candidate_sha256':hashlib.sha256(candidate.read_bytes()).hexdigest(),'export_sha256':hashlib.sha256(fbx.read_bytes()).hexdigest(),'source_idle_take':idle_name,'bone_paths':sorted(op.values()),'original_mesh_attachment_count':len(ob),'candidate_mesh_attachment_count':len(cb),'candidate_attachment_names':sorted(cb),'rest_matrix_max_error_candidate_vs_original':max(err(cr[n],orr[n]) for n in op),'reimport_rest_matrix_max_error':max(err(er[n],orr[n]) for n in op),'fps':s.render.fps,'reimport_frame_range':[start,end],'source_frames':85,'duration_s':(end-start)/s.render.fps,'reimport_inferred_rest_deformation_error_not_for_use':max(reimport_errors),'reimport_direct_pose_matrix_error':max(x[0] for x in direct_errors),'reimport_head_error_m':max(x[0] for x in head_errors),'reimport_parent_relative_matrix_error':max(parent_errors),'reimport_original_bind_deformation_error':max(original_bind_errors),'source_exact_idle_matrix_error':max(err(expected[1][n],idle_pose[n]) for n in op),'reimport_root_matrix_max_delta':root_error,'reimport_object_matrix_max_delta':obj_error,'idle_mesh_min_z':idle_floor,'source_floor_samples':records,'source_start_end_matrix_max_error':max(err(expected[1][n],expected[85][n]) for n in op),'actual_unity_replay':False,'export_mesh_count':0}
(out/'checks.json').write_text(json.dumps(check,indent=2));print('ART82 PASS',check['duration_s'],check['reimport_parent_relative_matrix_error'],root_error,obj_error)
