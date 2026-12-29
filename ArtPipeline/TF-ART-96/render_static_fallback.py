import bpy,sys,json
from pathlib import Path
from mathutils import Vector
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene;normal=bpy.data.collections['ART96 Normal tree candidate'];infected=bpy.data.collections['ART96 Fictional altered tree candidate']
normal.hide_render=True;normal.hide_viewport=True;infected.hide_render=False;infected.hide_viewport=False;g=bpy.data.objects['ART96_FictionalSurfaceMotifs'];g.hide_render=True;g.hide_viewport=True
cam=s.camera;cd=cam.data;ground=bpy.data.objects['ART96 review floor'];ground.hide_render=False;s.render.film_transparent=False
def view(v,c,sc):
 p=Vector(c);cam.location=p+Vector(v).normalized()*12;cam.rotation_euler=(p-cam.location).to_track_quat('-Z','Y').to_euler();cd.ortho_scale=sc
for mode,v,center,sc in [('RTS',(-.56,-.85,1.68),(0,0,2.4),6.25),('Near',(-.65,-1.5,.72),(0,0,2.4),5.75)]:
 view(v,center,sc);s.render.resolution_x=s.render.resolution_y=480;s.render.filepath=str(d/f'Fallback_{mode}.png');bpy.ops.render.render(write_still=True)
c=json.loads((d/'checks.json').read_text());g.data.calc_loop_triangles();c['fallback']={'triangles':c['infected']['triangles']-len(g.data.loop_triangles),'meshes':2,'slots':3,'note':'Hide optional fictional surface motifs; preserve altered bark and foliage colors. No runtime LOD.'};c['render_count']=8;(d/'checks.json').write_text(json.dumps(c,indent=2));print(c['fallback'])
