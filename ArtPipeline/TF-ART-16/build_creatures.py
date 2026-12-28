"""TF-ART-16 original infected silhouettes; fully non-graphic fictional creatures.
Blender background -- <repo>. GNM-derived small body; original giant organic sculpture.
"""
import bpy,bmesh,math,sys,json,random,numpy as np
from pathlib import Path
from mathutils import Vector,Quaternion
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-16';models=root/'Game/Assets/TaskForce/Art/TFART16/Models';texdir=root/'Game/Assets/TaskForce/Art/TFART16/Textures'
random.seed(90)
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def noisy(v):
 x,y,z=v;return .55*math.sin(x*13+y*8+z*7)+.29*math.sin(x*27-y*20+z*17)+.16*math.cos(x*53+y*31)
def material(name,col,rough=.82):
 m=bpy.data.materials.new(name);m.diffuse_color=(*col,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*col,1);p.inputs['Roughness'].default_value=rough
 return m
palette=[('InfectedSkin',(.26,.29,.22),.93),('InfectedCloth',(.24,.27,.26),.94),('InfectedPants',(.15,.19,.18),.92),('InfectedTrim',(.13,.13,.12),.9),('GiantHide',(.23,.245,.20),.92),('GiantPlate',(.26,.235,.16),.87),('GiantRidge',(.14,.155,.125),.85),('InfectedEye',(.29,.30,.15),.58)]
def generate_maps():
 N=512;yy,xx=np.mgrid[0:N,0:N]/N;rng=np.random.default_rng(6283)
 for index,(name,c,rough) in enumerate(palette):
  col=np.array(c)
  wave=(np.sin(xx*math.tau*4+np.sin(yy*math.tau*3))+.46*np.cos(xx*math.tau*11-yy*math.tau*7)+.22*np.sin(xx*math.tau*29+yy*math.tau*19))/1.68
  fine=rng.normal(0,1,(N,N));pores=np.sin(xx*math.tau*77)*np.cos(yy*math.tau*67)
  if 'Plate' in name or 'Ridge' in name:
   vein=np.abs(np.sin((xx*7+yy*4+.14*np.sin(yy*30))*math.tau)); grooves=np.exp(-vein*19);h=.24*wave-.42*grooves+.045*fine+.10*pores;v=.88+.24*wave-.25*grooves+.035*fine
  elif 'Cloth' in name or 'Pants' in name:
   weave=np.sin(xx*math.tau*90)*np.cos(yy*math.tau*90);h=.12*wave+.13*weave+.035*fine;v=.85+.22*wave+.048*weave+.04*fine
  else:
   h=.18*wave+.05*pores+.03*fine;v=.88+.22*wave+.07*pores+.035*fine
  dy,dx=np.gradient(h);n=np.stack([-dx*2.5,-dy*2.5,np.ones_like(h)],axis=-1);n/=np.linalg.norm(n,axis=-1)[...,None]
  for suffix,arr in [('Albedo',col[None,None,:]*v[...,None]),('Normal',n*.5+.5)]:
   # PNG stored in real Unity color space, map loaded via material binding.
   im=bpy.data.images.new(name+'_'+suffix,width=N,height=N,alpha=True)
   if suffix=='Normal':im.colorspace_settings.name='Non-Color'
   im.pixels.foreach_set(np.concatenate([np.clip(arr,0,1),np.ones((N,N,1))],axis=2).astype(np.float32).ravel());im.filepath_raw=str(texdir/(name+'_'+suffix+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
def uv_project(o,scale=.65):
 m=o.data;uv=m.uv_layers.active or m.uv_layers.new(name='SurfaceUV')
 for p in m.polygons:
  axis=max(range(3),key=lambda i:abs(p.normal[i]));a,b=[i for i in range(3) if i!=axis]
  for li in p.loop_indices:
   v=m.vertices[m.loops[li].vertex_index].co;uv.data[li].uv=(v[a]*scale,v[b]*scale)
def set_mat(o,mat):
 o.data.materials.clear();o.data.materials.append(mat)
 for f in o.data.polygons:f.use_smooth=True;f.material_index=0
def mesh_obj(n,vs,fs,mat):
 m=bpy.data.meshes.new(n+'_mesh');m.from_pydata(vs,[],fs);m.update();o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o);set_mat(o,mat)
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free();m.update();return o
def assign_skin(o,rig,weights=None):
 names=[b.name for b in rig.data.bones]
 for name in names:o.vertex_groups.new(name=name)
 seg=[(b.name,b.head_local.copy(),b.tail_local.copy()) for b in rig.data.bones]
 for v in o.data.vertices:
  if weights:
   w=weights(v.co)
  else:
   scores=[]
   for n,a,b in seg:
    d=b-a;t=max(0,min(1,(v.co-a).dot(d)/max(d.length_squared,1e-8)));dist=(v.co-a-d*t).length
    scores.append((dist,n))
   scores.sort();w={n:1/(max(dist,.035)**4) for dist,n in scores[:4]}
  total=sum(w.values())
  for n,value in w.items():
   if value/total>.0001:o.vertex_groups[n].add([v.index],value/total,'REPLACE')
 o.parent=rig;mod=o.modifiers.new('Organic Skin','ARMATURE');mod.object=rig
def animate(rig,giant):
 # Original noncombat ambient movement; no target, attack or combat gesture.
 bpy.context.scene.render.fps=30
 base={}
 if not giant:
  prior=next((a for a in bpy.data.actions if a.name.endswith('_Idle')),None)
  if prior:
   rig.animation_data.action=prior;bpy.context.scene.frame_set(1)
   for b in rig.pose.bones:base[b.name]=b.matrix_basis.to_quaternion().to_euler('XYZ')
 for action in list(bpy.data.actions):bpy.data.actions.remove(action)
 rig.animation_data_create();act=bpy.data.actions.new('Creature_Ambient');act.use_fake_user=True;rig.animation_data.action=act
 for f in range(1,121,3):
  phase=(f-1)/120*math.tau
  for b in rig.pose.bones:
   b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0)
   n=b.name
   if n=='hips':b.location=(.012*math.sin(phase),0,.018*math.sin(phase*2))
   elif n=='spine_1':b.rotation_euler=(.025*math.sin(phase*2),0,.018*math.sin(phase))
   elif n=='spine_3':b.rotation_euler=(.035*math.sin(phase*2),.02*math.sin(phase),0)
   elif n=='head':b.rotation_euler=(.04*math.sin(phase),.065*math.sin(phase*.999),.025*math.cos(phase))
   elif n.endswith('_arm'):
    s=1 if n.startswith('left') else -1;b.rotation_euler=(.035*math.sin(phase+s),0,.025*math.sin(phase))
   elif n.endswith('_elbow'):b.rotation_euler=(.055*math.sin(phase),0,0)
   if n in base:b.rotation_euler=tuple(b.rotation_euler[i]+base[n][i] for i in range(3))
   b.keyframe_insert('rotation_euler',frame=f,group=n);b.keyframe_insert('location',frame=f,group=n)
 # identical final key for a clean loop
 for b in rig.pose.bones:
  bpy.context.scene.frame_set(1);rot=b.rotation_euler.copy();loc=b.location.copy();b.rotation_euler=rot;b.location=loc;b.keyframe_insert('rotation_euler',frame=121,group=b.name);b.keyframe_insert('location',frame=121,group=b.name)
 bpy.context.scene.frame_set(1)
 return act
