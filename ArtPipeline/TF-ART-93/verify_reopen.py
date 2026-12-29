import bpy,bmesh,sys,json,hashlib,struct
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;c=json.loads((d/'reduced_checks.json').read_text());o=bpy.data.objects[c['asset']]
o.data.calc_loop_triangles()
assert len(o.data.loop_triangles)==c['triangles'] and len(o.data.vertices)==c['vertices'] and len(o.data.materials)==c['material_slots']
assert len(bpy.data.collections['ART93 reduced fantasy bird'].objects)==1
assert all(abs(a-b)<1e-6 for a,b in zip(o.dimensions,c['dimensions_art_units'])) and all(abs(v)<1e-6 for v in o.location) and all(abs(v-1)<1e-6 for v in o.scale)
assert abs(min(v.co.z for v in o.data.vertices)-c['geometry_min_z'])<1e-6 and len(bpy.data.images)==0 and not o.animation_data
h=hashlib.sha256()
for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+('i'*len(p.vertices)),*p.vertices))
assert h.hexdigest()==c['geometry_sha256']
bm=bmesh.new();bm.from_mesh(o.data);bm.verts.ensure_lookup_table();boundary=sum(e.is_boundary for e in bm.edges);nonmanifold=sum(not e.is_manifold for e in bm.edges)
seen=set();components=0;signed_volumes=[]
for v in bm.verts:
 if v.index in seen:continue
 components+=1;stack=[v];seen.add(v.index);group=[]
 while stack:
  u=stack.pop();group.append(u)
  for e in u.link_edges:
   w=e.other_vert(u)
   if w.index not in seen:seen.add(w.index);stack.append(w)
 faces=set(f for v in group for f in v.link_faces);volume=0
 for f in faces:
  vs=[x.co for x in f.verts]
  for i in range(1,len(vs)-1):volume+=vs[0].dot(vs[i].cross(vs[i+1]))/6
 signed_volumes.append(volume)
bm.free()
assert boundary==0 and nonmanifold==0 and all(v>0 for v in signed_volumes), (boundary,nonmanifold,signed_volumes)
assert s.cycles.device=='CPU' and s.render.threads==2
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','mesh_count':1,'geometry_sha256':h.hexdigest(),'closed_mesh_components':components,'boundary_edges':boundary,'non_manifold_edges':nonmanifold,'positive_signed_volume_components':len(signed_volumes),'separate_intersecting_visual_shells_not_union':True,'geometry_min_z':min(v.co.z for v in o.data.vertices),'external_textures':0,'no_rig_or_animation':True},indent=2))
print('ART93 REOPEN PASS',components,boundary,nonmanifold)
