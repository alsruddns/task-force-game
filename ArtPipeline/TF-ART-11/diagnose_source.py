import bpy, sys, json
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1])
bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline/TF-ART-06/Map01_Realism.blend'))
result={}
for name in ['Env_Shelter_A','Env_Shelter_B','Env_Road','Env_Markings']:
    o=bpy.data.objects[name]
    ps=[]
    for p in o.data.polygons:
        mat=o.data.materials[p.material_index].name
        if 'Shelter' in name and 'Canvas' not in mat:continue
        if 'Shelter' in name or name=='Env_Road':
            normal=o.matrix_world.to_3x3()@p.normal; center=o.matrix_world@p.center
            ps.append({'material':mat,'normal':[round(float(x),4) for x in normal.normalized()],'center':[round(float(x),4) for x in center]})
    result[name]={'vertices':len(o.data.vertices),'triangles':sum(len(p.vertices)-2 for p in o.data.polygons),'faces':ps,'z_min':min((o.matrix_world@v.co).z for v in o.data.vertices),'z_max':max((o.matrix_world@v.co).z for v in o.data.vertices)}
(root/'Docs/Art/TFART11/source_geometry_diagnosis.json').write_text(json.dumps(result,indent=2))
print(result)
