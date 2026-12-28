"""Verify modular scene FBX and original hood skin independently of Blender source."""
import bpy, sys, json, numpy as np
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-05';docs=root/'Docs/Art/TFART05'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Map01_Vignette.fbx'))
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
metrics=json.loads((docs/'metrics.json').read_text())
assert len(meshes)==metrics['modules'],(len(meshes),metrics['modules'])
assert all(o.data.uv_layers for o in meshes)
triangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
assert abs(triangles-metrics['triangles'])<10
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(out/'Rifleman_Ethan_Hood.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');hood=next(o for o in bpy.context.scene.objects if o.name=='Face_Hood')
assert len(rig.data.bones)==22
idx=hood.vertex_groups['head'].index
assert all(any(g.group==idx and g.weight>.999 for g in v.groups) for v in hood.data.vertices)
motion={}
for n in ['Idle','Walk','Hit']:
    a=next(a for a in bpy.data.actions if a.name.endswith('_'+n));rig.animation_data.action=a
    def sample(ratio):
        lo,hi=a.frame_range;bpy.context.scene.frame_set(round(lo+(hi-lo)*ratio));bpy.context.view_layer.update()
        e=hood.evaluated_get(bpy.context.evaluated_depsgraph_get());me=e.to_mesh()
        h=(rig.matrix_world@rig.pose.bones['head'].matrix).inverted()
        absolute=np.array([(e.matrix_world@v.co)[:] for v in me.vertices]);local=np.array([(h@e.matrix_world@v.co)[:] for v in me.vertices]);e.to_mesh_clear();return absolute,local
    x,l=sample(0);y,k=sample(.43 if n=='Hit' else .25);drift=float(np.linalg.norm(k-l,axis=1).max());delta=float(np.linalg.norm(y-x,axis=1).max())
    assert drift<.00005 and delta>.0001
    motion[n]={'movement_m':delta,'head_local_drift_m':drift}
result={'modules':len(meshes),'triangles':triangles,'hood_motion':motion}
(docs/'fbx_roundtrip.json').write_text(json.dumps(result,indent=2));print('TFART05_FBX_PASS',result)
