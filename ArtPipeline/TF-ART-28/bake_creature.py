"""Original fictional creature sculpt; two real selected-to-active surface bakes.
Only cosmetic art. Exact prior low mesh positions/weights and motion retained."""
import bpy,math,sys,json,time,numpy as np
from pathlib import Path
from mathutils import noise,Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-28';dest=root/'Game/Assets/TaskForce/Art/TFART28';textures=dest/'Textures'
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-27/Hive_Mother.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
body=bpy.data.objects['Base_ContinuousBody']
# Same geometry, same bones, same weights: consolidate shell lobes solely for one shared non-overlapping atlas.
shell=[o for o in bpy.context.scene.objects if o.type=='MESH' and any(k in o.name for k in ('AbdominalLobe','DorsalKeel'))]
active(shell[0])
for o in shell:o.select_set(True)
bpy.ops.object.join();shell=bpy.context.object;shell.name='Base_ShellAtlas'
parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.render.threads_mode='FIXED';scene.render.threads=2;scene.cycles.samples=4
scene.render.bake.use_selected_to_active=True;scene.render.bake.cage_extrusion=.13;scene.render.bake.max_ray_distance=.25;scene.render.bake.margin=12
metrics=[];size=2048
def meshtris(o):return sum(len(p.vertices)-2 for p in o.data.polygons)
def bake_surface(low,plate):
 role='Shell' if plate else 'Hide';name='Hive28_'+role
 coords=np.array([v.co[:] for v in low.data.vertices]);lowtri=meshtris(low)
 active(low)
 for uv in list(low.data.uv_layers):low.data.uv_layers.remove(uv)
 low.data.uv_layers.new(name='HiveUniqueUV');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(64),island_margin=.012,area_weight=.25,correct_aspect=True,scale_to_bounds=False);bpy.ops.object.mode_set(mode='OBJECT')
 high=low.copy();high.data=low.data.copy();high.name='Sculpt_'+role;bpy.context.collection.objects.link(high)
 world=low.matrix_world.copy();high.parent=None;high.matrix_world=world
 for mod in list(high.modifiers):high.modifiers.remove(mod)
 active(high);sub=high.modifiers.new('Dense original surface sculpture','SUBSURF');sub.subdivision_type='SIMPLE';sub.levels=2;sub.render_levels=2;bpy.ops.object.modifier_apply(modifier=sub.name)
 high.data.update();orig=[v.co.copy() for v in high.data.vertices];norm=[v.normal.copy() for v in high.data.vertices];delta=[]
 for p in orig:
  x,y,z=p
  n=noise.fractal(p*2.8,1.1,2.,3)
  if plate:
   # irregular branching scute separations with ridged crest lip and directional grain
   v=noise.voronoi(Vector((x*4.1,y*5.4,z*3.2)))[0]
   seam=math.exp(-max(v[1]-v[0],0)*13)
   wave=math.sin(24*y+9*x+4*math.sin(z*9)+3*n)
   d=.035*n-.035*seam+.013*wave*(.5+.5*math.sin(x*7+y*3))
  else:
   # uneven folded surface around flexing limbs and body; asymmetrical neck/side folds
   limb=1 if z<2.3 and abs(x)>.9 else .55
   wave=math.sin(z*21+5*math.sin(y*5+x*3)+3*n)
   fold=math.sin(z*10+y*11+x*5+2.8*n)
   d=.018*n+.023*limb*wave+.025*fold*math.exp(-((z-2.6)/.85)**2)
  delta.append(d)
 for v,n,d in zip(high.data.vertices,norm,delta):v.co+=n*d
 high.data.update()
 for f in high.data.polygons:f.use_smooth=True
 hm=bpy.data.materials.new('SculptMaterial_'+role);hm.use_nodes=True;nd=hm.node_tree.nodes;links=hm.node_tree.links;nd.clear()
 output=nd.new('ShaderNodeOutputMaterial');pr=nd.new('ShaderNodeBsdfPrincipled');links.new(pr.outputs[0],output.inputs['Surface'])
 coord=nd.new('ShaderNodeTexCoord')
 def tex(scale,detail):
  n=nd.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=scale;n.inputs['Detail'].default_value=detail;n.inputs['Roughness'].default_value=.72;links.new(coord.outputs['Generated'],n.inputs['Vector']);return n
 broad=tex(5.8,4.0);fine=tex(95,2.0)
 # Colour and roughness are spatially varied, independently authored; no lighting baked into base color.
 ramp=nd.new('ShaderNodeValToRGB');cr=ramp.color_ramp
 colors=([(.16,.115,.059,1),(.26,.205,.112,1),(.49,.385,.205,1)] if plate else [(.027,.033,.030,1),(.085,.105,.092,1),(.195,.219,.172,1)])
 cr.elements[0].position=.15;cr.elements[0].color=colors[0];cr.elements[1].position=.83;cr.elements[1].color=colors[2];mid=cr.elements.new(.51);mid.color=colors[1];links.new(broad.outputs['Fac'],ramp.inputs[0]);links.new(ramp.outputs['Color'],pr.inputs['Base Color'])
 rough=nd.new('ShaderNodeMapRange');rough.inputs['To Min'].default_value=.55 if plate else .63;rough.inputs['To Max'].default_value=.91;links.new(broad.outputs['Fac'],rough.inputs['Value']);links.new(rough.outputs[0],pr.inputs['Roughness'])
 bump=nd.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.26;bump.inputs['Distance'].default_value=.014 if plate else .008;links.new(fine.outputs['Fac'],bump.inputs['Height']);links.new(bump.outputs[0],pr.inputs['Normal'])
 high.data.materials.clear();high.data.materials.append(hm)
 for f in high.data.polygons:f.material_index=0
 lm=bpy.data.materials.new(name);lm.use_nodes=True;low.data.materials.clear();low.data.materials.append(lm)
 for f in low.data.polygons:f.material_index=0
 ln=lm.node_tree.nodes;lp=ln.get('Principled BSDF');target=ln.new('ShaderNodeTexImage');times={}
 def bake(suffix,typ,noncolor=False):
  im=bpy.data.images.new(name+'_'+suffix,width=size,height=size,alpha=False)
  if noncolor:im.colorspace_settings.name='Non-Color'
  target.image=im;ln.active=target;active(low);high.select_set(True)
  t=time.monotonic();bpy.ops.object.bake(type=typ);times[suffix]=round(time.monotonic()-t,2)
  im.filepath_raw=str(textures/(name+'_'+suffix+'.png'));im.file_format='PNG';im.save();im.pack();print('TFART28_BAKE',name,suffix,times[suffix],flush=True);return im
 nor=bake('Normal','NORMAL',True)
 em=nd.new('ShaderNodeEmission');links.new(ramp.outputs[0],em.inputs['Color']);links.new(em.outputs[0],output.inputs['Surface'])
 alb=bake('Albedo','EMIT');links.new(pr.outputs[0],output.inputs['Surface']);rou=bake('Roughness','ROUGHNESS',True)
 pixels=np.empty(size*size*4,np.float32);rou.pixels.foreach_get(pixels);mask=np.zeros_like(pixels.reshape(-1,4));mask[:,3]=np.clip(1-pixels.reshape(-1,4)[:,0],.04,.48)
 im=bpy.data.images.new(name+'_Mask',width=size,height=size,alpha=True);im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(mask.ravel());im.filepath_raw=str(textures/(name+'_Mask.png'));im.file_format='PNG';im.save();im.pack()
 for source,sock in [(alb,'Base Color'),(rou,'Roughness')]:
  node=ln.new('ShaderNodeTexImage');node.image=source;lm.node_tree.links.new(node.outputs['Color'],lp.inputs[sock])
 node=ln.new('ShaderNodeTexImage');node.image=nor;nm=ln.new('ShaderNodeNormalMap');lm.node_tree.links.new(node.outputs[0],nm.inputs['Color']);lm.node_tree.links.new(nm.outputs[0],lp.inputs['Normal'])
 high.hide_render=True;high.hide_set(True);high.hide_viewport=True
 metrics.append({'role':role,'lowTriangles':lowtri,'highTriangles':meshtris(high),'maxDisplacementM':float(max(abs(d) for d in delta)),'lowVertexDelta':float(np.max(np.abs(coords-np.array([v.co[:] for v in low.data.vertices])))),'bakeSeconds':times})
bake_surface(body,False);bake_surface(shell,True)
rig.data.pose_position='POSE';scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Hive_Mother_Sculpt.blend'),compress=True)
active(rig)
for o in parts:o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(dest/'Models/Hive_Mother_Sculpt.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
report={'mapsSize':size,'surfaces':metrics,'bones':len(rig.data.bones),'actions':[a.name for a in bpy.data.actions],'totalLowTriangles':sum(meshtris(o) for o in parts)}
(root/'Docs/Art/TFART28/source_metrics.json').write_text(json.dumps(report,indent=2));print('TFART28_SOURCE_PASS',report,flush=True)
