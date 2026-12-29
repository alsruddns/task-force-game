import bpy,sys,json,hashlib,struct
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;o=bpy.data.objects['TF_ART95_Crow_VisualMotionCandidate'];rig=bpy.data.objects['ART95_Crow_VisualRig'];c=json.loads((d/'checks.json').read_text())
assert set(b.name for b in rig.data.bones)==set(c['bones']);o.data.calc_loop_triangles();assert len(o.data.loop_triangles)==c['triangles'] and len(o.data.vertices)==c['vertices'] and len(o.data.materials)==3
h=hashlib.sha256()
for v in o.data.vertices:h.update(struct.pack('<3f',*v.co))
for p in o.data.polygons:h.update(struct.pack('<i',len(p.vertices)));h.update(struct.pack('<'+'i'*len(p.vertices),*p.vertices))
assert h.hexdigest()==c['geometry_sha256'];assert len(bpy.data.images)==0
assert [m.type for m in o.modifiers]==['ARMATURE'] and o.modifiers[0].object==rig
assert max(abs(sum(g.weight for g in v.groups)-1) for v in o.data.vertices)<1e-6
def pts(f):
 s.frame_set(f);q=o.evaluated_get(bpy.context.evaluated_depsgraph_get());m=q.to_mesh();v=[q.matrix_world@x.co for x in m.vertices];q.to_mesh_clear();return v
neutral=[o.matrix_world@v.co for v in o.data.vertices];start=pts(1);end=pts(25)
neutral_err=max((a-b).length for a,b in zip(neutral,start));seam=max((a-b).length for a,b in zip(start,end))
assert neutral_err<1e-5 and seam<1e-6
samples=[]
for f in (1,7,13,19,25):
 x=pts(f);samples.append({'frame':f,'min_z':min(v.z for v in x),'max_z':max(v.z for v in x),'max_displacement':max((a-b).length for a,b in zip(start,x))})
assert min(x['min_z'] for x in samples)>0.01 and max(x['max_displacement'] for x in samples)>.25
assert list(rig.location)==[0,0,0] and list(rig.rotation_euler)==[0,0,0]
assert s.cycles.device=='CPU' and s.render.threads==2 and s.render.fps==24
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','geometry_sha256':h.hexdigest(),'neutral_max_vertex_error':neutral_err,'loop_seam_max_vertex_error':seam,'samples':samples,'image_dependencies':0,'unity_integration':False},indent=2));print('ART95 REOPEN PASS')
