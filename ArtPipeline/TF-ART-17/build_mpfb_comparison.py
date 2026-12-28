"""Compare CC0 MakeHuman MPFB native GameEngine body/rig to original GNM pipeline.
No unverified assets. Only original project costume, locally fitted; source-only mocap unchanged.
Run Blender background with -- <repo> <official mpfb2 checkout> <local CMU skeleton directory>.
"""
import bpy,bmesh,sys,math,json,addon_utils
from pathlib import Path
from mathutils import Vector,Quaternion,Matrix
from mathutils.bvhtree import BVHTree
args=sys.argv[sys.argv.index('--')+1:]; root,mpfb,cmu=map(Path,args[:3]); claire=len(args)>3 and args[3]=='claire'; ethan20=len(args)>3 and args[3]=='ethan20'
out=root/('ArtPipeline/TF-ART-19' if claire else 'ArtPipeline/TF-ART-20' if ethan20 else 'ArtPipeline/TF-ART-17')
# Local source extension in process-specific Blender profile; do not save global preferences.
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.extension_repo_add(name="TaskForce MPFB source",use_custom_directory=True,custom_directory=str(mpfb/'src'),type='LOCAL')
repo=next(r for r in bpy.context.preferences.extensions.repos if r.name=="TaskForce MPFB source")
name="bl_ext."+repo.module+".mpfb"
mod=addon_utils.enable(name,default_set=True,persistent=False)
if mod is None:raise RuntimeError("MPFB source extension did not enable")
services=__import__(name+'.services',fromlist=['HumanService','TargetService'])
H=services.HumanService;T=services.TargetService
macro=T.get_default_macro_info_dict();macro['gender']=.13 if claire else .98 if ethan20 else .84;macro['age']=.5;macro['muscle']=.53 if claire else .70 if ethan20 else .61;macro['weight']=.38 if claire else .36;macro['proportions']=.56
body=H.create_human(mask_helpers=True,detailed_helpers=True,extra_vertex_groups=True,feet_on_ground=True,scale=.1,macro_detail_dict=macro)
if ethan20:
 # Official CC0 core morphs, moderate upper-body proportions. No ethnicity/race criteria.
 targets={'measure-shoulder-dist-incr':.37,'torso-vshape-incr':.30,'torso-muscle-pectoral-incr':.24,'torso-muscle-dorsi-incr':.24,'neck-scale-horiz-incr':.18,'neck-scale-depth-incr':.12,'l-upperarm-shoulder-muscle-incr':.18,'r-upperarm-shoulder-muscle-incr':.18}
 for n,w in targets.items():
  path=next((mpfb/'src/mpfb/data/targets').rglob(n+'.target.gz'))
  T.load_target(body,str(path),weight=w)
 bpy.context.view_layer.update()
rig=H.add_builtin_rig(body,'game_engine');rig.name='MPFB_GameEngine_Rig'
sourceBodyVerts=len(body.data.vertices);sourceBodyFaces=len(body.data.polygons);sourceBones=len(rig.data.bones)
# Append the original ART14 editable clothes and rig as sources, not as new third-party content.
with bpy.data.libraries.load(str(root/('ArtPipeline/TF-ART-14/Claire_Tailored.blend' if claire else 'ArtPipeline/TF-ART-14/Ethan_Tailored.blend')),link=False) as (src,dst):
 dst.objects=[n for n in src.objects if n.startswith(('Base_','Light_','Heavy_','Amber_','Ice_','Face_')) or n.endswith('_Rig')]
oldObjects=[o for o in dst.objects if o is not None];oldRig=next(o for o in oldObjects if o.type=='ARMATURE')
oldBody=next(o for o in oldObjects if o.name=='Base_ClothedBody');oldParts=[o for o in oldObjects if o.type=='MESH' and o!=oldBody]
mapping={'hips':'pelvis','spine_1':'spine_01','spine_2':'spine_02','spine_3':'spine_03','neck':'neck_01','head':'head'}
for a,b in [('left','l'),('right','r')]:
 for gn,mh in [('shoulder','clavicle'),('arm','upperarm'),('elbow','lowerarm'),('hand','hand'),('leg','thigh'),('knee','calf'),('foot','foot'),('toe_base','ball')]:mapping[a+'_'+gn]=mh+'_'+b
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
active(body)
# Bake phenotype, remove helpers physically. Retain only actual anatomical surface vertices and native skin weights.
if body.data.shape_keys:bpy.ops.object.shape_key_remove(all=True,apply_mix=True)
idx=body.vertex_groups['body'].index
valid={v.index for v in body.data.vertices if any(g.group==idx and g.weight>.1 for g in v.groups)}
for m in list(body.modifiers):
 if m.type=='MASK':body.modifiers.remove(m)
