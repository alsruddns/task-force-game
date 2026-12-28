"""Original LV3 Carrier fantasy game art only. Blender background. No gameplay or actual biology."""
from pathlib import Path
import sys
root=Path(sys.argv[sys.argv.index('--')+1])
exec((root/'ArtPipeline/TF-ART-16/build_creatures.py').read_text().split('bpy.ops.wm.read_factory_settings(use_empty=True);generate_maps()')[0])
from mathutils import Matrix
out=root/'ArtPipeline/TF-ART-39';models=root/'Game/Assets/TaskForce/Art/TFART39/Models';texdir=root/'Game/Assets/TaskForce/Art/TFART39/Textures'
palette=[('Carrier39_Hide',(.175,.205,.21),.89),('Carrier39_Mantle',(.22,.265,.25),.82),('Carrier39_Fold',(.27,.23,.17),.91),('Carrier39_Eye',(.19,.21,.12),.58)]
bpy.ops.wm.read_factory_settings(use_empty=True)
# Seamless original albedo, normal and roughness mask. Shape-specific shell UV follows the flowing ridges.
N=1024;yy,xx=np.mgrid[0:N,0:N]/N
for idx,(name,c,rough) in enumerate(palette):
 rng=np.random.default_rng(3940+idx)
 broad=(np.sin(xx*math.tau*3+np.sin(yy*math.tau*2)*1.4)+.65*np.cos(yy*math.tau*4-xx*math.tau*2))/1.65
 ridge=np.exp(-np.abs(np.sin((xx*11+np.sin(yy*math.tau*2)*.13+yy*.25)*math.tau))*12)
 groove=np.exp(-np.abs(np.sin((xx*17-yy*2+np.sin(yy*math.tau*3)*.12)*math.tau))*15)
 fleck=np.sin(xx*math.tau*81+np.sin(yy*math.tau*12))*np.cos(yy*math.tau*63)
 noise=rng.normal(0,1,(N,N))
 if idx==1:h=.24*broad+.19*ridge-.16*groove+.065*fleck+.022*noise;v=.85+.19*broad+.05*ridge-.07*groove+.035*noise
 elif idx==2:h=.18*broad+.10*ridge+.04*fleck+.012*noise;v=.86+.18*broad+.13*ridge+.02*noise
 else:h=.10*broad-.045*groove+.065*fleck+.026*noise;v=.90+.08*broad-.025*groove+.035*noise
 dy,dx=np.gradient(h);normal=np.stack([-dx*3.1,-dy*3.1,np.ones_like(h)],-1);normal/=np.linalg.norm(normal,axis=-1)[...,None]
 color=np.clip(np.array(c)[None,None,:]*v[...,None],0,1)
 mask=np.zeros((N,N,4),np.float32);mask[...,1]=1;mask[...,3]=np.clip(1-rough+.045*broad+.035*ridge,.035,.35)
 def savetex(suffix,arr,linear):
  im=bpy.data.images.new(name+'_'+suffix,width=N,height=N,alpha=True)
  if linear:im.colorspace_settings.name='Non-Color'
  rgba=arr if arr.shape[-1]==4 else np.concatenate([arr,np.ones((N,N,1))],axis=-1)
  im.pixels.foreach_set(np.clip(rgba,0,1).astype(np.float32).ravel());im.filepath_raw=str(texdir/(name+'_'+suffix+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
 savetex('Albedo',color,False);savetex('Normal',normal*.5+.5,True);savetex('Mask',mask,True)
mats={n:material(n,c,r) for n,c,r in palette};hide=mats['Carrier39_Hide'];mantle=mats['Carrier39_Mantle'];fold=mats['Carrier39_Fold'];eye=mats['Carrier39_Eye']
arm=bpy.data.armatures.new('Carrier_Skeleton');rig=bpy.data.objects.new('Carrier_Rig',arm);bpy.context.collection.objects.link(rig);active(rig);bpy.ops.object.mode_set(mode='EDIT')
def bone(n,a,b,p=None):
 v=arm.edit_bones.new(n);v.head=a;v.tail=b
 if p:v.parent=arm.edit_bones[p]
bone('hips',(0,.16,1.53),(0,.12,1.92));bone('spine_1',(0,.12,1.92),(0,.03,2.45),'hips');bone('spine_2',(0,.03,2.45),(0,-.10,3.04),'spine_1');bone('head',(0,-.10,3.04),(0,-.70,3.0),'spine_2')
legs=[];arms=[]
for s,side in [(-1,'L'),(1,'R')]:
 a=(s*.50,.14,1.66);k=(s*.69,-.12,.91);h=(s*.59,.16,.26);f=(s*.59,-.20,.13)
 bone(side+'_upper',a,k,'hips');bone(side+'_lower',k,h,side+'_upper');bone(side+'_foot',h,f,side+'_lower');legs.append((side,a,k,h,f))
 a=(s*.78,-.12,2.80);k=(s*1.23,.02,1.97);h=(s*1.32,-.18,1.38);f=(s*1.28,-.22,1.06)
 bone(side+'_arm',a,k,'spine_2');bone(side+'_forearm',k,h,side+'_arm');bone(side+'_hand',h,f,side+'_forearm');arms.append((side,a,k,h,f))
bpy.ops.object.mode_set(mode='OBJECT')
# Unified original body and softly curved limbs. No human template or real-world biological structures.
parts=[]
for j,(c,r) in enumerate([((0,.12,1.72),(.73,.47,.53)),((0,.03,2.19),(.65,.48,.65)),((0,-.10,2.67),(.88,.56,.56)),((0,-.64,2.94),(.38,.43,.43)),((0,-.85,2.75),(.27,.28,.25))]):
 parts.append(ellipsoid('Core'+str(j),c,r,hide,amp=.055))
for side,a,k,h,f in legs+arms:
 isleg=(side,a,k,h,f) in legs;r=.24 if isleg else .22
 for j,(v,w,rr) in enumerate([(a,k,r),(k,h,r*.80),(h,f,r*.66)]):
  direction=(Vector(w)-Vector(v)).normalized();parts.append(capsule('Limb'+side+str(j),Vector(v)-direction*rr*.52,Vector(w)+direction*rr*.52,rr,rr*.80,hide,.22,.09))
 parts.append(ellipsoid('Pad'+side,f,(.235,.36,.13) if isleg else (.16,.20,.23),hide,amp=.11))
active(parts[0])
for o in parts:o.select_set(True)
bpy.ops.object.join();body=bpy.context.object;body.name='Base_ContinuousBody'
mod=body.modifiers.new('Original continuous fantasy body','REMESH');mod.mode='VOXEL';mod.voxel_size=.033;mod.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=mod.name)
mod=body.modifiers.new('Relax','SMOOTH');mod.factor=.82;mod.iterations=4;bpy.ops.object.modifier_apply(modifier=mod.name)
mod=body.modifiers.new('Lowpoly body','DECIMATE');mod.ratio=min(1,9500/sum(len(p.vertices)-2 for p in body.data.polygons));mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
for v in body.data.vertices:v.co+=v.normal*.014*noisy(v.co);v.co.z=max(.025,v.co.z)
body.data.update();set_mat(body,hide);uv_project(body,2.1);assign_skin(body,rig)
objects=[body]
# Sculpted asymmetrical cowl, with ridged outer folds travelling around a closed organic bell.
def shell(name,rings,mat,n=72,offset=0.0):
 vs=[];uvs=[]
 for j,(z,rx,ry,cy) in enumerate(rings):
  t=j/max(1,len(rings)-1)
  for i in range(n):
   a=i*math.tau/n;lobes=1+.07*math.sin(a*7+t*2.5+offset)+.04*math.cos(a*11-t*3)+.06*math.sin(a*3+.6);scallop=(.12*math.sin(7*a+.6)+.11*math.cos(3*a+1)+.12*math.cos(a-.38))*math.sin(math.pi*t*.82)**2
   p=Vector((math.cos(a)*rx*lobes+.16*math.sin(t*2.3),cy+math.sin(a)*ry*lobes,z+scallop+.028*math.sin(a*13+t*8)))
   # uneven directional pleats for visible surface instead of clean primitive shell
   p+=Vector((math.cos(a),math.sin(a),.2))*(.022*math.sin(a*31+t*6)+.018*noisy(p))
   vs.append(p);uvs.append((i/n,t))
 fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(rings)-1) for i in range(n)]
 fs+=[tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))]
 o=mesh_obj(name,vs,fs,mat);o.data.materials.append(fold);uv=o.data.uv_layers.new(name='MantleUV');rimStart=7*n
 for poly in o.data.polygons:
  poly.material_index=1 if rimStart<=poly.index<rimStart+2*n else 0;corners=[uvs[o.data.loops[k].vertex_index] for k in poly.loop_indices];seam=max(a for a,b in corners)-min(a for a,b in corners)>.5
  for k,(a,b) in zip(poly.loop_indices,corners):uv.data[k].uv=(a+1 if seam and a<.5 else a,b)
 assign_skin(o,rig,lambda v:{'spine_2':.8,'spine_1':.2});objects.append(o);return o