def export(name,rig,objects):
 bpy.context.scene.frame_set(1);bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
 bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
 for o in objects:o.select_set(True)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.export_scene.fbx(filepath=str(models/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
 return {'name':name,'bones':len(rig.data.bones),'parts':len(objects),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in objects),'minZ':min(v.co.z for o in objects for v in o.data.vertices),'maxZ':max(v.co.z for o in objects for v in o.data.vertices)}
def ellipsoid(name,center,radii,mat,axis=None,amp=.04):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=18 if ('Plate' in mat.name or 'Ridge' in mat.name or 'Eye' in mat.name) else 24,ring_count=12 if ('Plate' in mat.name or 'Ridge' in mat.name or 'Eye' in mat.name) else 16,radius=1)
 o=bpy.context.object;o.name=name;q=Vector((0,0,1)).rotation_difference(Vector(axis).normalized()) if axis else Quaternion()
 for v in o.data.vertices:
  p=v.co;v.co=Vector(center)+q@Vector((p.x*radii[0],p.y*radii[1],p.z*radii[2]))*(1+amp*noisy(Vector(center)+p))
 o.data.update();set_mat(o,mat);return o
def capsule(name,a,b,r1,r2,mat,bulge=.12,amp=.045):
 a=Vector(a);b=Vector(b);d=b-a;u=d.normalized().cross(Vector((0,1,0))).normalized()
 if u.length<.1:u=d.normalized().cross(Vector((1,0,0))).normalized()
 w=d.normalized().cross(u);n=20;rows=12;vs=[]
 for j in range(rows+1):
  t=j/rows;center=a.lerp(b,t);radius=(r1*(1-t)+r2*t)*(1+bulge*math.sin(t*math.pi));radius*=max(.07,math.sin(math.pi*t)**.33)
  for i in range(n):
   an=i*math.tau/n;rad=u*math.cos(an)+w*math.sin(an);v=center+rad*radius*(1+amp*noisy(center+rad));vs.append(v)
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(rows) for i in range(n)];fs+=[tuple(reversed(range(n))),tuple(range(rows*n,(rows+1)*n))]
 return mesh_obj(name,vs,fs,mat)
