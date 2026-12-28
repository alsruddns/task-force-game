"""Textured character polish; all textures generated deterministically, no external images."""
import bpy, sys, math, json, numpy as np
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline'/'TF-ART-03';docs=root/'Docs'/'Art'/'TFART03';assets=root/'Game'/'Assets'/'TaskForce'/'Art'/'TFART03'/'Textures'
# Reuse only definitions, not the previous generation invocation.
namespace={'__name__':'polish_helpers'};source=(root/'ArtPipeline'/'TF-ART-02'/'build_modular.py').read_text()
exec(source.split("result=[generate(")[0],namespace)
rng=np.random.default_rng(391); N=256
y,x=np.mgrid[0:N,0:N]; xx=x/N; yy=y/N
grain=rng.normal(0,1,(N,N))
patch=(np.sin(2*math.pi*(xx*3+yy*2))+.5*np.cos(2*math.pi*(xx*7-yy*5))+.3*np.sin(2*math.pi*(xx*17+yy*13)))/1.8
weave=(np.sin(2*math.pi*xx*32)*np.sin(2*math.pi*yy*32))
def writepng(name,arr,noncolor=False):
    img=bpy.data.images.new(name,width=N,height=N,alpha=True)
    if noncolor: img.colorspace_settings.name='Non-Color'
    if arr.ndim==2: arr=np.repeat(arr[...,None],3,axis=2)
    rgba=np.concatenate([np.clip(arr,0,1),np.ones((N,N,1))],axis=2)
    img.pixels.foreach_set(rgba.astype(np.float32).ravel());img.filepath_raw=str(assets/(name+'.png'));img.file_format='PNG';img.save()
    img.pack();return img
def uv_project(o):
    mesh=o.data;uv=mesh.uv_layers.active or mesh.uv_layers.new(name='SurfaceUV')
    for p in mesh.polygons:
        n=p.normal; axis=max(range(3),key=lambda i:abs(n[i]));a,b=[i for i in range(3) if i!=axis]
        for li in p.loop_indices:
            v=mesh.vertices[mesh.loops[li].vertex_index].co
            uv.data[li].uv=(v[a]*2.25,v[b]*2.25)
def material_textures(m,character,infected):
    nm=m.name; key=character+'_'+nm.replace(' ','_')
    p=m.node_tree.nodes.get('Principled BSDF');base=np.array(p.inputs['Base Color'].default_value[:3])
    cloth=any(s in nm for s in ('Jacket','Trousers','Fabric','webbing','Seam','Binding','Belt'))
    skin='Complexion' in nm;eye=nm in ('Eye','Iris')
    hard=not (cloth or skin or eye)
    if eye:
        # Lower white-eye intensity and avoid toy-like polished appearance.
        p.inputs['Base Color'].default_value=(.20,.23,.16,1) if infected else (.38,.36,.32,1);m.diffuse_color=p.inputs['Base Color'].default_value
        p.inputs['Roughness'].default_value=.47
        return None
    if skin:
        base=np.array([.24,.29,.20]) if infected else np.array([.42,.27,.19])
        v=.82+patch*.20+grain*.03
        h=grain*.04+patch*.18
        rough=.82
    elif cloth:
        v=.72+patch*.19+weave*.085+grain*.04
        h=weave*.20+patch*.08+grain*.035
        rough=.87
    else:
        v=.80+patch*.10+grain*.055
        h=grain*.055+patch*.07
        rough=.65
    albedo=writepng(key+'_Albedo',base[None,None,:]*v[...,None])
    dy,dx=np.gradient(h); normal=np.stack([-dx*2,-dy*2,np.ones_like(h)],axis=-1);normal/=np.linalg.norm(normal,axis=-1)[...,None]
    normal=writepng(key+'_Normal',normal*.5+.5,True)
    nodes=m.node_tree.nodes;links=m.node_tree.links
    t=nodes.new('ShaderNodeTexImage');t.image=albedo;links.new(t.outputs['Color'],p.inputs['Base Color'])
    q=nodes.new('ShaderNodeTexImage');q.image=normal;no=nodes.new('ShaderNodeNormalMap');no.inputs['Strength'].default_value=.48;links.new(q.outputs['Color'],no.inputs['Color']);links.new(no.outputs['Normal'],p.inputs['Normal'])
    p.inputs['Roughness'].default_value=rough
    return {'name':nm,'albedo':key+'_Albedo.png','normal':key+'_Normal.png','roughness':rough}