bm=bmesh.new();bm.from_mesh(body.data);bm.verts.ensure_lookup_table();bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index not in valid],context='VERTS');bm.to_mesh(body.data);bm.free();body.data.update()
nativeVerts=len(body.data.vertices);nativeTris=sum(len(f.vertices)-2 for f in body.data.polygons)
# Generate an opaque, fitted original cloth shell from native MPFB topology, not a nude render.
# Same palette names/textile materials as ART14; lower bulk is intentional aesthetic variant.
names=['Tailored_Jacket','Tailored_Trousers','Tailored_Glove','Tailored_Boot','Complexion']
body.data.materials.clear()
for n in names:body.data.materials.append(bpy.data.materials[n])
boneNames=set(b.name for b in rig.data.bones)
groupNames={g.index:g.name for g in body.vertex_groups}
def dom(v):
 q=[g for g in v.groups if groupNames.get(g.group) in boneNames]
 return groupNames[max(q,key=lambda g:g.weight).group] if q else 'pelvis'
dominant={v.index:dom(v) for v in body.data.vertices}
def gauss(x,c,w):return math.exp(-((x-c)/w)**2)
for f in body.data.polygons:
 c=sum((body.data.vertices[i].co for i in f.vertices),Vector())/len(f.vertices)
 groups=[dominant[i] for i in f.vertices]
 if c.z<.20:mat=3
 elif any(g.startswith(('hand_','index_','middle_','pinky_','ring_','thumb_')) for g in groups):mat=2
 elif c.z>1.46 and abs(c.x)<.15:mat=4
 elif c.z<.94:mat=1
 else:mat=0
 f.material_index=mat;f.use_smooth=True
cloth={vi for f in body.data.polygons if f.material_index in (0,1,2,3) for vi in f.vertices}
body.data.update()
for v in body.data.vertices:
 if v.index not in cloth:continue
 x,y,z=v.co;g=dominant[v.index];side='l' if x>0 else 'r'
 if g.startswith(('hand_','index_','middle_','pinky_','ring_','thumb_')):amount=.004
 elif z<.20:amount=.019
 elif z<.94:amount=.017+.004*gauss(z,.48,.11)*math.sin(z*70+x*16)
 else:amount=.014+.004*gauss(z,1.2,.18)*math.sin(z*65+x*13)
 v.co+=v.normal*amount
 # Smooth fitted, opaque trouser shell across the center of the pelvis.
 if abs(x)<.12 and .76<z<.98 and y<-.06:
  blend=gauss(x,0,.10)*gauss(z,.86,.08)
  v.co.y=v.co.y*(1-blend)+(-.13)*blend
 v.co.z=max(0,v.co.z)
body.data.update()
# Remove helper-only vertex groups; preserve complete native 53-bone deform weights.
for g in list(body.vertex_groups):
 if g.name not in boneNames:body.vertex_groups.remove(g)
# Target near-triangle count comparable with GNM's original body shell.
active(body);dec=body.modifiers.new('Comparable lightweight body topology','DECIMATE');dec.ratio=min(1,9500/nativeTris);dec.use_collapse_triangulate=True
# Decimate before armature evaluation; rest mode.
rig.data.pose_position='REST'
bpy.ops.object.modifier_apply(modifier=dec.name)
rig.data.pose_position='POSE'
body.name='Base_MpfbClothedBody'
for f in body.data.polygons:f.use_smooth=True
# Preserve UV mapping, repeat the same procedural textile tile for native shell.
uv=body.data.uv_layers.active
if uv:
 for t in uv.data:t.uv*=3.1
