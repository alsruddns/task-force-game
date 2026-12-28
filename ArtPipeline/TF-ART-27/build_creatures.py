"""Original fictional animal/creature art. Blender background only; no gameplay."""
from pathlib import Path
import sys
root=Path(sys.argv[sys.argv.index('--')+1])
# Shared original art helpers (no upstream asset needed).
source=(root/'ArtPipeline/TF-ART-16/build_creatures.py').read_text()
exec(source.split('bpy.ops.wm.read_factory_settings(use_empty=True);generate_maps()')[0])
out=root/'ArtPipeline/TF-ART-27';models=root/'Game/Assets/TaskForce/Art/TFART27/Models';texdir=root/'Game/Assets/TaskForce/Art/TFART27/Textures'
palette=[('HoundHide',(.105,.145,.13),.87),('HoundRidge',(.20,.24,.19),.92),('HiveHide',(.145,.145,.13),.89),('HivePlate',(.23,.22,.16),.93),('CreatureEye',(.15,.19,.11),.6)]
def rigged(name,giant):
 bpy.ops.wm.read_factory_settings(use_empty=True)
 mats={n:material(n,c,r) for n,c,r in palette}
 hide=mats['HiveHide' if giant else 'HoundHide'];ridge=mats['HivePlate' if giant else 'HoundRidge'];eye=mats['CreatureEye']
 arm=bpy.data.armatures.new(name+'_Skeleton');rig=bpy.data.objects.new(name+'_Rig',arm);bpy.context.collection.objects.link(rig);active(rig);bpy.ops.object.mode_set(mode='EDIT')
 def bone(n,a,b,p=None):
  v=arm.edit_bones.new(n);v.head=a;v.tail=b
  if p:v.parent=arm.edit_bones[p]
 # Blender front is -Y. Giant has six arched legs and a broad rounded abdomen.
 z=2.70 if giant else .91
 bone('hips',(0,.43 if giant else .43,z),(0,0,z))
 bone('spine_1',(0,0,z),(0,-.55 if giant else -.42,z+.12),'hips')
 bone('spine_2',(0,-.55 if giant else -.42,z+.12),(0,-1.0 if giant else -.65,z+.26),'spine_1')
 bone('head',(0,-1.0 if giant else -.65,z+.26),(0,-1.78 if giant else -1.06,z+.22),'spine_2')
 bone('tail',(0,1.1 if giant else .61,z),(0,1.78 if giant else 1.05,z-.07),'hips')
 legsets=[]
 for s,side in [(-1,'L'),(1,'R')]:
  for i,y in enumerate([-.99,.02,1.05] if giant else [-.45,.48]):
   if giant:
    a=(s*.92,y,z-.18);k=(s*(1.7+(.18 if i==1 else 0)),y-.07,2.02);h=(s*2.02,y+.18,.75);f=(s*2.22,y-.16,.16)
   else:
    a=(s*.26,y,.86);k=(s*.30,y+(.25 if i else -.09),.52);h=(s*.28,y+(.08 if i else .08),.20);f=(s*.28,y-.16,.09)
   nm=side+str(i);bone(nm+'_upper',a,k,'spine_1' if i==0 else 'hips');bone(nm+'_lower',k,h,nm+'_upper');bone(nm+'_foot',h,f,nm+'_lower')
   legsets.append((nm,a,k,h,f))
 bpy.ops.object.mode_set(mode='OBJECT')
 objs=[]
 if giant: centres=[((0,.43,2.72),(1.20,1.75,1.0)),((0,-.63,2.63),(1.18,.88,.82)),((0,-1.3,2.81),(.71,.78,.60)),((0,-1.8,2.66),(.48,.64,.37)),((0,1.45,2.60),(.70,.92,.68))]
 else: centres=[((0,.26,.92),(.32,.66,.31)),((0,-.38,.99),(.37,.46,.39)),((0,-.73,1.10),(.23,.34,.25)),((0,-1.01,1.12),(.23,.28,.24)),((0,-1.27,.99),(.16,.28,.125)),((0,.77,.87),(.17,.40,.14))]
 for j,(c,r) in enumerate(centres):objs.append(ellipsoid('core'+str(j),c,r,hide,amp=.055))
 for nm,a,k,h,f in legsets:
  r=.35 if giant else .15
  for j,(v,w,rr) in enumerate([(a,k,r),(k,h,r*.72),(h,f,r*.45)]):
   d=(Vector(w)-Vector(v)).normalized();objs.append(capsule(nm+str(j),Vector(v)-d*rr*.60,Vector(w)+d*rr*.60,rr,rr*.76,hide,.15,.08))
  objs.append(ellipsoid(nm+'foot',f,(r*.65,r*.94,r*.40),hide))
 active(objs[0])
 for o in objs:o.select_set(True)
 bpy.ops.object.join();body=bpy.context.object;body.name='Base_ContinuousBody'
 mod=body.modifiers.new('Unified original sculpt','REMESH');mod.mode='VOXEL';mod.voxel_size=.055 if giant else .021;mod.use_smooth_shade=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 mod=body.modifiers.new('Relax surface','SMOOTH');mod.factor=1;mod.iterations=4;bpy.ops.object.modifier_apply(modifier=mod.name)
 mod=body.modifiers.new('Game surface budget','DECIMATE');mod.ratio=min(1,(10500 if giant else 6500)/sum(len(p.vertices)-2 for p in body.data.polygons));mod.use_collapse_triangulate=True;bpy.ops.object.modifier_apply(modifier=mod.name)
 for v in body.data.vertices:v.co+=v.normal*(.023 if giant else .010)*noisy(v.co);v.co.z=max(.025,v.co.z)
 body.data.update();set_mat(body,hide);uv_project(body,1.1 if giant else 2.6);assign_skin(body,rig)
 objects=[body]
 def add(o,b):assign_skin(o,rig,lambda v:{b:1});uv_project(o,1.4 if giant else 3.5);objects.append(o)
 if giant:
  # asymmetrical organic lobes arranged on the abdominal shell, not identical spheres.
  for s in [-1,1]:
   for i in range(4):
    y=-.05+i*.47;add(ellipsoid('Base_AbdominalLobe',(s*(.50+.035*i),y,3.42+.12*math.sin(i)),(.61,.43+.04*i,.40),ridge,axis=(s*.35,.13,1),amp=.13),'hips')
  for j in range(5):add(ellipsoid('Base_DorsalKeel',(0,-.92+j*.43,3.43+.07*j),(.30,.38,.36),ridge,axis=(0,.45,1),amp=.13),'spine_1' if j<3 else 'hips')
 else:
  for i in range(5):add(ellipsoid('Base_RaisedRidge',(0,-.44+i*.23,1.24-.02*i),(.16,.19,.12),ridge,axis=(0,.30,1),amp=.10),'spine_1' if i<3 else 'hips')
  for s in [-1,1]:
   add(capsule('Base_Ear',(s*.18,-.83,1.24),(s*.26,-.69,1.54),.105,.015,hide,.10,.07),'head')
 if not giant:
  add(ellipsoid('Base_Nose',(0,-1.51,1.01),(.101,.065,.07),ridge,amp=.02),'head')
  add(ellipsoid('Base_LowerJaw',(0,-1.23,.88),(.138,.22,.081),ridge,amp=.025),'head')
 for s in [-1,1]:
  for j in range(2 if giant else 1):
   c=(s*(.39 if giant else .20),(-1.98 if giant else -1.10)+j*.20,(2.87 if giant else 1.17)+j*.11)
   add(ellipsoid('Base_Eye',c,(.105,.05,.062) if giant else (.043,.029,.026),eye,amp=.02),'head')
 bpy.context.scene.render.fps=30
 for mode in ['Ambient','Walk']:
  rig.animation_data_create();act=bpy.data.actions.new(mode);act.use_fake_user=True;rig.animation_data.action=act
  frames=120 if mode=='Ambient' else 48
  for f in range(1,frames+2,2):
   t=(f-1)/frames*math.tau
   for b in rig.pose.bones:
    b.rotation_mode='XYZ';b.rotation_euler=(0,0,0);b.location=(0,0,0);n=b.name
    if n=='hips':b.location.z=(.018 if giant else .012)*math.cos(t*2)
    elif n=='spine_1':b.rotation_euler.z=.025*math.sin(t)
    elif n=='head':b.rotation_euler.x=.035*math.sin(t)
    elif n=='tail':b.rotation_euler.y=.07*math.sin(t)
    elif n[0] in 'LR' and n[1].isdigit():
     s=1 if n.startswith('L') else -1;i=int(n[1]);p=t+i*math.pi+(0 if s==1 else math.pi)
     if mode=='Walk':
      if n.endswith('_upper'):b.rotation_euler.x=.16*math.sin(p)
      elif n.endswith('_lower'):b.rotation_euler.x=.14*max(0,math.sin(p))
      elif n.endswith('_foot'):b.rotation_euler.x=-.12*math.sin(p)
     else:b.rotation_euler.z=.014*math.sin(p)
    b.keyframe_insert('rotation_euler',frame=f,group=n);b.keyframe_insert('location',frame=f,group=n)
 rig.animation_data.action=bpy.data.actions['Ambient'];return export(name,rig,objects)
bpy.ops.wm.read_factory_settings(use_empty=True);generate_maps()
for name,col,rough in palette:
 for suffix in ['Albedo','Normal']:
  path=texdir/(name+'_'+suffix+'.png');im=bpy.data.images.load(str(path));arr=np.array(im.pixels[:],dtype=np.float32).reshape(-1,4);t=np.array(col if suffix=='Albedo' else [.5,.5,1.0]);arr[:,:3]=t+(arr[:,:3]-t)*(.32 if suffix=='Albedo' else .20);im.pixels.foreach_set(arr.ravel());im.filepath_raw=str(path);im.save();bpy.data.images.remove(im)
results=[rigged('Mutant_Hound',False),rigged('Hive_Mother',True)]
(root/'Docs/Art/TFART27/source_metrics.json').write_text(json.dumps(results,indent=2));print('TFART27_SOURCE_PASS',results)
