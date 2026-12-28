import bpy,sys,json
from pathlib import Path
r=Path(sys.argv[sys.argv.index('--')+1]);results=[]
for name in ['Rifleman_Ethan','Infected_Grunt']:
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(r/'ArtPipeline/TF-ART-07'/(name+'_Motion.fbx')))
    ms=[o for o in bpy.context.scene.objects if o.type=='MESH'];t=lambda o:sum(len(p.vertices)-2 for p in o.data.polygons)
    active=[o for o in ms if o.name.startswith('Base_') or (name=='Rifleman_Ethan' and (o.name.startswith('Heavy_') or o.name.startswith('Ice_') or o.name=='Face_Hood'))]
    results.append({'character':name,'parts_all':len(ms),'triangles_all':sum(t(o) for o in ms),'active_parts_heavy_hood_or_infected':len(active),'active_triangles_heavy_hood_or_infected':sum(t(o) for o in active)})
(r/'Docs/Art/TFART07/geometry_metrics.json').write_text(json.dumps(results,indent=2));print(results)
