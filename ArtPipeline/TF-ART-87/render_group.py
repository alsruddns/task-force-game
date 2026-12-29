import bpy,sys
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene
for c in bpy.data.collections:
 c.hide_viewport=False;c.hide_render=False
for p,n in zip(((-2.15,0,0),(0,0,0),(2.3,0,0)),('TF_ART87_AreaLamp_Candidate','TF_ART87_CampfireVisual_Candidate','TF_ART87_FieldAidStation_Candidate')):
 bpy.data.objects[n].location=p
v=Vector((-.62,-.89,1.58)).normalized();center=Vector((0,0,.65));cam=s.camera;cam.location=center+v*7;cam.rotation_euler=(center-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=8.2
s.render.resolution_x=960;s.render.resolution_y=540;s.render.filepath=str(d/'Group_RTS.png');bpy.ops.render.render(write_still=True)