def make_small():
 bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-03/Infected_Grunt_Polished.blend'))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');rig.name='Hollow_Runner_Rig';rig.data.pose_position='REST'
 mats={n:material(n,c,r) for n,c,r in palette};body=bpy.data.objects['Base_ClothedBody']
 # Original GNM shape remapped for hunched rail-yard worker, elongated forearms and narrow shoulders.
 def f(p):
  x,y,z=p;upper=smooth((z-.78)/.9);arm=smooth((abs(x)-.18)/.29)*smooth((z-.78)/.28)
  return Vector((x*(.89+.34*arm),y-.21*upper+.02*math.sin(z*8),z*.93-.055*upper-.073*arm))
 for o in list(bpy.context.scene.objects):
  if o.type!='MESH':continue
  if o!=body and not any(k in o.name for k in ('TatteredBelt','Pupil','Iris')):
   bpy.data.objects.remove(o,do_unlink=True);continue
  for v in o.data.vertices:v.co=f(v.co)
  for i,mat in enumerate(o.data.materials):
   n=mat.name;r='InfectedSkin' if 'Complexion' in n else 'InfectedCloth' if 'Jacket' in n or 'Fabric' in n else 'InfectedPants' if 'Trousers' in n else 'InfectedEye' if 'Eye' in n or 'Iris' in n or 'Pupil' in n else 'InfectedTrim'
   o.data.materials[i]=mats[r]
  uv_project(o,2.7)
 active(rig);bpy.ops.object.mode_set(mode='EDIT')
 for b in rig.data.edit_bones:b.head=f(b.head);b.tail=f(b.tail)
 bpy.ops.object.mode_set(mode='OBJECT');rig.data.pose_position='POSE'
 # Original opaque torn outer coat, irregular lower hem and draped collar. Fitted to actual torso.
 vs=[];n=36
 for row,(z,rx,ry) in enumerate([(1.33,.16,.13),(1.26,.205,.167),(1.15,.207,.185),(1.04,.18,.158),(.91,.17,.145),(.76,.19,.15)]):
  for i in range(n):
   t=i*math.tau/n;zz=z+(.06*math.sin(t*3)+.045*math.sin(t*7) if row==5 else .009*math.sin(t*7+row));v=f(Vector((math.cos(t)*rx,math.sin(t)*ry-.012,zz)));vs.append(v)
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(5) for i in range(n)]
 coat=mesh_obj('Base_RaggedWorkerCoat',vs,fs,mats['InfectedCloth']);assign_skin(coat,rig);uv_project(coat,3.0)
 # Sculpted uneven shoulder lesions as matte non-graphic surface crust, not open wounds.
 for k,(centre,rad) in enumerate([((-.19,.035,1.31),(.10,.085,.09)),((.12,.07,1.37),(.08,.075,.08)),((.02,.10,1.27),(.065,.055,.09))]):
  o=ellipsoid('Base_WeatheredGrowth'+str(k),f(Vector(centre)),rad,mats['GiantRidge'],amp=.13);assign_skin(o,rig);uv_project(o,3.5)
 objects=[o for o in bpy.context.scene.objects if o.type=='MESH'];animate(rig,False);return export('Hollow_Runner',rig,objects)
