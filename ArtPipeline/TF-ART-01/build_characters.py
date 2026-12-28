"""TF-ART-01: generate two clothed skinned character pilots from GNM bind meshes.
Run Blender background with -- <compact_npz> <asset_dir> <preview_dir>.
No runtime dependencies, generated animations are original in-place clips.
"""
import bpy, math, sys, json
from pathlib import Path
import numpy as np
from mathutils import Vector, Quaternion

src, dest, previews = map(Path,sys.argv[sys.argv.index("--")+1:])
d=np.load(src); dest.mkdir(parents=True,exist_ok=True); previews.mkdir(parents=True,exist_ok=True)
N=d["names"].tolist(); P=d["parents"]; joints=d["joints"][:,[0,2,1]].copy(); joints[:,1]*=-1
V=d["vertices"][:,[0,2,1]].copy(); V[:,1]*=-1
T=d["triangles"]; W=d["weights"]; skin=d["skin"]>.5; eye=d["eyes"]>.5; pup=d["pupil"]>.5
BONES=[i for i,n in enumerate(N) if i in (0,1,2,3,4,5,8,9,10,11,32,33,34,35,56,57,58,59,60,61,62,63)]
next_bone={0:1,1:2,2:3,3:4,4:5,8:9,9:10,10:11,32:33,33:34,34:35,56:57,57:58,58:59,60:61,61:62,62:63}
def reduced(i):
    while i not in BONES: i=int(P[i])
    return i
NAMES={i: N[i] for i in BONES}
def setup():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def material(name, color, rough=.85, metallic=0):
    m=bpy.data.materials.new(name); m.diffuse_color=(*color,1); m.use_nodes=True
    p=m.node_tree.nodes.get("Principled BSDF"); p.inputs["Base Color"].default_value=(*color,1); p.inputs["Roughness"].default_value=rough; p.inputs["Metallic"].default_value=metallic
    return m
