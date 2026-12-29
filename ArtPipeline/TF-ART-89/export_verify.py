"""Offline static game-art FBX handoff only. Uses established TFART05/06 export convention."""
import bpy,sys,json,hashlib,math
from pathlib import Path
from collections import Counter
from mathutils.kdtree import KDTree
from io_scene_fbx import parse_fbx
args=sys.argv[sys.argv.index('--')+1:];out=Path(args[0]);sources=[Path(args[1]),Path(args[2])]
assets=[
 ('TF_ART86_MedicalKit_Candidate',0),
 ('TF_ART86_SharedSupplyChest_Candidate',0),
 ('TF_ART86_FieldRestStation_Candidate',0),
 ('TF_ART87_AreaLamp_Candidate',1),
 ('TF_ART87_CampfireVisual_Candidate',1),
 ('TF_ART87_FieldAidStation_Candidate',1)
]
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
def coords(o):return [o.matrix_world @ v.co for v in o.data.vertices]
def props(o):
 o.data.calc_loop_triangles();points=coords(o);materials=[m.name for m in o.data.materials]
 c=Counter(materials[t.material_index] for t in o.data.loop_triangles)
 return {'object_name':o.name,'vertices':len(points),'triangles':len(o.data.loop_triangles),'slots':materials,'triangles_by_material':dict(sorted(c.items())),'bounds_min':[min(v[i] for v in points) for i in range(3)],'bounds_max':[max(v[i] for v in points) for i in range(3)],'origin':list(o.matrix_world.translation),'local_scale':list(o.scale),'image_dependencies':sorted({n.image.name for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes if n.type=='TEX_IMAGE' and n.image}), 'animated':bool(o.animation_data)}
def material_info(o):
 result=[]
 for m in o.data.materials:
  p=m.node_tree.nodes.get('Principled BSDF') if m.use_nodes else None
  result.append({'name':m.name,'base_color_linear':list(p.inputs['Base Color'].default_value) if p else list(m.diffuse_color),'roughness':p.inputs['Roughness'].default_value if p else None,'metallic':p.inputs['Metallic'].default_value if p else None,'emission_color_linear':list(p.inputs['Emission Color'].default_value) if p else None,'emission_strength':p.inputs['Emission Strength'].default_value if p else None})
 return result
def maxdist(a,b):
 tree=KDTree(len(b))
 for i,v in enumerate(b):tree.insert(v,i)
 tree.balance();return max(tree.find(v)[2] for v in a)
def axis_settings(path):
 root,version=parse_fbx.parse(str(path));g=next(c for c in root.elems if c.id==b'GlobalSettings');p=next(c for c in g.elems if c.id==b'Properties70')
 keys={'UpAxis','UpAxisSign','FrontAxis','FrontAxisSign','CoordAxis','CoordAxisSign','UnitScaleFactor','OriginalUnitScaleFactor'}
 found={c.props[0].decode():c.props[-1] for c in p.elems if c.props and c.props[0].decode() in keys}
 return {'version':version,'global_settings':found}
records=[]
for name,i in assets:
 bpy.ops.wm.open_mainfile(filepath=str(sources[i]));s=bpy.context.scene;o=bpy.data.objects[name]
 for c in o.users_collection:c.hide_viewport=False;c.hide_render=False
 bpy.context.view_layer.update();bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
 original=props(o);origcoords=coords(o);mp=material_info(o)
 assert not original['animated'] and not original['image_dependencies']
 f=out/(name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP')
 axis=axis_settings(f)
 bpy.ops.wm.read_factory_settings(use_empty=True)
 bpy.ops.import_scene.fbx(filepath=str(f),use_anim=False)
 objects=list(bpy.context.scene.objects);assert len(objects)==1 and objects[0].type=='MESH'
 q=objects[0];bpy.context.view_layer.update();after=props(q);newcoords=coords(q)
 d=max(maxdist(origcoords,newcoords),maxdist(newcoords,origcoords))
 err=max(abs(a-b) for what in ('bounds_min','bounds_max','origin') for a,b in zip(original[what],after[what]))
 assert original['object_name']==after['object_name']
 assert original['triangles']==after['triangles'] and original['triangles_by_material']==after['triangles_by_material']
 assert set(original['slots'])==set(after['slots'])
 assert d<1e-5 and err<1e-5
 assert len(after['image_dependencies'])==0 and not after['animated'] and len(bpy.data.images)==0
 record={'stable_art_candidate_id':name,'source_file':sources[i].name,'source_sha256':sha(sources[i]),'fbx_file':f.name,'fbx_sha256':sha(f),'fbx_bytes':f.stat().st_size,'source':original,'reimport':after,'matched_material_slot_order':original['slots']==after['slots'],'source_materials_for_manual_urp_binding':mp,'geometry_bidirectional_max_nearest_distance_art_units':d,'max_bounds_or_origin_error_art_units':err,'fbx_axis_metadata':axis,'reimport_object_types':[v.type for v in objects],'status':'PASS'}
 records.append(record);print(name,'PASS',original['triangles'],after['triangles'],d,err,axis,flush=True)
manifest={'status':'OFFLINE FBX ROUNDTRIP PASS','scope':'Original ART86/87 static meshes, visual-only. No runtime IDs assigned or Unity import tested. ART88 animation excluded.','blender_version':bpy.app.version_string,'export_convention':'TFART05/build_environment.py and TFART06/build_realism.py: selection only, MESH only, unit scale true, -Z forward / Y up, no baked animations, path strip','suggested_later_unity_import_check':'TFART05 TfArt05Import.cs and Map01_Vignette.fbx.meta: None animation, importAnimation false, readable for QA, no cameras/lights, material standard/manual named binding, globalScale1, file scale/units on, compression Off; verify actual Unity bounds and material mapping in disposable scene before integration.','coordinate_scope':'Blender reimport world XYZ matches source Z-up, FBX metadata Y-up; exact engine conversion untested.','assets':records,'total_triangles':sum(r['source']['triangles'] for r in records),'total_meshes':len(records),'total_external_images':0,'unity_validation':False}
(out/'ART89_StaticSupportManifest.json').write_text(json.dumps(manifest,indent=2));print('ART89 ALL SIX PASS')
