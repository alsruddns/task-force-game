"""Original cinematic cloth upgrade on approved Ethan. Background-only sculpt and bake.
No functional equipment geometry; ordinary fictional garments and decorative pockets.
"""
import bpy, math, sys, json, time, numpy as np
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-51';dest=root/'Game/Assets/TaskForce/Art/TFART51';tex=dest/'Textures'
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-26/Ethan_OriginalCosmetics.blend'))
scene=bpy.context.scene;rig=next(o for o in scene.objects if o.type=='ARMATURE');rig.data.pose_position='REST'
parts=[o for o in scene.objects if o.type=='MESH' and not o.name.startswith('HighDetail_')]
prior={o.name:np.array([v.co[:] for v in o.data.vertices]) for o in parts}; prior_rest={b.name:np.array(b.matrix_local) for b in rig.data.bones}
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.hide_viewport=False;o.select_set(True);bpy.context.view_layer.objects.active=o
def tri(o):return sum(len(p.vertices)-2 for p in o.data.polygons)
def g(x,c,w):return math.exp(-((x-c)/w)**2)
def ridge(x,c,w):return g(x,c,w)-.48*g(x,c+w*.96,w*.80)
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def armcoords(p):
 s='l' if p.x>0 else 'r';a=rig.data.bones['upperarm_'+s].head_local;b=rig.data.bones['upperarm_'+s].tail_local;c=rig.data.bones['lowerarm_'+s].tail_local
 def q(a,b):
  axis=(b-a).normalized();d=(p-a).dot(axis);dist=(p-a-axis*max(0,min((b-a).length,d))).length
  return dist,d,axis
 d1,t1,u1=q(a,b);d2,t2,u2=q(b,c)
 pa,axis,along=(a,u1,t1) if d1<d2 else (b,u2,t2+(b-a).length)
 rad=p-pa-axis*((p-pa).dot(axis));u=axis.cross(Vector((0,1,0))).normalized();w=axis.cross(u).normalized()
 return along,math.atan2(rad.dot(w),rad.dot(u)),(b-a).length,(b-a).length+(c-b).length
def jacket(p,detail=False):
 x,y,z=p;ax=abs(x)
 if ax>.205 and z>1.00:
  along,ang,elbow,end=armcoords(p);side=1 if x>0 else -1
  w=smooth((ax-.205)/.075)*smooth((end-along)/.06)
  # Bulky cloth only at the elbow and upper sleeves, not anatomy. Broad asymmetric textile compression ridges.
  a=.004+.006*g(along,elbow-.07,.11)
  a+=.014*ridge(along,elbow-.030+.028*math.sin(ang+side*.7),.023)*(.55+.45*math.cos(ang-.2)**2)
  a+=.012*ridge(along,elbow+.048+.018*math.cos(ang*2+side),.025)
  a+=.009*ridge(along,elbow+.112-.024*math.sin(ang),.028)
  a+=.006*ridge(along,.095+.046*math.cos(ang),.041)
  if detail:a=.007*ridge(along,elbow-.064+.019*math.sin(ang+side),.012)+.005*ridge(along,elbow+.018+.014*math.cos(ang),.011)+.004*ridge(along,elbow+.086+.021*math.sin(ang*2),.015)
  return w*a
 # Hem compression and drape toward side. Preserve collar and shoulder/vest fit.
 w=smooth((z-.963)/.025)*smooth((1.46-z)/.07)
 a=.0065*ridge(z,1.015+.035*math.sin(x*11+y*5),.031)+.008*ridge(z+x*.42,1.145+y*.13,.045)*g(ax,.15,.12)
 a+=.005*ridge(z-x*.50,1.245,.045)*g(ax,.17,.07)
 if detail:a=.004*ridge(z+x*.49,1.11+y*.16,.014)+.0032*ridge(z-x*.35,1.075,.018)
 return w*a
