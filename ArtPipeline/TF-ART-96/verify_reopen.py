import bpy,sys,json,hashlib
from pathlib import Path
from mathutils import Vector
from mathutils.kdtree import KDTree
d=Path(sys.argv[sys.argv.index('--')+1]);c=json.loads((d/'checks.json').read_text());s=bpy.context.scene
for n,v in c['packed_images'].items():
 im=bpy.data.images[n];assert im.packed_file and hashlib.sha256(im.packed_file.data).hexdigest()==v
assert len(bpy.data.images)==3
def points(o):return [o.matrix_world@v.co for v in o.data.vertices]
def count(col):
 objs=[o for o in bpy.data.collections[col].objects if o.type=='MESH'];p=[v for o in objs for v in points(o)]
 for o in objs:o.data.calc_loop_triangles()
 return {'meshes':len(objs),'vertices':sum(len(o.data.vertices) for o in objs),'triangles':sum(len(o.data.loop_triangles) for o in objs),'material_slots':sum(len(o.data.materials) for o in objs),'bounds_min':[min(v[i] for v in p) for i in range(3)],'bounds_max':[max(v[i] for v in p) for i in range(3)]}
normal=count('ART96 Normal tree candidate');altered=count('ART96 Fictional altered tree candidate')
for key,rec in [('normal',normal),('infected',altered)]:
 for k,val in rec.items():assert val==c[key][k] or (isinstance(val,list) and max(abs(a-b) for a,b in zip(val,c[key][k]))<1e-6)
assert abs(normal['bounds_min'][2])<1e-6 and abs(altered['bounds_min'][2])<1e-6
nb=bpy.data.objects['ART96_Normal_Bark'];ib=bpy.data.objects['ART96_Altered_Bark'];ls=bpy.data.objects['ART96_Normal_Leaves'];assert max((a-b).length for a,b in zip(points(nb),points(ib)))<1e-7
saved=[points(nb),points(ls)]
g=bpy.data.objects['ART96_FictionalSurfaceMotifs'];g.data.calc_loop_triangles();assert altered['triangles']-len(g.data.loop_triangles)==c['fallback']['triangles']
assert s.cycles.device=='CPU' and s.render.threads==2
# Independently re-read the original portable FBX, compare normalized geometry.
p=d/'base_assets/Map01_Realism.fbx';assert hashlib.sha256(p.read_bytes()).hexdigest()==c['source_files'][p.name]
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p),use_anim=False);pivot=Vector(c['source_pivot_world'])
err=[]
for name,actual in zip(c['portable_source_objects'],saved):
 q=bpy.data.objects[name];exp=[q.matrix_world@v.co-pivot for v in q.data.vertices];assert len(exp)==len(actual)
 error=max((a-b).length for a,b in zip(exp,actual));assert error<1e-5;err.append(error)
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','normal':normal,'infected':altered,'normal_source_ordered_vertex_errors':err,'normal_altered_bark_geometry_equal':True,'packed_exact_sha256':c['packed_images'],'fallback_triangles':c['fallback']['triangles'],'runtime_integration':False},indent=2));print('ART96 REOPEN PASS',err)
