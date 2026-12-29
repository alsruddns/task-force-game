import bpy,sys,json
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene
c=json.loads((out/'checks.json').read_text());obj=[]
for rec in c['assets']:
 o=bpy.data.objects[rec['object']];assert o.type=='MESH'
 o.data.calc_loop_triangles()
 assert len(o.data.loop_triangles)==rec['triangles']
 assert list(o.location)==[0,0,0] and all(abs(v-1)<.000001 for v in o.scale)
 assert all(abs(x-y)<.000001 for x,y in zip(o.dimensions,rec['dimensions_art_units']))
 assert all(not m.node_tree or not any(n.type=='TEX_IMAGE' for n in m.node_tree.nodes) for m in o.data.materials)
 obj.append({'name':o.name,'triangles':len(o.data.loop_triangles),'material_slots':len(o.data.materials),'origin':list(o.location)})
assert len(obj)==3 and s.cycles.device=='CPU' and s.render.threads==2 and len(bpy.data.images)==0
(out/'reopen_checks.json').write_text(json.dumps({'status':'PASS','assets':obj,'source_external_images':0,'cpu_threads':2},indent=2));print('ART86 REOPEN PASS',obj)
