"""Six-second silent motion proof from actual authored rig, with blended state transitions."""
import bpy,sys,math
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]);out=root/'ArtPipeline/TF-ART-07';docs=root/'Docs/Art/TFART07';frames=Path(sys.argv[sys.argv.index('--')+2]);frames.mkdir(parents=True,exist_ok=True)
ns={};exec((root/'ArtPipeline/TF-ART-02/build_modular.py').read_text().split('result=[generate(')[0],ns)
bpy.ops.wm.open_mainfile(filepath=str(out/'Rifleman_Ethan_Motion.blend'))
rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']
for o in meshes:o.hide_render=not(o.name.startswith('Base_') or o.name.startswith('Heavy_') or o.name.startswith('Ice_') or o.name=='Face_Hood')
acts={k:next(a for a in bpy.data.actions if a.name.endswith('_'+k)) for k in ['Idle','Walk','Run']}
s=ns['set_studio']();s.render.resolution_x=720;s.render.resolution_y=480;s.render.resolution_percentage=100
# Ground stripes provide visual displacement references, unobtrusive studio only.
m=ns['material']('Floor scale stripes',(.075,.09,.11),.86)
for y in range(-9,3):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(0,y,.002));o=bpy.context.object;o.scale=(2.8,.018,.007);o.data.materials.append(m)
def sample(kind,seconds):
    a=acts[kind];rig.animation_data.action=a;lo,hi=a.frame_range;f=lo+(seconds*30)%(hi-lo);s.frame_set(int(f),subframe=f-int(f));bpy.context.view_layer.update()
    return {p.name:(p.rotation_quaternion.copy(),p.location.copy()) for p in rig.pose.bones}
def blend(a,b,t):
    t=max(0,min(1,t));t=t*t*(3-2*t)
    for p in rig.pose.bones:
        q,v=a[p.name];r,w=b[p.name];p.rotation_mode='QUATERNION';p.rotation_quaternion=q.slerp(r,t);p.location=v.lerp(w,t)
def motion(t):
    # Deterministic state time. Preview-scale speeds reflect gait stride, not game movement stats.
    if t<1.25:return 'Idle',t,0
    if t<3.55:return 'Walk',t-1.25,.43/(.62*1.1)
    if t<5.25:return 'Run',t-3.55,.56/(.43*(23/30))
    return 'Idle',t-5.25,0
pos=0;last=0
for i in range(90):
    t=i/15;kind,phase,speed=motion(t)
    if i:pos+=speed*(t-last)
    last=t
    if 1.25<=t<1.45:blend(sample('Idle',t),sample('Walk',phase),(t-1.25)/.20)
    elif 3.55<=t<3.73:blend(sample('Walk',t-1.25),sample('Run',phase),(t-3.55)/.18)
    elif 5.25<=t<5.47:blend(sample('Run',t-3.55),sample('Idle',phase),(t-5.25)/.22)
    else:sample(kind,phase)
    rig.location=(0,-pos,0);bpy.context.view_layer.update()
    # Slight tracking camera keeps limbs readable as actual actor moves past ground markings.
    s.camera.data.ortho_scale=3.2;s.camera.location=(3.7,-1.4-pos*.85,2.05);s.camera.rotation_euler=(Vector((0,-pos*.92,.86))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(frames/('frame_%03d.png'%i));bpy.ops.render.render(write_still=True)
