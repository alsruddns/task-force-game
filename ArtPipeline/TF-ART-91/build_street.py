"""Optional original surface weathering visual only, isolated studio fixture."""
import bpy,sys,json,math,hashlib
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);bpy.ops.wm.read_factory_settings(use_empty=True);s=bpy.context.scene
base=bpy.data.collections.new('ART91 isolated stage');dec=bpy.data.collections.new('ART91 optional weathering decals');s.collection.children.link(base);s.collection.children.link(dec)
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
paths=[d/'base_textures'/n for n in ['Road_Albedo.png','Road_Normal.png','Paving_Albedo.png','Paving_Normal.png']];paths.append(d/'ART91_WeatheringAtlas.png')
imgs={}
for p in paths:
 im=bpy.data.images.load(str(p));im.pack();imgs[p.name]=im
def plain(n,c):
 m=bpy.data.materials.new(n);m.use_nodes=True;p=m.node_tree.nodes['Principled BSDF'];p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.84;return m
def surface(n,albedo,normal):
 m=plain(n,(.4,.4,.4));nd=m.node_tree.nodes;l=m.node_tree.links;p=nd['Principled BSDF'];a=nd.new('ShaderNodeTexImage');a.image=imgs[albedo];nm=nd.new('ShaderNodeTexImage');nm.image=imgs[normal];nm.image.colorspace_settings.name='Non-Color';nn=nd.new('ShaderNodeNormalMap');nn.inputs['Strength'].default_value=.45;l.new(a.outputs['Color'],p.inputs['Base Color']);l.new(nm.outputs['Color'],nn.inputs['Color']);l.new(nn.outputs['Normal'],p.inputs['Normal']);return m
road=surface('ART59 source road in isolated review','Road_Albedo.png','Road_Normal.png')
paving=surface('ART59 source paving in isolated review','Paving_Albedo.png','Paving_Normal.png')
curb=plain('Review curb neutral concrete',(.27,.26,.23));mark=plain('Review muted old painted dash',(.52,.47,.29));wall=plain('Review masonry face',(.31,.30,.26))
def quad(n,cx,cy,z,wx,wy,m,repeat=(1,1),col=base):
 v=[(cx-wx/2,cy-wy/2,z),(cx+wx/2,cy-wy/2,z),(cx+wx/2,cy+wy/2,z),(cx-wx/2,cy+wy/2,z)]
 mesh=bpy.data.meshes.new(n);mesh.from_pydata(v,[],[(0,1,2,3)]);mesh.update();o=bpy.data.objects.new(n,mesh);col.objects.link(o);mesh.materials.append(m);uv=mesh.uv_layers.new()
 for i,p in enumerate([(0,0),(repeat[0],0),repeat,(0,repeat[1])]):uv.data[i].uv=p
 return o
def box(n,loc,dim,m):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n
 for c in list(o.users_collection):c.objects.unlink(o)
 base.objects.link(o);o.dimensions=dim;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m);return o
# Just a local original street swatch, not the ART59 map or game placement.
quad('Review street swatch',0,-2.1,0,12,4.2,road,(2.2,.78))
quad('Review paving swatch',0,1.95,.105,12,3.9,paving,(1,.325))
box('Review curb edge',(0,.008,.048),(12,.105,.102),curb)
box('Review masonry rear strip',(0,3.83,.35),(12,.15,.70),wall)
for x in [-4.0,-1.45,1.10,3.65]:
 quad('Existing-style visual dash on stage',x,-2.8,.002,1.48,.055,mark)
# New optional atlas material: alpha blend in original Blender study only.
m=bpy.data.materials.new('ART91 original atlas decal surface');m.use_nodes=True;n=m.node_tree.nodes;n.clear();l=m.node_tree.links
out=n.new('ShaderNodeOutputMaterial');mix=n.new('ShaderNodeMixShader');t=n.new('ShaderNodeBsdfTransparent');p=n.new('ShaderNodeBsdfDiffuse');p.inputs['Roughness'].default_value=.7
im=n.new('ShaderNodeTexImage');im.image=imgs['ART91_WeatheringAtlas.png'];im.interpolation='Linear';im.extension='CLIP'
l.new(im.outputs['Color'],p.inputs['Color']);l.new(im.outputs['Alpha'],mix.inputs[0]);l.new(t.outputs[0],mix.inputs[1]);l.new(p.outputs[0],mix.inputs[2]);l.new(mix.outputs[0],out.inputs[0])
# Nonfunctional decorative cards along surface edges; no new objects in middle roadway.
cards=[
 (-4.10,-.30,.003,2.5,.69,0,0),(-1.05,-.34,.003,3.10,.72,1,.04),(2.35,-.28,.003,2.74,.66,0,-.03),
 (-3.02,.27,.108,2.12,.56,1,.04),(.04,.28,.108,2.12,.64,0,-.04),(3.25,.30,.108,2.34,.57,1,0),
 (-3.50,3.22,.108,1.96,.82,2,.15),(0.10,3.19,.108,2.20,.83,2,-.06),(3.73,3.24,.108,1.85,.79,2,-.12),
 (-2.45,.50,.109,1.25,.66,3,.14),(1.30,.48,.109,1.17,.66,3,-.19),(3.82,2.98,.109,1.10,.71,3,.25)]