# Original costume remapped to corresponding native bone heads/orientations, with surface fit.
def surface(o):
 v=[x.co.copy() for x in o.data.vertices];faces=[tuple(f.vertices) for f in o.data.polygons]
 return BVHTree.FromPolygons(v,faces)
oldtree=surface(oldBody);newtree=surface(body)
def front(tree,x,z,sign):
 p,n,_,_=tree.ray_cast(Vector((x,sign*.5,z)),Vector((0,-sign,0)),1)
 return p.y if p is not None else None
# Chest/back cloth clearance computed on actual bodies (same height within ~1%).
fitFront=[];fitBack=[]
for x in (-.08,0,.08):
 for z in (1.15,1.24,1.31):
  for sign,arr in [(-1,fitFront),(1,fitBack)]:
   a=front(oldtree,x,z,sign);b=front(newtree,x,z,sign)
   if a is not None and b is not None:arr.append(b-a)
dyFront=sum(fitFront)/len(fitFront) if fitFront else 0
dyBack=sum(fitBack)/len(fitBack) if fitBack else 0
skip={'Base_WristPanel_left','Base_WristPanel_right','Base_JacketPlacket','Base_JacketHem','Base_WaistSeam'}
parts=[]
for old in oldParts:
 if old.name in skip:continue
 partName=old.name;old.name="SourceOnly_"+partName; o=bpy.data.objects.new(partName,old.data.copy());bpy.context.collection.objects.link(o)
 # Source geometry in bind coordinates; matching bone heads/directions, no roll twist on decorative parts.
 for gn,mh in mapping.items():o.vertex_groups.new(name=mh) if mh not in o.vertex_groups else None
 for v in o.data.vertices:
  source=old.data.vertices[v.index];pos=Vector();wtotal=0;ww={}
  for group in source.groups:
   gn=old.vertex_groups[group.group].name
   if gn not in mapping:continue
   mh=mapping[gn];g=oldRig.data.bones[gn];m=rig.data.bones[mh]
   q=(g.tail_local-g.head_local).normalized().rotation_difference((m.tail_local-m.head_local).normalized())
   t=m.head_local+q@(source.co-g.head_local)
   # Torso modules should remain near corresponding actual chest/back surface, avoid excessive bulk.
   if gn in ('spine_2','spine_3') and ('Chest' in partName or 'PouchFlap' in partName or 'UtilityPouch' in partName or 'BackPanel' in partName or 'Pack' in partName):
    t.y+=dyFront if source.co.y<0 else dyBack
    t.z+=.055
   pos+=t*group.weight;wtotal+=group.weight;ww[mh]=ww.get(mh,0)+group.weight
  if wtotal>0:
   v.co=pos/wtotal
   for mh,w in ww.items():o.vertex_groups[mh].add([v.index],w/wtotal,'REPLACE')
  else:
   v.co=source.co;o.vertex_groups['pelvis'].add([v.index],1,'REPLACE')
 o.parent=rig;mod=o.modifiers.new('Native GameEngine skin','ARMATURE');mod.object=rig
 parts.append(o)
# Reuse source motions through the very same retargeting algorithm and source clip boundaries.
# Map original abstract 22-joint roles to native 53-joint GameEngine rig names (fingers remain relaxed).
class AliasBones:
 def __init__(self,b):self.b=b
 def __getitem__(self,key):return self.b[mapping.get(key,key)]
 def __iter__(self):return iter(self.b)
class AliasPose:
 def __init__(self,r):self.bones=AliasBones(r.pose.bones)
class AliasRig:
 def __init__(self,r):self.r=r;self.pose=AliasPose(r)
 def __getattr__(self,n):return getattr(self.r,n)
