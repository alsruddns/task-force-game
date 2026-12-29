"""Inspect previously authored ART85 visual markers; no playback or gameplay binding."""
import bpy,sys,json,hashlib
from pathlib import Path
d=Path(sys.argv[sys.argv.index('--')+1]);s=bpy.context.scene
C=bpy.data.objects['Claire_Rig'];E=bpy.data.objects['Ethan_Rig'];R=[o for o in s.objects if o.name.startswith('Brief gold confirmation stroke')]
assert len(R)==3 and s.frame_start==1 and s.frame_end==141 and s.render.fps==30
rec=[]
for f in range(1,142):
 s.frame_set(f);bpy.context.view_layer.update()
 rec.append({'frame':f,'source_elapsed_s':(f-1)/30,'claire_pelvis_art_z':(C.matrix_world@C.pose.bones['pelvis'].head).z,'ethan_pelvis_art_z':(E.matrix_world@E.pose.bones['pelvis'].head).z,'gold_visual_scale':max(o.scale.x for o in R)})
visible=[x['frame'] for x in rec if x['gold_visual_scale']>.01]
assert min(visible)==120 and max(visible)==135
# Source knee/pose hold is not a tested loop; phases overlap and no timed game action is represented.
m={'status':'OFFLINE source timeline inspection; art staging candidate only','source_sha256':hashlib.sha256(Path(bpy.data.filepath).read_bytes()).hexdigest(),'source_frame_range':[1,141],'source_fps':30,'source_elapsed_s':140/30,'existing_approach_source_frames':[1,25],'existing_claire_lowering_source_frames':[25,59],'existing_ethan_rise_source_frames':[55,113],'existing_claire_recovery_source_frames':[90,126],'gold_scale_above_0_01_source_frames':[min(visible),max(visible)],'source_markers':[{'name':x.name,'frame':x.frame} for x in s.timeline_markers],'samples':rec,'game_event_binding':False,'actual_game_timing':False}
(d/'ART100_SourceTimeline.json').write_text(json.dumps(m,indent=2));print('source timeline read PASS',m['gold_scale_above_0_01_source_frames'])
