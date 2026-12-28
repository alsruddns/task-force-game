"""Round trip FBX and verify actual animated skin deformation in Blender."""
import bpy,sys,json
from pathlib import Path
import numpy as np
root=Path(sys.argv[sys.argv.index("--")+1]); report=[]
for file in sorted(root.glob("*.fbx")):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(file))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    mesh=next(o for o in bpy.context.scene.objects if o.type=='MESH')
    acts=[a for a in bpy.data.actions if 'Idle' in a.name or 'Walk' in a.name]
    assert len(acts)==2, [a.name for a in bpy.data.actions]
    def sample(f):
        bpy.context.scene.frame_set(f); bpy.context.view_layer.update()
        ev=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get()); m=ev.to_mesh()
        arr=np.array([v.co[:] for v in m.vertices]);ev.to_mesh_clear();return arr
    check={}
    for a in acts:
        rig.animation_data.action=a
        start,end=a.frame_range
        lo=sample(int(start)); hi=sample(int(start+round((end-start)*.25)))
        delta=np.linalg.norm(hi-lo,axis=1)
        assert np.isfinite(delta).all() and delta.max()>.001,(a.name,delta.max())
        check[a.name]={"frames":[float(start),float(end)],"vertices_moved":int((delta>.001).sum()),"max_local_delta":float(delta.max())}
    mesh.data.calc_loop_triangles()
    report.append({"file":file.name,"triangles":len(mesh.data.loop_triangles),"bones":len(rig.data.bones),"clips":check})
print("FBX_ROUNDTRIP_PASS",json.dumps(report,indent=2))
(root.parent.parent/'Docs'/'Art'/'TFART01'/'fbx_roundtrip.json').write_text(json.dumps(report,indent=2))
