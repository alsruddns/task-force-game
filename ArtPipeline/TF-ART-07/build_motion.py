"""Grounded original non-tactical locomotion by analytic two-bone gait fitting."""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline'/'TF-ART-07';docs=root/'Docs'/'Art'/'TFART07'
ns={};exec((root/'ArtPipeline/TF-ART-02/build_modular.py').read_text().split('result=[generate(')[0],ns)
TAU=math.tau
def rotworld(pb,axis,a):
    q=pb.bone.matrix_local.to_quaternion();pb.rotation_mode='QUATERNION';pb.rotation_quaternion=q.inverted()@Quaternion(Vector(axis),a)@q
def move_local(pb,v):
    q=pb.bone.matrix_local.to_quaternion();pb.location=q.inverted()@Vector(v)
def aim(pb,start,end):
    orig=pb.bone.tail_local-pb.bone.head_local;dest=end-start
    q=orig.rotation_difference(dest)@pb.bone.matrix_local.to_quaternion()
    pb.matrix=Matrix.Translation(start)@q.to_matrix().to_4x4()
def legsolve(rig,side,target,pitch):
    leg=rig.pose.bones[side+'_leg'];knee=rig.pose.bones[side+'_knee'];foot=rig.pose.bones[side+'_foot']
    hip=leg.head.copy();delta=target-hip;distance=min(delta.length,leg.bone.length+knee.bone.length-.001);direction=delta.normalized()
    a=leg.bone.length;b=knee.bone.length;along=(a*a-b*b+distance*distance)/(2*distance)
    height=math.sqrt(max(0,a*a-along*along))
    forward=Vector((0,-1,0));perp=forward-direction*forward.dot(direction)
    if perp.length<.001:perp=Vector((0,0,1))
    perp.normalize();joint=hip+direction*along+perp*height
    actual=hip+direction*distance
    aim(leg,hip,joint);bpy.context.view_layer.update()
    aim(knee,joint,actual);bpy.context.view_layer.update()
    q=Quaternion(Vector((1,0,0)),pitch)@foot.bone.matrix_local.to_quaternion()
    foot.matrix=Matrix.Translation(actual)@q.to_matrix().to_4x4()
    bpy.context.view_layer.update()
    return (foot.head-target).length
def gait_pose(rig,kind,phase,infected=False):
    for p in rig.pose.bones:p.rotation_mode='QUATERNION';p.rotation_quaternion=Quaternion();p.location=(0,0,0);p.scale=(1,1,1)
    idle=kind=='Idle';run=kind=='Run';p=phase*TAU
    if idle:
        shift=.012*math.sin(p);down=-.014+(1-math.cos(p))* .003
        torso=.018*math.sin(p);twist=.018*math.sin(p)
    else:
        shift=(.024 if run else .020)*math.sin(p)
        down=(-.080 if run else -.060)+(.025 if run else .012)*(1-math.cos(2*p))/2
        torso=.036*math.sin(2*p);twist=(.13 if run else .075)*math.sin(p)
    move_local(rig.pose.bones['hips'],(shift,0,down))
    rotworld(rig.pose.bones['hips'],(0,0,1),-twist*.45)
    lean=-.11 if infected else -.015
    if run:lean-=.15
    rotworld(rig.pose.bones['spine_1'],(1,0,0),lean*.55+torso*.35)
    rotworld(rig.pose.bones['spine_2'],(1,0,0),lean*.45+torso*.65)
    rotworld(rig.pose.bones['spine_3'],(0,0,1),twist)
    rotworld(rig.pose.bones['neck'],(1,0,0),-lean*.35)
    rotworld(rig.pose.bones['head'],(0,0,1),(.024 if idle else .036)*math.sin(p))
    for side,sign in [('left',1),('right',-1)]:
        pb=rig.pose.bones[side+'_arm'];q=pb.bone.matrix_local.to_quaternion()
        lower=sign*(.68 if not infected else .57);swing=sign*math.sin(p)*(.022 if idle else .38 if run else .24)
        swing+=(-.18 if infected else -.06) + (-.12 if run else 0)
        pb.rotation_quaternion=q.inverted()@(Quaternion(Vector((1,0,0)),swing)@Quaternion(Vector((0,1,0)),lower))@q
        elbow=-(.20 if idle else .60 if run else .32)-(.10 if not idle else .015)*max(0,sign*math.sin(p))
        rotworld(rig.pose.bones[side+'_elbow'],(1,0,0),elbow)
        rotworld(rig.pose.bones[side+'_hand'],(0,1,0),sign*.045)
    bpy.context.view_layer.update()
    targets={}
    for side,offset in [('left',0),('right',.5)]:
        f=rig.data.bones[side+'_foot'].head_local
        q=(phase+offset)%1.0
        if idle:dy=0;z=0;pitch=0;stance=True
        else:
            fraction=.43 if run else .62;span=.56 if run else .43;lift=.135 if run else .085
            stance=q<fraction
            if stance:
                s=q/fraction;dy=-span/2+span*s;z=0
                # subtle roll confined to transition; ankle stays on ground reference.
                pitch=0
            else:
                s=(q-fraction)/(1-fraction);ss=s*s*(3-2*s);dy=span/2-span*ss;z=lift*math.sin(math.pi*s)**1.5;pitch=-.13*math.sin(math.pi*s)
        target=Vector((f.x*.92,f.y+dy,f.z+z))
        err=legsolve(rig,side,target,pitch)
        targets[side]=(tuple(target),stance,err)
    return targets
