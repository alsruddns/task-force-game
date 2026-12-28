"""TF-ART-02, builds on verified GNM-derived modular rig. Only cosmetic geometry.
Blender background args: <repo>. Source and export are independent of TFART01.
"""
import bpy, math, sys, json
from pathlib import Path
from mathutils import Vector, Quaternion
root=Path(sys.argv[sys.argv.index("--")+1])
out=root/'ArtPipeline'/'TF-ART-02'; previews=root/'Docs'/'Art'/'TFART02'
def active(o):
    bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
def material(n,c,rough=.78):
    m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True
    p=m.node_tree.nodes.get("Principled BSDF");p.inputs["Base Color"].default_value=(*c,1);p.inputs["Roughness"].default_value=rough
    return m
def skin(o,rig,bone,slot):
    g=o.vertex_groups.new(name=bone);g.add(list(range(len(o.data.vertices))),1,'REPLACE')
    m=o.modifiers.new('Skeleton','ARMATURE');m.object=rig;o.parent=rig
    o['ArtSlot']=slot;o['VisualPart']=o.name
    return o
def rounded(n,loc,size,m,rig,bone,slot,r=.012,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=size;o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    b=o.modifiers.new("Edge rounding","BEVEL");b.width=r;b.segments=3;bpy.ops.object.modifier_apply(modifier=b.name)
    for p in o.data.polygons:p.use_smooth=True
    o.data.materials.append(m)
    return skin(o,rig,bone,slot)
def ring(n,loc,rx,ry,h,m,rig,bone,slot):
    # A tailored elliptical seam/cuff with curved rim, not just a painted edge.
    vs=[];fs=[];num=24
    for z,f in [(-h*.5,.93),(-h*.35,1),(h*.35,1),(h*.5,.93),(h*.4,.82),(-h*.4,.82)]:
        for k in range(num):
            t=math.tau*k/num;vs.append((loc[0]+rx*f*math.cos(t),loc[1]+ry*f*math.sin(t),loc[2]+z))
    for r in range(6):
        for k in range(num):fs.append((r*num+k,r*num+(k+1)%num,((r+1)%6)*num+(k+1)%num,((r+1)%6)*num+k))
    me=bpy.data.meshes.new(n+'_Mesh');me.from_pydata(vs,[],fs);me.update()
    o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);o.data.materials.append(m)
    for p in me.polygons:p.use_smooth=True
    return skin(o,rig,bone,slot)
def world_rot(pb, axis, ang):
    q=pb.bone.matrix_local.to_quaternion();pb.rotation_mode='QUATERNION';pb.rotation_quaternion=q.inverted() @ Quaternion(Vector(axis),ang) @ q
def animate(rig,name,infected,kind):
    # Stylized torso/arm gesture and reaction; animation only, no simulated weapon behavior.
    action=bpy.data.actions.new(name+'_'+kind);action.use_fake_user=True;rig.animation_data.action=action
    for frame, p in [(1,0),(6,.45),(10,1),(15,.25),(22,0)]:
        for pb in rig.pose.bones:
            pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion();pb.location=(0,0,0)
        for side,sign in [('left',1),('right',-1)]:
            pb=rig.pose.bones[side+'_arm'];q=pb.bone.matrix_local.to_quaternion()
            lower=sign*(.55 if infected else .70)
            swing=(-.45 if infected else -.16)
            if kind=='Attack':swing+=(-.80 if side=='right' else -.38)*p
            else:swing+=(.42 if side=='right' else .32)*p
            pb.rotation_quaternion=q.inverted()@(Quaternion(Vector((1,0,0)),swing)@Quaternion(Vector((0,1,0)),lower*(1-.35*p)))@q
            world_rot(rig.pose.bones[side+'_elbow'],(1,0,0),-.20-.40*p if kind=='Attack' else -.15+.35*p)
        world_rot(rig.pose.bones['spine_2'],(1,0,0),-.06+(-.26 if kind=='Attack' else .31)*p)
        world_rot(rig.pose.bones['spine_3'],(0,0,1),(.20 if kind=='Attack' else -.16)*p)
        world_rot(rig.pose.bones['head'],(1,0,0),(.06 if kind=='Attack' else .30)*p)
        world_rot(rig.pose.bones['left_knee'],(1,0,0),.12*p)
        world_rot(rig.pose.bones['right_knee'],(1,0,0),.18*p)
        for pb in rig.pose.bones:
            pb.keyframe_insert('rotation_quaternion',frame=frame,group=pb.name)
            pb.keyframe_insert('location',frame=frame,group=pb.name)
    return action
