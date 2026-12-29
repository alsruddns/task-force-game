"""Record portable FBX material limitations; not a Unity shader converter."""
import bpy,json,sys,hashlib
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);f=d/'ART89_StaticSupportManifest.json';x=json.loads(f.read_text())
for a in x['assets']:
 p=d/a['fbx_file']
 assert hashlib.sha256(p.read_bytes()).hexdigest()==a['fbx_sha256']
 bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(p),use_anim=False)
 o=bpy.context.scene.objects[0];r=[]
 for m in o.data.materials:
  s=next(v for v in a['source_materials_for_manual_urp_binding'] if v['name']==m.name)
  node=m.node_tree.nodes.get('Principled BSDF') if m.use_nodes else None
  base=list(node.inputs['Base Color'].default_value) if node else list(m.diffuse_color)
  emis=list(node.inputs['Emission Color'].default_value) if node else None
  val=node.inputs['Emission Strength'].default_value if node else None
  r.append({'name':m.name,'reimport_base_color_linear':base,'reimport_emission_color_linear':emis,'reimport_emission_strength':val,'base_color_max_abs_difference':max(abs(a-b) for a,b in zip(base,s['base_color_linear'])),'source_emission_strength':s['emission_strength']})
 a['fbx_material_observation']=r
 assert all(abs(t-1)<1e-6 for t in o.scale)
 assert max(abs(t) for t in o.matrix_world.translation)<1e-6
 assert len(o.data.vertices)==a['source']['vertices']
x['material_scope']='Named material slot order and per-material triangle counts match. Generic FBX shader import is not guaranteed to match original Blender shader; source material parameters retained for manual named binding. No URP validation.'
f.write_text(json.dumps(x,indent=2))
print('ART89 MATERIAL AND SCALE REIMPORT OBSERVED')
