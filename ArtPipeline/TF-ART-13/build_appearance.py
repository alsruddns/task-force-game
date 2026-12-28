"""Original clothed GNM-derived appearance refinements; rig and all existing animation data untouched."""
import bpy,bmesh,sys,math,json
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-13';dest=root/'Game/Assets/TaskForce/Art/TFART13/Models'
source=root/'ArtPipeline/TF-ART-07/Rifleman_Ethan_Motion.blend'
helpers={};exec((root/'ArtPipeline/TF-ART-02/build_modular.py').read_text().split('result=[generate(')[0],helpers)
def gaussian(z,c,w):return math.exp(-((z-c)/w)**2)
def active(o):
 bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
def smallbox(n,loc,size,mat,rig,bone,rot=(0,0,0)):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=size;o.rotation_euler=rot
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 b=o.modifiers.new('Small textile border','BEVEL');b.width=min(.004,min(size)*.23);b.segments=1;bpy.ops.object.modifier_apply(modifier=b.name)
 for f in o.data.polygons:f.use_smooth=False
 o.data.materials.append(mat);helpers['skin'](o,rig,bone,'CosmeticAppearance')
 return o
def fit(o,s,shift=(0,0,0)):
 c=sum((v.co for v in o.data.vertices),Vector())/len(o.data.vertices)
 for v in o.data.vertices:
  q=v.co-c;v.co=c+Vector((q.x*s[0],q.y*s[1],q.z*s[2]))+Vector(shift)
def sculpt_cloth(o):
 cloth=set(i for i,m in enumerate(o.data.materials) if m.name in ('Jacket','Trousers','Fabric_Wear'))
 selected={vi for face in o.data.polygons if face.material_index in cloth for vi in face.vertices}
 o.data.update()
 for v in o.data.vertices:
  if v.index not in selected:continue
  x,y,z=v.co
  # Draped folds at knee, elbow, waist, cuff. Smooth small motion-safe displacement only.
  fold=(gaussian(z,.48,.10)*math.sin(z*83+x*11)+gaussian(z,.9,.12)*math.sin(z*62+x*14)+gaussian(abs(x),.34,.09)*gaussian(z,1.25,.20)*math.sin(x*78+z*19))
  v.co+=v.normal*.0039*fold
def claire_shape(o):
 # Modest proportion tailoring on the existing GNM-derived neutral base, preserving every joint and skin weight.
 # Height is a uniform model presentation transform in Unity; no gameplay stats or anatomy-specific exaggeration.
 for v in o.data.vertices:
  x,y,z=v.co
  if z>1.46:
   v.co.x=x*.952
   if z<1.65:v.co.y=-.055+(y+.055)*.97
  elif abs(x)<.33:
   narrow=.055*gaussian(z,1.28,.17)+.065*gaussian(z,.99,.12)
   broad=.027*gaussian(z,.83,.13)
   v.co.x=x*(1-narrow+broad)
   v.co.y=y*(1-.035*gaussian(z,1.14,.25))
def uv_project(o):
 uv=o.data.uv_layers.active or o.data.uv_layers.new(name='SurfaceUV')
 for p in o.data.polygons:
  a=max(range(3),key=lambda i:abs(p.normal[i]));i,j=[k for k in range(3) if k!=a]
  for li in p.loop_indices:
   q=o.data.vertices[o.data.loops[li].vertex_index].co;uv.data[li].uv=(q[i]*2.25,q[j]*2.25)
