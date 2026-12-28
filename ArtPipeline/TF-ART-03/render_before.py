import bpy,sys
from pathlib import Path
from mathutils import Vector
root=Path(sys.argv[sys.argv.index('--')+1]); ns={}
exec((root/'ArtPipeline/TF-ART-02/build_modular.py').read_text().split('result=[generate(')[0],ns)
for name,armor,held,title in [('Rifleman_Ethan','Heavy','Ice','Ethan_Before'),('Infected_Grunt',None,None,'Infected_Before')]:
    bpy.ops.wm.open_mainfile(filepath=str(root/'ArtPipeline'/'TF-ART-02'/(name+'_Modular.blend')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE')
    meshes=[o for o in bpy.context.scene.objects if o.type=='MESH']; ns['select_config'](meshes,armor,held)
    action=next(a for a in bpy.data.actions if a.name.endswith('_Hit' if armor is None else '_Idle'))
    rig.animation_data.action=action;s=ns['set_studio']();s.frame_set(10 if armor is None else 11)
    s.render.resolution_x=s.render.resolution_y=1200;s.camera.data.ortho_scale=1.03;s.camera.location=(1.65,-3.3,2.1);s.camera.rotation_euler=(Vector((0,0,1.30))-s.camera.location).to_track_quat('-Z','Y').to_euler()
    s.render.filepath=str(root/'Docs/Art/TFART03'/(title+'.png'));bpy.ops.render.render(write_still=True)