shell('Base_ContinuousMantle',[(4.24,.07,.09,.45),(4.20,.37,.31,.40),(4.05,.67,.58,.36),(3.88,.98,.80,.28),(3.67,1.21,1.0,.20),(3.42,1.38,1.13,.13),(3.20,1.38,1.07,.06),(3.02,1.32,.94,.01),(2.93,1.25,.87,.01),(2.85,1.13,.76,-.02),(2.98,.84,.59,-.05),(3.07,.57,.44,-.08)],mantle)
# Independent low-relief lower fluted collar, irregular ochre hem. Visible narrow contrasting edge.
# Distinct staggered ridges flowing down back and upper shoulders, matte panels rather than round spheres.
for s in [-1,1]:
 for j in range(4):
  z=3.66-.17*j;cy=.72+.085*j;x=s*(.40+.19*j)
  a=(x,cy,z+.22);b=(x+s*.17,cy+.23,z-.23)
  o=capsule('Base_BackFold'+str(s)+str(j),a,b,.10+.009*j,.043,mantle,.1,.16);assign_skin(o,rig,lambda v:{'spine_2':1});uv_project(o,2.4);objects.append(o)
# Small dusk-glass ovals recessed below the hood; no gore or exposed human tissue.
for s in [-1,1]:
 for j in [0,1]:
  o=ellipsoid('Base_FaceOval'+str(s)+str(j),(s*(.13+.115*j),-1.045+.077*j,2.99-.06*j),(.063-.014*j,.032,.044),eye,amp=.04);assign_skin(o,rig,lambda v:{'head':1});uv_project(o,2.1);objects.append(o)
