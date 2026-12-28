"""Artist-authored, purely fictional creature animation. No gameplay controllers.
Rest skeleton and mesh are untouched. Foot contact positions are DCC animation guides only."""
import bpy,sys,math,json,numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-29';dest=root/'Game/Assets/TaskForce/Art/TFART29/Clips'
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
def smooth(t):return t*t*(3-2*t)
def aim(bone,head,direction):
 rest=bone.bone.matrix_local.to_quaternion();axis=bone.bone.tail_local-bone.bone.head_local
 rot=axis.rotation_difference(direction)@rest
 bone.matrix=Matrix.Translation(head)@rot.to_matrix().to_4x4()
def model(giant):
 name='Hive_Mother' if giant else 'Mutant_Hound'
 source=root/('ArtPipeline/TF-ART-28/Hive_Mother_Sculpt.blend' if giant else 'ArtPipeline/TF-ART-27/Mutant_Hound.blend')
 bpy.ops.wm.open_mainfile(filepath=str(source));rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='POSE'
 scene=bpy.context.scene;scene.render.fps=30
 body=bpy.data.objects['Base_ContinuousBody'];basecoords=np.array([v.co[:] for v in body.data.vertices])
 legnames=[b.name[:-6] for b in rig.data.bones if b.name.endswith('_upper')]
 # Relative phases: six-leg alternating tripod, four-leg slow staggered support.
 phase={n:(0 if (int(n[1])+(0 if n[0]=='L' else 1))%2==0 else .5) for n in legnames} if giant else {'L0':0,'R1':.25,'R0':.5,'L1':.75}
 duration=2.0 if giant else 1.6;speed=.55 if giant else .55
 stance=.66 if giant else .72;lift=.17 if giant else .095;stride=speed*duration
 prior=next(a for a in bpy.data.actions if a.name=='Walk');rig.animation_data.action=prior
 def sample_old():
  rows=[]
  for i in range(round(duration*30)+1):
   f=prior.frame_range[0]+(prior.frame_range[1]-prior.frame_range[0])*i/(duration*30)
   scene.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
   for n in legnames:
    p=(i/(duration*30)+phase[n])%1
    if .08<p<stance-.08:
     v=rig.pose.bones[n+'_foot'].tail.copy();v.y-=speed*i/30;rows.append((n,i,v.copy()))
  return rows
 oldRows=sample_old()
 # New walk/idle bakes into existing skeleton only.
 for a in list(bpy.data.actions):bpy.data.actions.remove(a)
 recorded=[];soleIndices={}
 for n in legnames:
  foot=rig.data.bones[n+'_foot'].tail_local
  closest=min(range(len(body.data.vertices)),key=lambda j:(body.data.vertices[j].co-foot).length_squared)
  soleIndices[n]=closest
 diagnostics={}
 for idle in (True,False):
  mode='Ambient' if idle else 'Walk';act=bpy.data.actions.new(mode);act.use_fake_user=True;rig.animation_data.action=act
  frames=120 if idle else round(duration*30);maxerror=0;maxclamp=0;contacts=[];soles=[]
  for fr in range(1,frames+2):
   u=(fr-1)/frames;t=u*math.tau;scene.frame_set(fr)
   # Preserve rest hierarchy while giving the torso subtle weight transfer.
   for b in rig.pose.bones:b.rotation_mode='QUATERNION';b.matrix_basis=Matrix.Identity(4)
   b=rig.pose.bones['hips'];b.location=(.023*math.sin(t*2),0,0) if idle else (.045*math.sin(t),0,0)
   # Translation in rig coordinates via world matrix, not bone-local axes.
   bpy.context.view_layer.update()
   world=b.matrix.copy();world.translation+=Vector((.018*math.sin(t) if idle else .036*math.sin(t),0,-.035+.024*math.cos(t*2) if giant else -.025+.012*math.cos(t*2)))
   b.matrix=world
   for n,amp in [('spine_1',.022),('spine_2',.018),('head',.035),('tail',.04)]:
    q=rig.pose.bones[n];q.rotation_quaternion=(math.cos(amp*math.sin(t+.8)/2),0,math.sin(amp*math.sin(t+.8)/2),0)
   bpy.context.view_layer.update()
   for n in legnames:
    upper=rig.pose.bones[n+'_upper'];lower=rig.pose.bones[n+'_lower'];foot=rig.pose.bones[n+'_foot']
    a=upper.head.copy();oldA=upper.bone.head_local;oldK=upper.bone.tail_local;oldH=lower.bone.tail_local
    footTip=foot.bone.tail_local.copy();footSpan=foot.bone.tail_local-foot.bone.head_local
    p=(u+phase[n])%1
    if idle:travel=0;up=0
    elif p<stance:travel=stride*(p-stance*.5);up=0
    else:
     w=(p-stance)/(1-stance);travel=stride*stance*(.5-smooth(w));up=lift*math.sin(math.pi*w)**2
    tip=footTip+Vector((0,travel,up));ankle=tip-footSpan
    # DCC pose construction with a rest-pose knee plane, preserving original bone lengths.
    d=ankle-a;distance=d.length;axis=d.normalized();la=upper.bone.length;lb=lower.bone.length
    clamped=max(abs(la-lb)+.0005,min(la+lb-.0005,distance));maxclamp=max(maxclamp,abs(distance-clamped));ankle=a+axis*clamped
    bend=(oldK-oldA)-axis*(oldK-oldA).dot(axis)
    if bend.length<.01:bend=axis.cross(Vector((0,1,0)))
    bend.normalize();along=(la*la+clamped*clamped-lb*lb)/(2*clamped);height=math.sqrt(max(0,la*la-along*along));knee=a+axis*along+bend*height
    aim(upper,a,knee-a);bpy.context.view_layer.update();aim(lower,knee,ankle-knee);bpy.context.view_layer.update();aim(foot,ankle,footSpan);bpy.context.view_layer.update()
    maxerror=max(maxerror,(foot.tail-tip).length)
   for b in rig.pose.bones:
    b.keyframe_insert('location',frame=fr,group=b.name);b.keyframe_insert('rotation_quaternion',frame=fr,group=b.name)
   bpy.context.view_layer.update()
   if not idle:
    dg=bpy.context.evaluated_depsgraph_get();ob=body.evaluated_get(dg);mesh=ob.to_mesh()
    for n in legnames:
     p=(u+phase[n])%1
     if .08<p<stance-.08:
      tip=rig.pose.bones[n+'_foot'].tail.copy();tip.y-=speed*(fr-1)/30
      v=mesh.vertices[soleIndices[n]].co.copy();v.y-=speed*(fr-1)/30
      contacts.append((n,fr-1,tip));soles.append((n,fr-1,v))
    ob.to_mesh_clear()
  diagnostics[mode]={'maxTargetErrorM':maxerror,'maxReachClampM':maxclamp}
  if not idle:newRows=contacts;soleRows=soles
 # For each contiguous interior contact interval, measure drift without combining separate strides.
 def spans(rows):
  values=[];groups={}
  for n,f,v in rows:groups.setdefault(n,[]).append((f,v))
  for group in groups.values():
   start=None;prev=-999
   for f,v in group:
    if f!=prev+1:start=v.copy()
    values.append((v-start).length);prev=f
  return {'meanM':float(np.mean(values)),'maxM':float(max(values))}
 rig.animation_data.action=bpy.data.actions['Ambient'];scene.frame_set(1)
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_ContactWalk.blend')),compress=True)
 # Skeleton-only FBX exports animation; game model and materials are reused unchanged.
 active(rig);bpy.ops.export_scene.fbx(filepath=str(dest/(name+'_ContactWalk.fbx')),use_selection=True,object_types={'ARMATURE'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
 return {'name':name,'bones':len(rig.data.bones),'cycleSeconds':duration,'previewSpeedMps':speed,'stanceFraction':stance,'strideM':stride,'oldContactDrift':spans(oldRows),'newContactDrift':spans(newRows),'newNearestSoleVertexDrift':spans(soleRows),'stanceSoleMinZ':float(min(v.z for _,_,v in soleRows)),'stanceSoleMaxZ':float(max(v.z for _,_,v in soleRows)),'lowVertexDelta':float(np.max(np.abs(basecoords-np.array([v.co[:] for v in body.data.vertices])))),'diagnostics':diagnostics}
reports=[model(False),model(True)]
(root/'Docs/Art/TFART29/source_motion_metrics.json').write_text(json.dumps(reports,indent=2));print('TFART29_SOURCE_PASS',reports,flush=True)
