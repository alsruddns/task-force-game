import bpy,hashlib,sys,json
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;c=json.loads((d/'checks.json').read_text());o=bpy.data.objects['ART91_WeatheringCardBatch_Candidate'];o.data.calc_loop_triangles()
assert len(o.data.loop_triangles)==24 and len(o.data.vertices)==48 and len(o.data.polygons)==12 and len(o.data.materials)==1
assert len(o.data.uv_layers)==1 and len(o.data.uv_layers[0].data)==48
assert len(bpy.data.collections['ART91 optional weathering decals'].objects)==1
assert list(o.location)==[0,0,0] and not o.animation_data and not o.rigid_body
matches={}
for n,sha in c['packed_images'].items():
 im=bpy.data.images[n];assert im.packed_file
 h=hashlib.sha256(im.packed_file.data).hexdigest();assert h==sha
 matches[n]=h
assert len(bpy.data.images)==5 and s.cycles.device=='CPU' and s.render.threads==2
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','mesh_count':1,'cards':12,'triangles':24,'packed_verified_sha256':matches,'external_missing_images':0,'fallback_collection_isolated':True,'no_physics':True,'no_runtime_integration':True},indent=2));print('ART91 REOPEN PASS')
