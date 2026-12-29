import bpy,sys,json,hashlib,math
from pathlib import Path
from mathutils import Matrix,Vector
d=Path(sys.argv[sys.argv.index('--')+1]);c=json.loads((d/'atlas_checks.json').read_text());src=json.loads((d/'source_checks.json').read_text());s=bpy.context.scene
tex=bpy.data.images['ART94_Crow_DirectionalAtlas.png'];assert tex.packed_file and hashlib.sha256(tex.packed_file.data).hexdigest()==c['atlas_sha256'];assert list(tex.size)==[512,256] and len(bpy.data.images)==1
objs=list(bpy.data.collections['ART94 eight static review quads'].objects);assert len(objs)==8 and len([o for o in s.objects if o.type=='MESH'])==8;assert sum(not o.hide_render for o in objs)==1;center=Vector(src['center']);sc=src['orthographic_scale'];rec=[]
for r,camera in zip(c['rows'],src['angles']):
 i=r['index'];o=bpy.data.objects[f'ART94_Quad_{i:02d}'];o.data.calc_loop_triangles();assert len(o.data.vertices)==4 and len(o.data.loop_triangles)==2 and len(o.data.materials)==1 and not o.animation_data
 u0,v0,u1,v1=r['uv_minmax'];expected=[(u0,v0),(u1,v0),(u1,v1),(u0,v1)]
 got=[tuple(x.uv) for x in o.data.uv_layers[0].data];assert max(abs(a-b) for p,q in zip(expected,got) for a,b in zip(p,q))<1e-7
 matrix=Matrix(camera['camera_matrix']);right=matrix.to_3x3().col[0].normalized();up=matrix.to_3x3().col[1].normalized();normal=matrix.to_3x3().col[2].normalized()
 exp=[center+right*(x*sc/2)+up*(y*sc/2) for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 err=max((o.matrix_world@v.co-p).length for v,p in zip(o.data.vertices,exp));assert err<1e-6
 assert (o.data.polygons[0].normal-normal).length<1e-5
 assert o['visual_direction_index']==i and o['azimuth_deg']==r['azimuth_deg'];rec.append({'index':i,'triangles':2,'vertex_count':4,'uv':got,'max_position_error':err})
assert s.cycles.device=='CPU' and s.render.threads==2
(d/'reopen_checks.json').write_text(json.dumps({'status':'PASS','shared_meshes':8,'triangles_each':2,'visible_quads_on_open':1,'shared_materials':1,'packed_atlas_sha256':c['atlas_sha256'],'external_images':0,'direction_rows':rec,'runtime_integration':False},indent=2));print('ART94 REOPEN PASS')
