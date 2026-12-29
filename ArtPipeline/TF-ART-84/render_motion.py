"""Bounded CPU review rendering of the already saved ART84 refinement."""
import bpy,sys
from pathlib import Path
from mathutils import Vector
src,out=map(Path,sys.argv[sys.argv.index('--')+1:])
bpy.ops.wm.open_mainfile(filepath=str(src));s=bpy.context.scene
assert len([o for o in s.objects if o.type=='ARMATURE' and len(o.pose.bones)==53])==2
assert s.cycles.device=='CPU' and s.render.threads==2 and s.frame_end==141
cam=s.camera;center=Vector((0,.07,.63));vec=Vector((-.66,-1.4,1.55)).normalized();cam.location=center+vec*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=3.48
# 29 samples at 6 fps review from 30fps source, same camera as ART83.
for i,f in enumerate(range(1,142,5)):
 s.frame_set(f);s.render.filepath=str(out/f'frame_{i:03d}.png');bpy.ops.render.render(write_still=True)
print('ART84 CLOUD RENDER PASS',flush=True)