def trouser(p,detail=False):
 x,y,z=p;side=1 if x>0 else -1;cx=.125*side
 angle=math.atan2(y,x-cx);w=smooth((z-.26)/.09)*smooth((.96-z)/.10)*smooth((abs(x)-.015)/.055)
 # Soft knee and hem folds. No shape change to skin or bone.
 a=.006+.010*g(z,.53,.13)
 a+=.014*ridge(z,.56+.028*math.cos(angle+side*.3),.030)*(.5+.5*math.cos(angle)**2)
 a+=.011*ridge(z,.46+.023*math.sin(angle*1.5),.023)
 a+=.011*ridge(z,.365+.024*math.sin(angle+side),.023)
 a+=.009*ridge(z,.785+.042*math.sin(angle),.043)
 if detail:a=.006*ridge(z,.59+.021*math.sin(angle),.013)+.004*ridge(z,.49+.026*math.cos(angle),.013)+.004*ridge(z,.34+.021*math.sin(angle*2),.012)
 return w*a
jacket_obj=bpy.data.objects['Base_ContinuousJacket'];pants=[bpy.data.objects['Base_OriginalTrouser_l'],bpy.data.objects['Base_OriginalTrouser_r']]
changed=set()
hist={}
def deform(o,recipe,attached):
 o.data.update();old=[v.co.copy() for v in o.data.vertices];norm=[v.normal.copy() for v in o.data.vertices]
 tree=BVHTree.FromPolygons(old,[tuple(p.vertices) for p in o.data.polygons]);changed.add(o.name)
 for v,p,n in zip(o.data.vertices,old,norm):v.co=p+n*recipe(p)
 o.data.update();hist[o.name]=max((v.co-p).length for v,p in zip(o.data.vertices,old))
 for name in attached:
  other=bpy.data.objects[name];changed.add(name)
  for v in other.data.vertices:
   hit,n,_,_=tree.find_nearest(v.co)
   if hit is not None:v.co+=n*recipe(hit)
  other.data.update()
deform(jacket_obj,jacket,['Base_JacketClosure','Base_JacketClosureStitchL','Base_JacketClosureStitchR','Base_JacketSideSeam_left','Base_JacketSideSeam_right','Base_SleeveSeam_l','Base_SleeveSeam_r'])
for o,s in zip(pants,['l','r']):deform(o,trouser,['Base_TrouserOuterSeam_'+s,'Base_TrouserKneePanel_'+s])
# Join only the independent trouser textile shells, retain exact vertex groups and world positions.
active(pants[0]);pants[1].select_set(True);bpy.ops.object.join();pants_obj=pants[0];pants_obj.name='Base_OriginalTrouser51'
# New original decorative tapered cloth pocket built on trouser surface, not actual protective gear.
def material(name,color):
 m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=.88;return m
pocketmat=material('Art51_Pocket',(.095,.109,.084))
# Surface-conforming pocket flaps/stitched seams using original garment weights. One material.
def pocket(side):
 source=pants_obj;points=[v.co.copy() for v in source.data.vertices];tree=BVHTree.FromPolygons(points,[tuple(p.vertices) for p in source.data.polygons])
 kd=KDTree(len(points))
 for i,p in enumerate(points):kd.insert(p,i)
 kd.balance()
 V=[];F=[];uv=[]
 def project(y,z,raiseby):
  origin=Vector((side*.125,y,z));hit,n,_,_=tree.ray_cast(origin,Vector((side,0,0)),.25)
  if hit is None:hit,n,_,_=tree.find_nearest(Vector((side*.25,y,z)))
  return hit+n*raiseby
 # rounded/tapered patch with 5x7 grid; no hard block edge
 for j in range(7):
  t=j/6;z=.635+t*.188;half=.055*(.89+.11*math.sin(t*math.pi))
  for k in range(5):
   u=k/4;y=(u*2-1)*half-.014;bulge=.003+.014*math.sin(u*math.pi)*math.sin(t*math.pi)
   V.append(project(y,z,bulge));uv.append((u,t))
 for j in range(6):
  for k in range(4):i=j*5+k;F.append((i,i+1,i+6,i+5))
 # fabric fold along flap top, narrow raised seam with repeated stitch marks in material
 for j in range(2):
  t=j;z=.792+t*.029
  for k in range(5):
   u=k/4;V.append(project((u*2-1)*.057-.014,z,.010+.003*math.sin(u*math.pi)));uv.append((u,.82+t*.18))
 for k in range(4):i=35+k;F.append((i,i+1,i+6,i+5))
 mesh=bpy.data.meshes.new('Original decorative fabric pocket');mesh.from_pydata(V,[],F);mesh.update();o=bpy.data.objects.new('Base_ClothPocket51_'+str(side),mesh);bpy.context.collection.objects.link(o);o.parent=rig
 mesh.materials.append(pocketmat);u=mesh.uv_layers.new()
 for p in mesh.polygons:
  p.use_smooth=True
  for li in p.loop_indices:u.data[li].uv=uv[mesh.loops[li].vertex_index]
 for b in rig.data.bones:o.vertex_groups.new(name=b.name)
 for v in mesh.vertices:
  near=kd.find_n(v.co,4);weights={}
  for _,i,d in near:
   for g in source.data.vertices[i].groups:
    name=source.vertex_groups[g.group].name;weights[name]=weights.get(name,0)+g.weight/(max(d,.001)**2)
  top=sorted(weights.items(),key=lambda x:-x[1])[:4];total=sum(w for _,w in top)
  for name,w in top:
   if w>0:o.vertex_groups[name].add([v.index],w/total,'REPLACE')
 mod=o.modifiers.new('Original garment skin','ARMATURE');mod.object=rig
 return o
