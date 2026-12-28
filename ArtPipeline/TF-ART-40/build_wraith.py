"""Original LV3 fantasy flying-experiment visual. Pure DCC sculpture and artistic ambient movement."""
from pathlib import Path
import sys
root=Path(sys.argv[sys.argv.index('--')+1])
exec((root/'ArtPipeline/TF-ART-16/build_creatures.py').read_text().split('bpy.ops.wm.read_factory_settings(use_empty=True);generate_maps()')[0])
from mathutils import Matrix
out=root/'ArtPipeline/TF-ART-40';models=root/'Game/Assets/TaskForce/Art/TFART40/Models';texdir=root/'Game/Assets/TaskForce/Art/TFART40/Textures'
palette=[('Wraith40_Hide',(.16,.19,.21),.86),('Wraith40_Veil',(.205,.25,.27),.82),('Wraith40_Edge',(.26,.235,.175),.88),('Wraith40_Face',(.14,.19,.21),.66)]
bpy.ops.wm.read_factory_settings(use_empty=True)
N=1024;yy,xx=np.mgrid[0:N,0:N]/N
# Original PBR-compatible maps. Not a real biological material: abstract weathered fantasy surfaces.
for idx,(name,c,rough) in enumerate(palette):
 rng=np.random.default_rng(4040+idx);noise=rng.normal(0,1,(N,N))
 broad=(np.sin(xx*math.tau*3+np.sin(yy*math.tau*2)*1.1)+.62*np.cos(yy*math.tau*4-xx*math.tau*2))/1.62
 curl=np.exp(-np.abs(np.sin((yy*12+xx*2+np.sin(xx*math.tau*2)*.23)*math.tau))*14)
 fleck=np.sin(xx*math.tau*83+np.sin(yy*math.tau*8))*np.cos(yy*math.tau*71)
 if idx==1:h=.17*broad-.24*curl+.04*fleck+.015*noise;v=.94+.17*broad-.16*curl+.035*noise
 elif idx==2:h=.16*broad+.11*curl+.047*fleck+.017*noise;v=.91+.18*broad+.07*curl+.03*noise
 else:h=.07*broad-.035*curl+.06*fleck+.025*noise;v=.93+.075*broad-.025*curl+.03*noise
 dy,dx=np.gradient(h);normal=np.stack([-dx*3.4,-dy*3.4,np.ones_like(h)],-1);normal/=np.linalg.norm(normal,axis=-1)[...,None]
 color=np.clip(np.array(c)[None,None,:]*v[...,None],0,1)
 # Body/veil hues have subtle non-periodic looking swathes, not a rendered graphic effect.
 if idx==1:
  q=(.5+.5*np.sin(xx*math.tau*2+yy*math.tau*.5+np.sin(yy*math.tau*3)*.5))
  color*=np.stack([.86+.12*q,.94+.07*q,1.02-.13*q],axis=-1)
 mask=np.zeros((N,N,4),np.float32);mask[...,1]=1;mask[...,3]=np.clip(1-rough+.045*broad+.03*curl,.035,.35)
 def save(suffix,arr,linear):
  im=bpy.data.images.new(name+'_'+suffix,width=N,height=N,alpha=True)
  if linear:im.colorspace_settings.name='Non-Color'
  rgba=arr if arr.shape[-1]==4 else np.concatenate([arr,np.ones((N,N,1))],axis=-1)
  im.pixels.foreach_set(np.clip(rgba,0,1).astype(np.float32).ravel());im.filepath_raw=str(texdir/(name+'_'+suffix+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
 save('Albedo',color,False);save('Normal',normal*.5+.5,True);save('Mask',mask,True)
mats={n:material(n,c,r) for n,c,r in palette};hide=mats['Wraith40_Hide'];veil=mats['Wraith40_Veil'];edge=mats['Wraith40_Edge'];face=mats['Wraith40_Face']
arm=bpy.data.armatures.new('Wraith_Skeleton');rig=bpy.data.objects.new('Wraith_Rig',arm);bpy.context.collection.objects.link(rig);active(rig);bpy.ops.object.mode_set(mode='EDIT')
def bone(n,a,b,p=None):
 v=arm.edit_bones.new(n);v.head=a;v.tail=b
 if p:v.parent=arm.edit_bones[p]
bone('hips',(0,.5,2.73),(0,-.05,2.77));bone('spine',(0,-.05,2.77),(0,-.68,2.78),'hips');bone('head',(0,-.68,2.78),(0,-1.35,2.64),'spine')
for s,side in [(-1,'L'),(1,'R')]:
 pts=[(s*.42,-.18,2.79),(s*1.15,-.27,2.88),(s*1.90,-.44,2.98),(s*2.72,-.70,3.12),(s*3.57,-1.02,3.33)]
 for j in range(4):bone(side+'_wing'+str(j),pts[j],pts[j+1],'spine' if j==0 else side+'_wing'+str(j-1))
 pts=[(s*.24,.62,2.67),(s*.37,1.35,2.60),(s*.53,2.13,2.44),(s*.68,3.0,2.40)]
 for j in range(3):bone(side+'_tail'+str(j),pts[j],pts[j+1],'hips' if j==0 else side+'_tail'+str(j-1))
bpy.ops.object.mode_set(mode='OBJECT')
objs=[];parts=[]
for j,(c,r) in enumerate([((0,.23,2.72),(.65,1.02,.44)),((0,-.38,2.73),(.61,.72,.46)),((0,-.85,2.70),(.42,.54,.31)),((0,-1.23,2.62),(.26,.39,.19)),((0,.97,2.66),(.42,.46,.28))]):
 parts.append(ellipsoid('Core'+str(j),c,r,hide,amp=.055))
active(parts[0]);[o.select_set(True) for o in parts];bpy.ops.object.join();body=bpy.context.object;body.name='Base_UnifiedFantasyBody'
mod=body.modifiers.new('Continuous sculpt','REMESH');mod.mode='VOXEL';mod.voxel_size=.023;mod.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=mod.name)
mod=body.modifiers.new('Relax','SMOOTH');mod.factor=.85;mod.iterations=5;bpy.ops.object.modifier_apply(modifier=mod.name)
mod=body.modifiers.new('Scene asset budget','DECIMATE');mod.ratio=min(1,4800/sum(len(p.vertices)-2 for p in body.data.polygons));mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
for v in body.data.vertices:v.co+=v.normal*.012*noisy(v.co)
body.data.update();set_mat(body,hide);uv_project(body,2.2)
def bodyWeight(v):
 a=smooth((-v.y-.22)/.65);b=smooth((-v.y-.72)/.55)
 return {'hips':1-a,'spine':a*(1-b),'head':a*b}
assign_skin(body,rig,bodyWeight);objs.append(body)
# Closed soft veil shapes: original scalloped crescent silhouette, explicit thickness and ridges.
def wing(s,side):
 rows=28;cols=25;vs=[];uvs=[]
 for layer in range(2):
  for j in range(rows+1):
   t=j/rows
   lead=-1.00-.85*t-.11*math.sin(t*math.pi)
   trail=1.18-1.56*t+.22*math.sin(t*math.pi)
   width=(trail-lead)*(.09+.91*(1-t)**.54)
   for i in range(cols+1):
    u=i/cols
    scallop=.18*math.sin(t*math.tau*3.2+.7)*t*(u**5)
    x=s*(.42+3.16*t+.055*math.sin(math.pi*u)*math.sin(math.pi*t))
    y=(lead+trail)*.5+(u-.5)*width+scallop
    # Sculpted pleats and rounded edges; not a physics or aerodynamic surface.
    z=2.78+.45*t+.16*math.sin(math.pi*u)*(1-.5*t)-.20*u
    z+=.055*math.sin(math.pi*u)*math.sin(t*math.pi*7+u*3)+.032*math.sin(u*math.pi*9+t*2)*(math.sin(math.pi*t)**.6)
    thick=.032+.090*(1-t)*math.sin(math.pi*u)**.45
    z+=thick*.5*(1 if layer==0 else -1)
    vs.append(Vector((x,y,z)));uvs.append((t,u))
 n=(rows+1)*(cols+1);step=cols+1;fs=[]
 for layer in range(2):
  off=layer*n
  for j in range(rows):
   for i in range(cols):
    a=off+j*step+i;quad=(a,a+1,a+1+step,a+step);fs.append(quad if layer==0 else quad[::-1])
 # edge stitching connects surfaces
 for j in range(rows):
  for i in [0,cols]:
   a=j*step+i;fs.append((a,a+step,a+step+n,a+n))
 for i in range(cols):
  for j in [0,rows]:
   a=j*step+i;fs.append((a,a+1,a+1+n,a+n))
 o=mesh_obj('Base_'+side+'_Veil',vs,fs,veil);o.data.materials.append(edge);uv=o.data.uv_layers.new(name='VeilSurface')
 for poly in o.data.polygons:
  ps=[uvs[o.data.loops[li].vertex_index] for li in poly.loop_indices];mean=sum(v for u,v in ps)/len(ps)
  poly.material_index=1 if mean<.041 or mean>.975 else 0
  for li,coord in zip(poly.loop_indices,ps):uv.data[li].uv=coord
 def weights(v):
  t=max(0,min(.999,(abs(v.x)-.42)/3.16));q=t*4-.5;i=max(0,min(3,math.floor(q)));j=min(3,i+1);f=smooth(max(0,min(1,q-i)))
  if q<0:return {'spine':1-smooth(t/.12),side+'_wing0':smooth(t/.12)}
  if i==j:return {side+'_wing'+str(i):1}
  return {side+'_wing'+str(i):1-f,side+'_wing'+str(j):f}
 assign_skin(o,rig,weights);objs.append(o)
for s,side in [(-1,'L'),(1,'R')]:wing(s,side)
# Curved twin fantasy ribbons below the rear, each visually animated by its own three bones.
def tail(s,side):
 rows=25;cols=10;vs=[];uvs=[];fs=[]
 for layer in range(2):
  for j in range(rows+1):
   t=j/rows;cy=.63+2.46*t;cx=s*(.24+.44*t+.18*math.sin(t*math.pi));cz=2.67-.24*t+.13*math.sin(t*math.pi*2)
   width=(.43*(1-t)**.63+.025)
   for i in range(cols+1):
    u=i/cols;v=Vector((cx+(u-.5)*width,cy+.095*math.sin(math.pi*u)*math.sin(math.pi*t),cz+.07*math.sin(math.pi*u)+.018*math.sin(t*17+u*8)+(.018 if layer==0 else -.018)))
    vs.append(v);uvs.append((t,u))
 n=(rows+1)*(cols+1);step=cols+1
 for layer in range(2):
  for j in range(rows):
   for i in range(cols):
    a=layer*n+j*step+i;q=(a,a+1,a+1+step,a+step);fs.append(q if layer==0 else q[::-1])
 for j in range(rows):
  for i in [0,cols]:
   a=j*step+i;fs.append((a,a+step,a+step+n,a+n))
 for i in range(cols):
  for j in [0,rows]:
   a=j*step+i;fs.append((a,a+1,a+1+n,a+n))
 o=mesh_obj('Base_'+side+'_Ribbon',vs,fs,veil);o.data.materials.append(edge);uv=o.data.uv_layers.new(name='RibbonUV')
 for poly in o.data.polygons:
  pairs=[uvs[o.data.loops[k].vertex_index] for k in poly.loop_indices];poly.material_index=1 if sum(v for u,v in pairs)/len(pairs)<.15 or sum(v for u,v in pairs)/len(pairs)>.85 else 0
  for k,coord in zip(poly.loop_indices,pairs):uv.data[k].uv=coord
 def weights(v):
  t=max(0,min(.999,(v.y-.63)/2.46));q=t*3-.5;i=max(0,min(2,math.floor(q)));j=min(2,i+1);f=smooth(max(0,min(1,q-i)))
  if i==j:return {side+'_tail'+str(i):1}
  return {side+'_tail'+str(i):1-f,side+'_tail'+str(j):f}
 assign_skin(o,rig,weights);objs.append(o)
for s,side in [(-1,'L'),(1,'R')]:tail(s,side)
# Contiguous dorsal relief pieces and tiny front reflective ovals. Decorative, not actual anatomy.
# Continuous original low-profile dorsal crest with irregular fluted ridges, replacing separate repeated lumps.
vs=[];fs=[];rings=36;n=20
for j in range(rings+1):
 t=j/rings;y=-.48+1.32*t
 width=.18*(math.sin(math.pi*t)**.57)+.012
 height=.045+(.16+.035*math.sin(t*math.pi*5+.5))*math.sin(math.pi*t)**.60;surface=[v.co.z for v in body.data.vertices if abs(v.co.y-y)<.09 and abs(v.co.x)<.17];base=(max(surface) if surface else 3.12)-.052
 for i in range(n):
  a=i*math.tau/n;x=math.cos(a)*width*(1+.07*math.sin(5*a+t*8))+.032*math.sin(t*8)
  z=base+math.sin(a)*height+.009*noisy(Vector((x,y,3.1)))
  vs.append(Vector((x,y,z)))
for j in range(rings):
 for i in range(n):fs.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
fs.extend([tuple(reversed(range(n))),tuple(range(rings*n,(rings+1)*n))])
o=mesh_obj('Base_ContinuousDorsalRelief',vs,fs,edge);uv_project(o,2.6);assign_skin(o,rig,bodyWeight);objs.append(o)
for s in [-1,1]:
 for j in [0,1]:
  o=ellipsoid('Base_FaceMark'+str(s)+str(j),(s*(.14+.085*j),-1.49+.13*j,2.69+.04*j),(.062-.014*j,.04,.035),face,amp=.04);uv_project(o,2.0);assign_skin(o,rig,lambda v:{'head':1});objs.append(o)
# Artistic undulation with slight phase lag across fabric-like spans. Independent of game flight/physics.
scene=bpy.context.scene;scene.render.fps=30
metrics={}
for mode in ['Ambient','Glide']:
 idle=mode=='Ambient';frames=120 if idle else 60;rig.animation_data_create();act=bpy.data.actions.new(mode);act.use_fake_user=True;rig.animation_data.action=act;tips=[]
 for f in range(1,frames+2):
  t=(f-1)/frames;phase=t*math.tau;scene.frame_set(f)
  for b in rig.pose.bones:b.rotation_mode='QUATERNION';b.matrix_basis=Matrix.Identity(4)
  rootBone=rig.pose.bones['hips'];bpy.context.view_layer.update();m=rootBone.matrix.copy();m.translation+=Vector((.018*math.sin(phase),0,(.065 if idle else .14)*math.cos(phase)));rootBone.matrix=m
  rig.pose.bones['spine'].rotation_quaternion=Quaternion((1,0,0),.028*math.sin(phase+.2));rig.pose.bones['head'].rotation_quaternion=Quaternion((1,0,0),.048*math.sin(phase+.7))
  for s,side in [(-1,'L'),(1,'R')]:
   for j in range(4):
    a=(.07 if idle else .17)*math.sin(phase-j*.48+s*.05)*(1+j*.16)
    # Local artist rotation: x-span in rest bone points, the y/z waves flex naturally without a motion controller.
    b=rig.pose.bones[side+'_wing'+str(j)];b.rotation_quaternion=Quaternion((1,0,0),a*s)@Quaternion((0,1,0),.033*math.sin(phase-j*.55))
   for j in range(3):
    b=rig.pose.bones[side+'_tail'+str(j)];b.rotation_quaternion=Quaternion((1,0,0),(.07 if idle else .13)*math.sin(phase-j*.84+s*.5))@Quaternion((0,0,1),(.08 if idle else .14)*math.sin(phase-j*.62+s*.7))
  bpy.context.view_layer.update()
  tips.append([list(rig.pose.bones[x+'_wing3'].tail) for x in ['L','R']])
  for b in rig.pose.bones:b.keyframe_insert('location',frame=f,group=b.name);b.keyframe_insert('rotation_quaternion',frame=f,group=b.name)
 arr=np.array(tips);metrics[mode]={'seconds':frames/30,'loopTipDelta':float(np.max(np.abs(arr[-1]-arr[0]))),'maxTipExcursion':float(np.max(np.linalg.norm(arr-arr[0],axis=-1)))}
rig.animation_data.action=bpy.data.actions['Ambient'];scene.frame_set(1);result=export('Wraith40',rig,objs);result.update({'catalogId':'flying-experiment','grade':3,'textureResolution':N,'motion':metrics,'sourceWingSpan':max(v.co.x for o in objs for v in o.data.vertices)-min(v.co.x for o in objs for v in o.data.vertices)})
(root/'Docs/Art/TFART40/source_metrics.json').write_text(json.dumps(result,indent=2));print('TFART40_SOURCE_PASS',result,flush=True)
