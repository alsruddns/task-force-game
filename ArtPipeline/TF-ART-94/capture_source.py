"""Static digital art directional samples; no behavior or engine code."""
import bpy,sys,math,hashlib,json
from pathlib import Path
from mathutils import Vector
args=sys.argv[sys.argv.index('--')+1:];d=Path(args[0]);hi=Path(args[1]);lo=Path(args[2])
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
assert sha(hi)=='b41a8ce767cf9cb06fe0d58e6d3f578ade8c6b7d81c94fb66ff8610bdee999c2'
assert sha(lo)=='5e301adf30ae2994c039f5d54ea5574cc8ba13eafd5ca802bfd802fe0983dfca'
angles=list(range(0,360,45));center=Vector((0,.08,.55));scale=2.42
cams=[]
def setcam(s,idx):
 ang=math.radians(angles[idx]);v=Vector((math.sin(ang),-math.cos(ang),1.65)).normalized()*7
 c=s.camera;c.location=center+v;c.rotation_euler=(center-c.location).to_track_quat('-Z','Y').to_euler();c.data.ortho_scale=scale;bpy.context.view_layer.update()
 return [list(x) for x in c.matrix_world]
def render(s,name,px):
 s.render.resolution_x=s.render.resolution_y=px;s.render.resolution_percentage=100;s.render.filepath=str(d/name);bpy.ops.render.render(write_still=True)
for name,p in [('Reduced',lo),('Original',hi)]:
 bpy.ops.wm.open_mainfile(filepath=str(p));s=bpy.context.scene;s.render.film_transparent=True;bpy.data.objects['Review ground only'].hide_render=True
 s.render.image_settings.file_format='PNG';s.render.image_settings.color_mode='RGBA';s.cycles.samples=20;s.cycles.seed=94;s.cycles.device='CPU';s.render.threads_mode='FIXED';s.render.threads=2
 if name=='Reduced':
  for k in range(8):
   matrix=setcam(s,k);cams.append({'index':k,'azimuth_deg':angles[k],'camera_matrix':matrix});render(s,f'Source_{k}.png',192)
 for k in (0,3):
  matrix=setcam(s,k);assert matrix==cams[k]['camera_matrix']
  for px in (16,24):render(s,f'{name}_{k}_{px}.png',px)
(d/'source_checks.json').write_text(json.dumps({'original_sha256':sha(hi),'reduced_sha256':sha(lo),'angles':cams,'center':list(center),'orthographic_scale':scale,'source_count':8,'reference_comparison_count':8,'render_engine':'Blender 4.3.2 Cycles CPU two threads 20 samples; transparent'},indent=2));print('ART94 source renders PASS')
