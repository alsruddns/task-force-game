"""ART97 visual-only static FBX roundtrip. Named material remap is explicit; no engine import."""
import bpy,sys,json,hashlib,math
from pathlib import Path
from collections import Counter
from mathutils.kdtree import KDTree
from io_scene_fbx import parse_fbx
out=Path(sys.argv[sys.argv.index('--')+1]); src=out.parent/'art96'; source=src/'ART96_TreeVariants_Candidate.blend'
sha=lambda f:hashlib.sha256(f.read_bytes()).hexdigest()
expected=json.loads((src/'checks.json').read_text())
assert sha(source)=='68866a53fc6f54837ead5d4fafa91dbfd8f80932f7cd581b298080f07369797a'
assets={'Normal':['ART96_Normal_Bark','ART96_Normal_Leaves'],'Altered_Reduced':['ART96_Altered_Bark','ART96_Altered_Leaves']}
maps={}
def axis(f):
 root,ver=parse_fbx.parse(str(f));g=next(x for x in root.elems if x.id==b'GlobalSettings');p=next(x for x in g.elems if x.id==b'Properties70');return {'version':ver,**{x.props[0].decode():x.props[-1] for x in p.elems if x.props and x.props[0].decode() in {'UpAxis','UpAxisSign','FrontAxis','FrontAxisSign','CoordAxis','CoordAxisSign','UnitScaleFactor'}}}
def info(o):
 m=o.data;m.calc_loop_triangles();points=[o.matrix_world@v.co for v in m.vertices]; slots=[x.name for x in m.materials]
 # Compare position+UV+material corner attributes independent of vertex/face order. Use KDTree on matching material/UV layer.
 uvs={}
 for layer in m.uv_layers:
  groups={}
  for t in m.loop_triangles:
   for li in t.loops:
    v=points[m.loops[li].vertex_index];uv=layer.data[li].uv
    groups.setdefault(slots[t.material_index],[]).append((*v,*uv))
  uvs[layer.name]=groups
 return {'mesh':o.name,'vertex_count':len(points),'triangle_count':len(m.loop_triangles),'slots':slots,'triangles_by_material':dict(Counter(slots[t.material_index] for t in m.loop_triangles)), 'uv_layers':[x.name for x in m.uv_layers], 'bounds_min':[min(p[i] for p in points) for i in range(3)],'bounds_max':[max(p[i] for p in points) for i in range(3)],'origin':list(o.matrix_world.translation),'scale':list(o.scale)},points,uvs
def nearest(a,b):
 t=KDTree(len(b))
 for i,v in enumerate(b):t.insert(v,i)
 t.balance();return max(t.find(v)[2] for v in a)
def uv_error(a,b):
 # Map coordinates to nearest source position within each material. UV duplicate corners may share positions.
 err=0
 for key,groups in a.items():
  assert key in b
  for mat,arr in groups.items():
   oth=b[key][mat];assert len(arr)==len(oth)
   # sort into 1e-5 world position bins (coordinates exactly or ~1e-7 equivalent after roundtrip).
   pos=KDTree(len(oth))
   for i,v in enumerate(oth):pos.insert(v[:3],i)
   pos.balance()
   for v in arr:
    near=pos.find_range(v[:3],1e-5)
    assert near
    err=max(err,min(max(abs(v[3]-oth[i][3]),abs(v[4]-oth[i][4])) for _,i,_ in near))
 return err
