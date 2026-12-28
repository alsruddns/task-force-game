"""TF-ART-18 original fitted wardrobe from ART17 native body and unchanged mocap.
Blender background: -- <repo>.  No external source assets needed.
"""
import bpy,bmesh,sys,math,json
from pathlib import Path
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
args=sys.argv[sys.argv.index('--')+1:];root=Path(args[0]);claire=len(args)>1 and args[1]=='claire'; ethan20=len(args)>1 and args[1]=='ethan20'
bpy.ops.wm.open_mainfile(filepath=str(root/('ArtPipeline/TF-ART-19/MPFB_Claire_Base.blend' if claire else 'ArtPipeline/TF-ART-20/MPFB_Ethan_Base.blend' if ethan20 else 'ArtPipeline/TF-ART-17/MPFB_Ethan_Comparison.blend')))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
body=bpy.data.objects['Base_MpfbClothedBody'];mesh=body.data;h=rig.data.bones['neck_01'].head_local.z/1.4597168 if claire or ethan20 else 1.0
names={g.index:g.name for g in body.vertex_groups}
def dom(v):
 return names[max(v.groups,key=lambda g:g.weight).group] if len(v.groups) else 'pelvis'
def gauss(x,c,w):return math.exp(-((x-c)/w)**2)
def smooth(x):x=max(0,min(1,x));return x*x*(3-2*x)
def normals(o):
 bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
rig.data.pose_position='REST'
mesh.update()
# Fitted cloth ease over a lean neutral body: preserve the narrow hips, add soft sleeve and trouser drape.
for v in mesh.vertices:
 x,y,z0=v.co;z=z0/h;g=dom(v);side='l' if x>0 else 'r'
 if g.startswith(('hand_','index_','middle_','pinky_','ring_','thumb_')):
  v.co+=v.normal*.003
 elif g.startswith(('upperarm_','lowerarm_')):
  a=rig.data.bones[g].head_local;b=rig.data.bones[g].tail_local
  axis=(b-a).normalized();t=(v.co-a).dot(axis)/(b-a).length
  rad=v.co-(a+axis*(v.co-a).dot(axis))
  if rad.length>.001:
   rad.normalize();ang=math.atan2(rad.z,rad.y)
   envelope=smooth((t+.10)/.19)*smooth((1.16-t)/.19)
   v.co+=rad*envelope*(.015+.007*math.sin(t*16+ang*2)+.003*math.cos(ang*3))
 elif g.startswith(('thigh_','calf_')) and .205<z<.85:
  a=rig.data.bones[g].head_local;b=rig.data.bones[g].tail_local
  center=a.lerp(b,max(0,min(1,(a.z-z0)/(a.z-b.z))))
  rad=Vector((x-center.x,y-center.y,0))
  if rad.length>.001:
   rad.normalize();ang=math.atan2(rad.y,rad.x)
   env=smooth((z-.20)/.10)*smooth((.86-z)/.15)
   fold=.010*gauss(z,.48,.12)*math.sin(z*62+ang*1.2)+.006*gauss(z,.29,.08)*math.cos(z*88-ang)
   v.co+=rad*env*(.012+fold)
 elif g.startswith(('spine','pelvis','clavicle')) and .94<z<1.43:
  rad=Vector((x,y-.012,0))
  if rad.length>.001:
   rad.normalize()
   v.co+=rad*(.010+.007*gauss(z,.997,.10)*math.cos(z*66+x*19))
mesh.update()
# Remove anatomical feet entirely below shaft height, instead of painting exposed toes as shoes.
bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<.195*h],context='VERTS');bm.to_mesh(mesh);bm.free();mesh.update()
for o in list(bpy.context.scene.objects):
 if o.name.startswith(('Base_BootTop_','Base_BootSeam_','Base_Collar','Base_ThighFlap','Base_ThighPocket')):
  bpy.data.objects.remove(o,do_unlink=True)
verts=[v.co.copy() for v in mesh.vertices];faces=[tuple(p.vertices) for p in mesh.polygons]
tree=BVHTree.FromPolygons(verts,faces);kd=KDTree(len(verts))
for i,v in enumerate(verts):kd.insert(v,i)
kd.balance()
def fit(p,d,offset=.004,length=.6):
 h,n,_,_=tree.ray_cast(p,d,length)
 if h is None:return p+d*.08
 return h+n*offset