def select_config(meshes, armor, held):
    for o in meshes:
        show=(o.name.startswith('Base_') or (armor and o.name.startswith(armor+'_')) or (held and o.name.startswith(held+'_')))
        o.hide_render=not show
def set_studio():
    s=bpy.context.scene;s.render.engine='BLENDER_EEVEE';s.render.resolution_x=1000;s.render.resolution_y=1000;s.render.resolution_percentage=100
    s.world=bpy.data.worlds.new('TFART02 Studio');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.06,.08,.11,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.32
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.02));o=bpy.context.object;o.data.materials.append(material('Studio Floor',(.028,.036,.048)))
    def light(loc,energy,col,size):
        d=bpy.data.lights.new('Softbox','AREA');d.energy=energy;d.color=col;d.size=size;o=bpy.data.objects.new('Softbox',d);s.collection.objects.link(o);o.location=loc;o.rotation_euler=(Vector((0,0,.85))-o.location).to_track_quat('-Z','Y').to_euler()
    light((2,-3,4),430,(1,.86,.76),3);light((-3,-1,2.4),310,(.62,.8,1),2.5);light((1,2,3),500,(.90,.98,1),2)
    d=bpy.data.cameras.new('Preview');c=bpy.data.objects.new('Preview',d);s.collection.objects.link(c);s.camera=c;d.type='ORTHO';d.ortho_scale=2.2;c.location=(2.8,-4.6,3.5);c.rotation_euler=(Vector((0,0,.88))-c.location).to_track_quat('-Z','Y').to_euler()
    return s