# Ordinary slow walking visual cycle. All positions are animation poses, not physical movement logic.
def ease(t):return t*t*(3-2*t)
def aim(b,head,direction):
 rest=b.bone.matrix_local.to_quaternion();axis=b.bone.tail_local-b.bone.head_local;rot=axis.rotation_difference(direction)@rest;b.matrix=Matrix.Translation(head)@rot.to_matrix().to_4x4()
scene=bpy.context.scene;scene.render.fps=30;duration=2.0;speed=.62;stance=.66;stride=duration*speed;result={}
soleIndices={n:min(range(len(body.data.vertices)),key=lambda j:(body.data.vertices[j].co-rig.data.bones[n+'_foot'].tail_local).length_squared) for n,*rest in legs}
for idle in [True,False]:
 mode='Ambient' if idle else 'Walk';rig.animation_data_create();act=bpy.data.actions.new(mode);act.use_fake_user=True;rig.animation_data.action=act
 frames=120 if idle else 60;contacts=[];soles=[];maxerr=0;clamp=0
 for f in range(1,frames+2):
  t=(f-1)/frames;phase=t*math.tau;scene.frame_set(f)
  for b in rig.pose.bones:b.rotation_mode='QUATERNION';b.matrix_basis=Matrix.Identity(4)
  hips=rig.pose.bones['hips'];bpy.context.view_layer.update();world=hips.matrix.copy();world.translation+=Vector(((.018 if idle else .064)*math.sin(phase),0,-.068+(.013 if idle else .024)*math.cos(phase*2)));hips.matrix=world
  for name,amp in [('spine_1',.032),('spine_2',.043),('head',.025)]:
   b=rig.pose.bones[name];b.rotation_quaternion=Quaternion((0,1,0),amp*math.sin(phase+.7))
  for i,(name,*_) in enumerate(arms):
   wave=math.sin(phase+i*math.pi);rig.pose.bones[name+'_arm'].rotation_quaternion=Quaternion((1,0,0),wave*(.035 if idle else .15));rig.pose.bones[name+'_forearm'].rotation_quaternion=Quaternion((1,0,0),.055+(.035 if idle else .07)*wave)
  bpy.context.view_layer.update()
  for i,(name,*_) in enumerate(legs):
   upper=rig.pose.bones[name+'_upper'];lower=rig.pose.bones[name+'_lower'];foot=rig.pose.bones[name+'_foot'];u=upper.head.copy();oldA=upper.bone.head_local;oldK=upper.bone.tail_local;ft=foot.bone.tail_local.copy();span=foot.bone.tail_local-foot.bone.head_local
   p=(t+i*.5)%1
   if idle:travel=up=0
   elif p<stance:travel=stride*(p-stance*.5);up=0
   else:w=(p-stance)/(1-stance);travel=stride*stance*(.5-ease(w));up=.145*math.sin(math.pi*w)**2
   tip=ft+Vector((0,travel,up));ank=tip-span;d=ank-u;dist=d.length;axis=d.normalized();la=upper.bone.length;lb=lower.bone.length;dist2=max(abs(la-lb)+.0005,min(la+lb-.0005,dist));clamp=max(clamp,abs(dist-dist2));ank=u+axis*dist2
   bend=(oldK-oldA)-axis*(oldK-oldA).dot(axis);bend.normalize();along=(la*la+dist2*dist2-lb*lb)/(2*dist2);knee=u+axis*along+bend*math.sqrt(max(0,la*la-along*along))
   aim(upper,u,knee-u);bpy.context.view_layer.update();aim(lower,knee,ank-knee);bpy.context.view_layer.update();aim(foot,ank,span);bpy.context.view_layer.update();maxerr=max(maxerr,(foot.tail-tip).length)
  for b in rig.pose.bones:b.keyframe_insert('location',frame=f,group=b.name);b.keyframe_insert('rotation_quaternion',frame=f,group=b.name)
  if not idle:
   bpy.context.view_layer.update();dg=bpy.context.evaluated_depsgraph_get();ob=body.evaluated_get(dg);me=ob.to_mesh()
   for i,(name,*_) in enumerate(legs):
    p=(t+i*.5)%1
    if .08<p<stance-.08:
     tip=rig.pose.bones[name+'_foot'].tail.copy();tip.y-=speed*(f-1)/30;contacts.append((name,f,tip));v=me.vertices[soleIndices[name]].co.copy();v.y-=speed*(f-1)/30;soles.append((name,f,v))
   ob.to_mesh_clear()
 def drift(rows):
  values=[]
  for name,*_ in legs:
   start=None;prev=-999
   for n,f,v in rows:
    if n!=name:continue
    if f!=prev+1:start=v.copy()
    values.append((v-start).length);prev=f
  return max(values) if values else 0
 result[mode]={'maxTargetErrorM':maxerr,'maxReachClampM':clamp,'contactTipDriftM':drift(contacts),'nearestSoleDriftM':drift(soles)}
rig.animation_data.action=bpy.data.actions['Ambient'];scene.frame_set(1)
metrics=export('Carrier39',rig,objects);metrics.update({'catalogId':'carrier','grade':3,'cycleSeconds':duration,'visualDiagnosticSpeedMps':speed,'motion':result,'textureResolution':N})
(root/'Docs/Art/TFART39/source_metrics.json').write_text(json.dumps(metrics,indent=2))
print('TFART39_SOURCE_PASS',metrics,flush=True)