pockets=[pocket(1),pocket(-1)]
# Existing cosmetic decorative fabric panels share the new stitched weave rather than toy-like checker squares.
for o in scene.objects:
 if 'DecorativeCurvedFront' in o.name or 'TrouserKneePanel' in o.name:
  o.data.materials.clear();o.data.materials.append(pocketmat)
  for f in o.data.polygons:f.material_index=0
# Bake actual higher-resolution subdivision sculpt, separate UV for each garment.
metrics={};scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.render.threads_mode='FIXED';scene.render.threads=2;scene.cycles.samples=8
scene.render.bake.use_selected_to_active=True;scene.render.bake.cage_extrusion=.035;scene.render.bake.max_ray_distance=.075;scene.render.bake.margin=12
for low,recipe,name,palette in [(jacket_obj,jacket,'Jacket',((.076,.101,.077),(.175,.207,.138))),(pants_obj,trouser,'Trousers',((.054,.072,.051),(.117,.147,.092)))]:
 active(low)
 for uv in list(low.data.uv_layers):low.data.uv_layers.remove(uv)
 low.data.uv_layers.new(name='Original cloth bake UV');bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(angle_limit=math.radians(62),island_margin=.018,area_weight=.25,correct_aspect=True,scale_to_bounds=False);bpy.ops.object.mode_set(mode='OBJECT')
 high=low.copy();high.data=low.data.copy();high.name='HighDetail_51_'+name;bpy.context.collection.objects.link(high);world=low.matrix_world.copy();high.parent=None;high.matrix_world=world
 for mod in list(high.modifiers):high.modifiers.remove(mod)
 active(high);sub=high.modifiers.new('Cloth surface sculpt resolution','SUBSURF');sub.levels=2;bpy.ops.object.modifier_apply(modifier=sub.name);high.data.update()
 orig=[v.co.copy() for v in high.data.vertices];norm=[v.normal.copy() for v in high.data.vertices];ds=[]
 for p in orig:ds.append(recipe(p,True)+.00095*math.sin(p.x*151+p.z*109)*math.sin(p.y*132-p.z*88))
 for v,n,d in zip(high.data.vertices,norm,ds):v.co+=n*d
 high.data.update()
 for p in high.data.polygons:p.use_smooth=True
 hm=material('Sculpt51_'+name,palette[0]);nd=hm.node_tree.nodes;link=hm.node_tree.links;pr=nd.get('Principled BSDF');output=nd.get('Material Output')
 coord=nd.new('ShaderNodeTexCoord');noise=nd.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=9;noise.inputs['Detail'].default_value=5;noise.inputs['Roughness'].default_value=.7;link.new(coord.outputs['Generated'],noise.inputs['Vector'])
 ramp=nd.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].position=.16;ramp.color_ramp.elements[0].color=(*palette[0],1);ramp.color_ramp.elements[1].position=.84;ramp.color_ramp.elements[1].color=(*palette[1],1);link.new(noise.outputs['Fac'],ramp.inputs[0]);link.new(ramp.outputs['Color'],pr.inputs['Base Color'])
 rough=nd.new('ShaderNodeMapRange');rough.inputs['To Min'].default_value=.73;rough.inputs['To Max'].default_value=.97;link.new(noise.outputs['Fac'],rough.inputs['Value']);link.new(rough.outputs['Result'],pr.inputs['Roughness'])
 wave=nd.new('ShaderNodeTexWave');wave.wave_type='BANDS';wave.bands_direction='Z';wave.inputs['Scale'].default_value=155;wave.inputs['Distortion'].default_value=.17;link.new(coord.outputs['Generated'],wave.inputs['Vector'])
 weave=nd.new('ShaderNodeTexWave');weave.wave_type='BANDS';weave.bands_direction='X';weave.inputs['Scale'].default_value=155;link.new(coord.outputs['Generated'],weave.inputs['Vector'])
 mul=nd.new('ShaderNodeMath');mul.operation='MULTIPLY';link.new(wave.outputs['Fac'],mul.inputs[0]);link.new(weave.outputs['Fac'],mul.inputs[1]);bump=nd.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.23;bump.inputs['Distance'].default_value=.0013;link.new(mul.outputs[0],bump.inputs['Height']);link.new(bump.outputs[0],pr.inputs['Normal'])
 high.data.materials.clear();high.data.materials.append(hm)
 for p in high.data.polygons:p.material_index=0
 lm=material('Art51_'+name,palette[0]);low.data.materials.clear();low.data.materials.append(lm)
 for p in low.data.polygons:p.material_index=0
 ln=lm.node_tree.nodes;lp=ln.get('Principled BSDF');tn=ln.new('ShaderNodeTexImage');times={};size=1024
 # Exclude other geometry while baking to avoid unrelated overlap from costumes.
 old_hide={o.name:o.hide_render for o in scene.objects}
 for o in scene.objects:
  if o.type=='MESH':o.hide_render=o not in (high,low)
 def bake(suffix,typ,linear=False):
  key='Art51_'+name+'_'+suffix;im=bpy.data.images.new(key,width=size,height=size,alpha=False)
  if linear:im.colorspace_settings.name='Non-Color'
  tn.image=im;ln.active=tn;bpy.ops.object.select_all(action='DESELECT');high.select_set(True);low.select_set(True);bpy.context.view_layer.objects.active=low
  st=time.monotonic();bpy.ops.object.bake(type=typ);times[suffix]=round(time.monotonic()-st,2)
  im.filepath_raw=str(tex/(key+'.png'));im.file_format='PNG';im.save();im.pack();print('BAKE51',key,times[suffix],flush=True);return im
 normal=bake('Normal','NORMAL',True);em=nd.new('ShaderNodeEmission');link.new(ramp.outputs['Color'],em.inputs['Color']);link.new(em.outputs[0],output.inputs['Surface']);alb=bake('Albedo','EMIT');link.new(pr.outputs[0],output.inputs['Surface']);roughim=bake('Roughness','ROUGHNESS',True)
 ao=nd.new('ShaderNodeAmbientOcclusion');ao.inputs['Distance'].default_value=.045;ao.only_local=True;link.new(ao.outputs['AO'],em.inputs['Color']);link.new(em.outputs[0],output.inputs['Surface']);aoim=bake('AO','EMIT',True);link.new(pr.outputs[0],output.inputs['Surface'])
 pixels=np.empty(size*size*4,np.float32);roughim.pixels.foreach_get(pixels);q=pixels.reshape((-1,4));mask=np.zeros_like(q);mask[:,3]=np.clip(1-q[:,0],.03,.3)
 mi=bpy.data.images.new('Art51_'+name+'_Mask',width=size,height=size,alpha=True);mi.colorspace_settings.name='Non-Color';mi.pixels.foreach_set(mask.ravel());mi.filepath_raw=str(tex/('Art51_'+name+'_Mask.png'));mi.file_format='PNG';mi.save();mi.pack()
 al=ln.new('ShaderNodeTexImage');al.image=alb;nm=ln.new('ShaderNodeTexImage');nm.image=normal;mp=ln.new('ShaderNodeNormalMap');lm.node_tree.links.new(nm.outputs['Color'],mp.inputs['Color']);lm.node_tree.links.new(mp.outputs[0],lp.inputs['Normal']);lm.node_tree.links.new(al.outputs['Color'],lp.inputs['Base Color'])
 for o in scene.objects:o.hide_render=old_hide[o.name]
 high.hide_render=True;high.hide_set(True);high.hide_viewport=True
 metrics[name]={'low_triangles':tri(low),'high_triangles':tri(high),'high_fold_max_m':max(abs(x) for x in ds),'bake_seconds':times}