alias=AliasRig(rig)
# Only helper definitions from the project's original retargeting recipe.
retarget=(root/'ArtPipeline/TF-ART-15B/retarget_mocap.py').read_text(encoding='utf-8-sig')
head=retarget.split("bpy.ops.wm.open_mainfile(filepath=str(root/")[0]
# Remove the CLI root/input assignment from shared definitions so this script's source paths remain intact.
head=head.replace("root=Path(sys.argv[sys.argv.index('--')+1]);src=Path(sys.argv[sys.argv.index('--')+2]);out=root/'ArtPipeline/TF-ART-15B'","")
exec(head)
rig.animation_data_create()
# Native capture uses the same frame boundaries and source rate; all 53 bones are keyed.
walk=Capture(cmu/'08_01-walk_skeleton.glb');jog=Capture(cmu/'09_01-run_skeleton.glb')
wa,wm=cycle(walk,42,103,alias,'MPFB_NaturalWalk')
ja,jm=cycle(jog,5,49,alias,'MPFB_NaturalJog')
# Original relaxed GNM idle adapted into native skeleton; ordinary idle only.
bpy.context.collection.objects.link(oldRig)
oldRig.hide_render=True
oldIdle=next(a for a in bpy.data.actions if a.name.endswith('_Idle'))
oldRig.animation_data.action=oldIdle
idle=bpy.data.actions.new('MPFB_Idle');idle.use_fake_user=True;rig.animation_data.action=idle
for i in range(241):
 bpy.context.scene.frame_set(1+i//2,subframe=(i%2)*.5)
 reset(alias)
 for gn in mapping:
  a=oldRig.pose.bones[gn];b=rig.pose.bones[mapping[gn]];orig=a.bone.matrix_local.to_quaternion();delta=a.matrix.to_quaternion()@orig.inverted()
  if gn=='hips':
   set_rotation(b,delta@b.bone.matrix_local.to_quaternion(),b.bone.head_local+(a.head-a.bone.head_local))
  elif gn in ('head','neck','spine_1','spine_2','spine_3','left_shoulder','right_shoulder'):
   set_rotation(b,delta@b.bone.matrix_local.to_quaternion())
  else:
   targetDir=(a.tail-a.head).normalized();restDir=(b.bone.tail_local-b.bone.head_local).normalized();q=restDir.rotation_difference(targetDir)@b.bone.matrix_local.to_quaternion();set_rotation(b,q)
 for b in rig.pose.bones:
  b.keyframe_insert('rotation_quaternion',frame=i+1,group=b.name);b.keyframe_insert('location',frame=i+1,group=b.name)
# Native neutral idle leg fit prevents body sinking; actual source authored comparison is retained.
bpy.data.objects.remove(oldRig,do_unlink=True)
for a in list(bpy.data.actions):
 if a not in (wa,ja,idle):bpy.data.actions.remove(a)
rig.animation_data.action=idle;bpy.context.scene.render.fps=60;bpy.context.scene.frame_set(1)
for o in parts+[body]:o.hide_render=False;o.hide_viewport=False
bpy.ops.wm.save_as_mainfile(filepath=str(out/('MPFB_Claire_Base.blend' if claire else 'MPFB_Ethan_Base.blend' if ethan20 else 'MPFB_Ethan_Comparison.blend')),compress=True)
bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
for o in parts+[body]:o.select_set(True)
bpy.context.view_layer.objects.active=rig
if not claire and not ethan20:bpy.ops.export_scene.fbx(filepath=str(root/'Game/Assets/TaskForce/Art/TFART17/Models/MPFB_Ethan_Comparison.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0,path_mode='STRIP')
metrics={'sourceTool':'MPFB 2.0.18','sourceBodyVertsIncludingHelpers':sourceBodyVerts,'sourceFacesIncludingHelpers':sourceBodyFaces,'nativeBodyVerts':nativeVerts,'nativeBodyTris':nativeTris,'reducedBodyTris':sum(len(f.vertices)-2 for f in body.data.polygons),'bones':sourceBones,'parts':len(parts)+1,'allConfigurationTris':sum(sum(len(f.vertices)-2 for f in o.data.polygons) for o in parts+[body]),'frontFitM':dyFront,'backFitM':dyBack,'walk':wm,'jog':jm}
(root/('Docs/Art/TFART19/native_base_metrics.json' if claire else 'Docs/Art/TFART20/native_base_metrics.json' if ethan20 else 'Docs/Art/TFART17/source_metrics.json')).write_text(json.dumps(metrics,indent=2));print('TFART17_SOURCE_PASS',metrics)
