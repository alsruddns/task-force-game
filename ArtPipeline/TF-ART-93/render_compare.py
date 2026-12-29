import bpy,sys,json,hashlib,struct
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:];d=Path(args[0]);high=Path(args[1]);low=d/'ART93_InfectedCrow_Reduced.blend';sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(high)=='b41a8ce767cf9cb06fe0d58e6d3f578ade8c6b7d81c94fb66ff8610bdee999c2'
meta={}
for v,p,n in [('Original',high,'TF_ART92_InfectedCrow_StaticCandidate'),('Reduced',low,'TF_ART93_InfectedCrow_ReducedCandidate')]:
 bpy.ops.wm.open_mainfile(filepath=str(p));s=bpy.context.scene;o=bpy.data.objects[n];o.data.calc_loop_triangles()
 hh=hashlib.sha256()
 for x in o.data.vertices:hh.update(struct.pack('<3f',*x.co))
 for f in o.data.polygons:hh.update(struct.pack('<i',len(f.vertices)));hh.update(struct.pack('<'+'i'*len(f.vertices),*f.vertices))
 meta[v]={'vertices':len(o.data.vertices),'triangles':len(o.data.loop_triangles),'material_slots':len(o.data.materials),'dimensions':list(o.dimensions),'origin':list(o.location),'source_sha256':sha(p),'geometry_sha256':hh.hexdigest(),'external_images':len(bpy.data.images),'camera_matrix':[list(x) for x in s.camera.matrix_world],'scale':s.camera.data.ortho_scale}
 assert not bpy.data.images and s.cycles.device=='CPU' and s.render.threads==2
 s.cycles.samples=20;s.cycles.seed=93;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA'
 for px in [420,96,48]:
  s.render.resolution_x=s.render.resolution_y=px
  small=px<420;s.render.film_transparent=small;bpy.data.objects['Review ground only'].hide_render=small
  s.render.filepath=str(d/f'{v}_{px}.png');bpy.ops.render.render(write_still=True)
assert meta['Original']['camera_matrix']==meta['Reduced']['camera_matrix'] and meta['Original']['scale']==meta['Reduced']['scale']
assert meta['Original']['triangles']==8220 and meta['Reduced']['triangles']==3452
meta['reduction_pct']=100*(1-meta['Reduced']['triangles']/meta['Original']['triangles']);meta['render_count']=6;meta['textures_or_atlas']=0
(d/'comparison_checks.json').write_text(json.dumps(meta,indent=2));print('ART93 MATCHED RENDER PASS')