mat={m.name:m for m in bpy.data.materials}
def skinned(n,p,f,materials,ids=None,weight=None):
 m=bpy.data.meshes.new(n+'_Geometry');m.from_pydata(p,[],f);m.update()
 o=bpy.data.objects.new(n,m);bpy.context.collection.objects.link(o);o.parent=rig
 for material in materials:m.materials.append(mat[material])
 for g in body.vertex_groups:o.vertex_groups.new(name=g.name)
 for i,v in enumerate(p):
  weights={}
  if weight:weights=weight(v)
  else:
   for _,idx,dist in kd.find_n(v,4):
    factor=1/max(.002,dist)**2
    for gg in mesh.vertices[idx].groups:
     key=body.vertex_groups[gg.group].name;weights[key]=weights.get(key,0)+factor*gg.weight
  total=sum(weights.values())
  for key,w in weights.items():
   if w/total>.001:o.vertex_groups[key].add([i],w/total,'REPLACE')
 mo=o.modifiers.new('Native wardrobe skin','ARMATURE');mo.object=rig
 for i,face in enumerate(m.polygons):face.use_smooth=True;face.material_index=ids[i] if ids else 0
 uv=m.uv_layers.new(name='GarmentUV')
 for poly in m.polygons:
  for li in poly.loop_indices:
   v=p[m.loops[li].vertex_index];uv.data[li].uv=(v.x*3+v.y*1.2,v.z*3)
 normals(o)
 return o
# Genuine closed footwear last: rounded rectangle toe, wide outsole, heel, tapered ankle and cuff.
# Foot and ball blend at forefoot; calf blend at shaft keeps trousers tucked on walking and jogging.
def boot(side):
 s=1 if side=='l' else -1
 n=28;xc=rig.data.bones['foot_'+side].head_local.x if claire or ethan20 else s*.192; yoff=(rig.data.bones['foot_'+side].head_local.y+.0174456) if claire or ethan20 else 0
 # z, center-y, half-width, front depth, back depth. Outer sole remains at original ground.
 rings=[(0,-.080,.073,.163,.152),(.014,-.080,.075,.163,.152),(.030,-.080,.073,.158,.150),(.061,-.064,.069,.142,.132),(.095,-.034,.062,.088,.098),(.126,-.010,.058,.064,.072),(.175,-.006,.059,.052,.065),(.225,-.004,.061,.051,.063),(.245,-.004,.062,.051,.063),(.252,-.004,.057,.047,.058)]
 if claire or ethan20:rings[-3:]=[(.225,-.004,.065,.064,.065),(.265,-.004,.067,.060,.065),(.279,-.004,.064,.056,.061)]
 p=[]
 for j,(z,cy,w,fr,bk) in enumerate(rings):
  for i in range(n):
   a=i*math.tau/n;cx=math.cos(a);sy=math.sin(a)
   # Rounded toe box, not individually sculpted digits.
   exp=.72 if j<5 else 1.0
   xx=xc+math.copysign(abs(cx)**exp,cx)*w*h
   yy=yoff+h*(cy+math.copysign(abs(sy)**exp,sy)*(fr if sy<0 else bk))
   if (claire or ethan20) and j>=4:
    a=rig.data.bones['calf_'+side].head_local;b=rig.data.bones['calf_'+side].tail_local
    cc=b.lerp(a,max(0,min(1,(z*h-b.z)/(a.z-b.z))));blend=smooth((z-.09)/.10)
    xx+=(cc.x-xc)*blend;yy+=(cc.y-yoff-h*cy)*blend
   # Heel is narrower than forefoot.
   if j<5 and sy>0:xx=xc+(xx-xc)*(1-.15*sy)
   p.append(Vector((xx,yy,z*h)))
 f=[];ids=[]
 for j in range(len(rings)-1):
  for i in range(n):
   f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
   ids.append(1 if j<2 or j==8 else 0)
 f.extend([tuple(reversed(range(n))),tuple(range((len(rings)-1)*n,len(rings)*n))]);ids.extend([1,0])
 def weights(v):
  calf=smooth((v.z/h-.085)/.11)
  ball=smooth((-.095-(v.y-yoff)/h)/.065)*(1-calf)
  return {'foot_'+side:max(0,1-calf-ball),'calf_'+side:calf,'ball_'+side:ball}
 return skinned('Base_FittedBoot_'+side,p,f,['Tailored_Boot','Tailored_Hem'],ids,weights)