def active(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active=o
def mesh_obj(name, vs, fs, m):
    mesh=bpy.data.meshes.new(name+"_Geometry"); mesh.from_pydata(vs,[],fs);mesh.update()
    obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
    if m:obj.data.materials.append(m)
    return obj
def assign(obj,bone):
    g=obj.vertex_groups.new(name=N[bone]);g.add(list(range(len(obj.data.vertices))),1,'REPLACE')
def smooth(obj):
    for p in obj.data.polygons:p.use_smooth=True
def box(name,loc,dim,mat,bone,bevel=.015,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc); o=bpy.context.object;o.name=name;o.dimensions=dim;o.rotation_euler=rot
    bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    if bevel:
        mod=o.modifiers.new("rounded seams","BEVEL");mod.width=bevel;mod.segments=2
        bpy.ops.object.modifier_apply(modifier=mod.name)
    o.data.materials.append(mat);assign(o,bone);smooth(o)
    return o
def dome(name, center, radii, mat, bone, extent=1.8):
    # Elliptical shaped open lower brim; capped bottom ring.
    n=24; rings=9; vs=[]; faces=[]
    for r in range(rings):
        th=.035+(extent-.035)*r/(rings-1)
        for j in range(n):
            phi=2*math.pi*j/n
            vs.append((center[0]+radii[0]*math.sin(th)*math.cos(phi),center[1]+radii[1]*math.sin(th)*math.sin(phi),center[2]+radii[2]*math.cos(th)))
    faces.append(tuple(reversed(range(n))))
    for r in range(rings-1):
        for j in range(n):faces.append((r*n+j,r*n+(j+1)%n,(r+1)*n+(j+1)%n,(r+1)*n+j))
    faces.append(tuple((rings-1)*n+j for j in range(n)))
    o=mesh_obj(name,vs,faces,mat);assign(o,bone);smooth(o);return o
def armature(name):
    a=bpy.data.armatures.new(name+"_Skeleton"); rig=bpy.data.objects.new(name+"_Rig",a);bpy.context.collection.objects.link(rig)
    active(rig);bpy.ops.object.mode_set(mode="EDIT")
    for i in BONES:
        b=a.edit_bones.new(N[i]);b.head=joints[i]; b.tail=joints[next_bone[i]] if i in next_bone else Vector(joints[i])+Vector((0,0,.07))
        if i in (11,35): b.tail=Vector(joints[i])+Vector((-.065 if i==11 else .065,-.015,-.05))
        if i in (59,63):b.tail=Vector(joints[i])+Vector((0,-.06,0))
        if i!=0:b.parent=a.edit_bones[N[reduced(int(P[i]))]]
    bpy.ops.object.mode_set(mode="OBJECT");return rig
def body(infected,mat):
    visible=skin|eye
    fs=T[np.all(visible[T],axis=1)]
    used=np.unique(fs); remap=np.full(len(V),-1,dtype=np.int32);remap[used]=np.arange(len(used))
    o=mesh_obj("GNM_Derived_ClothedShell",V[used].tolist(),remap[fs].tolist(),None)
    for m in mat:o.data.materials.append(m)
    normals=np.array([v.normal[:] for v in o.data.vertices]); coords=V[used].copy()
    # Clothing offsets conform to the original human body but add room and reduce anatomy.
    z=coords[:,2]; x=np.abs(coords[:,0])
    hands=x>.51
    head=(z>1.455)&(x<.115)
    cloth=~(head|hands|eye[used])
    pants=z<.90
    amount=np.where(cloth,np.where(pants,.018,.025),0.0)
    amount+=np.where(cloth & (z<.18),.018,0)
    if infected:amount*=.6
    coords+=normals*amount[:,None]; coords[:,2]=np.maximum(coords[:,2],0)
    for v,p in zip(o.data.vertices,coords):v.co=p
    for k, poly in enumerate(o.data.polygons):
        orig=used[list(poly.vertices)]; c=V[orig].mean(axis=0); h=c[2]; side=abs(c[0])
        if np.all(eye[orig]):
            poly.material_index=7 if np.mean(pup[orig])>.2 else 6
        elif h>1.455 and side<.115:poly.material_index=0
        elif side>.51:poly.material_index=0 if infected else 4
        elif h<.16:poly.material_index=4
        elif h<.90 and side<.38:poly.material_index=2
        elif h<.965 and side<.22:poly.material_index=3
        else:poly.material_index=1
        if infected and poly.material_index in (1,2):
            # Broad asymmetrical worn fabric patches; restrained, non-gory tones.
            if (math.sin(c[2]*24+c[0]*43)*math.cos(c[1]*61+c[2]*17)>.78 and c[1]<.02):poly.material_index=5
    # Imported GNM linear-blend skin weights, finger/eye groups consolidated to 22 deform bones.
    combine=np.zeros((len(BONES),len(V)),dtype=np.float32)
    for i in range(len(N)):combine[BONES.index(reduced(i))]+=W[i]
    for idx,b in enumerate(BONES):
        g=o.vertex_groups.new(name=N[b])
        for k,weight in enumerate(combine[idx,used]):
            if weight>.001:g.add([k],float(weight),'REPLACE')
    smooth(o);active(o)
    # Preserve source geometry and weights while reducing the high resolution GNM base.
    dec=o.modifiers.new("Game_LowPoly","DECIMATE");dec.ratio=.135;dec.use_collapse_triangulate=True
    bpy.ops.object.modifier_apply(modifier=dec.name);smooth(o)
    return o
def rotworld(pb,axis,angle):
    q=pb.bone.matrix_local.to_quaternion();pb.rotation_mode='QUATERNION';pb.rotation_quaternion=q.inverted() @ Quaternion(Vector(axis),angle) @ q
def poselocal(pb,world):
    q=pb.bone.matrix_local.to_quaternion();pb.location=q.inverted()@Vector(world)
def animation(rig,name,infected,walk):
    act=bpy.data.actions.new(name); act.use_fake_user=True
    rig.animation_data_create();rig.animation_data.action=act
    end=31 if walk else 61
    for f in (list(range(1,end+1,5))):
        p=(f-1)/(end-1)*2*math.pi
        for pb in rig.pose.bones:pb.rotation_mode='QUATERNION';pb.rotation_quaternion=Quaternion();pb.location=(0,0,0)
        # Torso breathing and relaxed A-pose arms lowered into an anatomical pose.
        sway=math.sin(p)*(.04 if walk else .018)
        rotworld(rig.pose.bones['spine_2'],(1,0,0),(-.08 if infected else -.025)+sway)
        rotworld(rig.pose.bones['spine_3'],(0,0,1),sway*.8)
        rotworld(rig.pose.bones['head'],(0,0,1),math.sin(p)*(.055 if infected else .035))
        poselocal(rig.pose.bones['hips'],(0,0,abs(math.sin(p))*.018 if walk else (1-math.cos(p))*.004))
        for s,sign in [('left',1),('right',-1)]:
            pb=rig.pose.bones[s+'_arm']; q=pb.bone.matrix_local.to_quaternion()
            armangle=sign*(.55 if infected else .70)
            swing=sign*math.sin(p)*(.32 if walk else .018) + (-.23 if infected else 0)
            pb.rotation_quaternion=q.inverted()@(Quaternion(Vector((1,0,0)),swing)@Quaternion(Vector((0,1,0)),armangle))@q
            rotworld(rig.pose.bones[s+'_elbow'],(1,0,0),-.18 if infected else -.12)
            if walk:
                stride=math.sin(p)*sign
                rotworld(rig.pose.bones[s+'_leg'],(1,0,0),stride*.40)
                rotworld(rig.pose.bones[s+'_knee'],(1,0,0), max(0,-stride)*.52)
                rotworld(rig.pose.bones[s+'_foot'],(1,0,0),-stride*.13)
        for pb in rig.pose.bones:
            pb.keyframe_insert('rotation_quaternion',frame=f,group=pb.name);pb.keyframe_insert('location',frame=f,group=pb.name)
    return act
def studio(mesh,rig,act,name):
    scene=bpy.context.scene; scene.render.engine='BLENDER_EEVEE';scene.render.resolution_x=1000;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
    scene.world=bpy.data.worlds.new("Studio World");scene.world.use_nodes=True
    scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.07,.085,.11,1)
    scene.world.node_tree.nodes['Background'].inputs[1].default_value=.27
    ground=material("Slate Studio",(.025,.038,.048),.8)
    bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.025));bpy.context.object.data.materials.append(ground)
    def lamp(pos,energy,color,size):
        data=bpy.data.lights.new("Softbox",'AREA');data.energy=energy;data.color=color;data.shape='DISK';data.size=size
        o=bpy.data.objects.new("Softbox",data);scene.collection.objects.link(o);o.location=pos;o.rotation_euler=(Vector((0,0,.85))-o.location).to_track_quat('-Z','Y').to_euler()
    lamp((2,-3,4),400,(1,.84,.72),3);lamp((-3,-1,2.4),260,(.65,.80,1),2.5);lamp((1,2,3),450,(.95,.99,1),2)
    data=bpy.data.cameras.new('RTS Preview Camera');c=bpy.data.objects.new('RTS Preview Camera',data);scene.collection.objects.link(c);c.location=(2.8,-4.6,3.7);c.rotation_euler=(Vector((0,0,.86))-c.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=2.15;scene.camera=c
    rig.animation_data.action=act;scene.frame_set(11)
    scene.render.filepath=str(previews/(name+"_preview.png"));bpy.ops.render.render(write_still=True)
def generate(name,infected):
    setup()
    if infected: colors=[(.16,.23,.15),(.06,.075,.055),(.095,.10,.12),(.035,.045,.03),(.035,.03,.025),(.085,.105,.078),(.48,.53,.39),(.15,.22,.12)]
    else:colors=[(.38,.23,.14),(.07,.105,.065),(.075,.105,.073),(.025,.045,.028),(.018,.027,.022),(.15,.18,.10),(.64,.62,.54),(.17,.12,.07)]
    mats=[material(n,c,.87 if i<6 else .4) for i,(n,c) in enumerate(zip(['Complexion','Jacket','Trousers','Belt','Boots_Gloves','Fabric_Wear','Eye','Iris'],colors))]
    vest=material("Dark webbing",(.025,.035,.022) if not infected else (.06,.055,.042)); detail=material("Seams",(.09,.12,.063)); pale=material("Insignia",(.46,.40,.20)); metal=material("Hardware",(.14,.15,.13),.5,.4)
    rig=armature(name); o=body(infected,mats); objects=[o]
    if not infected:
        # Curved cushioned helmet silhouette, broad front/back armor and load-bearing kit.
        objects.append(dome("HelmetShell",(0,-.060,1.645),(.116,.152,.123),mats[3],5,1.49))
        objects.append(dome("HelmetBrim",(0,-.064,1.642),(.122,.157,.026),detail,5,1.55))
        objects.append(box("ChestPanel",(0,-.185,1.235),(.29,.106,.245),vest,3,.035))
        objects.append(box("BackPanel",(0,.13,1.22),(.235,.10,.245),vest,3,.03))
        objects.append(box("CompactPack",(0,.20,1.20),(.24,.14,.27),mats[2],3,.043))
        for s,sign in [('left',1),('right',-1)]:
            objects.append(box("ShoulderStrap_"+s,(sign*.10,-.072,1.345),(.064,.18,.09),detail,3,.025))
            for i in range(2):
                objects.append(box("UtilityPouch"+s+str(i),(sign*(.041+i*.072),-.266,1.19),(.063,.065,.10),mats[5],3,.01))
            objects.append(box("BeltPouch_"+s,(sign*.14,-.025,.94),(.095,.11,.105),vest,0,.018))
            objects.append(box("KneePad_"+s,(sign*.134,-.066,.47),(.102,.055,.12),mats[3],60 if sign==1 else 56,.025))
            objects.append(box("BootCuff_"+s,(sign*.171,.025,.13),(.093,.10,.12),mats[4],62 if sign==1 else 58,.025))
        objects.append(box("WaistBelt",(0,-.014,.965),(.29,.35,.04),mats[3],0,.011))
        objects.append(box("Patch",(.065,-.239,1.315),(.042,.008,.036),pale,3,.005))
        objects.append(box("PackFlap",(0,.275,1.29),(.19,.018,.068),detail,3,.008))
    else:
        # Uneven civilian outer layer, collar and pocket with a distinct hunched silhouette.
        objects.append(dome("ShortHair",(0,-.044,1.635),(.098,.116,.090),mats[4],5,1.50))
        objects.append(box("JacketPocket",(-.078,-.174,1.19),(.105,.03,.118),vest,3,.012,(0,0,-.06)))
        objects.append(box("JacketPlacket",(0,-.19,1.22),(.024,.013,.27),mats[5],3,.005))
        objects.append(box("FoldedCollarL",(-.049,-.118,1.375),(.095,.026,.07),mats[5],4,.008,(0,.3,.4)))
        objects.append(box("FoldedCollarR",(.048,-.118,1.368),(.071,.027,.06),mats[5],4,.008,(0,-.25,-.4)))
        objects.append(box("TatteredBelt",(0,-.016,.935),(.26,.16,.035),mats[4],0,.009))
        objects.append(box("CargoPocket",(.15,-.043,.69),(.075,.06,.145),vest,60,.015))
    # Keep every detachable piece as an independently weighted object in the editable source.
    for part in objects:
        part.parent=rig
        mod=part.modifiers.new("Skin","ARMATURE");mod.object=rig;mod.use_vertex_groups=True
        part["ArtSlot"]="BodyAndBaseClothes" if part==o else ("Armor" if not infected else "Costume")
        part["VisualPart"]=part.name
    o.name=name+"_BodyAndBaseClothes"
    idle=animation(rig,name+"_Idle",infected,False);walk=animation(rig,name+"_Walk",infected,True)
    rig.animation_data.action=idle
    scene=bpy.context.scene;scene.render.fps=30;scene.frame_start=1;scene.frame_end=61
    scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(dest/(name+".blend")))
    # Runtime pilot packs parts into one skinned mesh; future equipment visuals can be exported independently.
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:obj.select_set(True)
    bpy.context.view_layer.objects.active=o;bpy.ops.object.join();o.name=name+"_SkinnedMesh"
    o.data.calc_loop_triangles();metrics={"name":name,"verts":len(o.data.vertices),"triangles":len(o.data.loop_triangles),"bones":len(rig.data.bones),"actions":{idle.name:list(idle.frame_range),walk.name:list(walk.frame_range)}}
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True);o.select_set(True);bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+".fbx")),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0)
    studio(o,rig,idle,name)
    return metrics
print("TFART01 starting")
result=[generate('Rifleman_Ethan',False),generate('Infected_Grunt',True)]
(previews/'metrics.json').write_text(json.dumps(result,indent=2))
print('TFART01_COMPLETE',result)