records=[]
for variant,names in assets.items():
 bpy.ops.wm.open_mainfile(filepath=str(source));s=bpy.context.scene
 for c in bpy.data.collections:c.hide_viewport=False
 bpy.context.view_layer.update();bpy.ops.object.select_all(action='DESELECT')
 originals={}
 for name in names:
  o=bpy.data.objects[name];o.select_set(True);originals[name]=info(o)
  for mat in o.data.materials:
   if mat.name in maps:continue
   p=mat.node_tree.nodes['Principled BSDF'];images=[]
   for n in mat.node_tree.nodes:
    if n.type=='TEX_IMAGE':
     im=n.image;assert im.packed_file
     h=hashlib.sha256(im.packed_file.data).hexdigest();assert h==expected['packed_images'][im.name]
     images.append({'name':im.name,'sha256':h,'color_space':im.colorspace_settings.name,'alpha_mode':im.alpha_mode,'size':list(im.size)})
   maps[mat.name]={'roughness':p.inputs['Roughness'].default_value,'base_color_default_linear':list(p.inputs['Base Color'].default_value),'images':images,'alpha_connected':p.inputs['Alpha'].is_linked,'nodes':sorted(n.type for n in mat.node_tree.nodes),'manual_urp_rebind_required':True}
   for n in mat.node_tree.nodes:
    if n.type=='MIX_RGB':maps[mat.name]['tint_multiply']={'factor':n.inputs[0].default_value,'color_linear':list(n.inputs[2].default_value)}
    if n.type=='VALTORGB':maps[mat.name]['grayscale_ramp']=[{'position':e.position,'color_linear':list(e.color)} for e in n.color_ramp.elements]
    if n.type=='NORMAL_MAP':maps[mat.name]['normal_strength']=n.inputs['Strength'].default_value
 f=out/('ART97_'+variant+'_Tree.fbx')
 bpy.ops.export_scene.fbx(filepath=str(f),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,path_mode='STRIP')
 meta=axis(f);bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(f),use_anim=False);bpy.context.view_layer.update()
 assert sorted(o.name for o in bpy.context.scene.objects)==sorted(names)
 checks=[]
 for name,(before,pts,uvs) in originals.items():
  ob=bpy.data.objects[name];after,q,uv=info(ob)
  assert before['triangle_count']==after['triangle_count'] and before['triangles_by_material']==after['triangles_by_material'] and before['slots']==after['slots'] and before['uv_layers']==after['uv_layers']
  dist=max(nearest(pts,q),nearest(q,pts));ue=max(uv_error(uvs,uv),uv_error(uv,uvs));bd=max(abs(a-b) for k in ('bounds_min','bounds_max','origin') for a,b in zip(before[k],after[k]))
  assert dist<1e-5 and ue<1e-5 and bd<1e-5
  assert not ob.animation_data and ob.type=='MESH'
  checks.append({'source':before,'reimport':after,'geometry_max_nearest_error':dist,'uv_max_corner_error':ue,'bound_origin_error':bd})
 records.append({'variant':variant,'file':f.name,'sha256':sha(f),'bytes':f.stat().st_size,'fbx_axis':meta,'roundtrip_meshes':checks,'triangles':sum(x['source']['triangle_count'] for x in checks),'imported_image_references_not_validated':[(x.name,x.filepath) for x in bpy.data.images]})
manifest={'status':'OFFLINE geometry/UV/name PASS; shader alpha requires actual engine verification','source_commit':'e24918508ca4bef1c12e9060f96fc3f2d8cb6f65','original_base_commit':expected['source_commit'],'source_blend_sha256':sha(source),'export_convention':'ART89 / TFART05/06 static FBX selection MESH only, apply unit scale, -Z forward Y up, no bake animation, path STRIP','source_texture_provenance':expected['packed_images'],'assets':records,'manual_material_bindings':maps,'alpha_note':'Original leaf RGBA alpha bytes preserved separately, source alpha wired to Principled. FBX shader/alpha blend or clip settings not guaranteed. Reuse original project material texture files using SHA; do not change original assets. Verify correct alpha edges, color tint and URP normal mapping in disposable engine scene.','runtime_integration':False,'unity_validation':False}
(out/'ART97_TreeStaticManifest.json').write_text(json.dumps(manifest,indent=2));print('ART97 PASS',[(x['variant'],x['triangles']) for x in records])
