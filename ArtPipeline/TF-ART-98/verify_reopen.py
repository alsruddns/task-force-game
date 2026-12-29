"""Reopen independent visual montage and check asset counts and embedded bytes."""
import bpy,sys,json,hashlib
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);m=json.loads((d/'checks.json').read_text());s=bpy.context.scene
objs=[o for o in s.objects if o.type=='MESH' and not o.hide_render]
for o in objs:o.data.calc_loop_triangles()
rec={'meshes':len(objs),'triangles':sum(len(o.data.loop_triangles) for o in objs),'material_slots':sum(len(o.data.materials) for o in objs),'unique_materials':len({m.name for o in objs for m in o.data.materials if m})}
assert rec==m['scene_counts']
for k,h in m['packed_images'].items():
 i=bpy.data.images[k];assert i.packed_file and hashlib.sha256(i.packed_file.data).hexdigest()==h
assert not any(o.type=='ARMATURE' for o in s.objects)
assert s.cycles.device=='CPU' and s.render.threads==2
assert len([o for o in s.objects if o.name.startswith('ART96_')])==4
assert len([o for o in s.objects if o.name.startswith('TF_ART86_') or o.name.startswith('TF_ART87_')])==6
assert bpy.data.objects.get('ART98_Standing_Claire') and not bpy.data.objects.get('ART98_Standing_Ethan')
print('ART98 REOPEN PASS',rec,'packed',len(m['packed_images']))
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','scene_counts':rec,'packed_images_verified':len(m['packed_images']),'actual_map':False,'unity_validation':False},indent=2))
