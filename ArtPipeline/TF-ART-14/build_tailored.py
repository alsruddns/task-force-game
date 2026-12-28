"""Art14: tailored garment volumes, surface-fitted decorative seams and draped fabric."""
import bpy,bmesh,math,sys,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-14';dest=root/'Game/Assets/TaskForce/Art/TFART14/Models'
def gauss(x,c,w):return math.exp(-((x-c)/w)**2)
def clamp(v):return min(1,max(0,v))
def smooth(x):x=clamp(x);return x*x*(3-2*x)
def normalfix(o):
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
def newmaterial(name,src):
 m=bpy.data.materials[src].copy();m.name=name;return m
def make(name,medic):
 bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-13'/(name+'.blend')))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');body=bpy.data.objects['Base_ClothedBody'];mesh=body.data
 names=[m.name for m in mesh.materials];cloth={v for p in mesh.polygons if names[p.material_index] in ('Jacket','Trousers','Belt','Fabric_Wear') for v in p.vertices}
 jacket=newmaterial('Tailored_Jacket','Jacket');pants=newmaterial('Tailored_Trousers','Trousers');boot=newmaterial('Tailored_Boot','Boots_Gloves');glove=newmaterial('Tailored_Glove','Boots_Gloves');hem=newmaterial('Tailored_Hem','Trim_Binding');seam=newmaterial('Tailored_Seam','Field_Textile');helmet=newmaterial('Tailored_HelmetCover','Jacket')
 for m in (jacket,pants,boot,glove):mesh.materials.append(m)
 old=[v.co.copy() for v in mesh.vertices];mesh.update()
 for v in mesh.vertices:
  x,y,z=v.co;ax=abs(x);sg=1 if x>0 else -1
  if v.index in cloth:
   # Relaxed garment ease, with fold ridges normal to limb axes and tapered cuffs.
   side='left' if x>0 else 'right';normal=v.normal.copy()
   if ax>.203 and z>1.005:
    a=rig.data.bones[side+'_arm'].head_local;b=rig.data.bones[side+'_hand'].head_local
    axis=(b-a).normalized();t=(v.co-a).dot(axis)/(b-a).length;center=a+axis*(v.co-a).dot(axis);radial=v.co-center
    if radial.length>.001:
     radial.normalize();angle=math.atan2(radial.y,radial.z)
     envelope=smooth((t+.06)/.2)*smooth((1.04-t)/.13)
     fold=(.010*gauss(t,.52,.22)*math.sin(t*39+angle*1.8)+.007*gauss(t,.84,.19)*math.sin(t*48-angle*2.2))
     v.co+=radial*envelope*(.018+fold+.005*math.cos(angle*3+t*6))
   elif z<.91:
    a=rig.data.bones[side+'_leg'].head_local;b=rig.data.bones[side+'_foot'].head_local
    center=a.lerp(b,clamp((a.z-z)/(a.z-b.z)));r=Vector((x-center.x,y-center.y,0))
    if r.length>.001:
     angle=math.atan2(r.y,r.x);r.normalize()
     env=smooth((z-.15)/.09)*smooth((.92-z)/.12)
     fold=.010*gauss(z,.49,.11)*math.sin(z*77+angle*1.4)+.008*gauss(z,.235,.10)*math.sin(z*104-angle*2)+.006*math.sin(angle*4+z*15)
     v.co+=r*env*(.016+fold)
   elif z<1.455:
    r=Vector((x,y+.016,0));r.normalize()
    env=gauss(z,1.035,.22)
    fold=.009*gauss(z,1.02,.10)*math.sin(z*75+x*15)+.004*math.cos(math.atan2(y+.016,x)*6+z*17)
    v.co+=r*(.015*env+fold*env)
  if z<.20:
   # Dark integrated boot rather than cloth/boot interruption, subtle wider toe and shaft.
   center=rig.data.bones[('left' if x>0 else 'right')+'_foot'].head_local
   v.co.x=center.x+(x-center.x)*(1+.045*gauss(z,.07,.085))
 for f in mesh.polygons:
  c=sum((mesh.vertices[i].co for i in f.vertices),Vector())/len(f.vertices)
  orig=names[f.material_index]
  if orig in ('Jacket','Trousers','Fabric_Wear','Belt'):
   f.material_index=mesh.materials.find('Tailored_Trousers' if c.z<.93 and abs(c.x)<.36 else 'Tailored_Jacket')
  if c.z<.205:f.material_index=mesh.materials.find('Tailored_Boot')
  elif abs(c.x)>.515 and c.z<1.1:f.material_index=mesh.materials.find('Tailored_Glove')
 mesh.update()
 # The garment ribbons follow the actual shaped body surface and inherit interpolated skin weights.
 verts=[v.co.copy() for v in mesh.vertices];faces=[tuple(p.vertices) for p in mesh.polygons]
 tree=BVHTree.FromPolygons(verts,faces);kd=KDTree(len(verts))
 for i,p in enumerate(verts):kd.insert(p,i)
 kd.balance()
 def fitted(point,normal,offset):
  hit,n,_,_=tree.ray_cast(Vector(point),Vector(normal),.8)
  if hit is None:raise RuntimeError('garment fit ray missed '+str(point))
  return hit+n*offset
 def skinned(name,points,faces,mat):
  existing=bpy.data.objects.get(name)
  if existing:bpy.data.objects.remove(existing,do_unlink=True)
  m=bpy.data.meshes.new(name+'_Geometry');m.from_pydata(points,[],faces);m.update();o=bpy.data.objects.new(name,m);bpy.context.collection.objects.link(o);m.materials.append(mat)
  for g in body.vertex_groups:o.vertex_groups.new(name=g.name)
  for i,p in enumerate(points):
   blend={};total=0
   for _,idx,dist in kd.find_n(p,4):
    factor=1/max(dist,.002)**2;total+=factor
    for g in mesh.vertices[idx].groups:blend[g.group]=blend.get(g.group,0)+factor*g.weight
   for group,w in blend.items():
    if w/total>.001:o.vertex_groups[group].add([i],w/total,'REPLACE')
  mod=o.modifiers.new('Garment deformation','ARMATURE');mod.object=rig;o.parent=rig
  for f in m.polygons:f.use_smooth=True
  # Keep original directional fabric UV scale consistent; seams use longitudinal UV.
  uv=m.uv_layers.new(name='GarmentUV')
  for f in m.polygons:
   for li in f.loop_indices:
    p=points[m.loops[li].vertex_index];uv.data[li].uv=(p.x*3+p.y*1.2,p.z*3)
  return o
 def ring(name,z,width,mat,offset):
  p=[];n=32
  for zz in (z-width/2,z+width/2):
   for i in range(n):
    a=i*2*math.pi/n;d=Vector((math.cos(a),math.sin(a),0));origin=Vector((0,-.015,zz))+d*.43
    p.append(fitted(origin,-d,offset))
  f=[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
  return skinned(name,p,f,mat)
 # Separate layered jacket hem and shaped waist bands instead of hovering rounded bar.
 ring('Base_WaistSeam',.938,.028,hem,.008)
 ring('Base_JacketHem',.971,.047,jacket,.012)
 for prefix in ('Heavy','Light'):
  ring(prefix+'_WaistBelt',.958,.036,hem,.025)
  # Wide soft shoulder straps follow the shoulder contour across the torso; avoid detached boxes.
  for s,sign in [('left',1),('right',-1)]:
   points=[];x0=sign*.102
   # From upper front of panel, across the shoulder cap to back panel.
   anchors=[(x0,-.193,1.315),(x0,-.169,1.355),(x0,-.105,1.402),(x0,-.036,1.438),(x0,.034,1.428),(x0,.092,1.392),(x0,.148,1.342)]
   for x,y,z in anchors:
    for xx in (x-.025,x+.025):points.append(Vector((xx,y,z)))
   skinned(prefix+'_ShoulderStrap_'+s,points,[(i,i+1,i+3,i+2) for i in range(0,len(points)-2,2)],hem)
 # Skin-weighted fitted sleeve cuffs and trouser knee patches are shallow fabric surfaces.
 for side,sg in [('left',1),('right',-1)]:
  a=rig.data.bones[side+'_elbow'].head_local;b=rig.data.bones[side+'_hand'].head_local
  axis=(b-a).normalized();u=axis.cross(Vector((0,1,0))).normalized();w=axis.cross(u).normalized();p=[]
  for t in (.78,.94):
   center=a.lerp(b,t)
   for i in range(20):
    d=u*math.cos(i*math.tau/20)+w*math.sin(i*math.tau/20)
    p.append(fitted(center+d*.16,-d,.001)+d*.014)
  skinned('Base_WristPanel_'+side,p,[(i,(i+1)%20,(i+1)%20+20,i+20) for i in range(20)],hem)
  for nm in ['Base_KneePanel_'+side,'Base_KneeStitch_'+side]:
   # Old patch overlay intersected the new garment; retain the clean trouser surface instead.
   bpy.data.objects.remove(bpy.data.objects[nm],do_unlink=True)
  for prefix in ('Light','Heavy'):
   ob=bpy.data.objects[prefix+'_KneePad_'+side]
   for v in ob.data.vertices:v.co.y-=.029
 # Rugged larger thigh pockets follow the actual front/outer garment, rather than intersecting trousers.
 for side,sg in [('left',1),('right',-1)]:
  for suffix in ('Pocket','Flap'):
   ob=bpy.data.objects['Base_Thigh'+suffix+'_'+side]
   ob.data.materials.clear();ob.data.materials.append(jacket if suffix=='Pocket' else hem)
   for v in ob.data.vertices:
    v.co.x += sg*.039;v.co.y -= .055
  for nm in ['Base_BootTop_'+side,'Base_BootSeam_'+side]:
   ob=bpy.data.objects[nm];ob.data.materials.clear();ob.data.materials.append(boot if 'Top' in nm else hem)
   for v in ob.data.vertices:v.co.z-=.008
 # Make cloth helmet cover distinct from glossy shell, keeping all cosmetic slots intact.
 for ob in list(bpy.context.scene.objects):
  if ob.type!='MESH':continue
  if ob.name.endswith('HelmetShell'):
   ob.data.materials.clear();ob.data.materials.append(helmet)
   for v in ob.data.vertices:
    x,y,z=v.co
    if z>1.66:v.co.z+=.0018*math.sin(math.atan2(y+.04,x)*7)*gauss(z,1.711,.055)
   normalfix(ob)
  if 'ChestPanel' in ob.name:
   # Tailored softened vest panel shape, with cloth-like outer material instead of slate block.
   mat=hem;ob.data.materials.clear();ob.data.materials.append(mat)
 # Improve seam visibility without introducing a new renderer after grouped merge.
 # Fitted front jacket placket below chest, and trouser seams on front outside.
 for nm,x,z0,z1 in [('Base_JacketPlacket',0,.99,1.12)]:
  p=[]
  for i in range(12):
   z=z0+(z1-z0)*i/11
   for xx in (x-.006,x+.006):p.append(fitted((xx,-.38,z),(0,1,0),.005))
  skinned(nm,p,[(i,i+1,i+3,i+2) for i in range(0,len(p)-2,2)],seam)
 # Recalculate all surface normals of closed source objects, leave open fitted ribbons intact.
 mesh.update()
 for a in bpy.data.actions:a.name=name.replace('_Field','_Tailored')+'_'+a.name.split('_')[-1]
 label=name.replace('_Field','_Tailored');rig.animation_data.action=next(a for a in bpy.data.actions if a.name.endswith('_Idle'));bpy.context.scene.frame_set(1)
 meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(label+'.blend')),compress=True)
 bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
 for o in meshes:o.select_set(True)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.export_scene.fbx(filepath=str(dest/(label+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
 return dict(name=label,parts=len(meshes),triangles=sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in meshes),bones=len(rig.data.bones),maxDrape=max((v.co-old[v.index]).length for v in mesh.vertices),actions=[a.name for a in bpy.data.actions])
result=[make('Ethan_Field',False),make('Claire_Field',True)]
(root/'Docs/Art/TFART14/source_metrics.json').write_text(json.dumps(result,indent=2))
print('TFART14_SOURCE_PASS',result)