def generate(name,infected):
    bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline'/'TF-ART-02'/(name+'_Modular.blend')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH'];before=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
    # Rework surface color at visible garment edges; deliberately narrower, curved pads.
    material=namespace['material'];rounded=namespace['rounded'];ring=namespace['ring']
    textile=material('Field_Textile',(.10,.12,.075) if not infected else (.08,.075,.055),.9)
    edge=material('Stitched_Edge',(.16,.17,.105) if not infected else (.105,.095,.07),.86)
    for side,sign in [('left',1),('right',-1)]:
        k=rig.data.bones[side+'_knee'].head_local
        meshes.append(rounded('Base_KneePanel_'+side,(k.x,k.y-.055,k.z-.055),(.10,.035,.13),textile,rig,side+'_knee','BodyAndBaseClothes',.018))
        meshes.append(rounded('Base_KneeStitch_'+side,(k.x,k.y-.075,k.z-.055),(.065,.006,.085),edge,rig,side+'_knee','BodyAndBaseClothes',.006))
    # The decimated GNM eye shell lost iris faces; explicit tiny iris disks restore gaze.
    iris=material('Iris_Dark',(.055,.07,.045) if infected else (.025,.037,.032),.48)
    pupil=material('Pupil_Dark',(.012,.014,.012),.48)
    for side,sign in [('left',1),('right',-1)]:
        for nm,xr,zr,y0,mat in [('Iris',.007,.008,-.128,iris),('Pupil',.0037,.0045,-.1305,pupil)]:
            bpy.ops.mesh.primitive_uv_sphere_add(segments=12,ring_count=6,radius=1,location=(sign*.0305,y0,1.6045))
            o=bpy.context.object;o.name='Base_'+nm+'_'+side;o.scale=(xr,.0025,zr);bpy.ops.object.transform_apply(location=True,rotation=True,scale=True);o.data.materials.append(mat)
            for face in o.data.polygons:face.use_smooth=True
            namespace['skin'](o,rig,'head','BodyAndBaseClothes');meshes.append(o)
    for o in meshes:
        uv_project(o);o.hide_render=False;o.hide_viewport=False;o['VisualPart']=o.name
    mats=sorted({m for o in meshes for m in o.data.materials if m},key=lambda m:m.name);maps=[r for m in mats if (r:=material_textures(m,name,infected))]
    idle=next(a for a in bpy.data.actions if a.name.endswith('_Idle'));hit=next(a for a in bpy.data.actions if a.name.endswith('_Hit'))
    rig.animation_data.action=idle;bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'_Polished.blend')))
    bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
    for o in meshes:o.select_set(True)
    bpy.context.view_layer.objects.active=rig
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'_Polished.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,path_mode='STRIP')
    s=namespace['set_studio']();s.render.resolution_x=1200;s.render.resolution_y=1200
    # More level front three-quarter view exposes cloth and face detail.
    s.camera.location=(1.9,-4.5,2.35);s.camera.rotation_euler=(Vector((0,0,.89))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    configs=[('Infected_Polished',None,None,hit,10)] if infected else [('Light_Polished','Light','Amber',idle,11),('Reinforced_Polished','Heavy','Ice',idle,11)]
    for title,armor,held,a,f in configs:
        namespace['select_config'](meshes,armor,held);rig.animation_data.action=a;s.frame_set(f)
        s.render.filepath=str(docs/(title+'.png'));bpy.ops.render.render(write_still=True)
    # Portrait/detail render.
    title='Infected_Detail' if infected else 'Ethan_Detail';s.camera.data.ortho_scale=1.03;s.camera.location=(1.65,-3.3,2.1);s.camera.rotation_euler=(Vector((0,0,1.30))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(docs/(title+'.png'));bpy.ops.render.render(write_still=True)
    after=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
    return {'character':name,'mesh_parts':len(meshes),'triangles_before_all_configs':before,'triangles_after_all_configs':after,'bones':len(rig.data.bones),'maps':maps}
result=[generate('Rifleman_Ethan',False),generate('Infected_Grunt',True)]
(docs/'metrics.json').write_text(json.dumps(result,indent=2))
print('TFART03_TEXTURED',[(r['character'],r['triangles_after_all_configs']) for r in result])