def make_giant():
 bpy.ops.wm.read_factory_settings(use_empty=True)
 mats={n:material(n,c,r) for n,c,r in palette}
 arm=bpy.data.armatures.new('GiantOrganicRig');rig=bpy.data.objects.new('GiantOrganicRig',arm);bpy.context.collection.objects.link(rig);active(rig);bpy.ops.object.mode_set(mode='EDIT')
 def bone(name,head,tail,parent=None):
  b=arm.edit_bones.new(name);b.head=head;b.tail=tail
  if parent:b.parent=arm.edit_bones[parent]
 bone('hips',(0,.17,1.77),(0,.18,2.13))
 bone('spine_1',(0,.18,2.13),(0,.19,2.52),'hips')
 bone('spine_2',(0,.19,2.52),(0,.12,3.02),'spine_1')
 bone('spine_3',(0,.12,3.02),(0,-.09,3.60),'spine_2')
 bone('neck',(0,-.09,3.60),(0,-.46,3.78),'spine_3')
 bone('head',(0,-.46,3.78),(0,-.55,4.18),'neck')
 for s,side in [(1,'left'),(-1,'right')]:
  shoulder=(s*.97,.02,3.37+(.10 if s<0 else 0));elbow=(s*1.24,-.11,2.57);wrist=(s*1.37,-.44,1.68)
  bone(side+'_shoulder',(s*.14,-.01,3.47),shoulder,'spine_3');bone(side+'_arm',shoulder,elbow,side+'_shoulder');bone(side+'_elbow',elbow,wrist,side+'_arm');bone(side+'_hand',wrist,(s*1.40,-.50,1.38),side+'_elbow')
  hip=(s*.38,.14,1.76); knee=(s*.56,-.07,.98);ankle=(s*.62,.12,.29);toe=(s*.63,-.30,.12)
  bone(side+'_leg',hip,knee,'hips');bone(side+'_knee',knee,ankle,side+'_leg');bone(side+'_foot',ankle,toe,side+'_knee');bone(side+'_toe_base',toe,(s*.63,-.53,.11),side+'_foot')
 bpy.ops.object.mode_set(mode='OBJECT')
 hide=mats['GiantHide'];plate=mats['GiantPlate'];ridge=mats['GiantRidge'];eye=mats['InfectedEye']
 # Union many organic volumes into one sculpt, not visible primitives. Hunched upper trunk and asymmetry.
 base=[]
 for nm,c,r in [('pelvis',(0,.15,1.86),(.64,.48,.56)),('abdomen',(0,.12,2.35),(.65,.47,.73)),('ribcage',(0,.08,3.04),(1.02,.63,.83)),('upperback',(0,.24,3.47),(.91,.70,.60)),('neck',(0,-.31,3.62),(.40,.44,.40)),('skull',(0,-.48,3.92),(.32,.43,.46)),('jaw',(0,-.68,3.69),(.28,.27,.23))]:
  base.append(ellipsoid(nm,c,r,hide,amp=.075))
 for s,side in [(1,'left'),(-1,'right')]:
  rb=1.09 if s<0 else .94
  a=Vector((s*1.02,.00,3.37+(.10 if s<0 else 0)));e=Vector((s*1.24,-.11,2.57));w=Vector((s*1.37,-.44,1.68));h=Vector((s*1.42,-.54,1.40))
  base.append(ellipsoid('deltoid',a,(.47*rb,.44*rb,.53*rb),hide,amp=.10))
  base.append(capsule('upperarm',a+Vector((0,0,.15)),e+Vector((0,0,-.15)),.43*rb,.31*rb,hide,.22,.1))
  base.append(ellipsoid('elbow',e,(.29*rb,.28*rb,.30*rb),hide,amp=.08))
  base.append(capsule('forearm',e+Vector((0,0,.10)),w+Vector((0,0,-.14)),.36*rb,.30*rb,hide,.30,.1))
  base.append(ellipsoid('hand',h,(.29*rb,.31*rb,.45*rb),hide,amp=.09))
  for j in range(3):
   c=h+Vector(((j-1)*.16,-.13,-.20));tip=c+Vector(((j-1)*.055,-.06,-.31-(.05 if j==1 else 0)))
   base.append(capsule('digit',c,tip,.10*rb,.064*rb,hide,.12,.08))
  a=Vector((s*.38,.14,1.76));k=Vector((s*.56,-.07,.98));f=Vector((s*.62,.12,.29))
  base.append(ellipsoid('thigh',a,(.44,.39,.52),hide,amp=.08))
  base.append(capsule('leg',a+Vector((0,0,.13)),k+Vector((0,0,-.11)),.37,.29,hide,.13,.08))
  base.append(ellipsoid('knee',k,(.30,.28,.29),hide,amp=.09))
  base.append(capsule('calf',k+Vector((0,0,.1)),f+Vector((0,0,-.12)),.30,.26,hide,.23,.08))
  base.append(ellipsoid('foot',(s*.63,-.16,.20),(.35,.58,.24),hide,amp=.06))
 active(base[0])
 for o in base:o.select_set(True)
 bpy.ops.object.join();sculpt=bpy.context.object;sculpt.name='Base_OrganicBody'
 rem=sculpt.modifiers.new('Continuous sculpt union','REMESH');rem.mode='VOXEL';rem.voxel_size=.045;rem.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=rem.name)
 sm=sculpt.modifiers.new('Sculpt relax','SMOOTH');sm.factor=1.05;sm.iterations=4;bpy.ops.object.modifier_apply(modifier=sm.name)
 # Economical giant topology; preserve curved silhouette.
 target=10500;tri=sum(len(p.vertices)-2 for p in sculpt.data.polygons)
 dec=sculpt.modifiers.new('Giant RTS silhouette budget','DECIMATE');dec.ratio=min(1,target/tri);dec.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=dec.name)
 for v in sculpt.data.vertices:
  x,y,z=v.co;v.co+=v.normal*(.030*noisy(v.co));v.co.z=max(.01,v.co.z)
 sculpt.data.update();set_mat(sculpt,hide);uv_project(sculpt,.62);assign_skin(sculpt,rig)
 objects=[sculpt]
 # Organic overlapping carapace lobes, shaped grooved shell rather than visible armor pieces.
 def fixed(o,bone,material):
  set_mat(o,material);assign_skin(o,rig,lambda v:{bone:1});uv_project(o,1.15);objects.append(o)
 # Rib-shaped shell ridges across upper back and asymmetrical shoulder crown.
 for j in range(5):
  z=2.90+j*.21;c=(0,.63+.08*math.sin(j*.9),z)
  p=ellipsoid('Base_DorsalCrest_'+str(j),c,(.24+.045*j,.36,.30),plate,axis=(0,.55,1),amp=.17);fixed(p,'spine_3' if j>=2 else 'spine_2',plate)
 for s,side in [(1,'left'),(-1,'right')]:
  for j in range(4):
   # visible slightly overlapping shoulder/back shields, not separate wearable armor
   cx=s*(.64+j*.11);cy=.20+.08*j;cz=3.44+.09*j+(0.13 if s<0 else 0)
   p=ellipsoid('Base_ShellShoulder_'+side+str(j),(cx,cy,cz),(.40,.43,.25),plate,axis=(s*.50,.2,1),amp=.16);fixed(p,side+'_shoulder',plate)
  for j in range(3):
   z=2.47-j*.26;x=s*(1.26+j*.035);y=.00-j*.12
   p=ellipsoid('Base_ForearmShell_'+side+str(j),(x,y,z),(.31,.29,.25),ridge,axis=(s*.2,.05,1),amp=.14);fixed(p,side+'_elbow',ridge)
  # brow and recessed small amber eye, no open wounds.
  p=capsule('Base_Brow_'+side,(s*.055,-.82,4.015),(s*.29,-.75,4.10),.075,.065,ridge,.12,.11);fixed(p,'head',ridge)
  p=ellipsoid('Base_Eye_'+side,(s*.158,-.858,3.955),(.055,.016,.017),eye,amp=.01);fixed(p,'head',eye)
 animate(rig,True);return export('Bulwark_Colossus',rig,objects)
bpy.ops.wm.read_factory_settings(use_empty=True);generate_maps()
results=[make_small(),make_giant()]
(root/'Docs/Art/TFART16/source_metrics.json').write_text(json.dumps(results,indent=2));print('TFART16_SOURCE_PASS',results)