def make_action(rig,name,kind,infected):
    frames={'Idle':121,'Walk':34,'Run':24}[kind];a=bpy.data.actions.new(name+'_'+kind);a.use_fake_user=True;rig.animation_data.action=a
    # Every frame contains baked solved transforms; no runtime IK dependency.
    errors=[];ankles=[]
    for frame in range(1,frames+1):
        phase=(frame-1)/(frames-1);goal=gait_pose(rig,kind,phase,infected)
        errors.extend(v[2] for v in goal.values());ankles.append({s:{'target':list(v[0]),'stance':v[1],'error':v[2]} for s,v in goal.items()})
        for pb in rig.pose.bones:
            pb.keyframe_insert('rotation_quaternion',frame=frame,group=pb.name)
            pb.keyframe_insert('location',frame=frame,group=pb.name)
    return a,{'frames':frames,'seconds':(frames-1)/30,'max_ankle_target_error_m':max(errors),'stance_samples':sum(v['stance'] for a in ankles for v in a.values()),'gait_span_m':0 if kind=='Idle' else .56 if kind=='Run' else .43,'stance_ratio':1 if kind=='Idle' else .43 if kind=='Run' else .62}
def generate(name,infected,path):
    bpy.ops.wm.open_mainfile(filepath=str(path));rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    # Keep prior Attack and Hit clips; replace old idle/walk with new original motions in this new source only.
    for a in list(bpy.data.actions):
        if a.name.endswith('_Idle') or a.name.endswith('_Walk'):bpy.data.actions.remove(a)
    acts={};metrics={}
    for kind in ['Idle','Walk','Run']:
        a,m=make_action(rig,name,kind,infected);acts[kind]=a;metrics[kind]=m
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    for o in meshes:o.hide_render=False;o.hide_viewport=False
    rig.animation_data.action=acts['Idle'];bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_Motion.blend')),compress=True)
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
    for o in meshes:o.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'_Motion.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,path_mode='STRIP')
    s=ns['set_studio']();s.render.resolution_x=s.render.resolution_y=1100
    s.camera.data.ortho_scale=2.23;s.camera.location=(3.1,-4.5,2.4);s.camera.rotation_euler=(Vector((0,0,.88))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    for o in meshes:o.hide_render=not(o.name.startswith('Base_') or (not infected and (o.name.startswith('Heavy_') or o.name.startswith('Ice_') or o.name=='Face_Hood')))
    for kind,f in [('Idle',31),('Walk',9),('Run',7)]:
        rig.animation_data.action=acts[kind];s.frame_set(f);s.render.filepath=str(docs/(name+'_'+kind+'.png'));bpy.ops.render.render(write_still=True)
    return {'character':name,'bones':len(rig.data.bones),'mesh_parts':len(meshes),'motions':metrics}
result=[generate('Rifleman_Ethan',False,root/'ArtPipeline/TF-ART-05/Rifleman_Ethan_Hood.blend'),generate('Infected_Grunt',True,root/'ArtPipeline/TF-ART-03/Infected_Grunt_Polished.blend')]
(docs/'motion_metrics.json').write_text(json.dumps(result,indent=2));print('TFART07_MOTIONS',result)
