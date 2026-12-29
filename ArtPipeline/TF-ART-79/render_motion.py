"""ART79: render existing original support VFX transform animations in an isolated visual review."""
import bpy,sys,json
from pathlib import Path
from mathutils import Vector
root,tmp=map(Path,sys.argv[sys.argv.index('--')+1:]);tmp.mkdir(parents=True,exist_ok=True)
frames=[round(1+i*35/14) for i in range(15)]
groups=[('Recovery',77,'01 Recovery'),('Revive',78,'01 Revive')]
for key,number,active in groups:
 source=root/f'ArtPipeline/TF-ART-{number}/SupportSkillEffects{number}.blend'
 bpy.ops.wm.open_mainfile(filepath=str(source))
 s=bpy.context.scene
 for c in s.collection.children:
  if not c.name.startswith('00 '): c.hide_render=c.name!=active
 s.render.engine='CYCLES';s.cycles.device='CPU';s.cycles.samples=8;s.cycles.use_denoising=True
 s.render.threads_mode='FIXED';s.render.threads=2
 s.render.resolution_x=s.render.resolution_y=320;s.render.resolution_percentage=100
 s.render.image_settings.file_format='PNG';s.render.film_transparent=False
 cam=s.camera;center=Vector((0,0,.74));cam.location=center+Vector((-.60,-.82,1.37)).normalized()*6
 cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.45
 for i,f in enumerate(frames):
  s.frame_set(f);s.render.filepath=str(tmp/f'{key}_{i:02}.png');bpy.ops.render.render(write_still=True)
(root/'Docs/Art/TFART79/render_checks.json').write_text(json.dumps({'source_frames':frames,'effect_count':2,'render_count':30,'render_size':[320,320],'threads':2,'samples':8,'source_fps':30,'review_fps':12,'renderer':'Cycles CPU','original_sources':[f'TF-ART-{n}' for _,n,_ in groups]},indent=2))
print('ART79 RENDER PASS',flush=True)