def generate(name,infected):
    bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline'/'TF-ART-01'/(name+'.blend')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
    base=next(o for o in meshes if o.get('ArtSlot')=='BodyAndBaseClothes')
    base.name='Base_ClothedBody';base['VisualPart']=base.name
    binding=material('Trim_Binding',(.035,.047,.037) if not infected else (.045,.052,.044))
    seam=material('RaisedSeam',(.12,.14,.08) if not infected else (.09,.10,.075))
    heavy=material('Reinforced_Slate',(.045,.075,.090),.52)
    heavytrim=material('Reinforced_Edge',(.18,.22,.26),.58)
    blue=material('Cold_Accent',(.08,.32,.40),.5); amber=material('Amber_Accent',(.57,.26,.055),.52); core=material('Prop_Shell',(.05,.07,.08),.56)
    for o in meshes:
        if o==base:continue
        o.name=('Base_' if infected or 'BootCuff' in o.name else 'Light_')+o.name
    # Normalize the original jagged paint borders under real garment seam geometry.
    for face in base.data.polygons:
        c=face.center
        if c.z<.215 and abs(c.x)<.30: face.material_index=4
        if face.material_index==3 and c.z>.85 and c.z<1.05: face.material_index=1
    if not infected:
        for old in list(meshes):
            if 'BootCuff' in old.name:
                meshes.remove(old);bpy.data.objects.remove(old,do_unlink=True)
    meshes.append(ring('Base_WaistSeam',(0,-.013,.944),.168,.167,.035,binding,rig,'hips','BodyAndBaseClothes'))
    # Cover uneven topology/material boundaries with deliberate collar/cuff seam geometry.
    meshes.append(ring('Base_Collar',(0,-.019,1.464),.096,.091,.070,binding,rig,'neck','BodyAndBaseClothes'))
    meshes.append(ring('Base_CollarSeam',(0,-.019,1.49),.098,.093,.020,seam,rig,'neck','BodyAndBaseClothes'))
    for side,sign in [('left',1),('right',-1)]:
        foot=side+'_foot';calf=side+'_knee'
        j=rig.data.bones[foot].head_local
        meshes.append(ring('Base_BootTop_'+side,(j.x,j.y,.177),.070,.081,.099,binding,rig,foot,'BodyAndBaseClothes'))
        meshes.append(ring('Base_BootSeam_'+side,(j.x,j.y,.222),.072,.083,.018,seam,rig,foot,'BodyAndBaseClothes'))
    if not infected:
        # Reinforced silhouette: larger slate plates, wider shoulders, durable dark contrasting palette.
        for o in list(meshes):
            if not o.name.startswith('Light_'):continue
            dup=o.copy();dup.data=o.data.copy();bpy.context.collection.objects.link(dup);dup.name=o.name.replace('Light_','Heavy_',1)
            c=sum((v.co for v in dup.data.vertices),Vector())/len(dup.data.vertices)
            for v in dup.data.vertices:
                q=v.co-c;v.co=c+Vector((q.x*1.12,q.y*1.14,q.z*1.13))
            dup.data.materials.clear();dup.data.materials.append(heavy if ('Panel' in dup.name or 'Helmet' in dup.name or 'Pack' in dup.name) else heavytrim)
            dup['ArtSlot']='Armor';dup['VisualPart']=dup.name;meshes.append(dup)
        for sign,side in [(-1,'right'),(1,'left')]:
            meshes.append(rounded('Heavy_ShoulderGuard_'+side,(sign*.185,-.005,1.35),(.14,.20,.145),heavy,rig,side+'_arm','Armor',.040))
            meshes.append(rounded('Heavy_ShoulderTrim_'+side,(sign*.204,-.105,1.36),(.095,.024,.083),heavytrim,rig,side+'_arm','Armor',.015))
            meshes.append(rounded('Heavy_ChestStripe_'+side,(sign*.105,-.264,1.28),(.035,.021,.13),blue,rig,'spine_3','Armor',.007))
        meshes.append(rounded('Heavy_ChestRidge',(0,-.262,1.31),(.25,.045,.055),heavytrim,rig,'spine_3','Armor',.018))
        # Two obviously fictional held visual props, no mechanisms or real-world design.
        hand=rig.data.bones["right_hand"].head_local
        meshes.append(rounded('Amber_VisualProp',(hand.x-.032,hand.y-.045,hand.z-.04),(.082,.19,.075),core,rig,'right_hand','HeldVisual',.025))
        meshes.append(rounded('Amber_Accent',(hand.x-.032,hand.y-.115,hand.z-.04),(.072,.043,.062),amber,rig,'right_hand','HeldVisual',.015))
        meshes.append(rounded('Ice_VisualProp',(hand.x-.025,hand.y-.08,hand.z-.04),(.115,.30,.093),core,rig,'right_hand','HeldVisual',.032))
        meshes.append(rounded('Ice_Accent',(hand.x-.025,hand.y-.22,hand.z-.04),(.104,.063,.081),blue,rig,'right_hand','HeldVisual',.020))
    oldacts=list(bpy.data.actions)
    idle=next(a for a in oldacts if a.name.endswith('_Idle'))
    attack=animate(rig,name,infected,'Attack');hit=animate(rig,name,infected,'Hit')
    rig.animation_data.action=idle;bpy.context.scene.frame_set(1)
    # Save a source with the selectable pieces enabled; exported FBX includes all pieces and all clips.
    for o in meshes:o.hide_render=False;o.hide_viewport=False;o['VisualPart']=o.name
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_Modular.blend')))
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
    for o in meshes:o.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'_Modular.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0)
    s=set_studio()
    configs=[('Infected_Hit',None,None,hit,10)] if infected else [('Light_Amber','Light','Amber',idle,11),('Reinforced_Ice','Heavy','Ice',idle,11),('Reinforced_AttackPose','Heavy','Ice',attack,10)]
    for title,armor,held,a,f in configs:
        select_config(meshes,armor,held);rig.animation_data.action=a;s.frame_set(f)
        s.render.filepath=str(previews/(title+'.png'));bpy.ops.render.render(write_still=True)
    result={'name':name,'parts':len(meshes),'groups':{p:len([o for o in meshes if o.name.startswith(p+'_')]) for p in ['Base','Light','Heavy','Amber','Ice']},'bones':len(rig.data.bones),'clips':{a.name:list(a.frame_range) for a in bpy.data.actions}}
    return result
result=[generate('Rifleman_Ethan',False),generate('Infected_Grunt',True)]
(previews/'metrics.json').write_text(json.dumps(result,indent=2))
print('TFART02_COMPLETE',result)
