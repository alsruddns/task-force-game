import bpy,sys,math
from pathlib import Path
r=Path(sys.argv[sys.argv.index('--')+1]);out=r/'ArtPipeline/TF-ART-07';docs=r/'Docs/Art/TFART07'
bpy.ops.wm.open_mainfile(filepath=str(r/'ArtPipeline/TF-ART-06/Map01_Realism.blend'))
scene=bpy.context.scene;acts={}
for name in ['Rifleman_Ethan','Infected_Grunt']:
    with bpy.data.libraries.load(str(out/(name+'_Motion.blend')),link=False) as (src,dst):
        dst.actions=[a for a in src.actions if a.endswith(('_Idle','_Walk','_Run'))]
    acts[name]={k:next(a for a in dst.actions if ('_'+k) in a.name) for k in ['Idle','Walk','Run']}
# Actual scene rig instances with updated actions only. Keep existing camera and original art.
for rig in [o for o in scene.objects if o.type=='ARMATURE']:
    kind='Infected_Grunt' if rig.name.startswith('Infected') else 'Rifleman_Ethan'
    motion='Run' if rig.name.startswith('Operator_04') else 'Walk' if rig.name.startswith(('Operator_02','Infected_00')) else 'Idle'
    rig.animation_data.action=acts[kind][motion]
scene.frame_set(8);scene.render.resolution_x=1920;scene.render.resolution_y=1080
scene.render.filepath=str(docs/'RTS_Motion_Preview.png');bpy.ops.render.render(write_still=True)
