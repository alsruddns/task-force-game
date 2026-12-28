import bpy,sys,json,numpy as np
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(root/'ArtPipeline/TF-ART-04/Rifleman_Ethan_Face.fbx'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
parts=[o for o in bpy.context.scene.objects if o.name.startswith('Face_') and o.type=='MESH']
assert len(parts)==3 and len(rig.data.bones)==22
results={}
for part in parts:
    assert all(any(g.group==part.vertex_groups['head'].index and g.weight>.999 for g in v.groups) for v in part.data.vertices)
    metrics={}
    for kind in ['Idle','Walk','Hit']:
        action=next(a for a in bpy.data.actions if a.name.endswith('_'+kind));rig.animation_data.action=action
        def sample(ratio):
            lo,hi=action.frame_range;bpy.context.scene.frame_set(round(lo+(hi-lo)*ratio));bpy.context.view_layer.update()
            e=part.evaluated_get(bpy.context.evaluated_depsgraph_get());me=e.to_mesh()
            head=(rig.matrix_world@rig.pose.bones['head'].matrix).inverted()
            absolute=np.array([(e.matrix_world@v.co)[:] for v in me.vertices])
            local=np.array([(head@e.matrix_world@v.co)[:] for v in me.vertices]);e.to_mesh_clear()
            return absolute,local
        a,l=sample(0);b,k=sample(.43 if kind=='Hit' else .25)
        drift=float(np.linalg.norm(k-l,axis=1).max());movement=float(np.linalg.norm(b-a,axis=1).max())
        assert movement>.0001 and drift<.00005,(kind,movement,drift)
        metrics[kind]={'movement_m':movement,'head_local_drift_m':drift}
    results[part.name]=metrics
(root/'Docs/Art/TFART04/fbx_roundtrip.json').write_text(json.dumps(results,indent=2))
print('TFART04_FBX_HEAD_PASS',results)
