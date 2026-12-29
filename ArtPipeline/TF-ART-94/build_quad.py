"""Eight standalone static direction quads for visual review only, no runtime switch."""
import bpy,sys,json,hashlib
from pathlib import Path
from mathutils import Matrix,Vector
d=Path(sys.argv[sys.argv.index('--')+1]);src=json.loads((d/'source_checks.json').read_text());atlas=json.loads((d/'atlas_checks.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
center=Vector(src['center']);scale=src['orthographic_scale'];tex=bpy.data.images.load(str(d/'ART94_Crow_DirectionalAtlas.png'));tex.pack()
m=bpy.data.materials.new('ART94 static captured-color alpha material');m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
out=n.new('ShaderNodeOutputMaterial');mix=n.new('ShaderNodeMixShader');alpha=n.new('ShaderNodeBsdfTransparent');emit=n.new('ShaderNodeEmission');emit.inputs['Strength'].default_value=1
im=n.new('ShaderNodeTexImage');im.image=tex;im.interpolation='Linear';im.extension='CLIP';l.new(im.outputs['Color'],emit.inputs['Color']);l.new(im.outputs['Alpha'],mix.inputs[0]);l.new(alpha.outputs[0],mix.inputs[1]);l.new(emit.outputs[0],mix.inputs[2]);l.new(mix.outputs[0],out.inputs[0])
c=bpy.data.collections.new('ART94 eight static review quads');s.collection.children.link(c);objs=[]
for r,cam_rec in zip(atlas['rows'],src['angles']):
 i=r['index'];assert i==cam_rec['index'];matrix=Matrix(cam_rec['camera_matrix']);right=matrix.to_3x3().col[0].normalized();up=matrix.to_3x3().col[1].normalized()
 verts=[tuple(center+right*(x*scale/2)+up*(y*scale/2)) for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
 face=[(0,1,2,3)];mesh=bpy.data.meshes.new(f'ART94_Quad_{i:02d}_Mesh');mesh.from_pydata(verts,[],face);mesh.update();o=bpy.data.objects.new(f'ART94_Quad_{i:02d}',mesh);c.objects.link(o);mesh.materials.append(m);uv=mesh.uv_layers.new();u0,v0,u1,v1=r['uv_minmax']
 for a,val in enumerate([(u0,v0),(u1,v0),(u1,v1),(u0,v1)]):uv.data[a].uv=val
 o['visual_direction_index']=i;o['azimuth_deg']=r['azimuth_deg'];mesh.calc_loop_triangles();assert len(mesh.loop_triangles)==2;objs.append(o)
cd=bpy.data.cameras.new('ART94 review camera');cam=bpy.data.objects.new('ART94 review camera',cd);s.collection.objects.link(cam);s.camera=cam;cd.type='ORTHO';cd.ortho_scale=scale
s.render.engine='CYCLES';s.cycles.samples=24;s.cycles.use_denoising=False;s.cycles.device='CPU';s.cycles.seed=94;s.render.threads_mode='FIXED';s.render.threads=2;s.render.film_transparent=True;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA'
s.view_settings.view_transform='Standard';s.view_settings.look='None';s.view_settings.exposure=0;s.view_settings.gamma=1
def pick(i):
 cam.matrix_world=Matrix(src['angles'][i]['camera_matrix'])
 for j,o in enumerate(objs):o.hide_render=j!=i;o.hide_viewport=j!=i
 bpy.context.view_layer.update()
def render(i,px):
 pick(i);s.render.resolution_x=s.render.resolution_y=px;s.render.filepath=str(d/f'Quad_{i}_{px}.png');bpy.ops.render.render(write_still=True)
pick(0);s.render.resolution_x=s.render.resolution_y=96;bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART94_Crow_UltraStatic.blend'),compress=True)
for i in range(8):render(i,96)
for i in (0,3):
 for px in (16,24):render(i,px)
print('ART94 quad renders PASS')
