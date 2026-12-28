"""Validate detachable objects in editable source before any runtime packing."""
import bpy,sys,json
from pathlib import Path
root=Path(sys.argv[sys.argv.index("--")+1]); result=[]
for f in sorted((root/'ArtPipeline'/'TF-ART-01').glob('*.blend')):
    bpy.ops.wm.open_mainfile(filepath=str(f))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    mesh=[o for o in bpy.context.scene.objects if o.type=='MESH']
    assert len(mesh)>4
    info={}
    for o in mesh:
        assert o.parent==rig and any(m.type=='ARMATURE' and m.object==rig for m in o.modifiers)
        assert 'ArtSlot' in o and 'VisualPart' in o and len(o.vertex_groups)>0
        info[o.name]={"slot":o["ArtSlot"],"visualPart":o["VisualPart"],"bones":[g.name for g in o.vertex_groups]}
    result.append({"file":f.name,"parts":info})
print('MODULAR_SOURCE_PASS',[(r['file'],len(r['parts'])) for r in result])
(root/'Docs'/'Art'/'TFART01'/'modular_source.json').write_text(json.dumps(result,indent=2))
