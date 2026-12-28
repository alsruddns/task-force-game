"""TF-ART-22 real high-to-low selected-to-active cloth geometry baking.
Preserve exact native low rig, garment geometry and animation. Blender background only.
"""
import bpy,math,sys,json,time,numpy as np
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-22';dest=root/'Game/Assets/TaskForce/Art/TFART22';textures=dest/'Textures'
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-21/Ethan_OriginalOutfit.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
low=bpy.data.objects['Base_ContinuousJacket'];bodyparts=[o for o in bpy.context.scene.objects if o.type=='MESH']
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def g(x,c,w):return math.exp(-((x-c)/w)**2)
def ridge(x,c,w):return g(x,c,w)-.40*g(x,c+w*.85,w*.75)
def distseg(p,a,b):
 v=b-a;t=max(0,min(1,(p-a).dot(v)/v.length_squared));return (p-(a+v*t)).length,t
# Unique non-overlapping bake UV for this one continuous garment. Other parts keep their prior pattern UVs.
active(low)
for uv in list(low.data.uv_layers):low.data.uv_layers.remove(uv)
low.data.uv_layers.new(name='BakedClothUV');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.018,area_weight=.25,correct_aspect=True,scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')
# The unmodified low cloth geometry and skin binding remain exactly as approved.
lowcoords=np.array([v.co[:] for v in low.data.vertices]);lowtri=sum(len(p.vertices)-2 for p in low.data.polygons)
high=low.copy();high.data=low.data.copy();high.name='HighDetail_JacketSculpt';bpy.context.collection.objects.link(high)
world=low.matrix_world.copy();high.parent=None;high.matrix_world=world
for mod in list(high.modifiers):high.modifiers.remove(mod)
active(high)
sub=high.modifiers.new('High detail cloth subdivision','SUBSURF');sub.subdivision_type='CATMULL_CLARK';sub.levels=2;sub.render_levels=2
bpy.ops.object.modifier_apply(modifier=sub.name)
# Broad gathering and tension folds, intentionally anisotropic and location-specific. Sculpt actual high vertices.
high.data.update()
original=[v.co.copy() for v in high.data.vertices];origNormals=[v.normal.copy() for v in high.data.vertices]
directional=[]
for p in original:
 x,y,z=p;s='l' if x>0 else 'r'
 a=rig.data.bones['upperarm_'+s].head_local;b=rig.data.bones['upperarm_'+s].tail_local;c=rig.data.bones['lowerarm_'+s].tail_local
 d1,t1=distseg(p,a,b);d2,t2=distseg(p,b,c)
 if abs(x)>.215 and z>1.02:
  seg=0 if d1<d2 else 1;pa,pb=(a,b) if seg==0 else (b,c)
  axis=(pb-pa).normalized();dist=(p-pa).dot(axis);along=dist if seg==0 else (b-a).length+dist
  rad=p-(pa+axis*dist);u=axis.cross(Vector((0,1,0))).normalized();w=axis.cross(u).normalized();ang=math.atan2(rad.dot(w),rad.dot(u))
  # Asymmetric gathered compression around elbow, and looser diagonal folds around upper arm/cuff.
  elbow=g(along,(b-a).length,.075);cuff=g(along,.475,.075);upper=g(along,.105,.095)
  broad=.009*ridge(along,.235+.021*math.sin(ang+.5),.025)*(.72+.28*math.cos(ang*2))
  broad+=.006*ridge(along,.305-.020*math.cos(ang*1.6),.030)*(.65+.35*math.sin(ang+1))
  broad+=.0048*ridge(along,.475+.013*math.sin(ang*2),.028)*(.7+.3*math.cos(ang))
  broad+=.005*ridge(along,.115+.055*math.sin(ang+.5),.045)*(.6+.4*math.cos(ang))
 else:
  # Diagonal armpit-to-center and hem gathering; do not sculpt anatomical chest details.
  z0=z-1.03;ax=abs(x)
  hem=g(z,1.01,.095);side=g(ax,.18,.08)*g(z,1.20,.20)
  broad=.007*ridge(z,1.01+.042*ax+.012*math.cos(x*22),.034)*(.6+.4*math.sin(ax*15))
  broad+=.0046*ridge(z,1.07+.029*math.sin(x*14),.043)*(.7+.3*math.cos(x*19))
  broad+=.0065*side*ridge(z+x*.48,1.19+y*.08,.051)
  broad+=.0035*g(z,1.27,.14)*math.sin((z-x*.4)*18+y*8)
 detail=.0008*math.sin(x*126+y*53+z*113)*math.sin(z*96-y*84)
 directional.append(broad+detail)