V=[];F=[];uvs=[]
for x,y,z,w,h,tile,ang in cards:
 c=math.cos(ang);si=math.sin(ang);v=[(-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2)];idx=len(V)
 V.extend([(x+a*c-b*si,y+a*si+b*c,z) for a,b in v]);F.append((idx,idx+1,idx+2,idx+3))
 # 4px inset of each 256px cell avoids atlas bleed.
 u0=(tile%2)*.5+4/512;u1=u0+.5-8/512;v0=(1-tile//2)*.5+4/512;v1=v0+.5-8/512
 uvs.extend([(u0,v0),(u1,v0),(u1,v1),(u0,v1)])
mesh=bpy.data.meshes.new('ART91_WeatheringCardBatch_Mesh');mesh.from_pydata(V,[],F);mesh.update();o=bpy.data.objects.new('ART91_WeatheringCardBatch_Candidate',mesh);dec.objects.link(o);mesh.materials.append(m);uv=mesh.uv_layers.new()
for i,p0 in enumerate(uvs):uv.data[i].uv=p0
mesh.calc_loop_triangles();counts={'card_count':len(cards),'triangles':len(mesh.loop_triangles),'vertices':len(mesh.vertices),'material_slots':len(mesh.materials),'renderer_meshes':1,'dimensions_art_units':list(o.dimensions),'new_atlas_size':[512,512],'new_atlas_rgba_uncompressed_bytes':512*512*4,'new_external_dependencies':0,'packed_images':{p.name:sha(p) for p in paths},'original_art59_textures_commit':'5786cc38dad0d3194c78e45b59644da5b0348c33','fallback_extra_triangles':0,'actual_unity':False,'render_count':4}
def area(name,l,e,c,size):
 data=bpy.data.lights.new(name,'AREA');data.energy=e;data.color=c;data.size=size;q=bpy.data.objects.new(name,data);base.objects.link(q);q.location=l;q.rotation_euler=(Vector((0,0,0))-q.location).to_track_quat('-Z','Y').to_euler()
area('Review key',(-6,-5,12),2300,(.96,.95,.89),10);area('Review fill',(7,4,8),1050,(.83,.91,1),8)
s.world=bpy.data.worlds.new('Review world');s.world.use_nodes=True;s.world.node_tree.nodes['Background'].inputs[0].default_value=(.14,.18,.22,1);s.world.node_tree.nodes['Background'].inputs[1].default_value=.45
cd=bpy.data.cameras.new('Review camera');cam=bpy.data.objects.new('Review camera',cd);base.objects.link(cam);s.camera=cam;cd.type='ORTHO'
def view(vec,scale,center):
 p=Vector(center);cam.location=p+Vector(vec).normalized()*18;cam.rotation_euler=(p-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=scale
s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=16;s.cycles.use_denoising=False;s.render.threads_mode='FIXED';s.render.threads=2;s.render.resolution_x=720;s.render.resolution_y=440;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.cycles.seed=91
view((-.28,-.65,1.64),9.5,(0,.1,.10));dec.hide_render=False;bpy.ops.wm.save_as_mainfile(filepath=str(d/'ART91_WeatheringCandidate.blend'),compress=True)
for key,vec,sc,cen in [('RTS',(-.28,-.65,1.64),9.5,(0,.1,.10)),('Near',(-.27,-.84,1.30),4.0,(-.80,.10,.10))]:
 view(vec,sc,cen)
 for state in ['Before','After']:
  dec.hide_render=state=='Before';s.render.filepath=str(d/f'{key}_{state}.png');bpy.ops.render.render(write_still=True)
(d/'checks.json').write_text(json.dumps(counts,indent=2));print('ART91 PASS',counts)
