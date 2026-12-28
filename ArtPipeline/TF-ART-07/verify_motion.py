"""Verify actual exported five clips, ankle trajectories and loop closure."""
import bpy,sys,json,numpy as np
from pathlib import Path
r=Path(sys.argv[sys.argv.index('--')+1]);out=r/'ArtPipeline/TF-ART-07';docs=r/'Docs/Art/TFART07';results=[]
for name in ['Rifleman_Ethan','Infected_Grunt']:
    bpy.ops.wm.read_factory_settings(use_empty=True);bpy.ops.import_scene.fbx(filepath=str(out/(name+'_Motion.fbx')))
    rig=next(o for o in bpy.context.scene.objects if o.type=='ARMATURE');base=next(o for o in bpy.context.scene.objects if o.name.startswith('Base_ClothedBody'))
    acts={k:next(a for a in bpy.data.actions if a.name.endswith('_'+k)) for k in ['Idle','Walk','Run','Attack','Hit']}
    assert len(rig.data.bones)==22
    clips={}
    for kind,action in acts.items():
        rig.animation_data.action=action;start,end=action.frame_range
        def sample(fr):
            bpy.context.scene.frame_set(fr);bpy.context.view_layer.update()
            ev=base.evaluated_get(bpy.context.evaluated_depsgraph_get());me=ev.to_mesh()
            vertices=np.array([(ev.matrix_world@v.co)[:] for v in me.vertices]);ev.to_mesh_clear()
            ankles={s:np.array((rig.matrix_world@rig.pose.bones[s+'_foot'].head)[:]) for s in ['left','right']}
            return vertices,ankles
        a,aa=sample(round(start));b,bb=sample(round(start+(end-start)*.30));z,zz=sample(round(end))
        maxdelta=float(np.linalg.norm(b-a,axis=1).max());closure=float(np.linalg.norm(z-a,axis=1).max())
        assert maxdelta>.001
        metrics={'frames':list(action.frame_range),'skin_delta_m':maxdelta,'loop_closure_m':closure}
        if kind in ('Idle','Walk','Run'):
            assert closure<.005,(name,kind,closure)
            left=[];right=[]
            for fr in range(round(start),round(end)+1):
                _,ankles=sample(fr);left.append(ankles['left']);right.append(ankles['right'])
            left=np.array(left);right=np.array(right)
            if kind=='Idle':
                drift=float(max(np.linalg.norm(left-left[0],axis=1).max(),np.linalg.norm(right-right[0],axis=1).max()))
                assert drift<.005;metrics['idle_ankle_drift_m']=drift
            else:
                stance=.62 if kind=='Walk' else .43
                samples=left[:max(3,int((end-start)*stance))]
                # Source Blender world axes: y forward/back, z height, steady planted ankle elevation.
                height_range=float(np.ptp(samples[:,2]));span=float(np.ptp(samples[:,1]))
                assert height_range<.03 and span>.20,(kind,height_range,span)
                metrics.update({'stance_ankle_height_range_m':height_range,'stance_ankle_back_sweep_m':span,'swing_height_m':float(np.ptp(left[:,2]))})
        clips[kind]=metrics
    results.append({'character':name,'bones':len(rig.data.bones),'clips':clips})
(docs/'fbx_roundtrip.json').write_text(json.dumps(results,indent=2));print('TFART07_FBX_PASS',results)