for v,n,d in zip(high.data.vertices,origNormals,directional):v.co+=n*d
high.data.update()
for f in high.data.polygons:f.use_smooth=True
# Physically baked original dark fabric. High material color/roughness from procedural fibre shader;
# actual sculpted high-poly folds supply the normal projection, microfibre bump adds local weave.
hm=bpy.data.materials.new('HighDetail_Fabric');hm.use_nodes=True;nd=hm.node_tree.nodes;links=hm.node_tree.links;nd.clear()
outnode=nd.new('ShaderNodeOutputMaterial');pr=nd.new('ShaderNodeBsdfPrincipled');links.new(pr.outputs[0],outnode.inputs['Surface'])
coord=nd.new('ShaderNodeTexCoord');noise=nd.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=12;noise.inputs['Detail'].default_value=4.5;noise.inputs['Roughness'].default_value=.64;links.new(coord.outputs['Generated'],noise.inputs['Vector'])
ramp=nd.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.18;ramp.color_ramp.elements[0].color=(.064,.086,.066,1);ramp.color_ramp.elements[1].position=.82;ramp.color_ramp.elements[1].color=(.132,.168,.127,1);links.new(noise.outputs['Fac'],ramp.inputs[0]);links.new(ramp.outputs['Color'],pr.inputs['Base Color'])
rough=nd.new('ShaderNodeMapRange');rough.inputs['From Min'].default_value=0;rough.inputs['From Max'].default_value=1;rough.inputs['To Min'].default_value=.73;rough.inputs['To Max'].default_value=.96;links.new(noise.outputs['Fac'],rough.inputs['Value']);links.new(rough.outputs['Result'],pr.inputs['Roughness'])
# Twill-like micro fibre in two orientations, with subtle wear rather than high contrast checkering.
wave1=nd.new('ShaderNodeTexWave');wave1.wave_type='BANDS';wave1.bands_direction='X';wave1.inputs['Scale'].default_value=135;wave1.inputs['Distortion'].default_value=.18
wave2=nd.new('ShaderNodeTexWave');wave2.wave_type='BANDS';wave2.bands_direction='Z';wave2.inputs['Scale'].default_value=155;wave2.inputs['Distortion'].default_value=.16
for w in (wave1,wave2):links.new(coord.outputs['Generated'],w.inputs['Vector'])
mult=nd.new('ShaderNodeMath');mult.operation='MULTIPLY';links.new(wave1.outputs['Fac'],mult.inputs[0]);links.new(wave2.outputs['Fac'],mult.inputs[1]);bump=nd.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.18;bump.inputs['Distance'].default_value=.001;links.new(mult.outputs[0],bump.inputs['Height']);links.new(bump.outputs[0],pr.inputs['Normal'])
high.data.materials.clear();high.data.materials.append(hm)
for p in high.data.polygons:p.material_index=0
# Actual selected-to-active Cycles bake. Scene only in hidden Blender background with explicit CPU threads.
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.render.threads_mode='FIXED';scene.render.threads=2;scene.cycles.samples=8
scene.render.bake.use_selected_to_active=True;scene.render.bake.cage_extrusion=.035;scene.render.bake.max_ray_distance=.085;scene.render.bake.margin=12
lm=bpy.data.materials.new('Art22_JacketBaked');lm.use_nodes=True;low.data.materials.clear();low.data.materials.append(lm)
for p in low.data.polygons:p.material_index=0
ln=lm.node_tree.nodes;lp=ln.get('Principled BSDF');texnode=ln.new('ShaderNodeTexImage')
size=1024
maps={};times={}
def image_bake(name,typ,noncolor=False):
 im=bpy.data.images.new(name,width=size,height=size,alpha=False,float_buffer=False)
 if noncolor:im.colorspace_settings.name='Non-Color'
 texnode.image=im;ln.active=texnode
 bpy.ops.object.select_all(action='DESELECT');high.select_set(True);low.select_set(True);bpy.context.view_layer.objects.active=low
 started=time.monotonic();bpy.ops.object.bake(type=typ);times[name]=round(time.monotonic()-started,2)
 im.filepath_raw=str(textures/(name+'.png'));im.file_format='PNG';im.save();im.pack();maps[name]=im
 print('TFART22_BAKED',name,times[name],flush=True);return im