# Decorative pocket weave and stitched edge, original texture built without extra mesh.
N=512;y,x=np.mgrid[:N,:N]/N;noise=np.random.default_rng(51).normal(0,1,(N,N));thread=np.sin(x*185*math.tau)*np.sin(y*187*math.tau)
edge=np.minimum.reduce([x,1-x,y,1-y]);stitch=((abs(edge-.033)<.009)&(np.sin((x+y)*27*math.tau)>.08)).astype(float)
shade=.91+.10*np.sin(x*3*math.tau+y*5)+.07*thread+.035*noise;rgb=np.clip(shade[...,None]*np.array([.119,.145,.103])+stitch[...,None]*np.array([.092,.103,.072]),0,1)
h=.05*thread+.029*noise+.18*stitch;dy,dx=np.gradient(h);n=np.stack([-dx*1.3,-dy*1.3,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1)[...,None]
rgb=np.where(rgb<=.0031308,rgb*12.92,1.055*np.maximum(rgb,0)**(1/2.4)-.055)
for suffix,data in [('Albedo',rgb),('Normal',n*.5+.5)]:
 im=bpy.data.images.new('Art51_Pocket_'+suffix,width=N,height=N,alpha=True)
 if suffix=='Normal':im.colorspace_settings.name='Non-Color'
 im.pixels.foreach_set(np.concatenate([np.clip(data,0,1),np.ones((N,N,1))],axis=-1).astype(np.float32).ravel());im.filepath_raw=str(tex/('Art51_Pocket_'+suffix+'.png'));im.file_format='PNG';im.save();im.pack()
pn=pocketmat.node_tree.nodes;pl=pocketmat.node_tree.links;pp=pn.get('Principled BSDF')
al=pn.new('ShaderNodeTexImage');al.image=bpy.data.images['Art51_Pocket_Albedo'];pl.new(al.outputs['Color'],pp.inputs['Base Color'])
nm=pn.new('ShaderNodeTexImage');nm.image=bpy.data.images['Art51_Pocket_Normal'];nb=pn.new('ShaderNodeNormalMap');pl.new(nm.outputs['Color'],nb.inputs['Color']);pl.new(nb.outputs[0],pp.inputs['Normal'])
fixed={n:a for n,a in prior.items() if n not in changed}
delta=max(float(abs(a-np.array([v.co[:] for v in bpy.data.objects[n].data.vertices])).max()) for n,a in fixed.items())
assert delta<1e-7
assert max(float(abs(a-np.array(rig.data.bones[n].matrix_local)).max()) for n,a in prior_rest.items())<1e-7
result={'fold_low_max_m':hist,'bakes':metrics,'unchanged_meshes':len(fixed),'unchanged_vertices':sum(len(a) for a in fixed.values()),'fixed_delta':delta,'rig_bones':len(rig.data.bones),'pocket_triangles':sum(tri(o) for o in pockets)}
rig.data.pose_position='POSE';scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(out/'Ethan_Cloth51.blend'),compress=True)
active(rig)
for o in scene.objects:
 if o.type=='MESH' and not o.name.startswith('HighDetail_'):o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(dest/'Models/MPFB_Ethan_Comparison.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
(root/'Docs/Art/TFART51/source_metrics.json').write_text(json.dumps(result,indent=2));print('ART51_SOURCE_PASS',result,flush=True)
