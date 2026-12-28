"""Verify modular FBX round trip: one GNM rig, cosmetic part prefixes, four deformed clips."""
import bpy,sys,json,numpy as np
from pathlib import Path
root=Path(sys.argv[sys.argv.index("--")+1]);out=[]
for f in sorted((root/'ArtPipeline'/'TF-ART-02').glob('*.fbx')):
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(f))
    scene=bpy.context.scene; rigs=[o for o in scene.objects if o.type=='ARMATURE'];assert len(rigs)==1
    rig=rigs[0]; meshes=[o for o in scene.objects if o.type=='MESH']
    base=next(o for o in meshes if o.name.startswith('Base_ClothedBody'))
    assert len(rig.data.bones)==22 and len(meshes)>10
    assert all(any(m.type=='ARMATURE' and m.object==rig for m in o.modifiers) for o in meshes)
    clips={n:next(a for a in bpy.data.actions if a.name.endswith('_'+n)) for n in ['Idle','Walk','Attack','Hit']}
    def sample(a,ratio):
        rig.animation_data.action=a;start,end=a.frame_range;scene.frame_set(int(round(start+(end-start)*ratio)));bpy.context.view_layer.update()
        e=base.evaluated_get(bpy.context.evaluated_depsgraph_get());me=e.to_mesh();arr=np.array([v.co[:] for v in me.vertices]);e.to_mesh_clear();return arr
    metrics={}
    for name,a in clips.items():
        lo=sample(a,0);hi=sample(a,.43 if name in ['Attack','Hit'] else .25)
        delta=np.linalg.norm(hi-lo,axis=1);assert np.isfinite(delta).all() and delta.max()>.001
        metrics[name]={'frames':list(a.frame_range),'max_local_delta':float(delta.max())}
    out.append({'file':f.name,'bones':22,'meshes':len(meshes),'clips':metrics})
(root/'Docs'/'Art'/'TFART02'/'fbx_roundtrip.json').write_text(json.dumps(out,indent=2))
print('TFART02_FBX_PASS',out)