normal=image_bake('Art22_JacketBaked_Normal','NORMAL',True)
# Bake high material base colour via emission: no lighting baked into albedo.
em=nd.new('ShaderNodeEmission');links.new(ramp.outputs['Color'],em.inputs['Color']);links.new(em.outputs[0],outnode.inputs['Surface'])
albedo=image_bake('Art22_JacketBaked_Albedo','EMIT',False)
links.new(pr.outputs[0],outnode.inputs['Surface'])
roughness=image_bake('Art22_JacketBaked_Roughness','ROUGHNESS',True)
# URP metallic mask stores smoothness in alpha; compute 1-roughness from actual roughness bake.
pixels=np.empty(size*size*4,np.float32);roughness.pixels.foreach_get(pixels);q=pixels.reshape((-1,4));mask=np.zeros_like(q);mask[:,3]=np.clip(1-q[:,0],.04,.35)
smoothtex=bpy.data.images.new('Art22_JacketBaked_Mask',width=size,height=size,alpha=True);smoothtex.colorspace_settings.name='Non-Color';smoothtex.pixels.foreach_set(mask.ravel());smoothtex.filepath_raw=str(textures/'Art22_JacketBaked_Mask.png');smoothtex.file_format='PNG';smoothtex.save();smoothtex.pack()
# Material on low mesh uses baked normal/albedo/roughness for offline preview too.
alnode=ln.new('ShaderNodeTexImage');alnode.image=albedo;normalnode=ln.new('ShaderNodeTexImage');normalnode.image=normal;nm=ln.new('ShaderNodeNormalMap');lm.node_tree.links.new(normalnode.outputs['Color'],nm.inputs['Color']);lm.node_tree.links.new(nm.outputs[0],lp.inputs['Normal']);lm.node_tree.links.new(alnode.outputs['Color'],lp.inputs['Base Color'])
rr=ln.new('ShaderNodeTexImage');rr.image=roughness;lm.node_tree.links.new(rr.outputs['Color'],lp.inputs['Roughness'])
# High geometry explicitly excluded from game FBX. Keep editable high detail in source .blend.
high.hide_render=True;high.hide_set(True);high.hide_viewport=True
rig.data.pose_position='POSE';scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Ethan_HighToLow_Cloth.blend'),compress=True)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in bodyparts:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(dest/'Models/MPFB_Ethan_Comparison.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
metrics={'lowJacketTris':lowtri,'highJacketTris':sum(len(p.vertices)-2 for p in high.data.polygons),'lowVertexCoordinateChange':float(np.max(np.abs(lowcoords-np.array([v.co[:] for v in low.data.vertices])))),'highDisplacementMaxM':float(max(abs(x) for x in directional)),'mapsSize':size,'bakeTimesSeconds':times,'bakeMethod':'Cycles selected-to-active actual high sculpt tangent normals, emission albedo and roughness','rigBones':len(rig.data.bones),'actions':[a.name for a in bpy.data.actions]}
(root/'Docs/Art/TFART22/source_metrics.json').write_text(json.dumps(metrics,indent=2));print('TFART22_SOURCE_PASS',metrics,flush=True)