for side in ('l','r'):boot(side)
# Close fitting jacket hem, high collar and broad cuffs use underlying native surface and continuous weights.
def torso_ring(name,rows,material):
 n=36;p=[]
 for z,offset in rows:
  for i in range(n):
   a=i*math.tau/n;d=Vector((math.cos(a),math.sin(a),0));origin=Vector((0,.005,z*h))+d*.38
   p.append(fit(origin,-d,offset))
 f=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(rows)-1) for i in range(n)]
 return skinned(name,p,f,[material])
torso_ring('Base_FittedJacketHem',[(.955,.006),(.967,.012),(.991,.012),(1.004,.004)],'Tailored_Jacket')
torso_ring('Base_HighCollar',[(1.398,.009),(1.424,.016),(1.452,.018),(1.476,.009)],'Tailored_Hem')
for side in ('l','r'):
 a=rig.data.bones['lowerarm_'+side].head_local;b=rig.data.bones['lowerarm_'+side].tail_local
 axis=(b-a).normalized();u=axis.cross(Vector((0,1,0))).normalized();w=axis.cross(u).normalized()
 p=[];n=24
 for t,offset in [(0.78,.004),(.81,.010),(.96,.010),(1.00,.004)]:
  c=a.lerp(b,t)
  for i in range(n):
   d=u*math.cos(i*math.tau/n)+w*math.sin(i*math.tau/n);p.append(fit(c+d*.14,-d,offset,.22))
 f=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(3) for i in range(n)]
 skinned('Base_FittedCuff_'+side,p,f,['Tailored_Hem'])
# Absorb pockets into the outer trouser silhouette: fitted panels following actual leg surface.
for s,side in [(1,'l'),(-1,'r')]:
 p=[];n=7
 for z in [.655,.690,.735,.767]:
  for j in range(n):
   x=s*(.085+j*.014)*h;p.append(fit(Vector((x,-.35,z*h)),Vector((0,1,0)),.009+.009*math.sin(math.pi*j/(n-1))))
 f=[(r*n+i,r*n+i+1,(r+1)*n+i+1,(r+1)*n+i) for r in range(3) for i in range(n-1)]
 skinned('Base_FittedCargo_'+side,p,f,['Tailored_Trousers'])
 # flap as a distinct fabric edge but no extraneous protruding large plates
 pp=[v+Vector((0,-.006,0)) for v in p[-2*n:]]
 ff=[(i,i+1,i+1+n,i+n) for i in range(n-1)]
 skinned('Base_FittedCargoFlap_'+side,pp,ff,['Tailored_Hem'])
rig.data.pose_position='POSE';bpy.context.scene.frame_set(1)
parts=[o for o in bpy.context.scene.objects if o.type=='MESH']
bpy.ops.wm.save_as_mainfile(filepath=str(root/('ArtPipeline/TF-ART-19/MPFB_Claire_Fitted.blend' if claire else 'ArtPipeline/TF-ART-20/MPFB_Ethan_Fitted.blend' if ethan20 else 'ArtPipeline/TF-ART-18/MPFB_Ethan_Fitted.blend')),compress=True)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in parts:o.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.fbx(filepath=str(root/('Game/Assets/TaskForce/Art/TFART19/Models/MPFB_Claire_Comparison.fbx' if claire else 'Game/Assets/TaskForce/Art/TFART20/Models/MPFB_Ethan_Comparison.fbx' if ethan20 else 'Game/Assets/TaskForce/Art/TFART18/Models/MPFB_Ethan_Comparison.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
metrics={'nativeBones':len(rig.data.bones),'trianglesAll':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts),'bootPairTriangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in parts if o.name.startswith('Base_FittedBoot')),'meshParts':len(parts),'originalActions':[a.name for a in bpy.data.actions],'baseGarmentTriangles':sum(len(p.vertices)-2 for p in body.data.polygons)}
(root/('Docs/Art/TFART19/source_metrics.json' if claire else 'Docs/Art/TFART20/source_metrics.json' if ethan20 else 'Docs/Art/TFART18/source_metrics.json')).write_text(json.dumps(metrics,indent=2));print('TFART18_SOURCE_PASS',metrics)
