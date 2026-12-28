"""Original cosmetic cloth hood based on existing GNM head surface; no functional equipment."""
import bpy, bmesh, sys, json, math
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline'/'TF-ART-05';docs=root/'Docs'/'Art'/'TFART05'
ns={};exec((root/'ArtPipeline/TF-ART-02/build_modular.py').read_text().split('result=[generate(')[0],ns)
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-04/Rifleman_Ethan_Face.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');body=next(o for o in bpy.context.scene.objects if o.name.startswith('Base_ClothedBody'))
# Smooth, fitted textile shell modeled around the existing GNM head envelope.
# Different radii at jaw/cheek/brow, no mouth or nostril detail on cloth.
rows=[(1.475,.079,-.115,.060),(1.495,.072,-.153,.059),(1.515,.076,-.159,.062),(1.540,.081,-.163,.064),(1.563,.083,-.176,.065),(1.582,.084,-.170,.064),(1.595,.084,-.140,.064),(1.618,.083,-.140,.061),(1.642,.080,-.117,.057),(1.665,.074,-.105,.051),(1.688,.062,-.093,.040),(1.712,.032,-.065,.016)]
vs=[];fs=[];nseg=32
for z,w,front,back in rows:
    center=(front+back)/2; ry=(back-front)/2
    for k in range(nseg):
        t=math.tau*k/nseg;c=math.cos(t)
        # slightly flattened/squared face, rounded rear; cloth does not exactly trace skin.
        y=center-ry*math.copysign(abs(c)**(.63 if c>0 else 1.0),c)
        vs.append((w*math.sin(t),y,z))
for row in range(len(rows)-1):
    for k in range(nseg):fs.append((row*nseg+k,row*nseg+(k+1)%nseg,(row+1)*nseg+(k+1)%nseg,(row+1)*nseg+k))
fs.append(tuple(range((len(rows)-1)*nseg,len(rows)*nseg)))
mesh=bpy.data.meshes.new('FittedClothHood');mesh.from_pydata(vs,[],fs);mesh.update()
hood=bpy.data.objects.new('HoodShell',mesh);bpy.context.collection.objects.link(hood)
bpy.context.view_layer.objects.active=hood;hood.select_set(True)
sub=hood.modifiers.new('Cloth contour','SUBSURF');sub.levels=1;bpy.ops.object.modifier_apply(modifier=sub.name)
m=bpy.data.materials.get('Face_CoverFabric').copy();m.name='Face_HoodCloth'
p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(.012,.018,.015,1);p.inputs['Roughness'].default_value=.91;m.diffuse_color=(.018,.024,.020,1)
n=m.node_tree.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=175;n.inputs['Detail'].default_value=2
b=m.node_tree.nodes.new('ShaderNodeBump');b.inputs['Strength'].default_value=.25;b.inputs['Distance'].default_value=.002;m.node_tree.links.new(n.outputs['Fac'],b.inputs['Height']);m.node_tree.links.new(b.outputs['Normal'],p.inputs['Normal'])
hood.data.materials.clear();hood.data.materials.append(m)
for f in hood.data.polygons:f.material_index=0;f.use_smooth=True
# Rigid face covering attached to head, combined with existing opaque goggles.
for mod in list(hood.modifiers):hood.modifiers.remove(mod)
hood.vertex_groups.clear();g=hood.vertex_groups.new(name='head');g.add(list(range(len(hood.data.vertices))),1,'REPLACE')
gog=next(o for o in bpy.context.scene.objects if o.name=='Face_Goggles').copy();gog.data=gog.data.copy();bpy.context.collection.objects.link(gog)
for mod in list(gog.modifiers):gog.modifiers.remove(mod)
for v in gog.data.vertices:v.co.y-=.006
bpy.ops.object.select_all(action='DESELECT');hood.select_set(True);gog.select_set(True);bpy.context.view_layer.objects.active=hood;bpy.ops.object.join()
hood.name='Face_Hood';hood['ArtSlot']='FaceAccessory';hood['VisualPart']=hood.name
mod=hood.modifiers.new('Skeleton','ARMATURE');mod.object=rig;hood.parent=rig
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
for o in meshes:o.hide_render=False;o.hide_viewport=False
idle=next(a for a in bpy.data.actions if a.name.endswith('_Idle'));rig.animation_data.action=idle;bpy.context.scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Rifleman_Ethan_Hood.blend'))
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in meshes:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(out/'Rifleman_Ethan_Hood.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,path_mode='STRIP')
s=ns['set_studio']();s.render.resolution_x=s.render.resolution_y=1200
for o in meshes:o.hide_render=not (o.name.startswith('Base_') or o.name.startswith('Heavy_') or o.name.startswith('Ice_') or o.name=='Face_Hood')
s.camera.data.ortho_scale=.66;s.camera.location=(1.25,-4.2,1.90);s.camera.rotation_euler=(Vector((0,0,1.53))-s.camera.location).to_track_quat('-Z','Y').to_euler();s.frame_set(11)
s.render.filepath=str(docs/'Hood_Close.png');bpy.ops.render.render(write_still=True)
(docs/'hood_metrics.json').write_text(json.dumps({'triangles':sum(len(p.vertices)-2 for p in hood.data.polygons),'bones':len(rig.data.bones)},indent=2))