def make(name,claire):
 bpy.ops.wm.open_mainfile(filepath=str(source))
 rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
 before=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
 body=next(o for o in meshes if o.name=='Base_ClothedBody');sculpt_cloth(body)
 material=bpy.data.materials
 # Reduce toy-like round armor thickness and helmet overhang; leave underlying GNM rig unchanged.
 for o in meshes:
  nm=o.name
  if 'HelmetShell' in nm:fit(o,(1.01 if nm.startswith('Light') else .97,1.00 if nm.startswith('Light') else .96,1.00),(0,0,.004))
  elif 'HelmetBrim' in nm:fit(o,(.97,.93,.75))
  elif 'ChestPanel' in nm:fit(o,(.99,.82,.99),(0,.009,0))
  elif 'UtilityPouch' in nm:fit(o,(.93,.72,.96),(0,.011,0))
  elif 'ShoulderGuard' in nm:fit(o,(.78,.80,.79),(0,0,-.018))
  elif 'ShoulderTrim' in nm:fit(o,(.78,.75,.80),(0,.013,-.014))
  elif 'ChestStripe' in nm:fit(o,(.58,.70,.82),(0,.018,0))
  elif 'ChestRidge' in nm:fit(o,(.95,.58,.68),(0,.018,-.006))
  elif 'KneePad' in nm:fit(o,(.92,.76,.90),(0,.006,0))
  elif nm.startswith('Base_BootTop'):fit(o,(.93,.96,.80))
  elif nm.startswith('Base_BootSeam'):fit(o,(.94,.96,.72))
  elif 'WaistBelt' in nm:fit(o,(.96,.92,.73))
  elif 'WaistSeam' in nm:fit(o,(.94,.94,.72))
  elif 'ShoulderStrap' in nm:fit(o,(.90,.82,.89))
  if 'HelmetShell' in nm or 'HelmetBrim' in nm:
   bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
  if nm=='Face_Hood':
   cloth_index=next(i for i,m in enumerate(o.data.materials) if m.name=='Face_HoodCloth');cloth={vi for p in o.data.polygons if p.material_index==cloth_index for vi in p.vertices}
   for v in o.data.vertices:
    if v.index in cloth:v.co.x*=1.14;v.co.y=-.065+(v.co.y+.065)*1.09
    else:v.co.x*=1.035;v.co.y-=.004
 # Cosmetic clothing panel flaps, narrow wrist bindings, boot strap seams (existing bone groups).
 add=[]
 for side,sign in [('left',1),('right',-1)]:
  leg=rig.data.bones[side+'_leg'].head_local
  add.append(smallbox('Base_ThighPocket_'+side,(sign*.138,-.090,.716),(.096,.027,.124),material['Field_Textile'],rig,side+'_leg',rot=(0,sign*.07,0)))
  add.append(smallbox('Base_ThighFlap_'+side,(sign*.138,-.107,.755),(.103,.018,.032),material['Trim_Binding'],rig,side+'_leg'))
  add.append(smallbox('Base_WristPanel_'+side,(sign*.503,-.029,1.036),(.045,.027,.085),material['Trim_Binding'],rig,side+'_elbow'))
 for prefix in ('Light','Heavy'):
  for side,sign in [('left',1),('right',-1)]:
   add.append(smallbox(prefix+'_PouchFlap_'+side,(sign*.079,-.291,1.223),(.138,.016,.025),material['Belt'],rig,'spine_3'))
   add.append(smallbox(prefix+'_HelmetPanel_'+side,(sign*.102,-.060,1.692),(.014,.075,.030),material['Trim_Binding'],rig,'head',rot=(0,sign*.2,0)))
  add.append(smallbox(prefix+'_ChestSmallTrim',(0,-.222,1.274),(.16,.014,.034),material['Dark webbing'],rig,'spine_3'))
 # Distinct fictional medical role emblem: two simple cream/teal horizontal swatches, not any real protected emblem.
 if claire:
  accent=helpers['material']('Claire_MedicalTeal',(.095,.29,.28),.87)
  ivory=helpers['material']('Claire_MedicalIvory',(.62,.67,.58),.87)
  for prefix in ('Light','Heavy'):
   add.append(smallbox(prefix+'_MedicalPatch',(.065,-.244,1.325),(.081,.012,.040),accent,rig,'spine_3'))
   add.append(smallbox(prefix+'_MedicalMark',(.065,-.252,1.326),(.048,.006,.011),ivory,rig,'spine_3'))
  add.append(smallbox('Base_MedicalUpperSleeve_left',(.229,-.059,1.34),(.072,.012,.051),accent,rig,'left_arm'))
  add.append(smallbox('Base_MedicalSleeveStripe_left',(.229,-.068,1.34),(.043,.007,.012),ivory,rig,'left_arm'))
 meshes+=add
 for o in add:uv_project(o)
 if claire:
  for o in meshes:claire_shape(o)
 for o in meshes:o.hide_render=False;o.hide_viewport=False
 # Rename only this exported copy's existing actions for clear import labels; animation keys untouched.
 for a in bpy.data.actions:a.name=name+'_'+a.name.split('_')[-1]
 idle=next(a for a in bpy.data.actions if a.name.endswith('_Idle'));rig.animation_data.action=idle;bpy.context.scene.frame_set(1)
 bpy.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
 bpy.ops.object.select_all(action='DESELECT');rig.select_set(True)
 for o in meshes:o.select_set(True)
 bpy.context.view_layer.objects.active=rig
 bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,object_types={'ARMATURE','MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.0,path_mode='STRIP')
 return {'name':name,'meshParts':len(meshes),'beforeTriangles':before,'allTriangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes),'bones':len(rig.data.bones),'actions':[a.name for a in bpy.data.actions]}
result=[make('Ethan_Field',False),make('Claire_Field',True)]
(root/'Docs/Art/TFART13/source_metrics.json').write_text(json.dumps(result,indent=2))
print('TFART13_SOURCE_PASS',result)
