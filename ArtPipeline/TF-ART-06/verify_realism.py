import bpy,sys,json
from pathlib import Path
r=Path(sys.argv[sys.argv.index('--')+1]);docs=r/'Docs/Art/TFART06'
bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(r/'ArtPipeline/TF-ART-06/Map01_Realism.fbx'))
ms=[o for o in bpy.context.scene.objects if o.type=='MESH'];tri=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in ms)
m=json.loads((docs/'metrics.json').read_text())
assert len(ms)==m['modules'] and tri==m['triangles'] and all(o.data.uv_layers for o in ms),(len(ms),tri)
leaves=[o for o in ms if o.name.endswith('_Leaves')]
assert len(leaves)==m['original_tree_count'] and all(o.data.materials[0].name=='Real_LeafCard' for o in leaves)
res={'modules':len(ms),'triangles':tri,'tree_leaf_meshes':len(leaves),'leaf_triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in leaves)}
(docs/'fbx_roundtrip.json').write_text(json.dumps(res,indent=2));print('TFART06_FBX_PASS',res)
